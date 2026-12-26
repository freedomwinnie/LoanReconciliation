using System.ComponentModel.DataAnnotations;

namespace LoanReconciliation.Api.Dtos;

public class LoginRequest
{
    [Required]
    [MaxLength(50)]
    public required string Username { get; set; }
    [Required]
    public required string Password { get; set; }

}