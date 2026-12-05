using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Mappings;
using QTKD.Api.Models;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repository;

    public CustomerService(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<CustomerResponse>> GetAllAsync()
    {
        var customers = await _repository.GetAllAsync();
        return customers.Select(c => c.ToResponse()).ToList();
    }

    public async Task<CustomerResponse> GetByIdAsync(int id)
    {
        var customer = await _repository.GetByIdAsync(id);
        if (customer == null)
        {
            throw new NotFoundException($"Không tìm thấy khách hàng với Id = {id}");
        }

        return customer.ToResponse();
    }

    public async Task<CustomerResponse> CreateAsync(CreateCustomerRequest request)
    {
        if (request == null)
        {
            throw new BadRequestException("Dữ liệu tạo khách hàng không được để trống.");
        }

        var customer = new Customer
        {
            Name = ValidationHelper.RequireText(request.Name, "Tên khách hàng (Name)", 200),
            Status = ValidationHelper.NormalizeAllowedStatus(
                request.Status,
                CustomerStatus.Active,
                CustomerStatus.Allowed,
                "khách hàng"),
            Email = ValidationHelper.ValidateOptionalEmail(request.Email),
            Phone = ValidationHelper.ValidateOptionalPhone(request.Phone),
            Address = ValidationHelper.NormalizeOptionalText(request.Address, "Địa chỉ (Address)", 300),
            CreatedAt = DateTime.UtcNow
        };

        var created = await _repository.AddAsync(customer);
        return created.ToResponse();
    }

    public async Task<CustomerResponse> UpdateAsync(int id, UpdateCustomerRequest request)
    {
        if (request == null)
        {
            throw new BadRequestException("Dữ liệu cập nhật khách hàng không được để trống.");
        }

        var customer = await _repository.GetByIdForUpdateAsync(id);
        if (customer == null)
        {
            throw new NotFoundException($"Không tìm thấy khách hàng với Id = {id}");
        }

        customer.Name = ValidationHelper.RequireText(request.Name, "Tên khách hàng (Name)", 200);
        customer.Status = ValidationHelper.NormalizeAllowedStatus(
            request.Status,
            customer.Status,
            CustomerStatus.Allowed,
            "khách hàng");
        customer.Email = ValidationHelper.ValidateOptionalEmail(request.Email);
        customer.Phone = ValidationHelper.ValidateOptionalPhone(request.Phone);
        customer.Address = ValidationHelper.NormalizeOptionalText(request.Address, "Địa chỉ (Address)", 300);

        await _repository.SaveChangesAsync();
        return customer.ToResponse();
    }
}
