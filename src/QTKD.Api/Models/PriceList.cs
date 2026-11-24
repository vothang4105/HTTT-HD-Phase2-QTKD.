namespace QTKD.Api.Models;

public class PriceList
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public string Status { get; set; } = "Active"; // "Active", "Inactive"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property: Một bảng giá có nhiều mục đơn giá
    public ICollection<PriceItem> PriceItems { get; set; } = new List<PriceItem>();
}
