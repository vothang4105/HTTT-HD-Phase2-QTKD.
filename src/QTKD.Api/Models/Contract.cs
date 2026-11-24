namespace QTKD.Api.Models;

public class Contract
{
    public int Id { get; set; }
    public string ContractNo { get; set; } = string.Empty; // e.g. "HD-2026-018"
    public int CustomerId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Status { get; set; } = "Draft"; // "Draft", "PendingApproval", "Approved", "RevisionRequested"
    public decimal TotalValue { get; set; } = 0;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property: Hợp đồng thuộc về một khách hàng
    public Customer? Customer { get; set; }
}
