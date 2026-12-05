# TÀI LIỆU API & ĐỐI CHIẾU NGHIỆP VỤ — TUẦN 06 (QTKD)

> **Phạm vi:** Lập trình chức năng Customer, Contract, Pricing và luồng nghiệp vụ **US03 — Gửi hợp đồng trình duyệt** trên nền tảng Tuần 05.  
> **Cơ sở dữ liệu:** Giữ nguyên schema 4 bảng Tuần 05 (`Customers`, `Contracts`, `PriceLists`, `PriceItems`), không thêm migration mới.

---

## 1. Quy chuẩn Phản hồi Thành công và Phản hồi Lỗi

### 1.1. Mẫu phản hồi thành công
* **Truy vấn (`GET`) / Cập nhật (`PUT`):** Trả về `200 OK` kèm DTO tương ứng (`CustomerResponse`, `ContractResponse`, `PriceListResponse`, `PriceItemResponse` hoặc mảng JSON).
* **Tạo mới (`POST` tạo tài nguyên):** Trả về `201 Created` kèm header `Location` và DTO vừa tạo.
* **Gửi trình duyệt (`POST /api/contracts/{id}/submit`):** Trả về `200 OK` kèm đối tượng `SubmitContractResponse` ghi rõ trạng thái trước/sau, thời điểm gửi mô phỏng, thông điệp kết quả và toàn bộ thông tin `ContractResponse`:
```json
{
  "contractId": 2,
  "contractNo": "HD-2026-099",
  "previousStatus": "Draft",
  "currentStatus": "PendingApproval",
  "message": "Gửi hợp đồng trình duyệt thành công. Trạng thái đã chuyển sang PendingApproval (phiên bản hiện tại mô phỏng bước gửi, chưa xử lý phê duyệt Approval đầy đủ).",
  "submittedAt": "2026-12-01T12:00:00Z",
  "contract": {
    "id": 2,
    "contractNo": "HD-2026-099",
    "customerId": 3,
    "customerName": "Công ty TNHH Thương mại Hoàng Long",
    "startDate": "2026-04-01T00:00:00Z",
    "endDate": "2027-04-01T00:00:00Z",
    "status": "PendingApproval",
    "totalValue": 200000000,
    "description": "Hợp đồng dịch vụ vận chuyển và lưu kho toàn diện năm 2026",
    "createdAt": "2026-12-01T11:55:00Z"
  }
}
```

### 1.2. Mẫu phản hồi lỗi thống nhất (RFC 7807 `ProblemDetails`)
Mọi lỗi (từ validation đầu vào trong `InvalidModelStateResponseFactory` đến exception nghiệp vụ từ `GlobalExceptionHandler`) đều trả về cùng một cấu trúc `application/problem+json`:

| HTTP Status | Exception / Nguồn | `title` | Ý nghĩa sử dụng |
| :--- | :--- | :--- | :--- |
| `400 Bad Request` | `BadRequestException` / ModelState | `"Yêu cầu không hợp lệ"` | Thiếu trường bắt buộc, chuỗi quá độ dài, email/SĐT sai định dạng, giá trị âm, JSON sai cú pháp |
| `404 Not Found` | `NotFoundException` | `"Không tìm thấy"` | Không tìm thấy `Customer`, `Contract` hoặc `PriceList` theo `id` |
| `409 Conflict` | `ConflictException` | `"Xung đột dữ liệu"` | Trùng `ContractNo`, trùng `(PriceListId, ServiceCode)`, hoặc gửi trình duyệt lặp hợp đồng đã `PendingApproval` / `Approved` |
| `422 Unprocessable Entity` | `BusinessRuleException` | `"Vi phạm quy tắc nghiệp vụ"` | Vi phạm `CTR-01`, `CTR-02`, `CTR-03`, ngày kết thúc $\le$ ngày bắt đầu, Customer/PriceList `Inactive`, đơn giá $\le 0$ |
| `500 Internal Server Error` | Unhandled Exception | `"Lỗi hệ thống"` | Lỗi hệ thống không mong muốn (ví dụ mất kết nối PostgreSQL) |

Mẫu JSON lỗi:
```json
{
  "title": "Vi phạm quy tắc nghiệp vụ",
  "status": 422,
  "detail": "Vi phạm CTR-02: Hợp đồng 'HD-2026-099' chưa đủ điều kiện gửi trình duyệt: Thiếu ngày bắt đầu hiệu lực (StartDate); Thiếu ngày kết thúc hiệu lực (EndDate); Thiếu nội dung mô tả hợp đồng bắt buộc (Description); Tổng giá trị hợp đồng (TotalValue) phải lớn hơn 0.",
  "instance": "/api/contracts/2/submit"
}
```

---

## 2. Đặc tả US03 — Gửi Hợp đồng Trình duyệt & Sơ đồ Trạng thái

### 2.1. Sơ đồ chuyển trạng thái hợp đồng (Phạm vi Phase 2)
```mermaid
stateDiagram-v2
    [*] --> Draft : POST /api/contracts (Khởi tạo hợp đồng)
    Draft --> Draft : PUT /api/contracts/{id} (CTR-01 cho phép sửa)
    Draft --> PendingApproval : POST /api/contracts/{id}/submit (Đạt CTR-02 & CTR-03)
    RevisionRequested --> RevisionRequested : PUT /api/contracts/{id} (CTR-01 cho phép sửa)
    RevisionRequested --> PendingApproval : POST /api/contracts/{id}/submit (Đạt CTR-02 & CTR-03)
    PendingApproval --> PendingApproval : Từ chối PUT (CTR-01 -> 422) & Từ chối Submit lặp (409)
```

> **Lưu ý về trạng thái ngoài phạm vi Tuần 06:** Theo mục 2 của đề bài, quy trình Approval đầy đủ (`PendingApproval` $\rightarrow$ `Approved` hoặc `RevisionRequested`) chưa được xây dựng thành endpoint riêng ở Tuần 06; không tồn tại đường chuyển thẳng `Draft` $\rightarrow$ `Approved` (`CTR-03`).

### 2.2. Điều kiện gửi hợp đồng (Acceptance Criteria cho US03)
* **Trạng thái trước khi gửi:** Phải là `Draft` (hoặc `RevisionRequested`).
* **Trạng thái sau khi gửi thành công:** Chuyển duy nhất sang `PendingApproval` (`CTR-03`).
* **Điều kiện dữ liệu bắt buộc (`CTR-02`):**
  1. Khách hàng (`CustomerId`) phải tồn tại và có `Status = "Active"`.
  2. `StartDate` và `EndDate` phải đầy đủ và `EndDate > StartDate`.
  3. Nội dung & giá trị bắt buộc hợp lệ: `Description` không rỗng và `TotalValue > 0`.
* **Các trường hợp phải từ chối và giữ nguyên dữ liệu:**
  * Không tìm thấy `Contract` theo `id` $\rightarrow$ `404 Not Found`.
  * Hợp đồng đã ở `PendingApproval` hoặc `Approved` (gửi lặp) $\rightarrow$ `409 Conflict`, không đổi dữ liệu, không tạo thêm xử lý trùng.
  * Thiếu bất kỳ điều kiện nào của `CTR-02` $\rightarrow$ `422 Unprocessable Entity` liệt kê chi tiết các mục thiếu, trạng thái giữ nguyên `Draft`.
  * Thử đặt `Status = "Approved"` khi tạo hoặc cập nhật (`CTR-03`) $\rightarrow$ `422 Unprocessable Entity`.
  * Thử sửa hợp đồng đang ở `PendingApproval` hoặc `Approved` (`CTR-01`) $\rightarrow$ `422 Unprocessable Entity`, dữ liệu giữ nguyên.

### 2.3. Giả định bản Demo, Cách mô phỏng & Giới hạn phiên bản hiện tại
1. **Giả định danh sách nội dung/tài liệu bắt buộc (`CTR-02`):**
   * Vì giữ nguyên cấu trúc 4 bảng của Tuần 05 (chưa tạo bảng `ContractAttachments` hay cột lưu đường dẫn tệp đính kèm), bản demo Tuần 06 **giả định** điều kiện *"nội dung/tài liệu bắt buộc"* được kiểm tra thông qua trường `Description` (nội dung mô tả hợp đồng không được trống) kết hợp `TotalValue > 0`.
   * **Phần cần xác nhận lại từ Phase 1 / giảng viên:** Khi mở rộng ở các phase sau, cần chốt danh sách loại tệp đính kèm bắt buộc (ví dụ: bản scan PDF hợp đồng, phụ lục bảng giá) để bổ sung bảng/cột lưu tệp thay thế hoặc bổ sung cho kiểm tra `Description`.
2. **Cách mô phỏng việc gửi trình duyệt (`Submit`) và giới hạn hiện tại:**
   * Thao tác `POST /api/contracts/{id}/submit` mô phỏng bước chuyển trạng thái hợp đồng từ `Draft`/`RevisionRequested` sang `PendingApproval` trong PostgreSQL và trả về dấu thời gian `submittedAt` cùng `SubmitContractResponse`.
   * Phiên bản hiện tại **chưa** tạo bản ghi workflow `ApprovalTask`, **chưa** gửi email/thông báo cho người duyệt, và **chưa** xây dựng API `Approve`/`Reject` (đúng phạm vi mục 2 của đề bài).
   * Việc chống gửi lặp (`TC08`) được đảm bảo bằng kiểm tra trạng thái hiện tại ở đầu `SubmitAsync`: nếu hợp đồng đã ở `PendingApproval`, API từ chối ngay với `409 Conflict` trước khi gọi `SaveChangesAsync()`.

---

## 3. Bảng Đối chiếu US03 / CTR-01–03 với Mã nguồn

| Mã quy tắc / Yêu cầu | Ý nghĩa & Hành vi kiểm tra | Vị trí xử lý (File & Phương thức) | Đoạn dòng xử lý |
| :--- | :--- | :--- | :--- |
| **US03 (Endpoint Submit)** | Tiếp nhận `POST /api/contracts/{id}/submit`, trả `200 OK` (`SubmitContractResponse`) hoặc lỗi `ProblemDetails` | [`ContractsController.Submit`](../src/QTKD.Api/Controllers/ContractsController.cs#L74-L83) | L74–L83 |
| **US03 (Service Flow)** | Tìm Contract theo `id`, kiểm tra trạng thái hợp lệ, kiểm tra `CTR-02`, chỉ khi hợp lệ mới đổi sang `PendingApproval` và lưu | [`ContractService.SubmitAsync`](../src/QTKD.Api/Services/ContractService.cs#L131-L187) | L131–L187 |
| **CTR-01** | Chỉ cho phép chỉnh sửa hợp đồng ở `Draft` hoặc `RevisionRequested`; từ chối (`422`) khi đang ở `PendingApproval`/`Approved` | [`ContractService.UpdateAsync`](../src/QTKD.Api/Services/ContractService.cs#L90-L96) & [`ContractStatus.EditableStatuses`](../src/QTKD.Api/Models/DomainConstants.cs#L19-L20) | L90–L96 |
| **CTR-02** | Kiểm tra Customer tồn tại & `Active`, `StartDate`/`EndDate` hợp lệ (`EndDate > StartDate`), `Description` không trống & `TotalValue > 0`; thiếu điều kiện $\rightarrow$ `422` và không lưu | [`ContractService.CollectCtr02ValidationErrors`](../src/QTKD.Api/Services/ContractService.cs#L288-L327) & [`ContractService.SubmitAsync`](../src/QTKD.Api/Services/ContractService.cs#L161-L168) | L161–L168, L288–L327 |
| **CTR-03 (Chặn lên thẳng Approved)** | Cấm khởi tạo (`POST`) hoặc cập nhật (`PUT`) trạng thái thẳng sang `Approved`; `Submit` thành công chỉ chuyển sang `PendingApproval` | [`ContractService.ValidateInitialStatusForCreate`](../src/QTKD.Api/Services/ContractService.cs#L212-L237), [`ValidateRequestedStatusOnUpdate`](../src/QTKD.Api/Services/ContractService.cs#L239-L265), [`SubmitAsync`](../src/QTKD.Api/Services/ContractService.cs#L170-L173) | L212–L265, L170–L173 |
| **Chống gửi lặp (TC08)** | Gửi lặp Contract đang ở `PendingApproval` hoặc `Approved` $\rightarrow$ trả `409 Conflict`, không lưu hay xử lý trùng | [`ContractService.SubmitAsync`](../src/QTKD.Api/Services/ContractService.cs#L139-L152) | L139–L152 |
| **Customer hợp lệ** | `Name` bắt buộc, `Status` hợp lệ (`Active`/`Inactive`), định dạng `Email`/`Phone`; Customer tham chiếu ở Contract phải tồn tại & `Active` | [`CustomerService`](../src/QTKD.Api/Services/CustomerService.cs#L35-L85), [`ContractService.ValidateActiveCustomerAsync`](../src/QTKD.Api/Services/ContractService.cs#L189-L210) | L35–L85, L189–L210 |
| **Pricing hợp lệ** | Tạo `PriceList` có `Name` & `EffectiveDate`; thêm `PriceItem` kiểm tra `PriceList` tồn tại & `Active`, `UnitPrice > 0`, chống trùng `ServiceCode` | [`PriceListService`](../src/QTKD.Api/Services/PriceListService.cs#L35-L122) | L35–L122 |

---

## 4. Danh sách API & Request/Response Mẫu

### 4.1. Customer (`/api/customers`)

| Method | Endpoint | Chức năng | Mã HTTP |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/customers` | Danh sách khách hàng | `200` |
| `GET` | `/api/customers/{id}` | Chi tiết khách hàng | `200`, `404` |
| `POST` | `/api/customers` | Tạo mới khách hàng | `201`, `400` |
| `PUT` | `/api/customers/{id}` | Cập nhật khách hàng | `200`, `400`, `404` |

**Mẫu `POST /api/customers` (Thành công - `201 Created`):**
```json
// Request
{
  "name": "Công ty TNHH Thương mại Hoàng Long",
  "email": "contact@hoanglong.vn",
  "phone": "0912345678",
  "address": "789 Điện Biên Phủ, Q.3, TP.HCM"
}

// Response (201 Created)
{
  "id": 3,
  "name": "Công ty TNHH Thương mại Hoàng Long",
  "status": "Active",
  "email": "contact@hoanglong.vn",
  "phone": "0912345678",
  "address": "789 Điện Biên Phủ, Q.3, TP.HCM",
  "createdAt": "2026-12-01T11:50:00Z"
}
```

**Mẫu `POST /api/customers` (Thiếu tên bắt buộc - `400 Bad Request`):**
```json
// Request
{
  "name": "",
  "email": "missing-name@example.vn"
}

// Response (400 Bad Request)
{
  "title": "Yêu cầu không hợp lệ",
  "status": 400,
  "detail": "Tên khách hàng (Name) là bắt buộc và không được để trống.",
  "instance": "/api/customers"
}
```

**Mẫu `PUT /api/customers/{id}` (`200 OK`):**
```json
// Request
{
  "name": "Công ty TNHH Thương mại Hoàng Long (Cập nhật)",
  "status": "Active",
  "email": "sales@hoanglong.vn",
  "phone": "0912345999",
  "address": "789 Điện Biên Phủ, Q.3, TP.HCM"
}
```

---

### 4.2. Contract (`/api/contracts`)

| Method | Endpoint | Chức năng | Mã HTTP |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/contracts` | Danh sách hợp đồng | `200` |
| `GET` | `/api/contracts/{id}` | Chi tiết hợp đồng | `200`, `404` |
| `POST` | `/api/contracts` | Tạo hợp đồng (mặc định `Draft`) | `201`, `400`, `404`, `409`, `422` |
| `PUT` | `/api/contracts/{id}` | Sửa hợp đồng (`CTR-01`, `CTR-03`) | `200`, `400`, `404`, `409`, `422` |
| `POST` | `/api/contracts/{id}/submit` | Gửi hợp đồng trình duyệt (`US03`, `CTR-02`, `CTR-03`) | `200`, `404`, `409`, `422` |

**Mẫu `POST /api/contracts` (Tạo bản nháp thiếu thông tin để test luồng bổ sung - `201 Created`):**
```json
// Request
{
  "contractNo": "HD-2026-099",
  "customerId": 3,
  "totalValue": 0,
  "description": ""
}

// Response (201 Created)
{
  "id": 2,
  "contractNo": "HD-2026-099",
  "customerId": 3,
  "customerName": "Công ty TNHH Thương mại Hoàng Long",
  "startDate": null,
  "endDate": null,
  "status": "Draft",
  "totalValue": 0,
  "description": null,
  "createdAt": "2026-12-01T11:55:00Z"
}
```

**Mẫu `POST /api/contracts/2/submit` (Thất bại do thiếu dữ liệu `CTR-02` - `422 Unprocessable Entity`):**
```json
// Response (422 Unprocessable Entity)
{
  "title": "Vi phạm quy tắc nghiệp vụ",
  "status": 422,
  "detail": "Vi phạm CTR-02: Hợp đồng 'HD-2026-099' chưa đủ điều kiện gửi trình duyệt: Thiếu ngày bắt đầu hiệu lực (StartDate); Thiếu ngày kết thúc hiệu lực (EndDate); Thiếu nội dung mô tả hợp đồng bắt buộc (Description); Tổng giá trị hợp đồng (TotalValue) phải lớn hơn 0.",
  "instance": "/api/contracts/2/submit"
}
```

**Mẫu `PUT /api/contracts/2` (Bổ sung dữ liệu ở `Draft` - `200 OK`):**
```json
// Request
{
  "contractNo": "HD-2026-099",
  "customerId": 3,
  "startDate": "2026-04-01T00:00:00Z",
  "endDate": "2027-04-01T00:00:00Z",
  "totalValue": 200000000,
  "description": "Hợp đồng dịch vụ vận chuyển và lưu kho toàn diện năm 2026"
}
```

**Mẫu `PUT /api/contracts/2` (Thất bại do sửa khi đã `PendingApproval` - `CTR-01` - `422`):**
```json
// Response (422 Unprocessable Entity)
{
  "title": "Vi phạm quy tắc nghiệp vụ",
  "status": 422,
  "detail": "Vi phạm CTR-01: Không thể sửa hợp đồng đang ở trạng thái 'PendingApproval'. Chỉ cho phép chỉnh sửa khi hợp đồng ở trạng thái 'Draft' hoặc 'RevisionRequested'.",
  "instance": "/api/contracts/2"
}
```

**Mẫu `POST /api/contracts/2/submit` lần 2 (Thất bại chống gửi lặp - `409 Conflict`):**
```json
// Response (409 Conflict)
{
  "title": "Xung đột dữ liệu",
  "status": 409,
  "detail": "Hợp đồng 'HD-2026-099' (Id = 2) đã ở trạng thái 'PendingApproval', không thể gửi trình duyệt lặp lại.",
  "instance": "/api/contracts/2/submit"
}
```

---

### 4.3. Pricing (`/api/pricelists`)

| Method | Endpoint | Chức năng | Mã HTTP |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/pricelists` | Danh sách bảng giá kèm đơn giá | `200` |
| `GET` | `/api/pricelists/{id}` | Chi tiết bảng giá kèm đơn giá | `200`, `404` |
| `POST` | `/api/pricelists` | Tạo mới bảng giá | `201`, `400` |
| `GET` | `/api/pricelists/{id}/items` | Xem danh sách `PriceItem` của bảng giá | `200`, `404` |
| `POST` | `/api/pricelists/{id}/items` | Thêm `PriceItem` vào bảng giá | `201`, `400`, `404`, `409`, `422` |

**Mẫu `POST /api/pricelists` (`201 Created`):**
```json
// Request
{
  "name": "Bảng giá dịch vụ Logistics mở rộng Q2/2026",
  "effectiveDate": "2026-04-01T00:00:00Z",
  "status": "Active"
}

// Response (201 Created)
{
  "id": 2,
  "name": "Bảng giá dịch vụ Logistics mở rộng Q2/2026",
  "effectiveDate": "2026-04-01T00:00:00Z",
  "status": "Active",
  "priceItems": []
}
```

**Mẫu `POST /api/pricelists/1/items` (Thành công - `201 Created`):**
```json
// Request
{
  "serviceCode": "SRV-PACK-01",
  "serviceName": "Đóng gói và dán nhãn hàng hóa tiêu chuẩn",
  "unitPrice": 150000
}

// Response (201 Created)
{
  "id": 3,
  "priceListId": 1,
  "serviceCode": "SRV-PACK-01",
  "serviceName": "Đóng gói và dán nhãn hàng hóa tiêu chuẩn",
  "unitPrice": 150000
}
```

**Mẫu `POST /api/pricelists/1/items` (Đơn giá không hợp lệ `<= 0` - `422 Unprocessable Entity`):**
```json
// Request
{
  "serviceCode": "SRV-ERR-01",
  "serviceName": "Dịch vụ lỗi đơn giá",
  "unitPrice": 0
}

// Response (422 Unprocessable Entity)
{
  "title": "Vi phạm quy tắc nghiệp vụ",
  "status": 422,
  "detail": "Đơn giá dịch vụ (UnitPrice) phải lớn hơn 0.",
  "instance": "/api/pricelists/1/items"
}
```
