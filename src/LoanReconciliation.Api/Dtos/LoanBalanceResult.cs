namespace LoanReconciliation.Api.Dtos;

public enum LoanBalanceStatus
{
    Found,
    NotFound,
    UpstreamError
}
public class LoanBalanceResult
{
    public LoanBalanceStatus Status { get; set; }
    public long? BalanceCents { get; set; }
    public string? ErrorMessage { get; set; }
}