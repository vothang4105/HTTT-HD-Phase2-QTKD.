using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.DTOs;
using QTKD.Api.Models;

namespace QTKD.Tests.IntegrationTests;

[Collection(QtkdIntegrationTestCollection.Name)]
public class CustomerContractWorkflowIntegrationTests
{
    private readonly QtkdWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public CustomerContractWorkflowIntegrationTests(QtkdWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static string UniqueCode(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..Math.Min(30, prefix.Length + 9)].ToUpperInvariant();

    // =========================================================================
    // TC01: Tạo Customer hợp lệ -> Tạo được (201) và đọc lại đúng từ DB
    // =========================================================================
    [Fact]
    public async Task TC01_CreateCustomer_WhenValid_ShouldReturn201AndPersistInDatabase()
    {
        var request = new CreateCustomerRequest
        {
            Name = "Công ty TNHH Thương mại An Bình",
            Email = "contact@anbinh.vn",
            Phone = "0912345678",
            Address = "100 Hai Bà Trưng, Q.1, TP.HCM"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/customers", request);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<CustomerResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(request.Name, created.Name);
        Assert.Equal(CustomerStatus.Active, created.Status);
        Assert.Equal(request.Email, created.Email);
        Assert.Equal(request.Phone, created.Phone);
        Assert.Equal(request.Address, created.Address);

        // Đọc lại qua GET API
        var getResponse = await _client.GetAsync($"/api/customers/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<CustomerResponse>(JsonOptions);
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal(request.Name, fetched.Name);
        Assert.Equal(CustomerStatus.Active, fetched.Status);

        // Đối chiếu trực tiếp trong database kiểm thử PostgreSQL
        var dbCustomer = await _factory.ExecuteDbContextAsync(db =>
            db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == created.Id));
        Assert.NotNull(dbCustomer);
        Assert.Equal(request.Name, dbCustomer.Name);
        Assert.Equal(CustomerStatus.Active, dbCustomer.Status);
        Assert.Equal(request.Email, dbCustomer.Email);
    }

    // =========================================================================
    // TC02: Tạo Customer thiếu thông tin bắt buộc -> Bị từ chối (400), có thông báo lỗi
    // =========================================================================
    [Fact]
    public async Task TC02_CreateCustomer_WhenMissingRequiredName_ShouldReturn400WithProblemDetailsAndNotPersist()
    {
        var countBefore = await _factory.ExecuteDbContextAsync(db => db.Customers.CountAsync());

        var request = new CreateCustomerRequest
        {
            Name = "",
            Email = "missing-name@example.vn",
            Phone = "0901234567"
        };

        var response = await _client.PostAsJsonAsync("/api/customers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.Equal("Yêu cầu không hợp lệ", problem.Title);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
        Assert.Contains("Tên khách hàng (Name)", problem.Detail);

        var countAfter = await _factory.ExecuteDbContextAsync(db => db.Customers.CountAsync());
        Assert.Equal(countBefore, countAfter);
    }

    [Fact]
    public async Task TC02_CreateCustomer_WhenNamePropertyOmittedFromJson_ShouldReturn400WithVietnameseProblemDetails()
    {
        var countBefore = await _factory.ExecuteDbContextAsync(db => db.Customers.CountAsync());

        using var content = new StringContent(
            """{"email":"omitted-name@example.vn","phone":"0901234567"}""",
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync("/api/customers", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.Equal("Yêu cầu không hợp lệ", problem.Title);
        Assert.Contains("Tên khách hàng (Name)", problem.Detail);

        var countAfter = await _factory.ExecuteDbContextAsync(db => db.Customers.CountAsync());
        Assert.Equal(countBefore, countAfter);
    }

    // =========================================================================
    // TC03: Sửa Contract ở Draft -> Thành công (200) khi dữ liệu hợp lệ
    // =========================================================================
    [Fact]
    public async Task TC03_UpdateContract_WhenDraftAndValid_ShouldReturn200AndUpdateDatabase()
    {
        var customer = await CreateValidCustomerAsync("Công ty TC03");
        var contractNo = UniqueCode("HD-TC03");
        var created = await CreateContractAsync(new CreateContractRequest
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            TotalValue = 0m,
            Description = ""
        });
        Assert.Equal(ContractStatus.Draft, created.Status);

        var updateRequest = new UpdateContractRequest
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 220_000_000m,
            Description = "Hợp đồng đã bổ sung đủ điều khoản ở trạng thái Draft"
        };

        var updateResponse = await _client.PutAsJsonAsync($"/api/contracts/{created.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal(created.Id, updated.Id);
        Assert.Equal(ContractStatus.Draft, updated.Status);
        Assert.Equal(220_000_000m, updated.TotalValue);
        Assert.Equal(updateRequest.Description, updated.Description);
        Assert.Equal(updateRequest.StartDate, updated.StartDate);
        Assert.Equal(updateRequest.EndDate, updated.EndDate);

        // Kiểm tra dữ liệu đã lưu trong DB
        var dbContract = await _factory.ExecuteDbContextAsync(db =>
            db.Contracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == created.Id));
        Assert.NotNull(dbContract);
        Assert.Equal(ContractStatus.Draft, dbContract.Status);
        Assert.Equal(220_000_000m, dbContract.TotalValue);
        Assert.Equal(updateRequest.Description, dbContract.Description);
    }

    // =========================================================================
    // TC04: Sửa Contract ở PendingApproval -> Bị từ chối (422); dữ liệu giữ nguyên
    // =========================================================================
    [Fact]
    public async Task TC04_UpdateContract_WhenPendingApproval_ShouldReturn422AndPreserveDatabaseData()
    {
        var customer = await CreateValidCustomerAsync("Công ty TC04");
        var originalContractNo = UniqueCode("HD-TC04");
        var originalDescription = "Nội dung gốc trước khi trình duyệt";
        var originalTotalValue = 180_000_000m;

        var created = await CreateContractAsync(new CreateContractRequest
        {
            ContractNo = originalContractNo,
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = originalTotalValue,
            Description = originalDescription
        });

        var submitResponse = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        // Thử sửa hợp đồng khi đã ở PendingApproval
        var forbiddenUpdate = new UpdateContractRequest
        {
            ContractNo = UniqueCode("HD-TC04-EDIT"),
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 999_000_000m,
            Description = "Nội dung sửa trái phép"
        };

        var updateResponse = await _client.PutAsJsonAsync($"/api/contracts/{created.Id}", forbiddenUpdate);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, updateResponse.StatusCode);
        var problem = await updateResponse.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(422, problem.Status);
        Assert.Contains("CTR-01", problem.Detail);

        // Xác nhận dữ liệu trong DB giữ nguyên hoàn toàn
        var dbContract = await _factory.ExecuteDbContextAsync(db =>
            db.Contracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == created.Id));
        Assert.NotNull(dbContract);
        Assert.Equal(ContractStatus.PendingApproval, dbContract.Status);
        Assert.Equal(originalContractNo, dbContract.ContractNo);
        Assert.Equal(originalTotalValue, dbContract.TotalValue);
        Assert.Equal(originalDescription, dbContract.Description);
    }

    // =========================================================================
    // TC05: Submit Contract thiếu điều kiện CTR-02 -> Bị từ chối (422); vẫn là Draft
    // =========================================================================
    [Fact]
    public async Task TC05_SubmitContract_WhenMissingCtr02Conditions_ShouldReturn422AndRemainDraft()
    {
        var customer = await CreateValidCustomerAsync("Công ty TC05");
        var created = await CreateContractAsync(new CreateContractRequest
        {
            ContractNo = UniqueCode("HD-TC05"),
            CustomerId = customer.Id,
            StartDate = null,
            EndDate = null,
            TotalValue = 0m,
            Description = ""
        });

        var submitResponse = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, submitResponse.StatusCode);
        var problem = await submitResponse.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(422, problem.Status);
        Assert.Contains("CTR-02", problem.Detail);
        Assert.Contains("StartDate", problem.Detail);
        Assert.Contains("EndDate", problem.Detail);
        Assert.Contains("Description", problem.Detail);
        Assert.Contains("TotalValue", problem.Detail);

        // Đọc lại qua API và DB để xác nhận trạng thái vẫn là Draft
        var getResponse = await _client.GetAsync($"/api/contracts/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions);
        Assert.NotNull(fetched);
        Assert.Equal(ContractStatus.Draft, fetched.Status);

        var dbContract = await _factory.ExecuteDbContextAsync(db =>
            db.Contracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == created.Id));
        Assert.NotNull(dbContract);
        Assert.Equal(ContractStatus.Draft, dbContract.Status);
    }

    // =========================================================================
    // TC06: Submit Contract hợp lệ -> Chuyển sang PendingApproval
    // =========================================================================
    [Fact]
    public async Task TC06_SubmitContract_WhenValid_ShouldReturn200AndTransitionToPendingApproval()
    {
        var customer = await CreateValidCustomerAsync("Công ty TC06");
        var created = await CreateContractAsync(new CreateContractRequest
        {
            ContractNo = UniqueCode("HD-TC06"),
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 300_000_000m,
            Description = "Hợp đồng đầy đủ thông tin để trình duyệt"
        });

        var submitResponse = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);

        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);
        var body = await submitResponse.Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(created.Id, body.ContractId);
        Assert.Equal(ContractStatus.Draft, body.PreviousStatus);
        Assert.Equal(ContractStatus.PendingApproval, body.CurrentStatus);
        Assert.Equal(ContractStatus.PendingApproval, body.Contract.Status);

        // Đọc lại từ GET API và PostgreSQL
        var getResponse = await _client.GetAsync($"/api/contracts/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions);
        Assert.NotNull(fetched);
        Assert.Equal(ContractStatus.PendingApproval, fetched.Status);

        var dbContract = await _factory.ExecuteDbContextAsync(db =>
            db.Contracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == created.Id));
        Assert.NotNull(dbContract);
        Assert.Equal(ContractStatus.PendingApproval, dbContract.Status);
    }

    // =========================================================================
    // TC07: Thử chuyển Draft thẳng Approved -> Bị từ chối (422)
    // =========================================================================
    [Fact]
    public async Task TC07_TransitionDraftDirectlyToApproved_ShouldReturn422AndKeepDatabaseUnchanged()
    {
        var customer = await CreateValidCustomerAsync("Công ty TC07");

        // 1. Thử tạo thẳng ở trạng thái Approved
        var directCreateNo = UniqueCode("HD-TC07-NEW");
        var createApprovedResponse = await _client.PostAsJsonAsync("/api/contracts", new CreateContractRequest
        {
            ContractNo = directCreateNo,
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 120_000_000m,
            Description = "Thử tạo thẳng Approved",
            Status = ContractStatus.Approved
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, createApprovedResponse.StatusCode);
        var createProblem = await createApprovedResponse.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(createProblem);
        Assert.Contains("CTR-03", createProblem.Detail);

        var createdInDb = await _factory.ExecuteDbContextAsync(db =>
            db.Contracts.AsNoTracking().AnyAsync(c => c.ContractNo == directCreateNo));
        Assert.False(createdInDb);

        // 2. Tạo hợp đồng Draft hợp lệ rồi thử PUT đổi thẳng sang Approved
        var draftContract = await CreateContractAsync(new CreateContractRequest
        {
            ContractNo = UniqueCode("HD-TC07-UPD"),
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 120_000_000m,
            Description = "Hợp đồng Draft"
        });

        var updateApprovedResponse = await _client.PutAsJsonAsync($"/api/contracts/{draftContract.Id}", new UpdateContractRequest
        {
            ContractNo = draftContract.ContractNo,
            CustomerId = customer.Id,
            StartDate = draftContract.StartDate,
            EndDate = draftContract.EndDate,
            TotalValue = draftContract.TotalValue,
            Description = draftContract.Description,
            Status = ContractStatus.Approved
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, updateApprovedResponse.StatusCode);
        var updateProblem = await updateApprovedResponse.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(updateProblem);
        Assert.Contains("CTR-03", updateProblem.Detail);

        var dbContract = await _factory.ExecuteDbContextAsync(db =>
            db.Contracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == draftContract.Id));
        Assert.NotNull(dbContract);
        Assert.Equal(ContractStatus.Draft, dbContract.Status);
    }

    // =========================================================================
    // TC08: Submit lặp một Contract -> Bị từ chối (409), không tạo xử lý trùng
    // =========================================================================
    [Fact]
    public async Task TC08_SubmitContract_Twice_ShouldReturn409OnSecondCallAndNotDuplicateState()
    {
        var customer = await CreateValidCustomerAsync("Công ty TC08");
        var contractNo = UniqueCode("HD-TC08");
        var created = await CreateContractAsync(new CreateContractRequest
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 5, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 175_000_000m,
            Description = "Hợp đồng kiểm tra chống gửi lặp"
        });

        // Lần 1: thành công
        var firstSubmit = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, firstSubmit.StatusCode);

        // Lần 2: bị từ chối với 409 Conflict
        var secondSubmit = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, secondSubmit.StatusCode);

        var problem = await secondSubmit.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);
        Assert.Equal("Xung đột dữ liệu", problem.Title);
        Assert.Contains(ContractStatus.PendingApproval, problem.Detail);

        // Kiểm tra DB chỉ có đúng 1 bản ghi hợp đồng ở trạng thái PendingApproval
        var matchingContracts = await _factory.ExecuteDbContextAsync(db =>
            db.Contracts.AsNoTracking().Where(c => c.ContractNo == contractNo).ToListAsync());
        Assert.Single(matchingContracts);
        Assert.Equal(ContractStatus.PendingApproval, matchingContracts[0].Status);
    }

    // =========================================================================
    // Toàn bộ luồng Demo Tuần 06 (Bước 13):
    // Customer -> Contract Draft thiếu dữ liệu -> Submit thất bại -> Bổ sung -> Submit thành công -> Kiểm tra DB
    // =========================================================================
    [Fact]
    public async Task EndToEnd_Week06DemoFlow_ShouldExecuteCompletelyAndPersistConsistentState()
    {
        // 1. Tạo Customer mới
        var customer = await CreateValidCustomerAsync("Công ty TNHH Demo Xuyên Suốt");

        // 2. Tạo Contract Draft còn thiếu dữ liệu
        var contractNo = UniqueCode("HD-DEMO");
        var draft = await CreateContractAsync(new CreateContractRequest
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            TotalValue = 0m,
            Description = ""
        });
        Assert.Equal(ContractStatus.Draft, draft.Status);

        // 3. Gửi khi thiếu dữ liệu -> 422 và giữ Draft
        var failSubmit = await _client.PostAsync($"/api/contracts/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, failSubmit.StatusCode);

        // 4. Bổ sung dữ liệu hợp lệ qua PUT
        var putResponse = await _client.PutAsJsonAsync($"/api/contracts/{draft.Id}", new UpdateContractRequest
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 200_000_000m,
            Description = "Hợp đồng đầy đủ điều khoản sau khi bổ sung"
        });
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);

        // 5. Gửi lại -> 200 OK, chuyển sang PendingApproval
        var okSubmit = await _client.PostAsync($"/api/contracts/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, okSubmit.StatusCode);
        var submitResult = await okSubmit.Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions);
        Assert.NotNull(submitResult);
        Assert.Equal(ContractStatus.PendingApproval, submitResult.CurrentStatus);

        // 6. Gửi lặp -> 409 Conflict; Sửa sau khi gửi -> 422 Unprocessable Entity
        var repeatSubmit = await _client.PostAsync($"/api/contracts/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, repeatSubmit.StatusCode);

        var editAfterSubmit = await _client.PutAsJsonAsync($"/api/contracts/{draft.Id}", new UpdateContractRequest
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 500_000_000m,
            Description = "Cố sửa sau submit"
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, editAfterSubmit.StatusCode);

        // 7. Đọc lại từ DB xác nhận cuối cùng
        var finalDb = await _factory.ExecuteDbContextAsync(db =>
            db.Contracts.AsNoTracking().FirstAsync(c => c.Id == draft.Id));
        Assert.Equal(ContractStatus.PendingApproval, finalDb.Status);
        Assert.Equal(200_000_000m, finalDb.TotalValue);
    }

    private async Task<CustomerResponse> CreateValidCustomerAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest
        {
            Name = name,
            Email = "sales@qtkd-test.vn",
            Phone = "0909123456",
            Address = "TP.HCM"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var customer = await response.Content.ReadFromJsonAsync<CustomerResponse>(JsonOptions);
        Assert.NotNull(customer);
        return customer;
    }

    private async Task<ContractResponse> CreateContractAsync(CreateContractRequest request)
    {
        var response = await _client.PostAsJsonAsync("/api/contracts", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var contract = await response.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions);
        Assert.NotNull(contract);
        return contract;
    }
}
