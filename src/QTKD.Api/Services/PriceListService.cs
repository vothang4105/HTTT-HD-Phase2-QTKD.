using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Mappings;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class PriceListService : IPriceListService
{
    private readonly IPriceListRepository _repository;

    public PriceListService(IPriceListRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<PriceListResponse>> GetAllAsync()
    {
        var priceLists = await _repository.GetAllAsync();
        return priceLists.Select(pl => pl.ToResponse()).ToList();
    }

    public async Task<PriceListResponse> GetByIdAsync(int id)
    {
        var priceList = await _repository.GetByIdAsync(id);
        if (priceList == null)
        {
            throw new NotFoundException($"Không tìm thấy bảng giá với Id = {id}");
        }

        return priceList.ToResponse();
    }
}
