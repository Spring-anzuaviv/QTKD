Theo mục 5.4, demo cuối đi theo thứ tự clone → cấu hình → migration → chạy API → chạy test, kèm chạy lại luồng Tuần 06 (bước 18).

Trước khi demo: code Tuần 07 chưa được commit. Phải commit và push thì bản clone mới có test. Nhớ mở Docker Desktop.

1. Clone

git clone <link-repo> QTKD-demo
cd QTKD-demo

2. Cấu hình

Copy-Item .env.example .env
notepad .env # điền chuỗi kết nối Supabase, đừng để lộ mật khẩu khi quay/chụp

3. Migration

dotnet tool restore
dotnet ef database update --project src/QTKD.Api

4. Chạy API và luồng nghiệp vụ

dotnet run --project src/QTKD.Api --launch-profile http
Gửi request trong src/QTKD.Api/QTKD.Api.http hoặc Swagger (http://localhost:5113/swagger):

┌─────┬────────────────────────────────────────────┬───────────────────────────────────────────────────────┐
│ # │ Thao tác │ Kết quả mong đợi │
├─────┼────────────────────────────────────────────┼───────────────────────────────────────────────────────┤
│ 1 │ Tạo Customer │ 201 │
├─────┼────────────────────────────────────────────┼───────────────────────────────────────────────────────┤
│ 2 │ Tạo Contract chưa có tên, khu vực, dịch vụ │ 201, Draft │
├─────┼────────────────────────────────────────────┼───────────────────────────────────────────────────────┤
│ 3 │ Gửi duyệt │ 400, liệt kê trường thiếu, vẫn Draft │
├─────┼────────────────────────────────────────────┼───────────────────────────────────────────────────────┤
│ 4 │ Bổ sung dữ liệu │ 200 │
├─────┼────────────────────────────────────────────┼───────────────────────────────────────────────────────┤
│ 5 │ Gửi lại │ 200, PendingApproval │
├─────┼────────────────────────────────────────────┼───────────────────────────────────────────────────────┤
│ 6 │ Gửi lặp cùng Idempotency-Key │ 200, alreadySubmitted: true │
├─────┼────────────────────────────────────────────┼───────────────────────────────────────────────────────┤
│ 7 │ Sửa hợp đồng đã gửi │ 409 CONTRACT_NOT_EDITABLE │
├─────┼────────────────────────────────────────────┼───────────────────────────────────────────────────────┤
│ 8 │ Đọc lại hợp đồng và mở Table Editor │ PendingApproval, đúng 1 dòng trong approval_instances │
└─────┴────────────────────────────────────────────┴───────────────────────────────────────────────────────┘

Dùng id của hợp đồng vừa tạo ở bước 2 cho các bước 3–8. File .http đang ghi sẵn id 1 và số HD-2026-100, nên nếu Supabase đã có dữ liệu từ lần demo trước thì đổi cả hai.

5. Chạy test

Nhấn Ctrl+C để tắt API, rồi:
dotnet test --logger "console;verbosity=normal"
Mong đợi 37/37 pass.

6. Trình bày một lỗi đã sửa

Nên chọn TC07 vì dễ giải thích:

- Tái hiện: sửa một hợp đồng Draft và gửi kèm "status": "Approved".
- Trước khi sửa: API trả 200, bỏ qua status nhưng vẫn ghi các trường khác.
- Nguyên nhân: JSON mặc định bỏ qua trường lạ.
- Sau khi sửa: API trả 400 và dữ liệu giữ nguyên.

Mở docs/Week07-test-report.md để chỉ bảng TC01–TC08 và kết quả trước/sau (30/37 → 37/37).
