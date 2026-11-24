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
}
