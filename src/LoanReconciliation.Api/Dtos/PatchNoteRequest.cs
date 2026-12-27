using System.ComponentModel.DataAnnotations;

namespace LoanReconciliation.Api.Dtos;

public class PatchNoteRequest
{
    [Required]
    [StringLength(1000)]
    public required string Note { get; set; }
}