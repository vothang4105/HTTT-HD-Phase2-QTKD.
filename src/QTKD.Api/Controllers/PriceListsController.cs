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
    public async Task<ActionResult<List<PriceListResponse>>> GetAll()
    {
        var result = await _priceListService.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Lấy chi tiết bảng giá theo Id kèm các mục đơn giá
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PriceListResponse>> GetById(int id)
    {
        var result = await _priceListService.GetByIdAsync(id);
        return Ok(result);
    }
}
