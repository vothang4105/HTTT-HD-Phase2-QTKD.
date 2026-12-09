using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Mappings;
using QTKD.Api.Models;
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

    public async Task<PriceListResponse> CreateAsync(CreatePriceListRequest request)
    {
        if (request == null)
        {
            throw new BadRequestException("Dữ liệu tạo bảng giá không được để trống.");
        }

        if (!request.EffectiveDate.HasValue)
        {
            throw new BadRequestException("Ngày bắt đầu hiệu lực (EffectiveDate) là bắt buộc.");
        }

        var priceList = new PriceList
        {
            Name = ValidationHelper.RequireText(request.Name, "Tên bảng giá (Name)", 200),
            EffectiveDate = ValidationHelper.NormalizeToUtc(request.EffectiveDate)!.Value,
            Status = ValidationHelper.NormalizeAllowedStatus(
                request.Status,
                PriceListStatus.Active,
                PriceListStatus.Allowed,
                "bảng giá"),
            CreatedAt = DateTime.UtcNow
        };

        var created = await _repository.AddAsync(priceList);
        return created.ToResponse();
    }

    public async Task<List<PriceItemResponse>> GetItemsByPriceListIdAsync(int priceListId)
    {
        var priceList = await _repository.GetByIdAsync(priceListId);
        if (priceList == null)
        {
            throw new NotFoundException($"Không tìm thấy bảng giá với Id = {priceListId}");
        }

        return priceList.PriceItems
            .OrderBy(pi => pi.Id)
            .Select(pi => pi.ToResponse())
            .ToList();
    }

    public async Task<PriceItemResponse> AddItemAsync(int priceListId, AddPriceItemRequest request)
    {
        if (request == null)
        {
            throw new BadRequestException("Dữ liệu thêm mục đơn giá không được để trống.");
        }

        var priceList = await _repository.GetByIdAsync(priceListId);
        if (priceList == null)
        {
            throw new NotFoundException($"Không tìm thấy bảng giá với Id = {priceListId}");
        }

        if (!string.Equals(priceList.Status, PriceListStatus.Active, StringComparison.Ordinal))
        {
            throw new BusinessRuleException(
                $"Bảng giá '{priceList.Name}' (Id = {priceListId}) đang ở trạng thái '{priceList.Status}', " +
                $"không thể thêm mục đơn giá mới.");
        }

        var serviceCode = ValidationHelper.RequireText(request.ServiceCode, "Mã dịch vụ (ServiceCode)", 50);
        var serviceName = ValidationHelper.RequireText(request.ServiceName, "Tên dịch vụ (ServiceName)", 200);

        if (!request.UnitPrice.HasValue)
        {
            throw new BadRequestException("Đơn giá dịch vụ (UnitPrice) là bắt buộc.");
        }

        if (request.UnitPrice.Value <= 0)
        {
            throw new BusinessRuleException("Đơn giá dịch vụ (UnitPrice) phải lớn hơn 0.");
        }

        if (await _repository.ExistsServiceCodeAsync(priceListId, serviceCode))
        {
            throw new ConflictException($"Mã dịch vụ '{serviceCode}' đã tồn tại trong bảng giá Id = {priceListId}.");
        }

        var priceItem = new PriceItem
        {
            PriceListId = priceListId,
            ServiceCode = serviceCode,
            ServiceName = serviceName,
            UnitPrice = request.UnitPrice.Value
        };

        var created = await _repository.AddItemAsync(priceItem);
        return created.ToResponse();
    }
}
