using System.ComponentModel.DataAnnotations;
using Microsoft.Net.Http.Headers;

namespace LoanReconciliation.Api.Dtos;

public class CheckLoanRequest
{
    [Range(1, int.MaxValue)]
    public required int LoanId { get; set; }

    [Range(0, long.MaxValue)]
    public required long ReportedBalanceCents { get; set; }
}