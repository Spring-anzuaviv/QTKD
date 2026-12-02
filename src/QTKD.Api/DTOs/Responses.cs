using QTKD.Api.Entities;

namespace QTKD.Api.DTOs;

public record CustomerResponse(int Id, string Name, string? Phone, string? Email, CustomerStatus Status);

public record ContractResponse(
    int Id,
    string ContractNo,
    int CustomerId,
    string? CustomerName,
    string? Name,
    string? Region,
    string? ServiceCode,
    DateOnly StartDate,
    DateOnly EndDate,
    ContractStatus Status,
    string CreatedBy);

public record PriceListResponse(int Id, string Name, DateOnly EffectiveDate);

public record PriceListDetailResponse(int Id, string Name, DateOnly EffectiveDate, IReadOnlyList<PriceItemResponse> Items);

public record PriceItemResponse(int PriceListId, string ServiceCode, decimal UnitPrice);

/// <summary>Kết quả gửi duyệt thành công (hoặc kết quả đã ghi nhận trước đó khi gửi lặp cùng Idempotency-Key).</summary>
public record SubmitContractResponse(
    int ContractId,
    string ContractNo,
    ContractStatus Status,
    int ApprovalInstanceId,
    string CurrentStep,
    string CurrentApprover,
    DateTime DueAt,
    string SubmittedBy,
    DateTime SubmittedAt,
    bool AlreadySubmitted);
