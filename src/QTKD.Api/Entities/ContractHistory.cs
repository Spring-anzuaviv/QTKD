namespace QTKD.Api.Entities;

/// <summary>Lịch sử xử lý (audit) của hợp đồng.</summary>
public class ContractHistory
{
    public int Id { get; set; }
    public int ContractId { get; set; }
    public string Action { get; set; } = string.Empty;
    public ContractStatus? FromStatus { get; set; }
    public ContractStatus ToStatus { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime PerformedAt { get; set; }
    public string? Comment { get; set; }

    public Contract? Contract { get; set; }
}
