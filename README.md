# HỆ THỐNG QUẢN TRỊ KINH DOANH (QTKD) - PHASE 2
> **Môn học:** Phát triển Ứng dụng Hệ thống Thông tin Hiện đại  
> **Giai đoạn:** Phase 2 — Xây dựng Hệ thống QTKD  
> **Tuần 05:** Tạo nền tảng cho QTKD (Cơ sở dữ liệu, Kiến trúc phân tầng và API đọc dữ liệu)  
> **Công nghệ:** C# · .NET 10 · ASP.NET Core Web API · Entity Framework Core · PostgreSQL · Swagger

---

## 1. Cấu trúc Thư mục Dự án

Dự án được tổ chức theo quy định chung cho toàn bộ Phase 2 (Tuần 05 đến 07):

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

## 3. Hướng dẫn Cài đặt & Chạy Dự án

### Bước 1: Cấu hình Chuỗi kết nối Database
Mở file [appsettings.json](file:///d:/HCMUS/Năm%204/HTTT%20HĐ/Lab/Phase%202/src/QTKD.Api/appsettings.json) và điều chỉnh thông tin tài khoản PostgreSQL của bạn (nếu có mật khẩu):

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=qtkddb;Username=postgres;Password=mat_khau_cua_ban"
}
```

> **Lưu ý:** Không commit mật khẩu cá nhân lên Git. Khi nộp bài hoặc đẩy lên remote repository, hãy xóa phần `Password=...` hoặc sử dụng biến môi trường/User Secrets.

### Bước 2: Khởi tạo Cơ sở Dữ liệu & Nạp Dữ liệu Mẫu

Bạn có thể chọn **1 trong 2 cách** sau:

* **Cách 1: Sử dụng EF Core Migration (Khuyến nghị)**  
  Mở terminal tại thư mục gốc và chạy:
  ```bash
  dotnet ef database update --project src/QTKD.Api
  ```

* **Cách 2: Chạy trực tiếp Script SQL**  
  Tạo database `qtkddb` trong pgAdmin hoặc `psql`, sau đó mở và chạy toàn bộ nội dung file script đã sinh sẵn tại:
  `docs/database/InitialCreate.sql`

### Bước 3: Khởi động Ứng dụng Web API
```bash
dotnet run --project src/QTKD.Api
```

Sau khi khởi động, truy cập giao diện Swagger UI để tương tác với API tại:
* 👉 **`http://localhost:5068/swagger`**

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

## 6. Hướng dẫn Kiểm tra và Lấy Minh chứng Nộp bài (Tuần 05)

Theo mục **3.4 của đề bài**, sinh viên cần chuẩn bị các minh chứng sau:

1. **Link Git Repository:**
   - Đảm bảo repo có đầy đủ mã nguồn trong `src/QTKD.Api`, thư mục `Migrations/`, sơ đồ trong `docs/` và file `README.md` này.
2. **Ảnh chụp hoặc Video ngắn:**
   - **Thao tác 1:** Mở Swagger UI (`http://localhost:5068/swagger`) hoặc dùng file [QTKD.Api.http](file:///d:/HCMUS/Năm%204/HTTT%20HĐ/Lab/Phase%202/src/QTKD.Api/QTKD.Api.http) gửi request:
     - `GET /api/customers`
     - `GET /api/contracts/1`
   - **Thao tác 2:** Mở giao diện cơ sở dữ liệu (pgAdmin / DBeaver / terminal psql) chạy câu lệnh:
     ```sql
     SELECT * FROM "Customers";
     SELECT * FROM "Contracts";
     ```
   - **Thao tác 3:** Đặt 2 cửa sổ cạnh nhau để quay video hoặc chụp ảnh đối chiếu dữ liệu trả về từ API trùng khớp với dữ liệu thực tế trong PostgreSQL.
3. **Sơ đồ Thành phần Solution:**
   - Tham khảo và đính kèm sơ đồ tại [docs/ARCHITECTURE.md](file:///d:/HCMUS/Năm%204/HTTT%20HĐ/Lab/Phase%202/docs/ARCHITECTURE.md).
