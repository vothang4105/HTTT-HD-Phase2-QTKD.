namespace QTKD.Api.Models;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Active"; // "Active", "Inactive"
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property: Một khách hàng có nhiều hợp đồng
    public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}
