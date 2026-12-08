# Tuần 06 – Danh sách API và đối chiếu US03 / CTR-01..03

Quy ước chung
- Header giả lập danh tính (chưa có đăng nhập thật): `X-User-Id`. Gửi duyệt cần thêm `Idempotency-Key`.
- Thành công: JSON của resource (200/201). Lỗi: ProblemDetails (RFC 7807) có thêm `code`; lỗi 400 là ValidationProblemDetails với `errors` theo từng trường.
- Request mẫu chạy được: `src/QTKD.Api/QTKD.Api.http`. Migration: `Week06_SubmitContract` (script `docs/Week06_SubmitContract.sql`).

## API

| Method | Endpoint | Mô tả | Lỗi chính |
|---|---|---|---|
| GET/POST | /api/customers | Danh sách / tạo (name bắt buộc; phone, email đúng định dạng nếu có) | 400 |
| GET/PUT | /api/customers/{id} | Chi tiết / cập nhật | 400, 404 |
| GET/POST | /api/contracts | Danh sách / tạo Draft (header `X-User-Id`) | 400 (customer không hợp lệ, ngày sai), 401, 409 `CONTRACT_NO_DUPLICATE` |
| GET/PUT | /api/contracts/{id} | Chi tiết / cập nhật (không nhận Status) | 400, 404, 409 `CONTRACT_NOT_EDITABLE` (CTR-01) |
| POST | /api/contracts/{id}/submit | **US03** gửi duyệt | 400, 401, 403, 404, 409 |
| GET/POST | /api/price-lists | Danh sách / tạo bảng giá | 400 |
| GET | /api/price-lists/{id} | Chi tiết kèm items | 404 |
| GET/POST | /api/price-lists/{id}/items | Xem / thêm PriceItem (unitPrice > 0; PriceListId lấy từ URL) | 400, 404, 409 `PRICE_ITEM_DUPLICATE` |

### Submit

Request: `POST /api/contracts/1/submit` + `X-User-Id: sales01`, `Idempotency-Key: <uuid>`
```json
{ "confirmed": true, "comment": "Gửi duyệt HD-2026-018" }
```
200:
```json
{ "contractId": 1, "contractNo": "HD-2026-018", "status": "PendingApproval", "approvalInstanceId": 1,
  "currentStep": "Trưởng phòng Kinh doanh duyệt", "currentApprover": "Trưởng phòng Kinh doanh",
  "dueAt": "2026-12-05T08:00:00Z", "submittedBy": "sales01", "submittedAt": "2026-12-02T08:00:00Z",
  "alreadySubmitted": false }
```
400 (CTR-02 chưa đạt – trả toàn bộ điều kiện thiếu):
```json
{ "title": "Hợp đồng chưa đủ điều kiện gửi duyệt.", "status": 400, "code": "SUBMIT_CONDITIONS_NOT_MET",
  "errors": { "name": ["Thiếu tên hợp đồng."], "region": ["Thiếu khu vực sử dụng dịch vụ."], "serviceCode": ["Thiếu dịch vụ sử dụng."] } }
```
409: `{ "title": "Conflict", "status": 409, "code": "CONTRACT_INVALID_STATE", "detail": "..." }`

Thứ tự kiểm tra: 404 → 401 (thiếu user) → 403 (không phải người tạo) → 400 thiếu Idempotency-Key → **replay cùng key → 200 `alreadySubmitted:true`** → 409 sai trạng thái → 400 CTR-02/xác nhận/comment → ghi DB.

### Request/response mẫu các API còn lại

| API | Request | Response |
|---|---|---|
| POST /api/customers | `{"name":"Công ty Demo","phone":"0912345678","email":"demo@example.com"}` | 201 `{"id":3,"name":"Công ty Demo","phone":"0912345678","email":"demo@example.com","status":"Active"}` |
| POST /api/customers (lỗi) | `{"name":""}` | 400 `{"title":"One or more validation errors occurred.","status":400,"errors":{"Name":["The Name field is required."]}}` |
| PUT /api/customers/{id} | như POST | 200 customer đã cập nhật; 404 nếu không có |
| POST /api/contracts | header `X-User-Id: sales01` + `{"contractNo":"HD-2026-100","customerId":1,"startDate":"2026-01-01","endDate":"2026-12-31"}` | 201 `{"id":2,"contractNo":"HD-2026-100","customerId":1,"customerName":"Công ty Minh Phát","name":null,"region":null,"serviceCode":null,"startDate":"2026-01-01","endDate":"2026-12-31","status":"Draft","createdBy":"sales01"}` |
| POST /api/contracts (lỗi) | `customerId: 99` hoặc `endDate` ≤ `startDate` | 400 `{"status":400,"code":"VALIDATION_FAILED","errors":{"customerId":["Khách hàng không tồn tại."]}}` |
| PUT /api/contracts/{id} | `{"customerId":1,"startDate":"2026-01-01","endDate":"2026-12-31","name":"HD hosting","region":"Miền Nam","serviceCode":"SVC-HOSTING"}` | 200 contract; 409 `CONTRACT_NOT_EDITABLE` nếu đang `PendingApproval` |
| POST /api/price-lists | `{"name":"Bảng giá 2027","effectiveDate":"2027-01-01"}` | 201 `{"id":2,"name":"Bảng giá 2027","effectiveDate":"2027-01-01"}` |
| POST /api/price-lists/{id}/items | `{"serviceCode":"SVC-BACKUP","unitPrice":250000}` | 201 `{"priceListId":1,"serviceCode":"SVC-BACKUP","unitPrice":250000}`; trùng dịch vụ 409; `unitPrice` ≤ 0 → 400; bảng giá không có → 404 |
| GET /api/price-lists/{id} | | 200 `{"id":1,"name":"Bảng giá 2026","effectiveDate":"2026-01-01","items":[{"priceListId":1,"serviceCode":"SVC-HOSTING","unitPrice":1500000}, ...]}` |

Bổ sung tuần 07 (trả 400): `PUT /api/contracts/{id}` có trường lạ như `status`; `X-User-Id` hoặc `Idempotency-Key` quá 100 ký tự; `unitPrice` quá 2 chữ số thập phân hoặc quá 16 chữ số phần nguyên.

`PUT` và `submit` chạy song song trên cùng hợp đồng: bên lưu sau nhận 409 `CONTRACT_MODIFIED`. `POST /api/contracts` có trường lạ cũng trả 400.

## Điều kiện gửi, trạng thái trước/sau, trường hợp từ chối
- Trước: `Draft`. Sau: `PendingApproval` + 1 `approval_instances` + 1 dòng `contract_histories` (Action=Submit), tất cả trong một `SaveChanges` (một transaction).
- Từ chối (hợp đồng không đổi, không tạo approval): không đăng nhập 401; không phải người tạo 403; sai trạng thái 409; thiếu CTR-02/xác nhận/comment 400.

## Đối chiếu
| Yêu cầu | Xử lý | Code |
|---|---|---|
| CTR-01 | Sửa chỉ khi Draft/RevisionRequested | `ContractRules.CanEdit` → `ContractService.UpdateAsync` |
| CTR-02 | Khách hàng Active + tên/SĐT/email; tên HĐ, khu vực, dịch vụ, ngày bắt đầu/kết thúc hợp lệ | `ContractRules.ValidateForSubmit` → `SubmitAsync` |
| CTR-03 | Chỉ cho `Draft → PendingApproval`; PUT không nhận Status; không có endpoint nào đặt `Approved` | `ContractRules.IsTransitionAllowed` |
| AC01 / TC01 | 403 `NOT_CONTRACT_OWNER` (Q1: chỉ người tạo) | `SubmitAsync` |
| AC02 / TC02 | 409 `CONTRACT_INVALID_STATE` | `SubmitAsync` |
| AC03 / TC03 | 400 + `errors` | `SubmitAsync` |
| AC04 / TC04 | 200, `PendingApproval`, approval instance | `SubmitAsync` |
| AC05 / TC05 | cùng Idempotency-Key → trả kết quả cũ; unique index `(ContractId, IdempotencyKey)` | `FindByKeyAsync` |
| AC05 / TC06 | Đồng thời: unique index một-Pending-mỗi-hợp-đồng; bên thua bắt `23505` rồi trả kết quả bên thắng/409 | `SubmitAsync` catch |
| A5 | Không dùng nhiều lần lưu; lỗi thì rollback, trạng thái giữ nguyên | `SubmitAsync` |

## Giả định / giới hạn (cần xác nhận)
- Danh tính: chưa có auth, dùng header `X-User-Id` làm chỗ giữ cho đăng nhập thật. Q1 → so với `Contract.CreatedBy`.
- Q2 trường bắt buộc: lấy từ câu trả lời Q2; **chưa có file đính kèm** (chưa yêu cầu file cụ thể). Dịch vụ chưa đối chiếu với PriceItem.
- Q3 "chặn nút Submit": là việc của UI; API vẫn kiểm tra và trả 400. Chưa có endpoint "readiness".
- Q4 bước/người duyệt/hạn xử lý: **mô phỏng cố định** ("Trưởng phòng Kinh doanh", hạn 3 ngày) vì chưa có Approval đầy đủ.
- Q6: bắt buộc `confirmed=true` và `comment` không rỗng (tôi hiểu "có" là bắt buộc cả hai). Cảnh báo "không sửa được sau khi gửi" do UI hiển thị; API thực thi bằng CTR-01.
- Mô phỏng gửi: chỉ ghi nhận approval instance `Pending`; Approve/Reject/Revision chưa làm. Unique index lọc theo `Pending` để sau này gửi lại sau khi yêu cầu chỉnh sửa vẫn được.

## Cập nhật thiết kế so với Phase 1 / tuần 05 (và lý do)
- `Customer` thêm `Phone`, `Email`; `Contract` thêm `Name`, `Region`, `ServiceCode`, `CreatedBy`: để kiểm tra CTR-02 theo Q2 và quyền gửi theo Q1.
- Thêm `approval_instances` (một lần gửi duyệt) và `contract_histories` (audit): theo bước 4 và 6 của luồng UC-CON-03.
- Seed hợp đồng HD-2026-018 cố ý thiếu `Name/Region/ServiceCode` để demo "gửi thiếu dữ liệu → thất bại → bổ sung → gửi lại".
