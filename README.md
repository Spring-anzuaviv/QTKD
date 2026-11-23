# QTKD – Hệ thống Quản trị Kinh doanh (Phase 2, Tuần 05)

Web API quản lý Customer, Contract, PriceList/PriceItem: ASP.NET Core (.NET 10) + EF Core + PostgreSQL.
Tuần 05 chuẩn bị nền tảng: entity, database, dữ liệu mẫu và 2 endpoint đọc dữ liệu. Tuần 06–07 tiếp tục trên cùng repository này.

## Cấu trúc

```
QTKD/
├─ src/QTKD.Api/      API: Controllers / Services / Data (DbContext, Migrations) / Entities / DTOs
├─ tests/             xUnit (tuần 07)
├─ docs/              thiết kế, tài liệu API, minh chứng
└─ README.md
```

## Yêu cầu

- .NET SDK 10, Git
- PostgreSQL 15+ (cài sẵn hoặc Docker)

PostgreSQL bằng Docker (bỏ qua nếu đã cài sẵn):

```powershell
docker run --name qtkd-postgres -e POSTGRES_PASSWORD=<mat_khau> -p 5432:5432 -d postgres:17
```

## 1. Cấu hình database

`appsettings.json` **không chứa mật khẩu**:

```json
"ConnectionStrings": { "QtkdDb": "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres" }
```

Mật khẩu lưu bằng User Secrets (nằm ngoài repository). Chạy tại thư mục gốc repo, thay `<mat_khau>`:

```powershell
dotnet user-secrets set "ConnectionStrings:QtkdDb" "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres;Password=<mat_khau>" --project src/QTKD.Api
```

Hoặc dùng biến môi trường `ConnectionStrings__QtkdDb`.

## 2. Chạy migration

```powershell
dotnet tool restore
dotnet ef database update --project src/QTKD.Api
```

Lệnh này tạo database `qtkd_db`, 4 bảng `customers`, `contracts`, `price_lists`, `price_items` và dữ liệu mẫu:

| Bảng | Dữ liệu mẫu |
|------|-------------|
| customers | Công ty Minh Phát (Id 1), Công ty An Khang (Id 2) |
| contracts | HD-2026-018 – khách Minh Phát – trạng thái `Draft` |
| price_lists | Bảng giá 2026 |
| price_items | SVC-HOSTING 1.500.000; SVC-SUPPORT 500.000 |

Script SQL tương ứng: `docs/InitialCreate.sql`.

## 3. Khởi động API

```powershell
dotnet run --project src/QTKD.Api --launch-profile http
```

Swagger UI: http://localhost:5113/swagger — request mẫu: `src/QTKD.Api/QTKD.Api.http`.

## 4. Thử 2 endpoint

| Method | Endpoint | Thành công | Lỗi |
|--------|----------|-----------|-----|
| GET | /api/customers | 200 – danh sách customer | |
| GET | /api/contracts/{id} | 200 – chi tiết contract | 404 (ProblemDetails) |

```powershell
curl http://localhost:5113/api/customers
curl http://localhost:5113/api/contracts/1
```

Kết quả mong đợi của `/api/contracts/1`:

```json
{ "id": 1, "contractNo": "HD-2026-018", "customerId": 1, "customerName": "Công ty Minh Phát",
  "startDate": "2026-01-01", "endDate": "2026-12-31", "status": "Draft" }
```

Đối chiếu với database:

```sql
SELECT c."Id", c."ContractNo", c."Status", cu."Name" FROM contracts c JOIN customers cu ON cu."Id" = c."CustomerId";
```

## Mô hình dữ liệu (tuần 05)

```
Customer 1 ──< Contract          Contract.CustomerId (FK, Restrict)
PriceList 1 ──< PriceItem        PK (PriceListId, ServiceCode); FK cascade
```

Trường là gợi ý của đề thực hành; tuần 06 sẽ bổ sung (nội dung/tệp hợp đồng cho CTR-02…) bằng migration mới.

## Lỗi thường gặp

| Lỗi | Cách xử lý |
|-----|-----------|
| `Failed to connect to 127.0.0.1:5432` | PostgreSQL/container chưa chạy |
| `password authentication failed` | Mật khẩu trong user-secrets khác mật khẩu PostgreSQL |
| `Connection string 'QtkdDb' not found` | Chưa đặt `ConnectionStrings:QtkdDb` |
| `dotnet-ef` không nhận | Chạy `dotnet tool restore` ở thư mục gốc repo |
