using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public class PriceListRepository : IPriceListRepository
{
    private readonly QtkdDbContext _context;

    public PriceListRepository(QtkdDbContext context)
    {
        _context = context;
    }

    public async Task<List<PriceList>> GetAllAsync()
    {
        return await _context.PriceLists
            .AsNoTracking()
            .Include(p => p.PriceItems)
            .OrderBy(p => p.Id)
            .ToListAsync();
    }

    public async Task<PriceList?> GetByIdAsync(int id)
    {
        return await _context.PriceLists
            .AsNoTracking()
            .Include(p => p.PriceItems)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<PriceList> AddAsync(PriceList priceList)
    {
        _context.PriceLists.Add(priceList);
        await _context.SaveChangesAsync();
        return priceList;
    }

    public async Task<List<PriceItem>> GetItemsByPriceListIdAsync(int priceListId)
    {
        return await _context.PriceItems
            .AsNoTracking()
            .Where(pi => pi.PriceListId == priceListId)
            .OrderBy(pi => pi.Id)
            .ToListAsync();
    }

    public async Task<bool> ExistsServiceCodeAsync(int priceListId, string serviceCode)
    {
        var normalized = serviceCode.ToLower();
        return await _context.PriceItems
            .AsNoTracking()
            .AnyAsync(pi => pi.PriceListId == priceListId && pi.ServiceCode.ToLower() == normalized);
    }

    public async Task<PriceItem> AddItemAsync(PriceItem priceItem)
    {
        _context.PriceItems.Add(priceItem);
        await _context.SaveChangesAsync();
        return priceItem;
    }
}
