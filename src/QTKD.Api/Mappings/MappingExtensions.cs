using QTKD.Api.DTOs;
using QTKD.Api.Models;

namespace QTKD.Api.Mappings;

public static class MappingExtensions
{
    public static CustomerResponse ToResponse(this Customer customer)
    {
        return new CustomerResponse
        {
            Id = customer.Id,
            Name = customer.Name,
            Status = customer.Status,
            Email = customer.Email,
            Phone = customer.Phone,
            Address = customer.Address,
            CreatedAt = customer.CreatedAt
        };
    }

    public static ContractResponse ToResponse(this Contract contract)
    {
        return new ContractResponse
        {
            Id = contract.Id,
            ContractNo = contract.ContractNo,
            CustomerId = contract.CustomerId,
            CustomerName = contract.Customer?.Name,
            StartDate = contract.StartDate,
            EndDate = contract.EndDate,
            Status = contract.Status,
            TotalValue = contract.TotalValue,
            Description = contract.Description,
            CreatedAt = contract.CreatedAt
        };
    }

    public static PriceItemResponse ToResponse(this PriceItem priceItem)
    {
        return new PriceItemResponse
        {
            Id = priceItem.Id,
            PriceListId = priceItem.PriceListId,
            ServiceCode = priceItem.ServiceCode,
            ServiceName = priceItem.ServiceName,
            UnitPrice = priceItem.UnitPrice
        };
    }

    public static PriceListResponse ToResponse(this PriceList priceList)
    {
        return new PriceListResponse
        {
            Id = priceList.Id,
            Name = priceList.Name,
            EffectiveDate = priceList.EffectiveDate,
            Status = priceList.Status,
            PriceItems = priceList.PriceItems
                .OrderBy(pi => pi.Id)
                .Select(pi => pi.ToResponse())
                .ToList()
        };
    }
}
