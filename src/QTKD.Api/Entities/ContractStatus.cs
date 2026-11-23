namespace QTKD.Api.Entities;

/// <summary>Trạng thái hợp đồng (theo sơ đồ trạng thái Phase 1).</summary>
public enum ContractStatus
{
    Draft,
    PendingApproval,
    RevisionRequested,
    Approved
}
