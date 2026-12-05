using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public interface IContractRepository
{
    Task<Contract?> GetByIdAsync(int id);
    Task<Contract?> GetByIdForUpdateAsync(int id);
    Task<List<Contract>> GetAllAsync();
    Task<bool> ExistsByContractNoAsync(string contractNo, int? excludeContractId = null);
    Task<Contract> AddAsync(Contract contract);
    Task SaveChangesAsync();
}
