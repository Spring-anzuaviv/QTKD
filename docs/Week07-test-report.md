# Tuần 07 – Báo cáo kiểm thử

## Cách chạy

```powershell
# Cần Docker Desktop đang chạy
dotnet test --logger "trx;LogFileName=week07.trx" --results-directory docs/evidence
```

- **Unit test** (`tests/QTKD.Tests/Unit`): CTR-01, CTR-02, CTR-03, không cần database.
- **Integration test** (`tests/QTKD.Tests/Integration`): gọi API thật qua `WebApplicationFactory`, PostgreSQL 17 tạm trong Docker. Mỗi lần chạy tạo database `qtkd_test_*`, chạy migration, xong thì xóa. Không đọc `.env`, không đụng Supabase.

## Kết quả

| Lần chạy | Tổng | Pass | Fail | File |
|---|---|---|---|---|
| Trước khi sửa lỗi | 37 | 30 | 7 | `evidence/week07-before-fix.trx` |
| Sau khi sửa lỗi | 37 | 37 | 0 | `evidence/week07-after-fix.trx` |

## Bảng TC01–TC08

| TC | Thao tác | Trước sửa | Sau sửa | Tự động? | Test (trong `AcceptanceTests`) |
|---|---|---|---|---|---|
| TC01 | Tạo Customer hợp lệ | Pass | Pass | Tự động | `TC01_CreateValidCustomer_IsSavedAndReadable` |
| TC02 | Tạo Customer thiếu tên | Pass | Pass | Tự động | `TC02_CreateCustomerWithoutName_IsRejected` |
| TC03 | Sửa Contract ở Draft | Pass | Pass | Tự động | `TC03_EditDraftContract_Succeeds` |
| TC04 | Sửa Contract ở PendingApproval | Pass | Pass | Tự động | `TC04_EditPendingApprovalContract_IsRejectedAndUnchanged` |
| TC05 | Submit thiếu điều kiện CTR-02 | Pass | Pass | Tự động | `TC05_SubmitIncompleteContract_IsRejectedAndStaysDraft` |
| TC06 | Submit hợp lệ | Pass | Pass | Tự động | `TC06_SubmitValidContract_BecomesPendingApproval` |
| TC07 | Chuyển Draft thẳng Approved | **Fail** | Pass | Tự động | `TC07_SetApprovedThroughUpdate_IsRejected` |
| TC08 | Submit lặp | Pass | Pass | Tự động | `TC08_*` (cùng key, khác key, 8 request đồng thời) |

Không có TC nào phải chạy thủ công. Mã TC ở đây theo đề tuần 07, khác mã TC01–TC06 trong tài liệu US03.

## Lỗi tìm thấy và đã sửa

| # | Cách tái hiện | Trước sửa | Nguyên nhân | Cách sửa | Commit |
|---|---|---|---|---|---|
| 1 | `PUT /api/contracts/{id}` kèm `"status":"Approved"` | 200 (trạng thái vẫn Draft nhưng yêu cầu không bị từ chối, các trường khác vẫn bị ghi) | JSON bỏ qua trường lạ | `UpdateContractRequest` từ chối trường lạ → 400 | _điền sau khi commit_ |
| 2 | Submit với `Idempotency-Key` dài 101 ký tự | 500 | Không kiểm tra độ dài, DB báo lỗi `varchar(100)` | `[MaxLength(100)]` ở header → 400 | _điền sau khi commit_ |
| 3 | Tạo Contract với `X-User-Id` dài 101 ký tự | 500 | Như trên | Như trên | _điền sau khi commit_ |
| 4 | Thêm PriceItem `unitPrice` = 0.001 hoặc 10.005 | 201, giá bị làm tròn âm thầm (0.001 thành 0.00) | Chỉ kiểm tra `> 0`, cột là `numeric(18,2)` | Tối đa 2 chữ số thập phân → 400 | _điền sau khi commit_ |
| 5 | Thêm PriceItem `unitPrice` = 10^16 | 409 `PRICE_ITEM_DUPLICATE` (báo sai lỗi) | Tràn số bị `catch (DbUpdateException)` coi là trùng | Chặn giá trị tối đa → 400 | _điền sau khi commit_ |
| 6 | Đặt biến môi trường `ConnectionStrings__QtkdDb` khi đã có file `.env` | API dùng chuỗi trong `.env` (có thể ghi nhầm vào database thật) | `DotNetEnv` mặc định ghi đè biến môi trường | `Env.NoClobber()` | _điền sau khi commit_ |

Test tái hiện lỗi 2–6: `RegressionTests`; lỗi 1: `TC07`.

## Chạy lại luồng demo tuần 06

Chạy `dotnet ef database update` và `dotnet run` trên PostgreSQL tạm, gọi lần lượt: tạo Customer → Contract Draft → gửi thiếu (400) → bổ sung → gửi lại (200, PendingApproval) → lặp (không tạo thêm) → sửa (409). Kết quả: `evidence/week07-demo-flow.txt`.

## Lỗi/giới hạn còn tồn tại

- **Sửa và gửi duyệt cùng lúc:** `contracts` không có concurrency token, nên một `PUT` chạy song song với `submit` có thể ghi đè nội dung sau khi đã kiểm tra (CTR-01/02). Phát hiện khi đọc code, chưa có test tái hiện.
- `POST /api/contracts` vẫn bỏ qua trường lạ (hợp đồng luôn được tạo ở Draft).
- Dịch vụ của hợp đồng chưa đối chiếu với PriceItem.
- Chưa có xác thực thật: `X-User-Id` giả mạo được; `PUT` không kiểm tra người sửa.
- Chưa có Approval đầy đủ (Approve/Reject/Revision) và file đính kèm.
