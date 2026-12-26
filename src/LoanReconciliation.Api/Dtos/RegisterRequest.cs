using System.ComponentModel.DataAnnotations;


namespace LoanReconciliation.Api.Dtos;

public class RegisterRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public required string Username { get; set; }
    [Required]
    [MinLength(8)]
    public required string Password { get; set; }

}