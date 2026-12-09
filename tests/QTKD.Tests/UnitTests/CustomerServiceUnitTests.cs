using Moq;
using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Models;
using QTKD.Api.Repositories;
using QTKD.Api.Services;

namespace QTKD.Tests.UnitTests;

public class CustomerServiceUnitTests
{
    private readonly Mock<ICustomerRepository> _customerRepoMock = new();
    private readonly CustomerService _sut;

    public CustomerServiceUnitTests()
    {
        _sut = new CustomerService(_customerRepoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ShouldNormalizeAndReturnActiveCustomer()
    {
        _customerRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Customer>()))
            .ReturnsAsync((Customer c) =>
            {
                c.Id = 10;
                return c;
            });

        var request = new CreateCustomerRequest
        {
            Name = "  Công ty TNHH Thương mại Hoàng Long  ",
            Email = "contact@hoanglong.vn",
            Phone = "0912345678",
            Address = "789 Điện Biên Phủ, Q.3, TP.HCM"
        };

        var result = await _sut.CreateAsync(request);

        Assert.Equal(10, result.Id);
        Assert.Equal("Công ty TNHH Thương mại Hoàng Long", result.Name);
        Assert.Equal(CustomerStatus.Active, result.Status);
        Assert.Equal("contact@hoanglong.vn", result.Email);
        _customerRepoMock.Verify(r => r.AddAsync(It.IsAny<Customer>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_WhenNameIsMissing_ShouldThrowBadRequestException(string invalidName)
    {
        var request = new CreateCustomerRequest
        {
            Name = invalidName,
            Email = "valid@example.vn"
        };

        var ex = await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request));

        Assert.Contains("Name", ex.Message);
        _customerRepoMock.Verify(r => r.AddAsync(It.IsAny<Customer>()), Times.Never);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("first.last@localhost")]
    [InlineData("user@domain.")]
    [InlineData("user@.com")]
    [InlineData("user@domain..vn")]
    public async Task CreateAsync_WhenEmailFormatIsInvalid_ShouldThrowBadRequestException(string invalidEmail)
    {
        var request = new CreateCustomerRequest
        {
            Name = "Công ty Kiểm thử",
            Email = invalidEmail
        };

        var ex = await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request));

        Assert.Contains("Email", ex.Message);
        _customerRepoMock.Verify(r => r.AddAsync(It.IsAny<Customer>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenPhoneHasFewerThan8Digits_ShouldThrowBadRequestException()
    {
        var request = new CreateCustomerRequest
        {
            Name = "Công ty Kiểm thử",
            Phone = "090123"
        };

        var ex = await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request));

        Assert.Contains("Phone", ex.Message);
        _customerRepoMock.Verify(r => r.AddAsync(It.IsAny<Customer>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenStatusIsInvalid_ShouldThrowBadRequestException()
    {
        var request = new CreateCustomerRequest
        {
            Name = "Công ty Kiểm thử",
            Status = "Deleted"
        };

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request));
        _customerRepoMock.Verify(r => r.AddAsync(It.IsAny<Customer>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenCustomerNotFound_ShouldThrowNotFoundException()
    {
        _customerRepoMock.Setup(r => r.GetByIdForUpdateAsync(999)).ReturnsAsync((Customer?)null);

        var request = new UpdateCustomerRequest { Name = "Tên mới" };

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(999, request));
        _customerRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}
