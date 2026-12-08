using QTKD.Api.Entities;

namespace QTKD.Api.Domain;

/// <summary>Quy tắc nghiệp vụ hợp đồng (CTR-01..03) dạng hàm thuần, dễ unit test ở tuần 07.</summary>
public static class ContractRules
{
    /// <summary>CTR-01: chỉ sửa khi Draft hoặc RevisionRequested.</summary>
    public static bool CanEdit(ContractStatus status)
        => status is ContractStatus.Draft or ContractStatus.RevisionRequested;

    /// <summary>
    /// CTR-03: không chuyển thẳng Draft -> Approved.
    /// Phạm vi US03 chỉ cho phép Draft -> PendingApproval.
    /// </summary>
    public static bool IsTransitionAllowed(ContractStatus from, ContractStatus to)
        => (from, to) == (ContractStatus.Draft, ContractStatus.PendingApproval);

    /// <summary>Trạng thái cho phép gửi duyệt (A2).</summary>
    public static bool CanSubmit(ContractStatus status) => status == ContractStatus.Draft;

    /// <summary>
    /// CTR-02 + Q2: khách hàng hợp lệ, ngày hiệu lực hợp lệ, đủ trường bắt buộc.
    /// Trả về dictionary field -> danh sách lỗi (rỗng nếu đạt).
    /// </summary>
    public static Dictionary<string, string[]> ValidateForSubmit(Contract contract, Customer? customer)
    {
        var errors = new Dictionary<string, string[]>();

        if (customer is null)
            errors["customerId"] = ["Khách hàng không tồn tại."];
        else
        {
            if (customer.Status != CustomerStatus.Active)
                errors["customerId"] = ["Khách hàng không ở trạng thái Active."];
            if (string.IsNullOrWhiteSpace(customer.Name))
                errors["customerName"] = ["Thiếu tên khách hàng."];
            if (string.IsNullOrWhiteSpace(customer.Phone))
                errors["customerPhone"] = ["Thiếu số điện thoại liên hệ của khách hàng."];
            if (string.IsNullOrWhiteSpace(customer.Email))
                errors["customerEmail"] = ["Thiếu email liên hệ của khách hàng."];
        }

        if (string.IsNullOrWhiteSpace(contract.Name))
            errors["name"] = ["Thiếu tên hợp đồng."];
        if (string.IsNullOrWhiteSpace(contract.Region))
            errors["region"] = ["Thiếu khu vực sử dụng dịch vụ."];
        if (string.IsNullOrWhiteSpace(contract.ServiceCode))
            errors["serviceCode"] = ["Thiếu dịch vụ sử dụng."];

        var dateErrors = ValidateDates(contract.StartDate, contract.EndDate);
        if (dateErrors.Length > 0)
            errors["startDate"] = dateErrors;

        return errors;
    }

    public static string[] ValidateDates(DateOnly start, DateOnly end)
    {
        var errors = new List<string>();
        if (start == default) errors.Add("Thiếu ngày bắt đầu hợp đồng.");
        if (end == default) errors.Add("Thiếu ngày kết thúc hợp đồng.");
        if (start != default && end != default && end <= start)
            errors.Add("Ngày kết thúc phải sau ngày bắt đầu.");
        return [.. errors];
    }
}
