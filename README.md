# QTKD – Hệ thống Quản trị Kinh doanh (Phase 2, Tuần 05–07)

Web API quản lý Customer, Contract, PriceList/PriceItem: ASP.NET Core (.NET 10) + EF Core + PostgreSQL (Supabase).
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
- Docker Desktop (chỉ để chạy integration test, mục 6)
- Một project **Supabase** (PostgreSQL trên cloud) — không cần cài PostgreSQL trên máy.

## 1. Cấu hình database (Supabase)

1. Trên [supabase.com](https://supabase.com) mở project → **Connect** → tab **Session pooler**, lấy thông tin kết nối:
   - Host dạng `aws-0-<region>.pooler.supabase.com`
   - Port **5432** (dùng Session pooler; không dùng 6543 vì EF Core migration không tương thích transaction pooler)
   - Database `postgres`
   - Username dạng `postgres.<project-ref>` (không phải chỉ `postgres`)
   - Password: mật khẩu database đã đặt khi tạo project (Project Settings → Database → Reset password nếu quên)
2. Tại thư mục gốc repo, sao chép file mẫu rồi điền thông tin:

```powershell
Copy-Item .env.example .env
```

```env
ConnectionStrings__QtkdDb=Host=aws-0-<region>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<mat_khau>;SSL Mode=Require;Trust Server Certificate=true
```

`.env` đã nằm trong `.gitignore` — **không commit**. `Program.cs` tự nạp `.env` (tìm ngược lên các thư mục cha) trước khi đọc cấu hình, nên các lệnh `dotnet run` và `dotnet ef` đều dùng được. `appsettings.json` chỉ chứa chuỗi kết nối localhost mẫu, không có mật khẩu và bị `.env` ghi đè.

Cách khác: `dotnet user-secrets set "ConnectionStrings:QtkdDb" "<chuoi_ket_noi>" --project src/QTKD.Api`.

## 2. Chạy migration

```powershell
dotnet tool restore
dotnet restore
dotnet ef database update --project src/QTKD.Api
```

Lệnh này tạo các bảng trong schema `public` của Supabase và dữ liệu mẫu:

| Bảng                                   | Dữ liệu mẫu                                        |
| -------------------------------------- | -------------------------------------------------- |
| customers                              | Công ty Minh Phát (Id 1), Công ty An Khang (Id 2)  |
| contracts                              | HD-2026-018 – khách Minh Phát – trạng thái `Draft` |
| price_lists                            | Bảng giá 2026                                      |
| price_items                            | SVC-HOSTING 1.500.000; SVC-SUPPORT 500.000         |
| approval_instances, contract_histories | (tuần 06) rỗng ban đầu                             |

Không dùng được `dotnet ef`? Mở Supabase → **SQL Editor**, dán và chạy lần lượt `docs/InitialCreate.sql` rồi `docs/Week06_SubmitContract.sql` (script tuần 06 chỉ chứa phần thay đổi từ InitialCreate).

Xem dữ liệu: Supabase → **Table Editor** (hoặc SQL Editor).

## 3. Khởi động API

```powershell
dotnet run --project src/QTKD.Api --launch-profile http
```

Swagger UI: http://localhost:5113/swagger — request mẫu: `src/QTKD.Api/QTKD.Api.http`.

## 4. Thử 2 endpoint

| Method | Endpoint            | Thành công               | Lỗi                  |
| ------ | ------------------- | ------------------------ | -------------------- |
| GET    | /api/customers      | 200 – danh sách customer |                      |
| GET    | /api/contracts/{id} | 200 – chi tiết contract  | 404 (ProblemDetails) |

```powershell
curl http://localhost:5113/api/customers
curl http://localhost:5113/api/contracts/1
```

Kết quả mong đợi của `/api/contracts/1`:

```json
{
  "id": 1,
  "contractNo": "HD-2026-018",
  "customerId": 1,
  "customerName": "Công ty Minh Phát",
  "startDate": "2026-01-01",
  "endDate": "2026-12-31",
  "status": "Draft"
}
```

Đối chiếu với database (chạy trong Supabase → SQL Editor):

```sql
SELECT c."Id", c."ContractNo", c."Status", cu."Name" FROM contracts c JOIN customers cu ON cu."Id" = c."CustomerId";
```

## Mô hình dữ liệu (tuần 05)

```
Customer 1 ──< Contract          Contract.CustomerId (FK, Restrict)
PriceList 1 ──< PriceItem        PK (PriceListId, ServiceCode); FK cascade
Contract 1 ──< ApprovalInstance  (tuần 06) mỗi lần gửi duyệt; unique 1 bản ghi Pending/hợp đồng
Contract 1 ──< ContractHistory   (tuần 06) lịch sử xử lý (audit)
```

Tuần 06 đã bổ sung trường (Phone, Email, Name, Region, ServiceCode, CreatedBy) và 2 bảng bằng migration `Week06_SubmitContract`; lý do ghi ở `docs/Week06-API-and-traceability.md`.

## Lỗi thường gặp

| Lỗi                                                           | Cách xử lý                                                                             |
| ------------------------------------------------------------- | -------------------------------------------------------------------------------------- |
| `Connection string 'QtkdDb' not found`                        | Chưa có file `.env` ở thư mục gốc (hoặc thiếu dòng `ConnectionStrings__QtkdDb`)        |
| `password authentication failed` / `Tenant or user not found` | Sai mật khẩu, hoặc Username thiếu hậu tố `.<project-ref>`                              |
| `Failed to connect` / timeout                                 | Sai Host/Port; dùng Session pooler cổng 5432; kiểm tra project Supabase không bị pause |
| `SSL`/certificate error                                       | Thêm `SSL Mode=Require;Trust Server Certificate=true` vào chuỗi kết nối                |
| `prepared statement ... already exists`                       | Đang dùng cổng 6543 (transaction pooler) — đổi sang 5432                               |
| `dotnet-ef` không nhận                                        | Chạy `dotnet tool restore` ở thư mục gốc repo                                          |

## 5. Tuần 06 – Chức năng & US03

Customer/Contract/PriceList CRUD cơ bản có kiểm tra nghiệp vụ, và `POST /api/contracts/{id}/submit` (US03). Cần chạy migration mới:

```powershell
dotnet ef database update --project src/QTKD.Api
```

Danh sách API, request/response mẫu, bảng đối chiếu CTR-01..03 và các giả định: `docs/Week06-API-and-traceability.md`. Request demo: `src/QTKD.Api/QTKD.Api.http`.

## 6. Tuần 07 – Kiểm thử

Mở Docker Desktop rồi chạy ở thư mục gốc:

```powershell
dotnet test
```

Test dùng PostgreSQL tạm trong Docker, không đụng database Supabase. Không có Docker: đặt biến `QTKD_TEST_DB` là chuỗi kết nối tới một PostgreSQL **dành riêng cho test** có quyền tạo database (chưa thử với Supabase).

Demo cuối: clone → cấu hình `.env` (mục 1) → migration (mục 2) → chạy API (mục 3) → `dotnet test`.

Kết quả TC01–TC08, lỗi đã sửa và lỗi còn tồn tại: `docs/Week07-Test-Report.docx`.
