using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public interface ICustomerRepository
{
    Task<List<Customer>> GetAllAsync();
    Task<Customer?> GetByIdAsync(int id);
    Task<Customer?> GetByIdForUpdateAsync(int id);
    Task<Customer> AddAsync(Customer customer);
    Task SaveChangesAsync();
}
