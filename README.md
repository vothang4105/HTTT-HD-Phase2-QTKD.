# HỆ THỐNG QUẢN TRỊ KINH DOANH (QTKD) - PHASE 2
> **Môn học:** Phát triển Ứng dụng Hệ thống Thông tin Hiện đại  
> **Giai đoạn:** Phase 2 — Xây dựng Hệ thống QTKD  
> **Tiến độ:** Tuần 05 (Nền tảng & Read APIs) + Tuần 06 (Write APIs, Business Rules `CTR-01..03` & `US03` Submit) + Tuần 07 (xUnit Unit/Integration Tests, Bug Fixes & Verification)  
> **Công nghệ:** C# · .NET 10 · ASP.NET Core Web API · Entity Framework Core · PostgreSQL · Swagger · xUnit · Moq

---

## 1. Cấu trúc Thư mục Dự án

```text
Phase 2/
├── src/
│   └── QTKD.Api/
│       ├── Controllers/          # CustomersController, ContractsController, PriceListsController
│       ├── Data/                 # QtkdDbContext cấu hình Fluent API & Seed Data
│       ├── DTOs/                 # Request & Response DTOs cho Customer, Contract, PriceList, Submit
│       ├── Exceptions/           # Custom Exceptions (400/404/409/422) & GlobalExceptionHandler (RFC 7807)
│       ├── Mappings/             # Extension methods chuyển đổi Entity <-> DTO
│       ├── Migrations/           # Lịch sử EF Core Migrations (InitialCreate)
│       ├── Models/               # Entities (Customer, Contract, PriceList, PriceItem) & DomainConstants
│       ├── Repositories/         # Repository Pattern (Read AsNoTracking & Tracked Update/Add)
│       ├── Services/             # Nghiệp vụ, ValidationHelper và quy tắc CTR-01, CTR-02, CTR-03
│       ├── appsettings.json      # Cấu hình chuỗi kết nối PostgreSQL
│       ├── Program.cs            # Cấu hình DI, ModelState ProblemDetails, Middleware & Swagger UI
│       └── QTKD.Api.http         # Kịch bản kiểm thử toàn bộ API Tuần 05–06
├── tests/
│   └── QTKD.Tests/
│       ├── UnitTests/            # Unit test nghiệp vụ (Moq): CTR-01..03, TC08, Customer, Pricing
│       ├── IntegrationTests/     # Integration test WebApplicationFactory + PostgreSQL riêng (qtkddb_test)
│       ├── appsettings.Testing.json  # Cấu hình tên database kiểm thử riêng (qtkddb_test)
│       └── QTKD.Tests.csproj     # Project xUnit tham chiếu trực tiếp QTKD.Api
├── docs/
│   ├── ARCHITECTURE.md           # Sơ đồ kiến trúc phân tầng & ERD thực thể quan hệ
│   ├── API_WEEK06.md             # Tài liệu API, mẫu JSON, giả định demo & bảng đối chiếu US03/CTR-01..03
│   ├── TEST_REPORT_WEEK07.md     # Báo cáo kiểm thử Tuần 07: bảng TC01–TC08 & nhật ký sửa lỗi
│   ├── test-results/
│   │   └── week07-test-results.trx   # Minh chứng kết quả chạy dotnet test (50/50 Pass)
│   └── database/
│       └── InitialCreate.sql     # SQL script khởi tạo bảng & dữ liệu mẫu
├── QTKD.sln                      # Solution quản lý QTKD.Api và QTKD.Tests
└── README.md                     # Hướng dẫn cài đặt, chạy API và chạy kiểm thử tự động
```

---

## 2. Yêu cầu Môi trường

* **.NET SDK 10.0** (dùng thống nhất cho cả `QTKD.Api` và `QTKD.Tests`)
* **PostgreSQL** (phiên bản 14 trở lên, cài đặt trực tiếp hoặc qua Docker, cổng mặc định `5432`)
* Công cụ dòng lệnh **`dotnet-ef`** (nếu chưa có: `dotnet tool install --global dotnet-ef`)

---

## 3. Hướng dẫn Cài đặt, Chạy API và Chạy Kiểm thử (Clone $\rightarrow$ Cấu hình $\rightarrow$ Migration $\rightarrow$ API $\rightarrow$ Test)

### Bước 1: Cấu hình Database PostgreSQL
Cấu hình chuỗi kết nối tới PostgreSQL bằng **User Secrets** (khuyến nghị, không đưa mật khẩu lên Git) hoặc `appsettings.Local.json`:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=qtkddb;Username=postgres;Password=MAT_KHAU_CUA_BAN" --project src/QTKD.Api
```

*(Hoặc cập nhật cục bộ trong `src/QTKD.Api/appsettings.json` khi chạy máy cá nhân và không commit mật khẩu lên Git.)*

### Bước 2: Chạy Migration tạo bảng và nạp dữ liệu mẫu
Tại thư mục gốc của repository, chạy lệnh:
```bash
dotnet ef database update --project src/QTKD.Api
```
*(Hoặc tạo database `qtkddb` rồi chạy trực tiếp script SQL trong [docs/database/InitialCreate.sql](docs/database/InitialCreate.sql)).*

### Bước 3: Khởi động Web API
```bash
dotnet run --project src/QTKD.Api
```
Sau khi ứng dụng khởi động thành công, mở trình duyệt truy cập Swagger UI tại:
* `http://localhost:5068/swagger`

### Bước 4: Chạy bộ Kiểm thử Tự động (Tuần 07 — xUnit)

Bộ kiểm thử nằm tại `tests/QTKD.Tests` và được tách rõ thành **Unit Tests** và **Integration Tests**:
* **Unit Tests** (`tests/QTKD.Tests/UnitTests/`): mock Repository bằng `Moq`, không phụ thuộc PostgreSQL, kiểm tra chi tiết `CTR-01`, `CTR-02`, `CTR-03`, chống gửi lặp (`TC08`), Customer và Pricing.
* **Integration Tests** (`tests/QTKD.Tests/IntegrationTests/`): sử dụng `WebApplicationFactory<Program>` gọi HTTP thật vào API và đối chiếu dữ liệu trực tiếp trên **database PostgreSQL kiểm thử riêng `qtkddb_test`** (tự động `EnsureDeletedAsync()` + `MigrateAsync()` trước mỗi phiên chạy).

#### Cấu hình database kiểm thử riêng (`qtkddb_test`)
`QtkdWebApplicationFactory` lấy chuỗi kết nối kiểm thử theo thứ tự ưu tiên:
1. Biến môi trường `QTKD_TEST_CONNECTION` (ví dụ: `Host=localhost;Port=5432;Database=qtkddb_test;Username=postgres;Password=postgres`).
2. `ConnectionStrings:TestConnection` trong `tests/QTKD.Tests/appsettings.Testing.json` hoặc User Secrets.
3. Tự động kế thừa `ConnectionStrings:DefaultConnection` từ User Secrets của `QTKD.Api` và **đổi tên database sang `qtkddb_test`**.

> **Cơ chế bảo vệ dữ liệu:** Factory từ chối chạy ngay lập tức nếu tên database kiểm thử là `qtkddb` hoặc không chứa từ khóa `test`, đảm bảo không bao giờ làm mất dữ liệu phát triển/demo.

#### Các lệnh chạy test
```bash
# Chạy toàn bộ 50 test (37 Unit Tests + 13 Integration Tests)
dotnet test QTKD.sln

# Chỉ chạy Unit Tests (không cần bật PostgreSQL)
dotnet test QTKD.sln --filter "FullyQualifiedName~UnitTests"

# Chỉ chạy Integration Tests (yêu cầu PostgreSQL đang chạy)
dotnet test QTKD.sln --filter "FullyQualifiedName~IntegrationTests"

# Chạy toàn bộ test và xuất file báo cáo TRX làm minh chứng
dotnet test QTKD.sln --results-directory "docs/test-results" --logger "trx;LogFileName=week07-test-results.trx" --logger "console;verbosity=normal"
```

### Bước 5: Chạy lại luồng Demo Tuần 06 (Customer $\rightarrow$ Contract $\rightarrow$ Submit)
Trên Swagger UI (`http://localhost:5068/swagger`) hoặc bằng [src/QTKD.Api/QTKD.Api.http](src/QTKD.Api/QTKD.Api.http):
1. **Tạo Customer mới:** `POST /api/customers` $\rightarrow$ `201 Created` (`Status: "Active"`).
2. **Tạo Contract Draft còn thiếu dữ liệu:** `POST /api/contracts` (bỏ trống `startDate`, `endDate`, `description`, `totalValue = 0`) $\rightarrow$ `201 Created` (`Status: "Draft"`).
3. **Thử Submit khi thiếu dữ liệu (`CTR-02`):** `POST /api/contracts/{id}/submit` $\rightarrow$ `422 Unprocessable Entity` (`application/problem+json`), gọi `GET /api/contracts/{id}` xác nhận hợp đồng vẫn là `"Draft"`.
4. **Thử chuyển thẳng Draft $\rightarrow$ Approved (`CTR-03`):** `PUT /api/contracts/{id}` với `status: "Approved"` $\rightarrow$ `422 Unprocessable Entity`.
5. **Bổ sung đầy đủ thông tin hợp lệ:** `PUT /api/contracts/{id}` $\rightarrow$ `200 OK`.
6. **Gửi trình duyệt lại (`US03`):** `POST /api/contracts/{id}/submit` $\rightarrow$ `200 OK`, hợp đồng chuyển sang `"PendingApproval"`.
7. **Kiểm tra gửi lặp (`TC08`) & sửa sau khi gửi (`CTR-01`):**
   * Gọi lại `POST /api/contracts/{id}/submit` lần 2 $\rightarrow$ `409 Conflict` (không tạo xử lý trùng).
   * Gọi `PUT /api/contracts/{id}` khi đang ở `PendingApproval` $\rightarrow$ `422 Unprocessable Entity` (dữ liệu trong DB giữ nguyên).
8. **Đối chiếu PostgreSQL:** Kiểm tra bảng `"Customers"` và `"Contracts"` thấy trạng thái đã cập nhật đúng `"PendingApproval"`.

---

## 4. Danh sách Endpoint API (Tuần 05 & Tuần 06)

### Customer (`/api/customers`)
| Method | Endpoint | Mô tả chức năng | Kết quả mong đợi |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/customers` | Lấy danh sách toàn bộ khách hàng | `200 OK` |
| `GET` | `/api/customers/{id}` | Lấy thông tin chi tiết một khách hàng | `200 OK` hoặc `404 Not Found` |
| `POST` | `/api/customers` | Tạo mới khách hàng (kiểm tra tên & trường bắt buộc) | `201 Created` hoặc `400 Bad Request` |
| `PUT` | `/api/customers/{id}` | Cập nhật thông tin & trạng thái khách hàng | `200 OK`, `400`, `404` |

### Contract (`/api/contracts`)
| Method | Endpoint | Mô tả chức năng | Kết quả mong đợi |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/contracts` | Lấy danh sách toàn bộ hợp đồng | `200 OK` |
| `GET` | `/api/contracts/{id}` | Lấy chi tiết hợp đồng kèm tên khách hàng | `200 OK` hoặc `404 Not Found` |
| `POST` | `/api/contracts` | Tạo mới hợp đồng (kiểm tra Customer `Active`, `CTR-03`, ngày hiệu lực) | `201 Created`, `400`, `404`, `409`, `422` |
| `PUT` | `/api/contracts/{id}` | Cập nhật hợp đồng (kiểm tra `CTR-01` & `CTR-03`) | `200 OK`, `400`, `404`, `409`, `422` |
| `POST` | `/api/contracts/{id}/submit` | Gửi hợp đồng trình duyệt (`US03`, `CTR-02`, `CTR-03`, chống gửi lặp) | `200 OK`, `404`, `409`, `422` |

### Pricing (`/api/pricelists`)
| Method | Endpoint | Mô tả chức năng | Kết quả mong đợi |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/pricelists` | Lấy danh sách bảng giá kèm các mục đơn giá | `200 OK` |
| `GET` | `/api/pricelists/{id}` | Lấy chi tiết một bảng giá kèm đơn giá dịch vụ | `200 OK` hoặc `404 Not Found` |
| `POST` | `/api/pricelists` | Tạo mới bảng giá dịch vụ | `201 Created` hoặc `400 Bad Request` |
| `GET` | `/api/pricelists/{id}/items` | Xem danh sách `PriceItem` thuộc bảng giá (sắp xếp theo `Id`) | `200 OK` hoặc `404 Not Found` |
| `POST` | `/api/pricelists/{id}/items` | Thêm `PriceItem` vào bảng giá (kiểm tra `UnitPrice > 0`, chống trùng `ServiceCode`) | `201 Created`, `400`, `404`, `409`, `422` |

> Chi tiết Request/Response mẫu và đối chiếu `US03`/`CTR-01..03` xem tại [docs/API_WEEK06.md](docs/API_WEEK06.md).  
> Báo cáo kiểm thử `TC01–TC08`, danh sách lỗi đã sửa ở Tuần 07 và minh chứng `TRX` xem tại [docs/TEST_REPORT_WEEK07.md](docs/TEST_REPORT_WEEK07.md).

---

## 5. Dữ liệu Mẫu Ban đầu (Seed Data)

Hệ thống đã tự động nạp sẵn dữ liệu ban đầu vào database thông qua migration `InitialCreate`:
* **Customers:** `Id = 1` (`Công ty TNHH Minh Phát`, `Active`), `Id = 2` (`Công ty Cổ phần Vận tải Toàn Cầu`, `Active`).
* **Contracts:** `Id = 1` (`HD-2026-018`, thuộc Customer `1`, `Status = Draft`, `01/03/2026 - 01/03/2027`, `150,000,000 VND`).
* **PriceLists & PriceItems:** `Id = 1` (`Bảng giá dịch vụ Logistics tiêu chuẩn 2026`) gồm 2 dịch vụ `SRV-TRANS-01` (`1,200,000 VND`) và `SRV-WAREHOUSE-01` (`350,000 VND`).

---

## 6. Lỗi còn tồn tại & Giới hạn Hiện tại (Tuần 07)

* **Trạng thái lỗi chức năng:** Tất cả **4 lỗi** phát hiện trong quá trình kiểm thử Tuần 07 (header `Content-Type` của `ProblemDetails` & thông báo thiếu trường tiếng Việt, phân biệt hoa/thường khi truyền `status` ở `PUT`, kiểm tra tên miền email ở `ValidationHelper`, và thứ tự `PriceItem` ở `GET /api/pricelists/{id}/items`) đã được khắc phục ở commit `c241bd8` và kiểm chứng đạt **50/50 tests Pass**.
* **Giới hạn theo phạm vi Phase 2 (không phải lỗi):**
  1. Quy trình phê duyệt đầy đủ (`PendingApproval` $\rightarrow$ `Approved` / `RevisionRequested`), thanh toán (`Payment`), ký điện tử và giao diện web nằm ngoài phạm vi bắt buộc Phase 2; thao tác `POST /api/contracts/{id}/submit` mô phỏng bước chuyển trạng thái sang `PendingApproval`.
  2. Kiểm tra điều kiện "nội dung/tệp bắt buộc" trong `CTR-02` hiện được mô phỏng thông qua trường `Description` không rỗng và `TotalValue > 0` (chưa có bảng tệp đính kèm riêng).
  3. Integration Tests yêu cầu dịch vụ PostgreSQL đang chạy cục bộ (hoặc cung cấp qua `QTKD_TEST_CONNECTION`) để khởi tạo database kiểm thử riêng `qtkddb_test`. Nếu không có PostgreSQL, vẫn có thể chạy độc lập 37 Unit Tests bằng `--filter "FullyQualifiedName~UnitTests"`.
