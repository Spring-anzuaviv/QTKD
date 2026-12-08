using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace QTKD.Tests.Integration;

/// <summary>Test tái hiện các lỗi tìm thấy ở tuần 07 (xem docs/Week07-test-report.md).</summary>
[Collection("api")]
public class RegressionTests(ApiFixture api)
{
    [Fact]
    public async Task Submit_IdempotencyKeyTooLong_Returns400()
    {
        var contract = await api.CreateContract();

        var response = await api.Submit(contract.Id, new string('k', 101));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await api.WithDb(db => db.ApprovalInstances.CountAsync(a => a.ContractId == contract.Id)));
    }

    [Fact]
    public async Task CreateContract_UserIdTooLong_Returns400()
    {
        var customer = await api.CreateCustomer();

        var response = await api.Send(HttpMethod.Post, "/api/contracts",
            new { contractNo = "HD-LONG-USER", customerId = customer.Id, startDate = "2026-01-01", endDate = "2026-12-31" },
            userId: new string('u', 101));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await api.WithDb(db => db.Contracts.AnyAsync(c => c.ContractNo == "HD-LONG-USER")));
    }

    [Theory]
    [InlineData("0.001")]               // làm tròn thành 0.00 trong cột numeric(18,2)
    [InlineData("10.005")]              // bị làm tròn âm thầm
    [InlineData("10000000000000000")]   // vượt numeric(18,2)
    public async Task AddPriceItem_UnitPriceNotStorable_Returns400(string price)
    {
        var code = $"SVC-{Guid.NewGuid():N}";

        var response = await api.Send(HttpMethod.Post, "/api/price-lists/1/items",
            new { serviceCode = code, unitPrice = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await api.WithDb(db => db.PriceItems.AnyAsync(i => i.ServiceCode == code)));
    }

    /// <summary>File .env không được ghi đè biến môi trường đã đặt sẵn (CI, test, máy chủ).</summary>
    [Fact]
    public void DotEnvFile_DoesNotOverrideEnvironmentVariable()
    {
        const string key = "ConnectionStrings__QtkdDb";
        var previous = Environment.GetEnvironmentVariable(key);
        // Program.cs tìm .env từ thư mục hiện tại ngược lên -> đặt file giả ngay tại thư mục chạy test.
        var envFile = Path.Combine(Directory.GetCurrentDirectory(), ".env");
        try
        {
            File.WriteAllText(envFile, $"{key}=Host=from-dotenv\n");
            Environment.SetEnvironmentVariable(key, "Host=from-environment");

            using var factory = new WebApplicationFactory<Program>();
            var actual = factory.Services.GetRequiredService<IConfiguration>().GetConnectionString("QtkdDb");

            Assert.Equal("Host=from-environment", actual);
        }
        finally
        {
            Environment.SetEnvironmentVariable(key, previous);
            File.Delete(envFile);
        }
    }
}
