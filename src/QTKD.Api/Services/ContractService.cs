using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Mappings;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class ContractService : IContractService
{
    private readonly IContractRepository _repository;

    public ContractService(IContractRepository repository)
    {
        _repository = repository;
    }

    public async Task<ContractResponse> GetByIdAsync(int id)
    {
        var contract = await _repository.GetByIdAsync(id);
        if (contract == null)
        {
            throw new NotFoundException($"Không tìm thấy hợp đồng với Id = {id}");
        }

        return contract.ToResponse();
    }

    public async Task<List<ContractResponse>> GetAllAsync()
    {
        var contracts = await _repository.GetAllAsync();
        return contracts.Select(c => c.ToResponse()).ToList();
    }
}
