using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.DTOs;
using QTKD.Api.Models;

namespace QTKD.Tests.IntegrationTests;

[Collection(QtkdIntegrationTestCollection.Name)]
public class PricingApiIntegrationTests
{
    private readonly QtkdWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public PricingApiIntegrationTests(QtkdWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreatePriceList_AndAddValidItems_ShouldPersistAndReturnLinkedItems()
    {
        var createPriceListResponse = await _client.PostAsJsonAsync("/api/pricelists", new CreatePriceListRequest
        {
            Name = "Bảng giá Kiểm thử Tích hợp 2026",
            EffectiveDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            Status = PriceListStatus.Active
        });

        Assert.Equal(HttpStatusCode.Created, createPriceListResponse.StatusCode);
        var priceList = await createPriceListResponse.Content.ReadFromJsonAsync<PriceListResponse>(JsonOptions);
        Assert.NotNull(priceList);
        Assert.True(priceList.Id > 0);
        Assert.Equal(PriceListStatus.Active, priceList.Status);

        var addItemResponse = await _client.PostAsJsonAsync($"/api/pricelists/{priceList.Id}/items", new AddPriceItemRequest
        {
            ServiceCode = "SRV-INT-01",
            ServiceName = "Dịch vụ đóng gói kiểm thử",
            UnitPrice = 250_000m
        });

        Assert.Equal(HttpStatusCode.Created, addItemResponse.StatusCode);
        var createdItem = await addItemResponse.Content.ReadFromJsonAsync<PriceItemResponse>(JsonOptions);
        Assert.NotNull(createdItem);
        Assert.Equal(priceList.Id, createdItem.PriceListId);
        Assert.Equal("SRV-INT-01", createdItem.ServiceCode);
        Assert.Equal(250_000m, createdItem.UnitPrice);

        // Đọc lại qua API GET /api/pricelists/{id}/items
        var getItemsResponse = await _client.GetAsync($"/api/pricelists/{priceList.Id}/items");
        Assert.Equal(HttpStatusCode.OK, getItemsResponse.StatusCode);
        var items = await getItemsResponse.Content.ReadFromJsonAsync<List<PriceItemResponse>>(JsonOptions);
        Assert.NotNull(items);
        Assert.Single(items);
        Assert.Equal("SRV-INT-01", items[0].ServiceCode);

        // Đối chiếu trực tiếp trong DB
        var dbItem = await _factory.ExecuteDbContextAsync(db =>
            db.PriceItems.AsNoTracking().FirstOrDefaultAsync(pi => pi.Id == createdItem.Id));
        Assert.NotNull(dbItem);
        Assert.Equal(priceList.Id, dbItem.PriceListId);
        Assert.Equal(250_000m, dbItem.UnitPrice);
    }

    [Fact]
    public async Task AddPriceItem_WhenUnitPriceIsZero_ShouldReturn422AndNotPersist()
    {
        var countBefore = await _factory.ExecuteDbContextAsync(db => db.PriceItems.CountAsync());

        var response = await _client.PostAsJsonAsync("/api/pricelists/1/items", new AddPriceItemRequest
        {
            ServiceCode = "SRV-ZERO-PRICE",
            ServiceName = "Dịch vụ giá 0",
            UnitPrice = 0m
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(422, problem.Status);
        Assert.Contains("UnitPrice", problem.Detail);

        var countAfter = await _factory.ExecuteDbContextAsync(db => db.PriceItems.CountAsync());
        Assert.Equal(countBefore, countAfter);
    }

    [Fact]
    public async Task AddPriceItem_WhenServiceCodeDuplicatesExisting_ShouldReturn409AndNotPersist()
    {
        // SRV-TRANS-01 đã tồn tại trong seed data của PriceList Id = 1
        var countBefore = await _factory.ExecuteDbContextAsync(db => db.PriceItems.CountAsync());

        var response = await _client.PostAsJsonAsync("/api/pricelists/1/items", new AddPriceItemRequest
        {
            ServiceCode = "SRV-TRANS-01",
            ServiceName = "Trùng mã dịch vụ seed",
            UnitPrice = 500_000m
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);

        var countAfter = await _factory.ExecuteDbContextAsync(db => db.PriceItems.CountAsync());
        Assert.Equal(countBefore, countAfter);
    }
}
