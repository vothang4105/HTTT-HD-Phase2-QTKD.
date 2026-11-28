# HỆ THỐNG QUẢN TRỊ KINH DOANH (QTKD) - PHASE 2
> **Môn học:** Phát triển Ứng dụng Hệ thống Thông tin Hiện đại  
> **Giai đoạn:** Phase 2 — Xây dựng Hệ thống QTKD  
> **Tuần 05:** Tạo nền tảng cho QTKD (Cơ sở dữ liệu, Kiến trúc phân tầng và API đọc dữ liệu)  
> **Công nghệ:** C# · .NET 10 · ASP.NET Core Web API · Entity Framework Core · PostgreSQL · Swagger

---

## 1. Cấu trúc Thư mục Dự án

```text
Phase 2/
├── src/
│   └── QTKD.Api/
│       ├── Controllers/          # Tiếp nhận HTTP request (Customers, Contracts, PriceLists)
│       ├── Data/                 # QtkdDbContext cấu hình Fluent API & Seed Data ban đầu
│       ├── DTOs/                 # Các Data Transfer Object trả về cho Client
│       ├── Exceptions/           # Hệ thống Custom Exception & GlobalExceptionHandler (RFC 7807)
│       ├── Mappings/             # Extension methods chuyển đổi Entity <-> DTO
│       ├── Migrations/           # Lịch sử EF Core Migrations (InitialCreate)
│       ├── Models/               # Domain Entities: Customer, Contract, PriceList, PriceItem
│       ├── Repositories/         # Đóng gói tầng truy cập dữ liệu (Repository Pattern)
│       ├── Services/             # Xử lý logic nghiệp vụ
│       ├── appsettings.json      # Cấu hình chuỗi kết nối PostgreSQL
│       ├── Program.cs            # Cấu hình DI, Middleware pipeline & Swagger UI
│       └── QTKD.Api.http         # Kịch bản kiểm thử API trực tiếp
├── docs/
│   ├── ARCHITECTURE.md           # Sơ đồ kiến trúc phân tầng & ERD thực thể quan hệ
│   └── database/
│       └── InitialCreate.sql     # Toàn bộ SQL script khởi tạo bảng & dữ liệu mẫu
├── tests/                        # Dành cho dự án kiểm thử xUnit ở Tuần 07
├── QTKD.sln                      # Solution quản lý toàn bộ dự án
└── README.md                     # Hướng dẫn cài đặt và chạy ứng dụng
```

---

## 2. Yêu cầu Môi trường

* **.NET SDK 10.0** (hoặc tương đương)
* **PostgreSQL** (phiên bản 14 trở lên, cổng mặc định `5432`)
* Công cụ dòng lệnh **`dotnet-ef`** (nếu chưa có: `dotnet tool install --global dotnet-ef`)

---

## 3. Hướng dẫn Cài đặt, Chạy và Thử API

### Bước 1: Cấu hình Database PostgreSQL
Mở [src/QTKD.Api/appsettings.json](src/QTKD.Api/appsettings.json) (hoặc tạo `src/QTKD.Api/appsettings.Local.json` / dùng `dotnet user-secrets` để không đưa mật khẩu lên Git) và cập nhật chuỗi kết nối tới PostgreSQL của bạn:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=qtkddb;Username=postgres;Password=MAT_KHAU_CUA_BAN"
}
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

### Bước 4: Thử hai Endpoint chính
Trên Swagger UI (hoặc dùng file [src/QTKD.Api/QTKD.Api.http](src/QTKD.Api/QTKD.Api.http)):
1. Gọi **`GET /api/customers`** → nhấn *Try it out* → *Execute* → kiểm tra trả về `200 OK` cùng danh sách 2 khách hàng mẫu.
2. Gọi **`GET /api/contracts/{id}`** với `id = 1` → nhấn *Execute* → kiểm tra trả về `200 OK` cùng hợp đồng `HD-2026-018` trạng thái `Draft` và thông tin khách hàng `Công ty TNHH Minh Phát`.
3. Đối chiếu kết quả JSON trả về với dữ liệu trong bảng `"Customers"` và `"Contracts"` của PostgreSQL.

---

## 4. Danh sách Endpoint API (Tuần 05)

| Method | Endpoint | Mô tả chức năng | Kết quả mong đợi |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/customers` | Lấy danh sách toàn bộ khách hàng | `200 OK` kèm mảng JSON khách hàng |
| `GET` | `/api/customers/{id}` | Lấy thông tin chi tiết một khách hàng | `200 OK` hoặc `404 Not Found` |
| `GET` | `/api/contracts` | Lấy danh sách toàn bộ hợp đồng | `200 OK` kèm mảng JSON hợp đồng |
| `GET` | `/api/contracts/{id}` | Lấy chi tiết hợp đồng kèm tên khách hàng | `200 OK` hoặc `404 Not Found` |
| `GET` | `/api/pricelists` | Lấy danh sách bảng giá kèm các mục đơn giá | `200 OK` kèm mảng bảng giá |
| `GET` | `/api/pricelists/{id}` | Lấy chi tiết một bảng giá kèm đơn giá dịch vụ | `200 OK` hoặc `404 Not Found` |

---

## 5. Dữ liệu Mẫu Ban đầu (Seed Data) & Kịch bản Đối chiếu

Hệ thống đã tự động nạp sẵn dữ liệu ban đầu vào database (đáp ứng đúng ví dụ xuyên suốt của đề bài):

### 1. Bảng Khách hàng (`Customers`)
* **ID = 1:** `Công ty TNHH Minh Phát` (Status: `Active`, Email: `contact@minhphat.vn`, Phone: `0901234567`)
* **ID = 2:** `Công ty Cổ phần Vận tải Toàn Cầu` (Status: `Active`, Email: `info@toancau-logistics.vn`)

### 2. Bảng Hợp đồng (`Contracts`)
* **ID = 1:** Số hợp đồng `HD-2026-018` thuộc khách hàng `Công ty TNHH Minh Phát` (CustomerId = 1).
  * **Trạng thái:** `Draft` (Bản nháp - sẵn sàng cho luồng Submit ở Tuần 06).
  * **Ngày hiệu lực:** `01/03/2026` đến `01/03/2027`.
  * **Tổng giá trị:** `150,000,000 VND`.

### 3. Bảng Bảng giá & Chi tiết (`PriceLists` & `PriceItems`)
* **Bảng giá ID = 1:** `Bảng giá dịch vụ Logistics tiêu chuẩn 2026` (Hiệu lực: `01/01/2026`).
  * Mục 1: Mã dịch vụ `SRV-TRANS-01` (Vận chuyển hàng nội thành 2 tấn) - Đơn giá: `1,200,000 VND`.
  * Mục 2: Mã dịch vụ `SRV-WAREHOUSE-01` (Lưu kho tiêu chuẩn theo m3/tháng) - Đơn giá: `350,000 VND`.

---
