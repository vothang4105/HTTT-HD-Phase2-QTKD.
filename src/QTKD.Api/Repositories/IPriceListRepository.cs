using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public interface IPriceListRepository
{
    Task<List<PriceList>> GetAllAsync();
    Task<PriceList?> GetByIdAsync(int id);
    Task<PriceList> AddAsync(PriceList priceList);
    Task<List<PriceItem>> GetItemsByPriceListIdAsync(int priceListId);
    Task<bool> ExistsServiceCodeAsync(int priceListId, string serviceCode);
    Task<PriceItem> AddItemAsync(PriceItem priceItem);
}
