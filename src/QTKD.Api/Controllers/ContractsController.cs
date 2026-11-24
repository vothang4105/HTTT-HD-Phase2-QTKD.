using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/contracts")]
public class ContractsController : ControllerBase
{
    private readonly IContractService _contractService;

    public ContractsController(IContractService contractService)
    {
        _contractService = contractService;
    }

    /// <summary>
    /// Lấy danh sách hợp đồng
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<ContractResponse>>> GetAll()
    {
        var result = await _contractService.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Lấy thông tin chi tiết hợp đồng theo Id (bao gồm thông tin khách hàng)
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContractResponse>> GetById(int id)
    {
        var result = await _contractService.GetByIdAsync(id);
        return Ok(result);
    }
}
