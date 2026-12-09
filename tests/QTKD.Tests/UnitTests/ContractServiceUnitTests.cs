using Moq;
using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Models;
using QTKD.Api.Repositories;
using QTKD.Api.Services;

namespace QTKD.Tests.UnitTests;

public class ContractServiceUnitTests
{
    private readonly Mock<IContractRepository> _contractRepoMock = new();
    private readonly Mock<ICustomerRepository> _customerRepoMock = new();
    private readonly ContractService _sut;

    public ContractServiceUnitTests()
    {
        _sut = new ContractService(_contractRepoMock.Object, _customerRepoMock.Object);
    }

    private static Customer CreateCustomer(int id = 1, string status = CustomerStatus.Active) => new()
    {
        Id = id,
        Name = "Công ty TNHH Minh Phát",
        Status = status,
        Email = "contact@minhphat.vn",
        Phone = "0901234567",
        Address = "123 Lê Lợi, Q.1, TP.HCM",
        CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    private static Contract CreateContract(
        int id = 1,
        string status = ContractStatus.Draft,
        Customer? customer = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        decimal totalValue = 150_000_000m,
        string? description = "Hợp đồng dịch vụ logistics năm 2026")
    {
        var linkedCustomer = customer ?? CreateCustomer();
        return new Contract
        {
            Id = id,
            ContractNo = "HD-2026-018",
            CustomerId = linkedCustomer.Id,
            Customer = linkedCustomer,
            StartDate = startDate ?? new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = endDate ?? new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            Status = status,
            TotalValue = totalValue,
            Description = description,
            CreatedAt = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)
        };
    }

    // =========================================================================
    // CTR-01: Chỉ cho sửa hợp đồng ở Draft hoặc RevisionRequested
    // =========================================================================

    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested)]
    public async Task CTR01_UpdateAsync_WhenStatusIsEditable_ShouldSucceedAndSaveChanges(string currentStatus)
    {
        var customer = CreateCustomer(1, CustomerStatus.Active);
        var contract = CreateContract(id: 10, status: currentStatus, customer: customer);

        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(10)).ReturnsAsync(contract);
        _contractRepoMock.Setup(r => r.ExistsByContractNoAsync("HD-2026-018-UPD", 10)).ReturnsAsync(false);
        _customerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(customer);

        var request = new UpdateContractRequest
        {
            ContractNo = "HD-2026-018-UPD",
            CustomerId = 1,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 250_000_000m,
            Description = "Cập nhật điều khoản vận chuyển",
            Status = currentStatus
        };

        var result = await _sut.UpdateAsync(10, request);

        Assert.Equal("HD-2026-018-UPD", result.ContractNo);
        Assert.Equal(250_000_000m, result.TotalValue);
        Assert.Equal(currentStatus, result.Status);
        Assert.Equal("Cập nhật điều khoản vận chuyển", result.Description);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData(ContractStatus.PendingApproval)]
    [InlineData(ContractStatus.Approved)]
    public async Task CTR01_UpdateAsync_WhenStatusIsNotEditable_ShouldThrowBusinessRuleExceptionAndNotSave(string currentStatus)
    {
        var contract = CreateContract(id: 10, status: currentStatus);
        var originalDescription = contract.Description;
        var originalTotalValue = contract.TotalValue;

        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(10)).ReturnsAsync(contract);

        var request = new UpdateContractRequest
        {
            ContractNo = "HD-2026-CHANGED",
            CustomerId = 1,
            StartDate = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 5, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 999_000_000m,
            Description = "Thử sửa trái phép"
        };

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(10, request));

        Assert.Contains("CTR-01", ex.Message);
        Assert.Equal(originalDescription, contract.Description);
        Assert.Equal(originalTotalValue, contract.TotalValue);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CTR01_UpdateAsync_WhenRequestedStatusMatchesCurrentIgnoringCase_ShouldSucceed()
    {
        var customer = CreateCustomer(1, CustomerStatus.Active);
        var contract = CreateContract(id: 11, status: ContractStatus.Draft, customer: customer);

        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(11)).ReturnsAsync(contract);
        _contractRepoMock.Setup(r => r.ExistsByContractNoAsync("HD-2026-018", 11)).ReturnsAsync(false);
        _customerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(customer);

        var request = new UpdateContractRequest
        {
            ContractNo = "HD-2026-018",
            CustomerId = 1,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 180_000_000m,
            Description = "Gửi kèm status viết thường 'draft'",
            Status = "draft"
        };

        var result = await _sut.UpdateAsync(11, request);

        Assert.Equal(ContractStatus.Draft, result.Status);
        Assert.Equal(180_000_000m, result.TotalValue);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    // =========================================================================
    // CTR-02: Chỉ gửi khi Customer, ngày hiệu lực, nội dung/giá trị hợp lệ
    // =========================================================================

    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested)]
    public async Task CTR02_SubmitAsync_WhenAllConditionsValid_ShouldTransitionToPendingApproval(string initialStatus)
    {
        var contract = CreateContract(id: 20, status: initialStatus);
        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(20)).ReturnsAsync(contract);

        var result = await _sut.SubmitAsync(20);

        Assert.Equal(20, result.ContractId);
        Assert.Equal(initialStatus, result.PreviousStatus);
        Assert.Equal(ContractStatus.PendingApproval, result.CurrentStatus);
        Assert.Equal(ContractStatus.PendingApproval, contract.Status);
        Assert.Equal(ContractStatus.PendingApproval, result.Contract.Status);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CTR02_SubmitAsync_WhenMissingDatesDescriptionAndTotalValue_ShouldThrowAndKeepDraft()
    {
        var contract = new Contract
        {
            Id = 21,
            ContractNo = "HD-2026-DRAFT",
            CustomerId = 1,
            Customer = CreateCustomer(1, CustomerStatus.Active),
            StartDate = null,
            EndDate = null,
            Status = ContractStatus.Draft,
            TotalValue = 0m,
            Description = null
        };
        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(21)).ReturnsAsync(contract);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(21));

        Assert.Contains("CTR-02", ex.Message);
        Assert.Contains("StartDate", ex.Message);
        Assert.Contains("EndDate", ex.Message);
        Assert.Contains("Description", ex.Message);
        Assert.Contains("TotalValue", ex.Message);
        Assert.Equal(ContractStatus.Draft, contract.Status);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CTR02_SubmitAsync_WhenCustomerIsInactive_ShouldThrowAndKeepDraft()
    {
        var inactiveCustomer = CreateCustomer(2, CustomerStatus.Inactive);
        var contract = CreateContract(id: 22, status: ContractStatus.Draft, customer: inactiveCustomer);
        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(22)).ReturnsAsync(contract);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(22));

        Assert.Contains("CTR-02", ex.Message);
        Assert.Contains("Inactive", ex.Message);
        Assert.Equal(ContractStatus.Draft, contract.Status);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CTR02_SubmitAsync_WhenEndDateIsNotAfterStartDate_ShouldThrowAndKeepDraft()
    {
        var sameDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var contract = CreateContract(
            id: 23,
            status: ContractStatus.Draft,
            startDate: sameDate,
            endDate: sameDate);
        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(23)).ReturnsAsync(contract);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(23));

        Assert.Contains("CTR-02", ex.Message);
        Assert.Contains("EndDate", ex.Message);
        Assert.Equal(ContractStatus.Draft, contract.Status);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    // =========================================================================
    // CTR-03: Không được chuyển Draft thẳng sang Approved
    // =========================================================================

    [Fact]
    public async Task CTR03_CreateAsync_WhenRequestedStatusIsApproved_ShouldThrowBusinessRuleException()
    {
        var request = new CreateContractRequest
        {
            ContractNo = "HD-2026-APPROVED",
            CustomerId = 1,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 100_000_000m,
            Description = "Thử tạo thẳng ở Approved",
            Status = ContractStatus.Approved
        };

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(request));

        Assert.Contains("CTR-03", ex.Message);
        _contractRepoMock.Verify(r => r.AddAsync(It.IsAny<Contract>()), Times.Never);
    }

    [Fact]
    public async Task CTR03_UpdateAsync_WhenTryingToJumpFromDraftToApproved_ShouldThrowAndKeepDraft()
    {
        var contract = CreateContract(id: 30, status: ContractStatus.Draft);
        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(30)).ReturnsAsync(contract);

        var request = new UpdateContractRequest
        {
            ContractNo = "HD-2026-018",
            CustomerId = 1,
            StartDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            TotalValue = 150_000_000m,
            Description = "Cố tình đổi thẳng sang Approved",
            Status = ContractStatus.Approved
        };

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(30, request));

        Assert.Contains("CTR-03", ex.Message);
        Assert.Equal(ContractStatus.Draft, contract.Status);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CTR03_SubmitAsync_WhenValid_ShouldNotJumpToApproved()
    {
        var contract = CreateContract(id: 31, status: ContractStatus.Draft);
        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(31)).ReturnsAsync(contract);

        var result = await _sut.SubmitAsync(31);

        Assert.NotEqual(ContractStatus.Approved, result.CurrentStatus);
        Assert.Equal(ContractStatus.PendingApproval, result.CurrentStatus);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    // =========================================================================
    // TC08: Submit lặp một hợp đồng không được tạo thêm xử lý trùng
    // =========================================================================

    [Theory]
    [InlineData(ContractStatus.PendingApproval)]
    [InlineData(ContractStatus.Approved)]
    public async Task TC08_SubmitAsync_WhenAlreadySubmittedOrApproved_ShouldThrowConflictExceptionAndNotSave(string status)
    {
        var contract = CreateContract(id: 40, status: status);
        _contractRepoMock.Setup(r => r.GetByIdForUpdateAsync(40)).ReturnsAsync(contract);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.SubmitAsync(40));

        Assert.Contains(status, ex.Message);
        Assert.Equal(status, contract.Status);
        _contractRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    // =========================================================================
    // Bổ sung: Validation tạo mới Contract
    // =========================================================================

    [Fact]
    public async Task CreateAsync_WhenValidDraft_ShouldPersistWithDraftStatus()
    {
        var customer = CreateCustomer(1, CustomerStatus.Active);
        _contractRepoMock.Setup(r => r.ExistsByContractNoAsync("HD-2026-NEW", null)).ReturnsAsync(false);
        _customerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(customer);
        _contractRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Contract>()))
            .ReturnsAsync((Contract c) =>
            {
                c.Id = 99;
                return c;
            });

        var request = new CreateContractRequest
        {
            ContractNo = "HD-2026-NEW",
            CustomerId = 1,
            TotalValue = 0m
        };

        var result = await _sut.CreateAsync(request);

        Assert.Equal(99, result.Id);
        Assert.Equal("HD-2026-NEW", result.ContractNo);
        Assert.Equal(ContractStatus.Draft, result.Status);
        Assert.Equal(customer.Name, result.CustomerName);
        _contractRepoMock.Verify(r => r.AddAsync(It.IsAny<Contract>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenContractNoDuplicated_ShouldThrowConflictException()
    {
        _contractRepoMock.Setup(r => r.ExistsByContractNoAsync("HD-2026-018", null)).ReturnsAsync(true);

        var request = new CreateContractRequest
        {
            ContractNo = "HD-2026-018",
            CustomerId = 1
        };

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(request));
        _contractRepoMock.Verify(r => r.AddAsync(It.IsAny<Contract>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenCustomerIsInactive_ShouldThrowBusinessRuleException()
    {
        _contractRepoMock.Setup(r => r.ExistsByContractNoAsync("HD-2026-INACT", null)).ReturnsAsync(false);
        _customerRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(CreateCustomer(5, CustomerStatus.Inactive));

        var request = new CreateContractRequest
        {
            ContractNo = "HD-2026-INACT",
            CustomerId = 5
        };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(request));
        _contractRepoMock.Verify(r => r.AddAsync(It.IsAny<Contract>()), Times.Never);
    }
}
