using Microsoft.EntityFrameworkCore;
using Npgsql;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.DTOs;
using QTKD.Api.Entities;

namespace QTKD.Api.Services;

public class ContractService(QtkdDbContext db, TimeProvider clock) : IContractService
{
    // Tuần 06 CHƯA có workflow duyệt đầy đủ: bước kế tiếp/người duyệt/hạn xử lý là giá trị mô phỏng cố định
    // (đáp ứng Q4 "hiển thị bước/người xử lý kế tiếp và hạn xử lý"). Cần PO xác nhận khi xây Approval.
    internal const string FirstStep = "Trưởng phòng Kinh doanh duyệt";
    internal const string FirstApprover = "Trưởng phòng Kinh doanh";
    internal static readonly TimeSpan FirstStepSla = TimeSpan.FromDays(3);

    private static ContractResponse ToResponse(Contract c, string? customerName) => new(
        c.Id, c.ContractNo, c.CustomerId, customerName, c.Name, c.Region, c.ServiceCode,
        c.StartDate, c.EndDate, c.Status, c.CreatedBy);

    // Lọc/sắp xếp phải làm TRÊN entity trước khi Select sang record (EF không dịch được OrderBy/Where trên constructor).
    private static IQueryable<ContractResponse> Project(IQueryable<Contract> query) => query
        .Select(c => new ContractResponse(
            c.Id, c.ContractNo, c.CustomerId, c.Customer!.Name, c.Name, c.Region, c.ServiceCode,
            c.StartDate, c.EndDate, c.Status, c.CreatedBy));

    public async Task<IReadOnlyList<ContractResponse>> GetAllAsync(CancellationToken ct = default)
        => await Project(db.Contracts.AsNoTracking().OrderBy(c => c.Id)).ToListAsync(ct);

    public Task<ContractResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        => Project(db.Contracts.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<Result<ContractResponse>> CreateAsync(string? userId, CreateContractRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return Result<ContractResponse>.Fail(ErrorKind.Unauthorized, "USER_REQUIRED", "Thiếu header X-User-Id.");

        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.ContractNo)) errors["contractNo"] = ["Số hợp đồng là bắt buộc."];

        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct);
        AddCustomerError(errors, customer);

        var dateErrors = ContractRules.ValidateDates(request.StartDate, request.EndDate);
        if (dateErrors.Length > 0) errors["startDate"] = dateErrors;

        if (errors.Count > 0)
            return Result<ContractResponse>.Invalid("VALIDATION_FAILED", "Dữ liệu không hợp lệ.", errors);

        var contractNo = request.ContractNo.Trim();
        if (await db.Contracts.AnyAsync(c => c.ContractNo == contractNo, ct))
            return Result<ContractResponse>.Fail(ErrorKind.Conflict, "CONTRACT_NO_DUPLICATE", $"Số hợp đồng '{contractNo}' đã tồn tại.");

        var contract = new Contract
        {
            ContractNo = contractNo,
            CustomerId = request.CustomerId,
            Name = request.Name?.Trim(),
            Region = request.Region?.Trim(),
            ServiceCode = request.ServiceCode?.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = ContractStatus.Draft,
            CreatedBy = userId.Trim()
        };
        db.Contracts.Add(contract);
        db.ContractHistories.Add(new ContractHistory
        {
            Contract = contract,
            Action = "Create",
            FromStatus = null,
            ToStatus = ContractStatus.Draft,
            PerformedBy = contract.CreatedBy,
            PerformedAt = clock.GetUtcNow().UtcDateTime
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return Result<ContractResponse>.Fail(ErrorKind.Conflict, "CONTRACT_NO_DUPLICATE", $"Số hợp đồng '{contractNo}' đã tồn tại.");
        }
        return Result<ContractResponse>.Ok(ToResponse(contract, customer!.Name));
    }

    public async Task<Result<ContractResponse>> UpdateAsync(int id, UpdateContractRequest request, CancellationToken ct = default)
    {
        var contract = await db.Contracts.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null)
            return Result<ContractResponse>.Fail(ErrorKind.NotFound, "CONTRACT_NOT_FOUND", $"Contract with id {id} does not exist.");

        // CTR-01: chỉ sửa khi Draft/RevisionRequested; sai trạng thái thì từ chối và không đổi dữ liệu.
        if (!ContractRules.CanEdit(contract.Status))
            return Result<ContractResponse>.Fail(ErrorKind.Conflict, "CONTRACT_NOT_EDITABLE",
                $"Hợp đồng ở trạng thái {contract.Status}, chỉ được sửa khi Draft hoặc RevisionRequested (CTR-01).");

        var errors = new Dictionary<string, string[]>();
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct);
        AddCustomerError(errors, customer);
        var dateErrors = ContractRules.ValidateDates(request.StartDate, request.EndDate);
        if (dateErrors.Length > 0) errors["startDate"] = dateErrors;
        if (errors.Count > 0)
            return Result<ContractResponse>.Invalid("VALIDATION_FAILED", "Dữ liệu không hợp lệ.", errors);

        contract.CustomerId = request.CustomerId;
        contract.Name = request.Name?.Trim();
        contract.Region = request.Region?.Trim();
        contract.ServiceCode = request.ServiceCode?.Trim();
        contract.StartDate = request.StartDate;
        contract.EndDate = request.EndDate;
        // Status KHÔNG nhận từ request => không thể nhảy Draft -> Approved qua PUT (CTR-03).
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<ContractResponse>.Fail(ErrorKind.Conflict, "CONTRACT_MODIFIED",
                "Hợp đồng vừa được thay đổi bởi yêu cầu khác, hãy tải lại rồi thử lại.");
        }
        return Result<ContractResponse>.Ok(ToResponse(contract, customer!.Name));
    }

    public async Task<Result<SubmitContractResponse>> SubmitAsync(
        int id, string? userId, string? idempotencyKey, SubmitContractRequest request, CancellationToken ct = default)
    {
        // 1-2. Nhận yêu cầu, kiểm tra quyền và trạng thái.
        var contract = await db.Contracts.Include(c => c.Customer).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null)
            return Fail(ErrorKind.NotFound, "CONTRACT_NOT_FOUND", $"Contract with id {id} does not exist.");

        if (string.IsNullOrWhiteSpace(userId))
            return Fail(ErrorKind.Unauthorized, "USER_REQUIRED", "Thiếu header X-User-Id.");
        userId = userId.Trim();

        // A1 / Q1: chỉ người tạo hợp đồng được gửi duyệt.
        if (!string.Equals(contract.CreatedBy, userId, StringComparison.Ordinal))
            return Fail(ErrorKind.Forbidden, "NOT_CONTRACT_OWNER", "Chỉ người tạo hợp đồng mới được gửi duyệt.");

        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return Result<SubmitContractResponse>.Invalid("VALIDATION_FAILED", "Dữ liệu không hợp lệ.",
                new Dictionary<string, string[]> { ["Idempotency-Key"] = ["Thiếu header Idempotency-Key."] });
        idempotencyKey = idempotencyKey.Trim();

        // A4 / AC05: gửi lặp cùng Idempotency-Key -> trả lại kết quả đã ghi nhận, không tạo thêm.
        var existing = await FindByKeyAsync(id, idempotencyKey, ct);
        if (existing is not null)
            return Result<SubmitContractResponse>.Ok(ToSubmitResponse(contract, existing, alreadySubmitted: true));

        // A2 / AC02: sai trạng thái. CTR-03 nằm ở IsTransitionAllowed: chỉ Draft -> PendingApproval.
        if (!ContractRules.CanSubmit(contract.Status)
            || !ContractRules.IsTransitionAllowed(contract.Status, ContractStatus.PendingApproval))
            return Fail(ErrorKind.Conflict, "CONTRACT_INVALID_STATE",
                $"Hợp đồng ở trạng thái {contract.Status}, chỉ gửi duyệt được khi ở trạng thái Draft.");

        // 3. A3 / AC03: xác nhận + comment (Q6) và CTR-02 (Q2). Trả TOÀN BỘ lỗi, không đổi dữ liệu.
        var errors = ContractRules.ValidateForSubmit(contract, contract.Customer);
        if (!request.Confirmed)
            errors["confirmed"] = ["Cần xác nhận gửi duyệt (hợp đồng sẽ không sửa được sau khi gửi)."];
        if (string.IsNullOrWhiteSpace(request.Comment))
            errors["comment"] = ["Comment là bắt buộc khi gửi duyệt."];
        if (errors.Count > 0)
            return Result<SubmitContractResponse>.Invalid("SUBMIT_CONDITIONS_NOT_MET",
                "Hợp đồng chưa đủ điều kiện gửi duyệt.", errors);

        // 4-6. Tạo approval instance + đổi trạng thái + ghi audit trong CÙNG một SaveChanges (một transaction):
        // lỗi ở bất kỳ bước nào (A5) thì không có gì được lưu, hợp đồng giữ nguyên trạng thái.
        var now = clock.GetUtcNow().UtcDateTime;
        var instance = new ApprovalInstance
        {
            Contract = contract,
            IdempotencyKey = idempotencyKey,
            Status = ApprovalStatus.Pending,
            SubmittedBy = userId,
            SubmittedAt = now,
            Comment = request.Comment!.Trim(),
            CurrentStep = FirstStep,
            CurrentApprover = FirstApprover,
            DueAt = now + FirstStepSla
        };
        var from = contract.Status;
        contract.Status = ContractStatus.PendingApproval;
        db.ApprovalInstances.Add(instance);
        db.ContractHistories.Add(new ContractHistory
        {
            Contract = contract,
            Action = "Submit",
            FromStatus = from,
            ToStatus = ContractStatus.PendingApproval,
            PerformedBy = userId,
            PerformedAt = now,
            Comment = instance.Comment
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || IsUniqueViolation(ex))
        {
            // AC05: request đồng thời cùng vượt qua kiểm tra; DB (unique index) chỉ cho một request thắng.
            db.ChangeTracker.Clear();
            var winner = await FindByKeyAsync(id, idempotencyKey, ct);
            var fresh = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == id, ct);
            if (winner is not null)
            {
                return Result<SubmitContractResponse>.Ok(ToSubmitResponse(fresh, winner, alreadySubmitted: true));
            }
            // Vẫn Draft nghĩa là bị sửa (không phải bị gửi) trong lúc đang kiểm tra: người gửi cần xem lại.
            return fresh.Status == ContractStatus.Draft
                ? Fail(ErrorKind.Conflict, "CONTRACT_MODIFIED", "Hợp đồng vừa được sửa, hãy tải lại rồi gửi lại.")
                : Fail(ErrorKind.Conflict, "CONTRACT_INVALID_STATE", "Hợp đồng đã được gửi duyệt bởi yêu cầu khác.");
        }

        // 7. Thành công.
        return Result<SubmitContractResponse>.Ok(ToSubmitResponse(contract, instance, alreadySubmitted: false));
    }

    private Task<ApprovalInstance?> FindByKeyAsync(int contractId, string key, CancellationToken ct)
        => db.ApprovalInstances.AsNoTracking()
            .FirstOrDefaultAsync(a => a.ContractId == contractId && a.IdempotencyKey == key, ct);

    private static SubmitContractResponse ToSubmitResponse(Contract c, ApprovalInstance a, bool alreadySubmitted) => new(
        c.Id, c.ContractNo, c.Status, a.Id, a.CurrentStep, a.CurrentApprover, a.DueAt, a.SubmittedBy, a.SubmittedAt, alreadySubmitted);

    private static void AddCustomerError(Dictionary<string, string[]> errors, Customer? customer)
    {
        if (customer is null) errors["customerId"] = ["Khách hàng không tồn tại."];
        else if (customer.Status != CustomerStatus.Active) errors["customerId"] = ["Khách hàng không ở trạng thái Active."];
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static Result<SubmitContractResponse> Fail(ErrorKind kind, string code, string message)
        => Result<SubmitContractResponse>.Fail(kind, code, message);
}
