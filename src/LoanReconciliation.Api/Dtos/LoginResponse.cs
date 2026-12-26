using LoanReconciliation.Core;

namespace LoanReconciliation.Api.Dtos;

public class LoginResponse
{
    public string? Token { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public string? Username { get; set; }
    public Role Role { get; set; }

}
