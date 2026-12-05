namespace QTKD.Api.DTOs;

public class UpdateCustomerRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Status { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
}
