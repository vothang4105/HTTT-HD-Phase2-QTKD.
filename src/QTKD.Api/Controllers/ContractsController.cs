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
    [ProducesResponseType(typeof(List<ContractResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ContractResponse>>> GetAll()
    {
        var result = await _contractService.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Lấy thông tin chi tiết hợp đồng theo Id (bao gồm thông tin khách hàng)
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ContractResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractResponse>> GetById(int id)
    {
        var result = await _contractService.GetByIdAsync(id);
        return Ok(result);
    }

    /// <summary>
    /// Tạo mới hợp đồng (mặc định ở trạng thái Draft)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ContractResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ContractResponse>> Create([FromBody] CreateContractRequest request)
    {
        var created = await _contractService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Cập nhật thông tin hợp đồng (CTR-01: chỉ cho sửa ở Draft hoặc RevisionRequested)
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ContractResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ContractResponse>> Update(int id, [FromBody] UpdateContractRequest request)
    {
        var updated = await _contractService.UpdateAsync(id, request);
        return Ok(updated);
    }

    /// <summary>
    /// Gửi hợp đồng trình duyệt (US03, CTR-02, CTR-03: Draft/RevisionRequested -> PendingApproval)
    /// </summary>
    [HttpPost("{id:int}/submit")]
    [ProducesResponseType(typeof(SubmitContractResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SubmitContractResponse>> Submit(int id)
    {
        var result = await _contractService.SubmitAsync(id);
        return Ok(result);
    }
}
