using QTKD.Api.Domain;
using QTKD.Api.Entities;

namespace QTKD.Tests.Unit;

/// <summary>Unit test quy tắc nghiệp vụ: không cần API hay database.</summary>
public class ContractRulesTests
{
    private static Customer ValidCustomer() => new()
    {
        Id = 1, Name = "Công ty Minh Phát", Phone = "0901234567",
        Email = "lienhe@minhphat.vn", Status = CustomerStatus.Active
    };

    private static Contract ValidContract() => new()
    {
        ContractNo = "HD-2026-018", CustomerId = 1, Name = "HĐ hosting", Region = "Miền Nam",
        ServiceCode = "SVC-HOSTING", StartDate = new(2026, 1, 1), EndDate = new(2026, 12, 31)
    };

    // ---- CTR-01 ----
    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested)]
    public void CTR01_DraftOrRevisionRequested_CanEdit(ContractStatus status)
        => Assert.True(ContractRules.CanEdit(status));

    [Theory]
    [InlineData(ContractStatus.PendingApproval)]
    [InlineData(ContractStatus.Approved)]
    public void CTR01_OtherStatuses_CannotEdit(ContractStatus status)
        => Assert.False(ContractRules.CanEdit(status));

    // ---- CTR-02 ----
    [Fact]
    public void CTR02_CompleteContract_HasNoErrors()
        => Assert.Empty(ContractRules.ValidateForSubmit(ValidContract(), ValidCustomer()));

    public static TheoryData<string, Action<Contract, Customer>> MissingConditions => new()
    {
        { "name", (c, _) => c.Name = " " },
        { "region", (c, _) => c.Region = null },
        { "serviceCode", (c, _) => c.ServiceCode = "" },
        { "startDate", (c, _) => c.StartDate = default },
        { "startDate", (c, _) => c.EndDate = default },
        { "startDate", (c, _) => c.EndDate = c.StartDate },
        { "customerId", (_, k) => k.Status = CustomerStatus.Inactive },
        { "customerName", (_, k) => k.Name = "" },
        { "customerPhone", (_, k) => k.Phone = null },
        { "customerEmail", (_, k) => k.Email = null },
    };

    [Theory]
    [MemberData(nameof(MissingConditions))]
    public void CTR02_OneMissingCondition_ReportsExactlyThatField(string field, Action<Contract, Customer> breakIt)
    {
        var contract = ValidContract();
        var customer = ValidCustomer();
        breakIt(contract, customer);

        var errors = ContractRules.ValidateForSubmit(contract, customer);

        Assert.Equal(field, Assert.Single(errors).Key);
    }

    [Fact]
    public void CTR02_CustomerNotFound_ReportsCustomerId()
        => Assert.Equal("customerId", Assert.Single(ContractRules.ValidateForSubmit(ValidContract(), null)).Key);

    // ---- CTR-03 ----
    [Fact]
    public void CTR03_DraftToPendingApproval_IsAllowed()
        => Assert.True(ContractRules.IsTransitionAllowed(ContractStatus.Draft, ContractStatus.PendingApproval));

    [Fact]
    public void CTR03_DraftToApproved_IsRejected()
        => Assert.False(ContractRules.IsTransitionAllowed(ContractStatus.Draft, ContractStatus.Approved));
}
