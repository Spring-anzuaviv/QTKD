using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.DTOs;
using QTKD.Api.Entities;

namespace QTKD.Tests.Integration;

/// <summary>TC01–TC08 (mục 5.3): kiểm tra HTTP status, nội dung trả về VÀ dữ liệu trong database.</summary>
[Collection("api")]
public class AcceptanceTests(ApiFixture api)
{
    private Task<Contract> ContractInDb(int id)
        => api.WithDb(db => db.Contracts.AsNoTracking().SingleAsync(c => c.Id == id));

    private Task<int> ApprovalCount(int contractId)
        => api.WithDb(db => db.ApprovalInstances.CountAsync(a => a.ContractId == contractId));

    private static async Task<string> ErrorCode(HttpResponseMessage response)
        => (await ApiFixture.Read<JsonElement>(response)).GetProperty("code").GetString()!;

    private static object Edit(ContractResponse c, string name) => new
    {
        customerId = c.CustomerId, startDate = c.StartDate, endDate = c.EndDate,
        name, region = "Miền Bắc", serviceCode = "SVC-SUPPORT"
    };

    [Fact]
    public async Task TC01_CreateValidCustomer_IsSavedAndReadable()
    {
        var response = await api.Send(HttpMethod.Post, "/api/customers",
            new { name = "Công ty TC01", phone = "0912345678", email = "tc01@example.com" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ApiFixture.Read<CustomerResponse>(response);
        var read = await ApiFixture.Read<CustomerResponse>(await api.Client.GetAsync(response.Headers.Location));
        Assert.Equal(created, read);
        var row = await api.WithDb(db => db.Customers.SingleAsync(c => c.Id == created.Id));
        Assert.Equal(("Công ty TC01", "0912345678", "tc01@example.com", CustomerStatus.Active),
            (row.Name, row.Phone, row.Email, row.Status));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TC02_CreateCustomerWithoutName_IsRejected(string? name)
    {
        var before = await api.WithDb(db => db.Customers.CountAsync());

        var response = await api.Send(HttpMethod.Post, "/api/customers", new { name, phone = "0912345678" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ApiFixture.Read<JsonElement>(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Name", out _), errors.ToString());
        Assert.Equal(before, await api.WithDb(db => db.Customers.CountAsync()));
    }

    [Fact]
    public async Task TC03_EditDraftContract_Succeeds()
    {
        var contract = await api.CreateContract();

        var response = await api.Send(HttpMethod.Put, $"/api/contracts/{contract.Id}", Edit(contract, "Tên mới"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Tên mới", (await ApiFixture.Read<ContractResponse>(response)).Name);
        var row = await ContractInDb(contract.Id);
        Assert.Equal(("Tên mới", "Miền Bắc", ContractStatus.Draft), (row.Name, row.Region, row.Status));
    }

    [Fact]
    public async Task TC04_EditPendingApprovalContract_IsRejectedAndUnchanged()
    {
        var contract = await api.CreateContract();
        (await api.Submit(contract.Id, "tc04")).EnsureSuccessStatusCode();

        var response = await api.Send(HttpMethod.Put, $"/api/contracts/{contract.Id}", Edit(contract, "Tên mới"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CONTRACT_NOT_EDITABLE", await ErrorCode(response));
        var row = await ContractInDb(contract.Id);
        Assert.Equal(("HĐ hosting", "Miền Nam", ContractStatus.PendingApproval), (row.Name, row.Region, row.Status));
    }

    [Fact]
    public async Task TC05_SubmitIncompleteContract_IsRejectedAndStaysDraft()
    {
        var contract = await api.CreateContract(complete: false);

        var response = await api.Submit(contract.Id, "tc05");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ApiFixture.Read<JsonElement>(response);
        Assert.Equal("SUBMIT_CONDITIONS_NOT_MET", body.GetProperty("code").GetString());
        Assert.Equal(["name", "region", "serviceCode"],
            body.GetProperty("errors").EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(ContractStatus.Draft, (await ContractInDb(contract.Id)).Status);
        Assert.Equal(0, await ApprovalCount(contract.Id));
    }

    /// <summary>Luồng demo tuần 06: tạo → gửi thiếu (thất bại) → bổ sung → gửi lại → đọc lại trạng thái.</summary>
    [Fact]
    public async Task TC06_SubmitValidContract_BecomesPendingApproval()
    {
        var contract = await api.CreateContract(complete: false);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Submit(contract.Id, "tc06-a")).StatusCode);
        (await api.Send(HttpMethod.Put, $"/api/contracts/{contract.Id}", Edit(contract, "Bổ sung"))).EnsureSuccessStatusCode();

        var response = await api.Submit(contract.Id, "tc06-b");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ApiFixture.Read<SubmitContractResponse>(response);
        Assert.Equal((ContractStatus.PendingApproval, "sales01", false),
            (body.Status, body.SubmittedBy, body.AlreadySubmitted));
        var read = await ApiFixture.Read<ContractResponse>(await api.Client.GetAsync($"/api/contracts/{contract.Id}"));
        Assert.Equal(ContractStatus.PendingApproval, read.Status);
        Assert.Equal(ContractStatus.PendingApproval, (await ContractInDb(contract.Id)).Status);
        Assert.Equal(1, await ApprovalCount(contract.Id));
        var history = await api.WithDb(db => db.ContractHistories
            .SingleAsync(h => h.ContractId == contract.Id && h.Action == "Submit"));
        Assert.Equal((ContractStatus.Draft, ContractStatus.PendingApproval), (history.FromStatus!.Value, history.ToStatus));
    }

    [Fact]
    public async Task TC07_SetApprovedThroughUpdate_IsRejected()
    {
        var contract = await api.CreateContract();

        var response = await api.Send(HttpMethod.Put, $"/api/contracts/{contract.Id}", new
        {
            customerId = contract.CustomerId, startDate = contract.StartDate, endDate = contract.EndDate,
            name = "x", status = "Approved"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var row = await ContractInDb(contract.Id);
        Assert.Equal((ContractStatus.Draft, "HĐ hosting"), (row.Status, row.Name));
    }

    [Fact]
    public async Task TC08_ResubmitSameKey_ReturnsFirstResult()
    {
        var contract = await api.CreateContract();
        var first = await ApiFixture.Read<SubmitContractResponse>(await api.Submit(contract.Id, "tc08"));

        var response = await api.Submit(contract.Id, "tc08");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var second = await ApiFixture.Read<SubmitContractResponse>(response);
        Assert.True(second.AlreadySubmitted);
        Assert.Equal(first.ApprovalInstanceId, second.ApprovalInstanceId);
        Assert.Equal(1, await ApprovalCount(contract.Id));
        Assert.Equal(1, await api.WithDb(db => db.ContractHistories
            .CountAsync(h => h.ContractId == contract.Id && h.Action == "Submit")));
    }

    [Fact]
    public async Task TC08_ResubmitDifferentKey_IsRejected()
    {
        var contract = await api.CreateContract();
        (await api.Submit(contract.Id, "tc08-a")).EnsureSuccessStatusCode();

        var response = await api.Submit(contract.Id, "tc08-b");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CONTRACT_INVALID_STATE", await ErrorCode(response));
        Assert.Equal(1, await ApprovalCount(contract.Id));
    }

    [Fact]
    public async Task TC08_ConcurrentSubmits_CreateOnlyOneApproval()
    {
        var contract = await api.CreateContract();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => api.Submit(contract.Id, $"race-{i}")));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await ApprovalCount(contract.Id));
    }

    [Fact]
    public async Task Submit_ByAnotherUser_IsForbidden()
    {
        var contract = await api.CreateContract();

        var response = await api.Send(HttpMethod.Post, $"/api/contracts/{contract.Id}/submit",
            new { confirmed = true, comment = "x" }, userId: "sales02", idempotencyKey: "other");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ContractStatus.Draft, (await ContractInDb(contract.Id)).Status);
    }
}
