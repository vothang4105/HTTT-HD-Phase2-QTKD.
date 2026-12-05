# Kiến trúc Hệ thống QTKD (Phase 2 - Tuần 05 & Tuần 06)

## 1. Sơ đồ Kiến trúc Solution (Phân tầng N-Tier)

Hệ thống được thiết kế theo kiến trúc phân tầng (Separation of Concerns), kế thừa trực tiếp từ nền tảng Phase 1 và mở rộng từ Read APIs (Tuần 05) sang Write APIs cùng bộ kiểm tra quy tắc nghiệp vụ (Tuần 06):

```mermaid
flowchart TD
    Client["Client (Browser / Postman / Swagger / .http)"]
    
    subgraph Presentation_Layer ["Tầng Trình diễn (Presentation Layer)"]
        Controllers["Controllers (CustomersController, ContractsController, PriceListsController)"]
        ExceptionHandler["GlobalExceptionHandler & ModelState Factory (RFC 7807 ProblemDetails)"]
        DTOs["Request / Response DTOs & Mappings"]
    end
    
    subgraph Business_Layer ["Tầng Nghiệp vụ (Business Logic Layer)"]
        Services["Services (CustomerService, ContractService, PriceListService)"]
        Validators["ValidationHelper & DomainConstants (CTR-01, CTR-02, CTR-03)"]
        Exceptions["Custom Exceptions (NotFound, BadRequest, Conflict, BusinessRule)"]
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
    Services -->|Validate Rules & Status| Validators
    Services -->|Query & Persist via Interface| Repositories
    Repositories -->|LINQ / Async Query| DbContext
    DbContext -->|SQL Query / TCP 5432| Postgres
    
    Services -.->|Map Entity to DTO| DTOs
    Services -.->|Throw Validation / Business Error| Exceptions
    Exceptions -.->|Catch & Format Response| ExceptionHandler
    ExceptionHandler -.->|JSON ProblemDetails| Client
    Controllers -->|200 OK / 201 Created| Client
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
        string Status "Trạng thái: Draft / PendingApproval / RevisionRequested / Approved"
        decimal TotalValue "Tổng giá trị hợp đồng"
        string Description "Mô tả nội dung hợp đồng"
        timestamp CreatedAt "Thời gian lập hợp đồng"
    }

    PRICELISTS {
        int Id PK "Khóa chính tự tăng"
        string Name "Tên bảng giá dịch vụ"
        timestamp EffectiveDate "Ngày bắt đầu có hiệu lực"
        string Status "Trạng thái bảng giá: Active / Inactive"
        timestamp CreatedAt "Thời gian tạo"
    }

    PRICEITEMS {
        int Id PK "Khóa chính tự tăng"
        int PriceListId FK "Khóa ngoại trỏ về PriceLists(Id)"
        string ServiceCode "Mã dịch vụ (ví dụ SRV-TRANS-01)"
        string ServiceName "Tên dịch vụ vận tải / lưu kho"
        decimal UnitPrice "Đơn giá dịch vụ (> 0)"
    }
```

---

## 3. Trách nhiệm của từng thành phần

1. **Controllers (`src/QTKD.Api/Controllers`)**:
   - Tiếp nhận HTTP requests (`GET`, `POST`, `PUT`), kiểm tra model binding.
   - Ủy quyền trực tiếp cho Service tương ứng xử lý nghiệp vụ và trả mã HTTP chuẩn (`200`, `201`).
   - Không chứa câu truy vấn Database hay logic nghiệp vụ trực tiếp.

2. **Services (`src/QTKD.Api/Services`) & Domain Constants (`src/QTKD.Api/Models/DomainConstants.cs`)**:
   - Nơi tập trung toàn bộ nghiệp vụ: chuẩn hóa dữ liệu (`ValidationHelper`), kiểm tra Customer/PriceList hợp lệ, và thực thi các quy tắc hợp đồng `CTR-01`, `CTR-02`, `CTR-03` cùng kiểm soát chống gửi lặp `POST /api/contracts/{id}/submit`.
   - Ném `BadRequestException` (`400`), `NotFoundException` (`404`), `ConflictException` (`409`), `BusinessRuleException` (`422`) trước khi lưu dữ liệu.
   - Sử dụng `MappingExtensions` để chuyển đổi Entity sang DTOs trước khi trả về Controller.

3. **Repositories (`src/QTKD.Api/Repositories`)**:
   - Đóng gói toàn bộ thao tác truy vấn và lưu dữ liệu với `QtkdDbContext`.
   - Sử dụng `.AsNoTracking()` cho các API đọc (Read-only) và truy vấn có tracking (`GetByIdForUpdateAsync`) cho các API cập nhật/chuyển trạng thái.
   - Sử dụng `.Include()` (Eager Loading) để nạp quan hệ liên kết (`Customer`, `PriceItems`).

4. **Data & Migrations (`src/QTKD.Api/Data`, `src/QTKD.Api/Migrations`)**:
   - Cấu hình quan hệ bảng, ràng buộc khóa chính, khóa ngoại, unique index bằng Fluent API.
   - Tuần 06 tái sử dụng toàn bộ schema 4 bảng từ migration `InitialCreate` của Tuần 05.
