using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface IContractService
{
    Task<ContractResponse> GetByIdAsync(int id);
    Task<List<ContractResponse>> GetAllAsync();
}
