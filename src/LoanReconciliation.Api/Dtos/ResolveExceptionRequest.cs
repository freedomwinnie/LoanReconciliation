using System.ComponentModel.DataAnnotations;

namespace LoanReconciliation.Api.Dtos;

public class ResolveExceptionRequest
{
    [Required]
    [StringLength(1000)]
    public required string Note { get; set; }

    [Required]
    public required int Version { get; set; }
}