# Kiến trúc Hệ thống QTKD (Phase 2 - Tuần 05)

## 1. Sơ đồ Kiến trúc Solution (Phân tầng N-Tier)

Hệ thống được thiết kế theo kiến trúc phân tầng (Separation of Concerns), kế thừa trực tiếp từ nền tảng Phase 1:

```mermaid
flowchart TD
    Client["Client (Browser / Postman / Swagger / .http)"]
    
    subgraph Presentation_Layer ["Tầng Trình diễn (Presentation Layer)"]
        Controllers["Controllers (CustomersController, ContractsController, PriceListsController)"]
        ExceptionHandler["GlobalExceptionHandler (RFC 7807 ProblemDetails)"]
        DTOs["Data Transfer Objects (DTOs & Mappings)"]
    end
    
    subgraph Business_Layer ["Tầng Nghiệp vụ (Business Logic Layer)"]
        Services["Services (CustomerService, ContractService, PriceListService)"]
        Exceptions["Custom Exceptions (NotFoundException, BusinessRuleException)"]
    end
    
    subgraph Data_Access_Layer ["Tầng Truy cập Dữ liệu (Data Access Layer)"]
        Repositories["Repositories (CustomerRepository, ContractRepository, PriceListRepository)"]
        DbContext["QtkdDbContext (Entity Framework Core)"]
        Entities["Domain Entities (Customer, Contract, PriceList, PriceItem)"]
    end
    
    subgraph Database_Layer ["Tầng Lưu trữ (Database Layer)"]
        Postgres[(PostgreSQL Database: qtkddb)]
    end

    Client -->|HTTP Request| Controllers
    Controllers -->|Invoke Business Logic| Services
    Services -->|Query via Interface| Repositories
    Repositories -->|LINQ / Async Query| DbContext
    DbContext -->|SQL Query / TCP 5432| Postgres
    
    Services -.->|Map Entity to DTO| DTOs
    Services -.->|Throw Business/Not Found Error| Exceptions
    Exceptions -.->|Catch & Format Response| ExceptionHandler
    ExceptionHandler -.->|JSON ProblemDetails| Client
    Controllers -->|HTTP Response 200 OK| Client
```

---

## 2. Mô hình Thực thể và Quan hệ Cơ sở dữ liệu (ERD)

```mermaid
erDiagram
    CUSTOMERS ||--o{ CONTRACTS : "1 Khách hàng có nhiều Hợp đồng"
    PRICELISTS ||--|{ PRICEITEMS : "1 Bảng giá chứa nhiều Mục đơn giá"

    CUSTOMERS {
        int Id PK "Khóa chính tự tăng"
        string Name "Tên khách hàng (bắt buộc, max 200)"
        string Status "Trạng thái: Active / Inactive"
        string Email "Email liên hệ"
        string Phone "Số điện thoại"
        string Address "Địa chỉ khách hàng"
        timestamp CreatedAt "Thời gian tạo"
    }

    CONTRACTS {
        int Id PK "Khóa chính tự tăng"
        string ContractNo UK "Mã hợp đồng (Unique, ví dụ HD-2026-018)"
        int CustomerId FK "Khóa ngoại trỏ về Customers(Id)"
        timestamp StartDate "Ngày bắt đầu hiệu lực"
        timestamp EndDate "Ngày kết thúc hiệu lực"
        string Status "Trạng thái: Draft / PendingApproval / Approved"
        decimal TotalValue "Tổng giá trị hợp đồng"
        string Description "Mô tả nội dung hợp đồng"
        timestamp CreatedAt "Thời gian lập hợp đồng"
    }

    PRICELISTS {
        int Id PK "Khóa chính tự tăng"
        string Name "Tên bảng giá dịch vụ"
        timestamp EffectiveDate "Ngày bắt đầu có hiệu lực"
        string Status "Trạng thái bảng giá"
        timestamp CreatedAt "Thời gian tạo"
    }

    PRICEITEMS {
        int Id PK "Khóa chính tự tăng"
        int PriceListId FK "Khóa ngoại trỏ về PriceLists(Id)"
        string ServiceCode "Mã dịch vụ (ví dụ SRV-TRANS-01)"
        string ServiceName "Tên dịch vụ vận tải / lưu kho"
        decimal UnitPrice "Đơn giá dịch vụ"
    }
```

---

## 3. Trách nhiệm của từng thành phần

1. **Controllers (`src/QTKD.Api/Controllers`)**:
   - Tiếp nhận HTTP requests, ràng buộc tham số.
   - Ủy quyền trực tiếp cho Service tương ứng xử lý nghiệp vụ.
   - Không chứa câu truy vấn Database hay logic nghiệp vụ trực tiếp.

2. **Services (`src/QTKD.Api/Services`)**:
   - Nơi tập trung toàn bộ nghiệp vụ (Business Rules).
   - Kiểm tra sự tồn tại của tài nguyên, ném `NotFoundException` hoặc `BusinessRuleException` khi không hợp lệ.
   - Sử dụng `MappingExtensions` để chuyển đổi Entity sang DTOs trước khi trả về Controller.

3. **Repositories (`src/QTKD.Api/Repositories`)**:
   - Đóng gói toàn bộ thao tác truy vấn dữ liệu với `QtkdDbContext`.
   - Sử dụng truy vấn bất đồng bộ `async/await` (`ToListAsync()`, `FirstOrDefaultAsync()`).
   - Sử dụng `.AsNoTracking()` cho các API đọc (Read-only) nhằm tối ưu hiệu năng bộ nhớ.
   - Sử dụng `.Include()` (Eager Loading) để nạp các quan hệ liên kết (như nạp Customer khi đọc Contract).

4. **Data & Migrations (`src/QTKD.Api/Data`, `src/QTKD.Api/Migrations`)**:
   - Cấu hình quan hệ bảng, ràng buộc khóa chính, khóa ngoại, unique index bằng Fluent API.
   - Quản lý lịch sử thay đổi cấu trúc bảng bằng Migration của EF Core.
   - Tự động nạp dữ liệu mẫu ban đầu (Data Seeding) chuẩn bị cho kịch bản Tuần 6.
