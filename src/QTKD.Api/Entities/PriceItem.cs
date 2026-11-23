namespace QTKD.Api.Entities;

/// <summary>Khóa chính ghép (PriceListId, ServiceCode): mỗi dịch vụ chỉ có một đơn giá trong một bảng giá.</summary>
public class PriceItem
{
    public int PriceListId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }

    public PriceList? PriceList { get; set; }
}
