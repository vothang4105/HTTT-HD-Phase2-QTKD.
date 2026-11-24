namespace QTKD.Api.DTOs;

public class PriceListResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<PriceItemResponse> PriceItems { get; set; } = new();
}
