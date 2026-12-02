# US03 – Submit Contract for Approval (Gửi hợp đồng trình duyệt)

> Nguồn: `Week_02_Requirements_Analysis_QTKD.pdf` (Modern IS Application Development – Week 2, Agile QTKD Case Study).
> Use case liên quan: **UC-CON-03**. Mục nào ghi "cần xác nhận" là chưa chốt trong tài liệu gốc, không tự thêm luật nghiệp vụ.

## 1. User Story

> **Là** nhân viên Sales,
> **tôi muốn** gửi một hợp đồng đã hoàn chỉnh để trình duyệt,
> **để** hợp đồng được xem xét và phê duyệt theo quy trình đã định nghĩa.

**Giá trị:** kiểm soát quy trình · ngăn phê duyệt khi hợp đồng ở trạng thái sai · theo dõi được tiến độ · lưu vết audit của lần gửi.

## 2. Quy tắc nghiệp vụ

| Mã         | Nội dung                                                                                     |
| ---------- | -------------------------------------------------------------------------------------------- |
| **CTR-01** | Chỉ được sửa hợp đồng khi ở trạng thái `Draft` hoặc `Revision Requested`.                    |
| **CTR-02** | Muốn gửi duyệt phải có: khách hàng hợp lệ, ngày hiệu lực hợp lệ, đủ thông tin/file bắt buộc. |
| **CTR-03** | Không được chuyển thẳng từ `Draft` sang `Approved`.                                          |

## 3. Phạm vi

- **Tiền điều kiện:** hợp đồng tồn tại; user đã đăng nhập, có quyền với hợp đồng; hợp đồng ở trạng thái cho phép gửi.
- **Dữ liệu cần validate:** khách hàng hợp lệ, ngày hiệu lực hợp lệ, các trường/file bắt buộc theo CTR-02.
- **Thành công:** tạo approval instance → đổi trạng thái sang `Pending Approval` → ghi lịch sử xử lý.
- **Thất bại:** giữ nguyên trạng thái hợp đồng → không tạo approval instance → trả chi tiết lỗi để UI hiển thị.
- **Chuyển trạng thái của US03:** chỉ `Draft → Pending Approval`. Các bước sau (Approve, Reject, Revision Requested, Revise, Active…) thuộc user story khác.

```
Draft ──Submit [CTR-02]──▶ Pending Approval
```

## 4. Luồng xử lý (UC-CON-03)

- **Tác nhân chính:** Sales Staff
- **Trigger:** user chọn "Submit for Approval"

**Luồng chính**

1. Hệ thống nhận yêu cầu gửi duyệt.
2. Kiểm tra quyền và trạng thái.
3. Validate CTR-02.
4. Khởi tạo approval workflow.
5. Cập nhật trạng thái thành `Pending Approval`.
6. Ghi lịch sử xử lý (audit).
7. Trả về thành công.

**Luồng ngoại lệ**

| Mã  | Tình huống              | Xử lý                            |
| --- | ----------------------- | -------------------------------- |
| A1  | Không có quyền          | Từ chối                          |
| A2  | Trạng thái không hợp lệ | Từ chối                          |
| A3  | CTR-02 chưa đạt         | Trả danh sách điều kiện chưa đạt |
| A4  | Gửi lặp                 | Không tạo thêm approval instance |
| A5  | Khởi tạo workflow lỗi   | Giữ nguyên trạng thái hợp đồng   |

## 5. Tiêu chí chấp nhận (AC)

| AC       | Nội dung                                                                |
| -------- | ----------------------------------------------------------------------- |
| **AC01** | Người dùng không có quyền → từ chối, hợp đồng không thay đổi.           |
| **AC02** | Hợp đồng không ở trạng thái cho phép gửi → từ chối.                     |
| **AC03** | CTR-02 chưa đạt → không tạo workflow, hiển thị các điều kiện chưa đạt.  |
| **AC04** | Đủ điều kiện → tạo approval workflow và chuyển sang `Pending Approval`. |
| **AC05** | Gửi lặp/đồng thời → không tạo nhiều approval instance cho một lần gửi.  |

### Test case truy vết từ AC

| TC   | Kịch bản                         | AC   | Kết quả mong đợi                         |
| ---- | -------------------------------- | ---- | ---------------------------------------- |
| TC01 | Người gửi không có quyền         | AC01 | 403, trạng thái không đổi                |
| TC02 | Hợp đồng sai trạng thái          | AC02 | 409, không tạo approval                  |
| TC03 | CTR-02 chưa đạt                  | AC03 | 400, trả danh sách lỗi                   |
| TC04 | Hợp đồng hợp lệ                  | AC04 | `PendingApproval` + có approval instance |
| TC05 | Gửi lặp với cùng Idempotency-Key | AC05 | Chỉ có 1 approval instance               |
| TC06 | Hai request đồng thời            | AC05 | Không tạo workflow trùng                 |

## Điểm chưa chốt (cần xác nhận với khách hàng/PO)

| #   | Câu hỏi                                                                                                                                         |
| --- | ----------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| Q1  | Ai được gửi: chỉ người tạo hợp đồng hay mọi Sales Staff có quyền phù hợp?                                                                       | ans: chỉ người tạo hợp đồng                                                                                                               |
| Q2  | Trường và file bắt buộc cụ thể cho từng loại hợp đồng là gì?                                                                                    | ans: tên khách hàng, số điện thoại liên hệ, email liên hệ, tên hợp đồng, khu vực và dịch vụ sử dụng, ngày bắt đầu, ngày kết thúc hợp đồng |
| Q3  | Khi chưa đạt yêu cầu: chặn nút Submit từ đầu hay cho gửi rồi trả lỗi?                                                                           | ans: chặn nút submit                                                                                                                      |
| Q4  | Sau khi gửi có hiển thị bước/người xử lý kế tiếp và hạn xử lý không?                                                                            | ans: có                                                                                                                                   |
| Q5  | Xử lý thế nào khi bấm lặp hoặc có request đồng thời? (Hướng thiết kế: `Idempotency-Key` + ràng buộc duy nhất ở DB)                              | ans: chặn lặp, chỉ ghi nhận 1 lần request                                                                                                 |
| Q6  | Có cần bước xác nhận không? Comment có bắt buộc không? Có cần cảnh báo "không sửa được sau khi gửi" không? Có hiển thị approver đầu tiên không? | ans: có                                                                                                                                   |

> Lưu ý: slide 7 của PDF có mục "Processing Risks" bị cắt, không có nội dung nên không đưa vào tài liệu này.

## 11. Đối chiếu với code (cập nhật tuần 06)

- Entity: `Contract` (thêm `Name`, `Region`, `ServiceCode`, `CreatedBy`), `Customer` (thêm `Phone`, `Email`), `ApprovalInstance`, `ContractHistory`.
- Quy tắc CTR-01..03: `src/QTKD.Api/Domain/ContractRules.cs`; logic submit: `ContractService.SubmitAsync`.
- Endpoint `POST /api/contracts/{id}/submit` ở `ContractsController`. Chi tiết, giả định và bảng đối chiếu AC/TC: `docs/Week06-API-and-traceability.md`.
- Chưa làm: file đính kèm, Approval đầy đủ (Approve/Reject/Revision), xác thực thật (đang dùng header `X-User-Id`).
