using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public class ContractRepository : IContractRepository
{
    private readonly QtkdDbContext _context;

    public ContractRepository(QtkdDbContext context)
    {
        _context = context;
    }

    public async Task<Contract?> GetByIdAsync(int id)
    {
        return await _context.Contracts
            .AsNoTracking()
            .Include(c => c.Customer)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Contract?> GetByIdForUpdateAsync(int id)
    {
        return await _context.Contracts
            .Include(c => c.Customer)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<List<Contract>> GetAllAsync()
    {
        return await _context.Contracts
            .AsNoTracking()
            .Include(c => c.Customer)
            .OrderBy(c => c.Id)
            .ToListAsync();
    }

    public async Task<bool> ExistsByContractNoAsync(string contractNo, int? excludeContractId = null)
    {
        var normalized = contractNo.ToLower();
        return await _context.Contracts
            .AsNoTracking()
            .AnyAsync(c => c.ContractNo.ToLower() == normalized &&
                           (!excludeContractId.HasValue || c.Id != excludeContractId.Value));
    }

    public async Task<Contract> AddAsync(Contract contract)
    {
        _context.Contracts.Add(contract);
        await _context.SaveChangesAsync();
        return contract;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
