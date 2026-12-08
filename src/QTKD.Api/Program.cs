using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Services;

// Nạp file .env (tìm ngược lên các thư mục cha) vào biến môi trường trước khi đọc configuration.
// NoClobber: biến môi trường đã đặt sẵn (CI, server, test) được ưu tiên hơn file .env.
DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Enum trả về dạng chữ ("Draft") thay vì số (0), khớp với cách lưu trong DB và tài liệu API.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// Connection string đọc từ configuration (appsettings / user-secrets / biến môi trường).
// Mật khẩu KHÔNG nằm trong appsettings.json -> không đưa lên Git.
string connectionString = builder.Configuration.GetConnectionString("QtkdDb")
    ?? throw new InvalidOperationException("Connection string 'QtkdDb' not found.");

builder.Services.AddDbContext<QtkdDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IContractService, ContractService>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "QTKD API v1"));
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

// Cho phép WebApplicationFactory<Program> ở tuần 07
public partial class Program;

