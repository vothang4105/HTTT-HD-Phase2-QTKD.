using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomersController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    /// <summary>
    /// Lấy danh sách khách hàng
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<CustomerResponse>>> GetAll()
    {
        var result = await _customerService.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Lấy thông tin chi tiết một khách hàng theo Id
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerResponse>> GetById(int id)
    {
        var result = await _customerService.GetByIdAsync(id);
        return Ok(result);
    }
}
