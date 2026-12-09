# BÁO CÁO KIỂM THỬ & SỬA LỖI — TUẦN 07 (QTKD)

> **Môn học:** Phát triển Ứng dụng Hệ thống Thông tin Hiện đại — Phase 2 (Tuần 07)  
> **Project kiểm thử:** `tests/QTKD.Tests/QTKD.Tests.csproj` (xUnit + Moq + `Microsoft.AspNetCore.Mvc.Testing`)  
> **Database kiểm thử riêng:** `qtkddb_test` (PostgreSQL 16 — tách biệt hoàn toàn với `qtkddb`)  
> **Minh chứng tự động (TRX):** [`docs/test-results/week07-test-results.trx`](test-results/week07-test-results.trx)

---

## 1. Tổng quan Tổ chức Bộ Kiểm thử

Bộ kiểm thử được đặt trong project xUnit riêng `tests/QTKD.Tests`, tham chiếu trực tiếp `src/QTKD.Api` và tách biệt rõ 2 lớp kiểm thử:

| Lớp kiểm thử | Thư mục / File | Công nghệ | Số lượng test | Phạm vi kiểm tra |
| :--- | :--- | :--- | :---: | :--- |
| **Unit Tests** | `tests/QTKD.Tests/UnitTests/ContractServiceUnitTests.cs` | xUnit + Moq | 19 | Quy tắc `CTR-01`, `CTR-02`, `CTR-03`, chống gửi lặp (`TC08`), tạo hợp đồng (mỗi rule có cả case đúng & case sai) |
| **Unit Tests** | `tests/QTKD.Tests/UnitTests/CustomerServiceUnitTests.cs` | xUnit + Moq | 10 | Validation tên bắt buộc, định dạng Email/SĐT, trạng thái khách hàng, không tìm thấy khách hàng |
| **Unit Tests** | `tests/QTKD.Tests/UnitTests/PriceListServiceUnitTests.cs` | xUnit + Moq | 8 | Tạo bảng giá, thêm `PriceItem` (`UnitPrice > 0`, chống trùng `ServiceCode`, bảng giá `Inactive`), thứ tự danh sách item |
| **Integration Tests** | `tests/QTKD.Tests/IntegrationTests/CustomerContractWorkflowIntegrationTests.cs` | `WebApplicationFactory<Program>` + PostgreSQL `qtkddb_test` | 10 | Đầy đủ `TC01`–`TC08` + toàn bộ luồng Demo Tuần 06 (kiểm tra cả HTTP status, JSON body & đọc lại trực tiếp từ DB) |
| **Integration Tests** | `tests/QTKD.Tests/IntegrationTests/PricingApiIntegrationTests.cs` | `WebApplicationFactory<Program>` + PostgreSQL `qtkddb_test` | 3 | Tạo `PriceList`, thêm `PriceItem` hợp lệ, từ chối `UnitPrice <= 0` (`422`), từ chối trùng `ServiceCode` (`409`) |
| **Tổng cộng** | — | — | **50** | **50/50 Pass (0 Failed, 0 Skipped)** |

### Cơ chế cách ly Database kiểm thử (`QtkdWebApplicationFactory`)
* Trước mỗi phiên chạy Integration Tests, `QtkdWebApplicationFactory.InitializeAsync()` thực thi `EnsureDeletedAsync()` và `MigrateAsync()` trên database riêng **`qtkddb_test`**.
* `EnsureSafeTestDatabaseName()` kiểm tra bắt buộc tên database phải chứa `"test"` và khác `"qtkddb"` — ném `InvalidOperationException` ngay nếu cấu hình nhầm sang database phát triển/demo.
* Mỗi Integration Test đều xác nhận đủ **3 lớp**: **(1) HTTP Status Code & Header**, **(2) Nội dung JSON phản hồi**, và **(3) Dữ liệu thực tế đọc lại từ API `GET` + truy vấn trực tiếp `QtkdDbContext` (`AsNoTracking`)**.

---

## 2. Bảng Kết quả Kiểm thử Tối thiểu (TC01–TC08)

| Mã TC | Dữ liệu / Thao tác | Kết quả mong đợi | Hình thức | Test tự động tương ứng | Kiểm chứng HTTP / Body / DB | Kết quả | Lý do chưa tự động hóa |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- |
| **TC01** | Tạo Customer hợp lệ (`Name`, `Email`, `Phone`, `Address`) | Tạo được (`201`) và đọc lại đúng từ DB | Tự động (Integration + Unit) | `TC01_CreateCustomer_WhenValid_ShouldReturn201AndPersistInDatabase` | HTTP `201 Created`, header `Location`, JSON `Status="Active"`, `GET /api/customers/{id}` = `200`, đối chiếu bảng `"Customers"` trong `qtkddb_test` | **PASS** | — (Đã tự động hóa) |
| **TC02** | Tạo Customer thiếu thông tin bắt buộc (`name: ""` và bỏ hẳn trường `name`) | Bị từ chối (`400`); có thông báo lỗi rõ ràng | Tự động (Integration + Unit) | `TC02_CreateCustomer_WhenMissingRequiredName_ShouldReturn400WithProblemDetailsAndNotPersist` & `TC02_CreateCustomer_WhenNamePropertyOmittedFromJson_ShouldReturn400WithVietnameseProblemDetails` | HTTP `400 Bad Request`, `Content-Type: application/problem+json`, `ProblemDetails.Detail` tiếng Việt nêu rõ thiếu `Name`, tổng số dòng `"Customers"` trong DB không đổi | **PASS** | — (Đã tự động hóa) |
| **TC03** | Sửa Contract đang ở trạng thái `Draft` với dữ liệu hợp lệ | Thành công (`200`) khi dữ liệu hợp lệ | Tự động (Integration + Unit) | `TC03_UpdateContract_WhenDraftAndValid_ShouldReturn200AndUpdateDatabase` & `CTR01_UpdateAsync_WhenStatusIsEditable_ShouldSucceedAndSaveChanges` | HTTP `200 OK`, JSON cập nhật đúng `StartDate`, `EndDate`, `TotalValue`, `Description`; đọc lại DB xác nhận các trường đã lưu và `Status="Draft"` | **PASS** | — (Đã tự động hóa) |
| **TC04** | Sửa Contract đang ở trạng thái `PendingApproval` (`CTR-01`) | Bị từ chối (`422`); dữ liệu giữ nguyên | Tự động (Integration + Unit) | `TC04_UpdateContract_WhenPendingApproval_ShouldReturn422AndPreserveDatabaseData` & `CTR01_UpdateAsync_WhenStatusIsNotEditable_ShouldThrowBusinessRuleExceptionAndNotSave` | HTTP `422 Unprocessable Entity`, `ProblemDetails.Detail` chứa `CTR-01`; đọc lại bảng `"Contracts"` trong DB xác nhận `ContractNo`, `TotalValue`, `Description`, `Status` giữ nguyên | **PASS** | — (Đã tự động hóa) |
| **TC05** | Submit Contract thiếu điều kiện `CTR-02` (thiếu ngày, mô tả, `TotalValue = 0`) | Bị từ chối (`422`); trạng thái vẫn là `Draft` | Tự động (Integration + Unit) | `TC05_SubmitContract_WhenMissingCtr02Conditions_ShouldReturn422AndRemainDraft` & `CTR02_SubmitAsync_WhenMissingDatesDescriptionAndTotalValue_ShouldThrowAndKeepDraft` | HTTP `422 Unprocessable Entity`, `ProblemDetails.Detail` liệt kê đủ `StartDate`, `EndDate`, `Description`, `TotalValue`; đọc lại qua `GET` và DB xác nhận `Status="Draft"` | **PASS** | — (Đã tự động hóa) |
| **TC06** | Submit Contract hợp lệ (đủ Customer `Active`, ngày hiệu lực, mô tả, `TotalValue > 0`) | Chuyển sang `PendingApproval` (`200`) | Tự động (Integration + Unit) | `TC06_SubmitContract_WhenValid_ShouldReturn200AndTransitionToPendingApproval` & `CTR02_SubmitAsync_WhenAllConditionsValid_ShouldTransitionToPendingApproval` | HTTP `200 OK`, `SubmitContractResponse` có `PreviousStatus="Draft"`, `CurrentStatus="PendingApproval"`; đọc lại qua `GET` và DB xác nhận `Status="PendingApproval"` | **PASS** | — (Đã tự động hóa) |
| **TC07** | Thử chuyển `Draft` thẳng sang `Approved` (`CTR-03`, qua cả `POST` và `PUT`) | Bị từ chối (`422`) | Tự động (Integration + Unit) | `TC07_TransitionDraftDirectlyToApproved_ShouldReturn422AndKeepDatabaseUnchanged`, `CTR03_CreateAsync_WhenRequestedStatusIsApproved_ShouldThrowBusinessRuleException`, `CTR03_UpdateAsync_WhenTryingToJumpFromDraftToApproved_ShouldThrowAndKeepDraft` | HTTP `422 Unprocessable Entity`, `ProblemDetails.Detail` chứa `CTR-03`; kiểm tra DB không tạo bản ghi `Approved` và hợp đồng `Draft` vẫn giữ nguyên `Draft` | **PASS** | — (Đã tự động hóa) |
| **TC08** | Submit lặp một Contract đã ở `PendingApproval` | Bị từ chối (`409`); không tạo thêm kết quả xử lý trùng | Tự động (Integration + Unit) | `TC08_SubmitContract_Twice_ShouldReturn409OnSecondCallAndNotDuplicateState` & `TC08_SubmitAsync_WhenAlreadySubmittedOrApproved_ShouldThrowConflictExceptionAndNotSave` | Lần 1 `200 OK`, lần 2 `409 Conflict` (`Title="Xung đột dữ liệu"`), kiểm tra DB chỉ tồn tại duy nhất 1 bản ghi với trạng thái `PendingApproval` | **PASS** | — (Đã tự động hóa) |

> **Kết luận bảng TC01–TC08:** **8/8 test case tối thiểu đạt PASS và 100% đã được tự động hóa** ở cả tầng Unit Test lẫn Integration Test trên database riêng `qtkddb_test`.

---

## 3. Nhật ký Lỗi Phát hiện và Sửa chữa (Tuần 07)

Trong lần chạy đầu tiên sau khi viết xong bộ kiểm thử (commit thêm test: `54840af`), bộ test đã phát hiện **4 lỗi thực tế** trong mã nguồn Tuần 06 (44/49 pass, 5 fail trước khi sửa). Toàn bộ 4 lỗi đã được khắc phục trong commit **`c241bd8`** (`fix(week-07): sua 4 loi phat hien qua kiem thu (ProblemDetails, CTR-01, Email, PriceItem)`).

### Lỗi #1: Phản hồi lỗi `GlobalExceptionHandler` sai header `Content-Type` & ModelState trả tiếng Anh khi thiếu trường JSON
* **Cách tái hiện:**
  1. Gọi `POST /api/customers` với `{ "name": "", "email": "missing-name@example.vn" }` (TC02) và kiểm tra header `Content-Type` của HTTP response `400`.
  2. Hoặc gọi `POST /api/customers` bỏ hẳn thuộc tính `"name"` trong JSON (`{ "email": "omitted-name@example.vn" }`).
* **Kết quả lỗi trước khi sửa:**
  1. `Content-Type` trả về là `application/json; charset=utf-8` thay vì `application/problem+json` như đã cam kết ở [API_WEEK06.md](API_WEEK06.md) (mục 1.2).
  2. Khi bỏ hẳn trường `"name"`, ASP.NET Core MVC bật implicit `[Required]` cho `string` non-nullable nên chặn trước khi vào `CustomerService` và trả thông báo tiếng Anh `"The Name field is required."` thay vì thông báo tiếng Việt chuẩn hóa.
* **Nguyên nhân gốc:**
  * Trong [`src/QTKD.Api/Exceptions/GlobalExceptionHandler.cs`](../src/QTKD.Api/Exceptions/GlobalExceptionHandler.cs) (L48–L50): code gán `httpContext.Response.ContentType = "application/problem+json"` nhưng sau đó gọi `WriteAsJsonAsync(problemDetails, cancellationToken)` không truyền tham số `contentType`, khiến ASP.NET Core tự động ghi đè lại `Content-Type` thành `application/json`.
  * Trong [`src/QTKD.Api/Program.cs`](../src/QTKD.Api/Program.cs) (L11): chưa bật `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true`.
* **Cách khắc phục & Commit:** Truyền tường minh `contentType: "application/problem+json; charset=utf-8"` vào `WriteAsJsonAsync(...)` và bật `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true` trong `AddControllers(...)`.  
  **Commit sửa lỗi:** `c241bd8`.

### Lỗi #2: `ContractService.UpdateAsync` từ chối sai khi truyền cùng trạng thái nhưng khác chữ hoa/thường
* **Cách tái hiện:** Gọi `PUT /api/contracts/{id}` trên hợp đồng đang ở `Draft` với payload hợp lệ và trường `"status": "draft"` (chữ thường).
* **Kết quả lỗi trước khi sửa:** Ném `BusinessRuleException` (`422`): *"Không thể thay đổi trạng thái từ 'Draft' sang 'draft' qua API cập nhật"*, không nhất quán với `CreateAsync` vốn chấp nhận `"draft"` không phân biệt hoa/thường.
* **Nguyên nhân gốc:** Trong [`src/QTKD.Api/Services/ContractService.cs`](../src/QTKD.Api/Services/ContractService.cs) (L259), hàm `ValidateRequestedStatusOnUpdate` dùng `StringComparison.Ordinal` thay vì `StringComparison.OrdinalIgnoreCase`.
* **Cách khắc phục & Commit:** Đổi sang `StringComparison.OrdinalIgnoreCase`.  
  **Commit sửa lỗi:** `c241bd8`.

### Lỗi #3: `ValidationHelper.ValidateOptionalEmail` cho lọt email sai định dạng tên miền
* **Cách tái hiện:** Gọi `POST /api/customers` với `"email": "first.last@localhost"` hoặc `"email": "user@domain."`.
* **Kết quả lỗi trước khi sửa:** Email vẫn vượt qua validation và được lưu vào hệ thống.
* **Nguyên nhân gốc:** Trong [`src/QTKD.Api/Services/ValidationHelper.cs`](../src/QTKD.Api/Services/ValidationHelper.cs) (L52–L56), hàm chỉ kiểm tra `!normalized.Contains('.')` trên toàn bộ chuỗi email (nên dấu `.` ở phần username `first.last` hoặc dấu `.` ở cuối tên miền `domain.` đều thỏa điều kiện).
* **Cách khắc phục & Commit:** Tách hàm `IsValidEmailHost(parsed.Host)` kiểm tra riêng tên miền phải có dấu `.`, không bắt đầu/kết thúc bằng `.`, không chứa `..` và phần TLD dài tối thiểu 2 ký tự.  
  **Commit sửa lỗi:** `c241bd8`.

### Lỗi #4: `GET /api/pricelists/{id}/items` không sắp xếp `PriceItem` theo `Id`
* **Cách tái hiện:** Gọi `PriceListService.GetItemsByPriceListIdAsync(id)` khi bảng giá có nhiều `PriceItem` trả về không theo thứ tự `Id`.
* **Kết quả lỗi trước khi sửa:** Thứ tự phần tử trả về không xác định, không nhất quán với `GET /api/pricelists/{id}` (vốn có `.OrderBy(pi => pi.Id)` trong `MappingExtensions.ToResponse()`).
* **Nguyên nhân gốc:** [`src/QTKD.Api/Services/PriceListService.cs`](../src/QTKD.Api/Services/PriceListService.cs) (L71) map trực tiếp `priceList.PriceItems.Select(...)` mà không sắp xếp.
* **Cách khắc phục & Commit:** Bổ sung `.OrderBy(pi => pi.Id)` trước `.Select(...)`.  
  **Commit sửa lỗi:** `c241bd8`.

---

## 4. Minh chứng Kết quả Chạy Test & Kiểm chứng lại Luồng Demo Tuần 06

### 4.1. Kết quả `dotnet test` sau khi sửa lỗi
Lệnh thực thi:
```bash
dotnet test QTKD.sln --results-directory "docs/test-results" --logger "trx;LogFileName=week07-test-results.trx" --logger "console;verbosity=normal"
```

Tóm tắt đầu ra console:
```text
Results File: D:\HCMUS\Năm 4\HTTT HĐ\Lab\Phase 2\docs\test-results\week07-test-results.trx

Test Run Successful.
Total tests: 50
     Passed: 50
 Total time: 6.8773 Seconds
```
File minh chứng TRX đầy đủ được lưu tại: [`docs/test-results/week07-test-results.trx`](test-results/week07-test-results.trx).

### 4.2. Kết quả chạy lại toàn bộ luồng Demo Tuần 06 trên API thật (`http://localhost:5068`)
Sau commit sửa lỗi `c241bd8`, toàn bộ 8 bước của luồng demo Tuần 06 đã được chạy kiểm chứng trực tiếp trên `QTKD.Api` kết nối PostgreSQL `qtkddb`:
1. `POST /api/customers` $\rightarrow$ `HTTP 201`, `Status = Active`.
2. `POST /api/contracts` (Draft thiếu dữ liệu) $\rightarrow$ `HTTP 201`, `Status = Draft`.
3. `POST /api/contracts/{id}/submit` (thiếu `CTR-02`) $\rightarrow$ `HTTP 422`, `Content-Type: application/problem+json; charset=utf-8`.
4. `PUT /api/contracts/{id}` (bổ sung đầy đủ dữ liệu, kèm `status: "draft"`) $\rightarrow$ `HTTP 200`, `Status = Draft`, `TotalValue = 200000000`.
5. `POST /api/contracts/{id}/submit` (hợp lệ) $\rightarrow$ `HTTP 200`, `Draft -> PendingApproval`.
6. `POST /api/contracts/{id}/submit` lần 2 (`TC08`) $\rightarrow$ `HTTP 409`, `Content-Type: application/problem+json; charset=utf-8`.
7. `PUT /api/contracts/{id}` khi đang ở `PendingApproval` (`CTR-01`) $\rightarrow$ `HTTP 422`, `Content-Type: application/problem+json; charset=utf-8`.
8. `GET /api/contracts/{id}` $\rightarrow$ `HTTP 200`, `Status = PendingApproval`, `TotalValue = 200000000` (khớp dữ liệu DB).

---

## 5. Lỗi còn tồn tại & Phạm vi chưa thực hiện

* **Lỗi tồn tại trong phạm vi Phase 2:** Không ghi nhận lỗi còn tồn tại sau commit `c241bd8` (50/50 test tự động Pass, luồng demo Tuần 06 hoạt động ổn định).
* **Giới hạn đã xác định từ thiết kế Phase 2:**
  * Chưa có các endpoint phê duyệt (`Approve` / `Reject` / `RequestRevision`), thanh toán (`Payment`) và tệp đính kèm thật (đúng giới hạn mục 2 đề bài).
  * Integration Tests cần PostgreSQL đang chạy để kết nối database kiểm thử riêng `qtkddb_test`.
