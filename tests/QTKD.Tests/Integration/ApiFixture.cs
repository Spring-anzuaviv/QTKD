using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using QTKD.Api.Data;
using QTKD.Api.DTOs;
using Testcontainers.PostgreSql;

namespace QTKD.Tests.Integration;

/// <summary>
/// Database kiểm thử RIÊNG: mỗi lần chạy tạo database mới qtkd_test_xxx, chạy migration, xong thì xóa.
/// Mặc định dùng PostgreSQL trong Docker (Testcontainers). Không có Docker thì đặt biến QTKD_TEST_DB
/// trỏ tới một PostgreSQL dùng để test. KHÔNG bao giờ đọc ConnectionStrings__QtkdDb / .env.
/// </summary>
public class ApiFixture : IAsyncLifetime
{
    private readonly BeforeSaveHook _hook = new();

    /// <summary>Chạy action ngay trước lần SaveChanges kế tiếp, để tái hiện hai request chen nhau.</summary>
    public void BeforeNextSave(Func<Task> action) => _hook.Next = action;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private PostgreSqlContainer? _container;
    private WebApplicationFactory<Program> _factory = null!;
    private string _connectionString = null!;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable("QTKD_TEST_DB");
        if (string.IsNullOrWhiteSpace(server))
        {
            _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await _container.StartAsync();
            server = _container.GetConnectionString();
        }
        _connectionString = new NpgsqlConnectionStringBuilder(server)
        {
            Database = $"qtkd_test_{Guid.NewGuid():N}"
        }.ConnectionString;

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<QtkdDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<QtkdDbContext>>();
            services.AddDbContext<QtkdDbContext>(o => o.UseNpgsql(_connectionString).AddInterceptors(_hook));
        }));
        Client = _factory.CreateClient();

        await WithDb(db => db.Database.MigrateAsync());
    }

    public async Task DisposeAsync()
    {
        await WithDb(db => db.Database.EnsureDeletedAsync());
        await _factory.DisposeAsync();
        if (_container is not null) await _container.DisposeAsync();
    }

    /// <summary>Đọc/ghi thẳng database bằng DbContext mới (không dính cache của request).</summary>
    public async Task<T> WithDb<T>(Func<QtkdDbContext, Task<T>> action)
    {
        using var scope = _factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<QtkdDbContext>());
    }

    public Task WithDb(Func<QtkdDbContext, Task> action)
        => WithDb(async db => { await action(db); return true; });

    // ---- Helper tạo dữ liệu qua API ----
    public async Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null,
        string? userId = null, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (userId is not null) request.Headers.Add("X-User-Id", userId);
        if (idempotencyKey is not null) request.Headers.Add("Idempotency-Key", idempotencyKey);
        return await Client.SendAsync(request);
    }

    public static async Task<T> Read<T>(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public async Task<CustomerResponse> CreateCustomer()
    {
        var response = await Send(HttpMethod.Post, "/api/customers",
            new { name = "Công ty Minh Phát", phone = "0901234567", email = "lienhe@minhphat.vn" });
        response.EnsureSuccessStatusCode();
        return await Read<CustomerResponse>(response);
    }

    /// <summary>Hợp đồng Draft; complete=false thì thiếu name/region/serviceCode (chưa đạt CTR-02).</summary>
    public async Task<ContractResponse> CreateContract(bool complete = true)
    {
        var customer = await CreateCustomer();
        var response = await Send(HttpMethod.Post, "/api/contracts", new
        {
            contractNo = $"HD-{Guid.NewGuid():N}",
            customerId = customer.Id,
            startDate = "2026-01-01",
            endDate = "2026-12-31",
            name = complete ? "HĐ hosting" : null,
            region = complete ? "Miền Nam" : null,
            serviceCode = complete ? "SVC-HOSTING" : null
        }, userId: "sales01");
        response.EnsureSuccessStatusCode();
        return await Read<ContractResponse>(response);
    }

    public Task<HttpResponseMessage> Submit(int contractId, string key)
        => Send(HttpMethod.Post, $"/api/contracts/{contractId}/submit",
            new { confirmed = true, comment = "Gửi duyệt" }, userId: "sales01", idempotencyKey: key);
}

public class BeforeSaveHook : SaveChangesInterceptor
{
    public Func<Task>? Next;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        var action = Interlocked.Exchange(ref Next, null); // chỉ chạy một lần
        if (action is not null) await action();
        return result;
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture>;
