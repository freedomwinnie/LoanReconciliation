using System.ComponentModel.DataAnnotations;

namespace LoanReconciliation.Api.Dtos;

public class PostNoteRequest
{
    [Required]
    [StringLength(1000)]
    public required string Note { get; set; }
}