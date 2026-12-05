# HỆ THỐNG QUẢN TRỊ KINH DOANH (QTKD) - PHASE 2
> **Môn học:** Phát triển Ứng dụng Hệ thống Thông tin Hiện đại  
> **Giai đoạn:** Phase 2 — Xây dựng Hệ thống QTKD  
> **Tiến độ:** Tuần 05 (Nền tảng & Read APIs) + Tuần 06 (Write APIs, Business Rules CTR-01..03 & US03 Submit)  
> **Công nghệ:** C# · .NET 10 · ASP.NET Core Web API · Entity Framework Core · PostgreSQL · Swagger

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
├── docs/
│   ├── ARCHITECTURE.md           # Sơ đồ kiến trúc phân tầng & ERD thực thể quan hệ
│   ├── API_WEEK06.md             # Tài liệu API, mẫu JSON, giả định demo & bảng đối chiếu US03/CTR-01..03
│   └── database/
│       └── InitialCreate.sql     # SQL script khởi tạo bảng & dữ liệu mẫu
├── tests/                        # Dành cho dự án kiểm thử xUnit ở Tuần 07
├── QTKD.sln                      # Solution quản lý toàn bộ dự án
└── README.md                     # Hướng dẫn cài đặt, chạy và kiểm thử API
```

---

## 2. Yêu cầu Môi trường

* **.NET SDK 10.0** (hoặc tương đương)
* **PostgreSQL** (phiên bản 14 trở lên, cổng mặc định `5432`)
* Công cụ dòng lệnh **`dotnet-ef`** (nếu chưa có: `dotnet tool install --global dotnet-ef`)

---

## 3. Hướng dẫn Cài đặt, Chạy và Thử API

### Bước 1: Cấu hình Database PostgreSQL
Mở [src/QTKD.Api/appsettings.json](src/QTKD.Api/appsettings.json) (hoặc dùng `dotnet user-secrets` / `appsettings.Local.json` để không đưa mật khẩu lên Git) và cấu hình chuỗi kết nối tới PostgreSQL:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=qtkddb;Username=postgres;Password=MAT_KHAU_CUA_BAN"
}
```

Ví dụ lưu mật khẩu an toàn bằng User Secrets:
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=qtkddb;Username=postgres;Password=MAT_KHAU_CUA_BAN" --project src/QTKD.Api
```

> **Lưu ý:** Không commit mật khẩu cá nhân lên Git.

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

### Bước 4: Chạy luồng Demo Tuần 06 (Customer $\rightarrow$ Contract $\rightarrow$ Submit)
Trên Swagger UI hoặc bằng file [src/QTKD.Api/QTKD.Api.http](src/QTKD.Api/QTKD.Api.http):
1. **Tạo Customer mới:** `POST /api/customers` $\rightarrow$ `201 Created` (`Status: "Active"`).
2. **Tạo Contract Draft còn thiếu dữ liệu:** `POST /api/contracts` (bỏ trống `startDate`, `endDate`, `description`, `totalValue = 0`) $\rightarrow$ `201 Created` (`Status: "Draft"`).
3. **Thử Submit khi thiếu dữ liệu (`CTR-02`):** `POST /api/contracts/{id}/submit` $\rightarrow$ `422 Unprocessable Entity` thông báo rõ các trường thiếu; gọi `GET /api/contracts/{id}` xác nhận hợp đồng vẫn giữ trạng thái `"Draft"`.
4. **Thử chuyển thẳng Draft $\rightarrow$ Approved (`CTR-03`):** `PUT /api/contracts/{id}` với `status: "Approved"` $\rightarrow$ `422 Unprocessable Entity` từ chối.
5. **Bổ sung đầy đủ thông tin hợp lệ:** `PUT /api/contracts/{id}` $\rightarrow$ `200 OK`.
6. **Gửi trình duyệt lại (`US03`):** `POST /api/contracts/{id}/submit` $\rightarrow$ `200 OK`, hợp đồng chuyển sang `"PendingApproval"`.
7. **Kiểm tra gửi lặp (`TC08`) & sửa sau khi gửi (`CTR-01`):**
   * Gọi lại `POST /api/contracts/{id}/submit` lần 2 $\rightarrow$ `409 Conflict` (không tạo xử lý trùng).
   * Gọi `PUT /api/contracts/{id}` khi đang ở `PendingApproval` $\rightarrow$ `422 Unprocessable Entity` (dữ liệu trong DB không đổi).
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
| `GET` | `/api/pricelists/{id}/items` | Xem danh sách `PriceItem` thuộc bảng giá | `200 OK` hoặc `404 Not Found` |
| `POST` | `/api/pricelists/{id}/items` | Thêm `PriceItem` vào bảng giá (kiểm tra `UnitPrice > 0`, chống trùng `ServiceCode`) | `201 Created`, `400`, `404`, `409`, `422` |

> Chi tiết Request/Response mẫu, bảng đối chiếu quy tắc `US03` / `CTR-01..03`, các giả định kiểm tra nội dung và giới hạn mô phỏng xem tại [docs/API_WEEK06.md](docs/API_WEEK06.md).

---

## 5. Dữ liệu Mẫu Ban đầu (Seed Data)

Hệ thống đã tự động nạp sẵn dữ liệu ban đầu vào database:
* **Customers:** `Id = 1` (`Công ty TNHH Minh Phát`, `Active`), `Id = 2` (`Công ty Cổ phần Vận tải Toàn Cầu`, `Active`).
* **Contracts:** `Id = 1` (`HD-2026-018`, thuộc Customer `1`, `Status = Draft`, `01/03/2026 - 01/03/2027`, `150,000,000 VND`).
* **PriceLists & PriceItems:** `Id = 1` (`Bảng giá dịch vụ Logistics tiêu chuẩn 2026`) gồm 2 dịch vụ `SRV-TRANS-01` (`1,200,000 VND`) và `SRV-WAREHOUSE-01` (`350,000 VND`).
