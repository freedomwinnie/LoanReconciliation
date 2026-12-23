using System.ComponentModel.DataAnnotations;

namespace LoanReconciliation.Api.Dtos;

public class CheckLoanRequest
{
    [Range(1, int.MaxValue)]
    public required int LoanId { get; set; }

    [Range(0, long.MaxValue)]
    public required long ReportedBalanceCents { get; set; }
}