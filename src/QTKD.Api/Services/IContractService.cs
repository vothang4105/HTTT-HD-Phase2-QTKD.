using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface IContractService
{
    Task<ContractResponse> GetByIdAsync(int id);
    Task<List<ContractResponse>> GetAllAsync();
    Task<ContractResponse> CreateAsync(CreateContractRequest request);
    Task<ContractResponse> UpdateAsync(int id, UpdateContractRequest request);
    Task<SubmitContractResponse> SubmitAsync(int id);
}
