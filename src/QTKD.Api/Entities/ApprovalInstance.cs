namespace QTKD.Api.Entities;

public enum ApprovalStatus
{
    Pending
}

/// <summary>
/// Một lần gửi duyệt của hợp đồng. Tuần 06 chỉ "mô phỏng" bước đầu của quy trình duyệt:
/// chỉ ghi nhận bước/người xử lý kế tiếp và hạn xử lý, chưa có Approve/Reject.
/// </summary>
public class ApprovalInstance
{
    public int Id { get; set; }
    public int ContractId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public string SubmittedBy { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string CurrentStep { get; set; } = string.Empty;
    public string CurrentApprover { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }

    public Contract? Contract { get; set; }
}
