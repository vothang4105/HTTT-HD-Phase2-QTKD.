namespace QTKD.Api.DTOs;

public class SubmitContractResponse
{
    public int ContractId { get; set; }
    public string ContractNo { get; set; } = string.Empty;
    public string PreviousStatus { get; set; } = string.Empty;
    public string CurrentStatus { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public ContractResponse Contract { get; set; } = null!;
}
