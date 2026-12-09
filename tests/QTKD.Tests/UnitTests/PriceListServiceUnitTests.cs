using Moq;
using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Models;
using QTKD.Api.Repositories;
using QTKD.Api.Services;

namespace QTKD.Tests.UnitTests;

public class PriceListServiceUnitTests
{
    private readonly Mock<IPriceListRepository> _priceListRepoMock = new();
    private readonly PriceListService _sut;

    public PriceListServiceUnitTests()
    {
        _sut = new PriceListService(_priceListRepoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WhenValid_ShouldReturnCreatedPriceList()
    {
        _priceListRepoMock
            .Setup(r => r.AddAsync(It.IsAny<PriceList>()))
            .ReturnsAsync((PriceList pl) =>
            {
                pl.Id = 5;
                return pl;
            });

        var request = new CreatePriceListRequest
        {
            Name = "Bảng giá Logistics Q3/2026",
            EffectiveDate = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var result = await _sut.CreateAsync(request);

        Assert.Equal(5, result.Id);
        Assert.Equal("Bảng giá Logistics Q3/2026", result.Name);
        Assert.Equal(PriceListStatus.Active, result.Status);
        _priceListRepoMock.Verify(r => r.AddAsync(It.IsAny<PriceList>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenEffectiveDateMissing_ShouldThrowBadRequestException()
    {
        var request = new CreatePriceListRequest
        {
            Name = "Bảng giá thiếu ngày",
            EffectiveDate = null
        };

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request));
        _priceListRepoMock.Verify(r => r.AddAsync(It.IsAny<PriceList>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenValid_ShouldPersistAndReturnItem()
    {
        var activePriceList = new PriceList
        {
            Id = 1,
            Name = "Bảng giá 2026",
            Status = PriceListStatus.Active,
            EffectiveDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        _priceListRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(activePriceList);
        _priceListRepoMock.Setup(r => r.ExistsServiceCodeAsync(1, "SRV-PACK-01")).ReturnsAsync(false);
        _priceListRepoMock
            .Setup(r => r.AddItemAsync(It.IsAny<PriceItem>()))
            .ReturnsAsync((PriceItem pi) =>
            {
                pi.Id = 12;
                return pi;
            });

        var request = new AddPriceItemRequest
        {
            ServiceCode = "SRV-PACK-01",
            ServiceName = "Đóng gói tiêu chuẩn",
            UnitPrice = 150_000m
        };

        var result = await _sut.AddItemAsync(1, request);

        Assert.Equal(12, result.Id);
        Assert.Equal(1, result.PriceListId);
        Assert.Equal("SRV-PACK-01", result.ServiceCode);
        Assert.Equal(150_000m, result.UnitPrice);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50000)]
    public async Task AddItemAsync_WhenUnitPriceIsNotPositive_ShouldThrowBusinessRuleException(decimal invalidPrice)
    {
        var activePriceList = new PriceList { Id = 1, Name = "Bảng giá 2026", Status = PriceListStatus.Active };
        _priceListRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(activePriceList);

        var request = new AddPriceItemRequest
        {
            ServiceCode = "SRV-ERR-01",
            ServiceName = "Dịch vụ lỗi giá",
            UnitPrice = invalidPrice
        };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AddItemAsync(1, request));
        _priceListRepoMock.Verify(r => r.AddItemAsync(It.IsAny<PriceItem>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenServiceCodeAlreadyExists_ShouldThrowConflictException()
    {
        var activePriceList = new PriceList { Id = 1, Name = "Bảng giá 2026", Status = PriceListStatus.Active };
        _priceListRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(activePriceList);
        _priceListRepoMock.Setup(r => r.ExistsServiceCodeAsync(1, "SRV-TRANS-01")).ReturnsAsync(true);

        var request = new AddPriceItemRequest
        {
            ServiceCode = "SRV-TRANS-01",
            ServiceName = "Trùng mã dịch vụ",
            UnitPrice = 100_000m
        };

        await Assert.ThrowsAsync<ConflictException>(() => _sut.AddItemAsync(1, request));
        _priceListRepoMock.Verify(r => r.AddItemAsync(It.IsAny<PriceItem>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenPriceListIsInactive_ShouldThrowBusinessRuleException()
    {
        var inactivePriceList = new PriceList { Id = 2, Name = "Bảng giá cũ", Status = PriceListStatus.Inactive };
        _priceListRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(inactivePriceList);

        var request = new AddPriceItemRequest
        {
            ServiceCode = "SRV-NEW-01",
            ServiceName = "Dịch vụ mới",
            UnitPrice = 200_000m
        };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AddItemAsync(2, request));
        _priceListRepoMock.Verify(r => r.AddItemAsync(It.IsAny<PriceItem>()), Times.Never);
    }

    [Fact]
    public async Task GetItemsByPriceListIdAsync_ShouldReturnItemsOrderedById()
    {
        var priceList = new PriceList
        {
            Id = 1,
            Name = "Bảng giá 2026",
            Status = PriceListStatus.Active,
            PriceItems = new List<PriceItem>
            {
                new() { Id = 5, PriceListId = 1, ServiceCode = "SRV-05", ServiceName = "Dịch vụ 5", UnitPrice = 500m },
                new() { Id = 2, PriceListId = 1, ServiceCode = "SRV-02", ServiceName = "Dịch vụ 2", UnitPrice = 200m },
                new() { Id = 8, PriceListId = 1, ServiceCode = "SRV-08", ServiceName = "Dịch vụ 8", UnitPrice = 800m }
            }
        };
        _priceListRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(priceList);

        var items = await _sut.GetItemsByPriceListIdAsync(1);

        Assert.Equal(new[] { 2, 5, 8 }, items.Select(i => i.Id).ToArray());
    }
}
