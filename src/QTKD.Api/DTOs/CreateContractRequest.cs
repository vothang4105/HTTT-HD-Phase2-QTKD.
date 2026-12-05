namespace QTKD.Api.DTOs;

public class CreateContractRequest
{
    public string ContractNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal TotalValue { get; set; } = 0;
    public string? Description { get; set; }
    public string? Status { get; set; }
}
