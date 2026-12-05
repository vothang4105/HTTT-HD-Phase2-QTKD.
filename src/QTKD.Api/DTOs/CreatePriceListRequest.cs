namespace QTKD.Api.DTOs;

public class CreatePriceListRequest
{
    public string Name { get; set; } = string.Empty;
    public DateTime? EffectiveDate { get; set; }
    public string? Status { get; set; }
}
