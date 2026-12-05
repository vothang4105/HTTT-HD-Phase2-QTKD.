namespace QTKD.Api.DTOs;

public class AddPriceItemRequest
{
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public decimal? UnitPrice { get; set; }
}
