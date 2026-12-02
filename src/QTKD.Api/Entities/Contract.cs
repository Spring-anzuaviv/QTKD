namespace QTKD.Api.Entities;

public class Contract
{
    public int Id { get; set; }
    public string ContractNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }

    /// <summary>Tên hợp đồng (bắt buộc khi gửi duyệt - Q2).</summary>
    public string? Name { get; set; }
    /// <summary>Khu vực sử dụng dịch vụ (bắt buộc khi gửi duyệt - Q2).</summary>
    public string? Region { get; set; }
    /// <summary>Dịch vụ sử dụng, là ServiceCode trong bảng giá (bắt buộc khi gửi duyệt - Q2).</summary>
    public string? ServiceCode { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;

    /// <summary>Người tạo hợp đồng; chỉ người này được gửi duyệt (Q1).</summary>
    public string CreatedBy { get; set; } = string.Empty;

    public Customer? Customer { get; set; }
}
