using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/pricelists")]
public class PriceListsController : ControllerBase
{
    private readonly IPriceListService _priceListService;

    public PriceListsController(IPriceListService priceListService)
    {
        _priceListService = priceListService;
    }

    /// <summary>
    /// Lấy danh sách bảng giá kèm các mục đơn giá
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<PriceListResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PriceListResponse>>> GetAll()
    {
        var result = await _priceListService.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Lấy chi tiết bảng giá theo Id kèm các mục đơn giá
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PriceListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PriceListResponse>> GetById(int id)
    {
        var result = await _priceListService.GetByIdAsync(id);
        return Ok(result);
    }

    /// <summary>
    /// Tạo mới bảng giá
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(PriceListResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PriceListResponse>> Create([FromBody] CreatePriceListRequest request)
    {
        var created = await _priceListService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Lấy danh sách các mục đơn giá (PriceItem) của một bảng giá
    /// </summary>
    [HttpGet("{id:int}/items")]
    [ProducesResponseType(typeof(List<PriceItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PriceItemResponse>>> GetItems(int id)
    {
        var items = await _priceListService.GetItemsByPriceListIdAsync(id);
        return Ok(items);
    }

    /// <summary>
    /// Thêm mới một mục đơn giá (PriceItem) vào bảng giá
    /// </summary>
    [HttpPost("{id:int}/items")]
    [ProducesResponseType(typeof(PriceItemResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PriceItemResponse>> AddItem(int id, [FromBody] AddPriceItemRequest request)
    {
        var created = await _priceListService.AddItemAsync(id, request);
        return CreatedAtAction(nameof(GetItems), new { id }, created);
    }
}
