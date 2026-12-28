namespace LoanReconciliation.Core;

public class ReconciliationException
{
    public int Id { get; set; }
    public int LoanId { get; set; }
    public long CalculatedBalanceCents { get; set; }
    public long ReportedBalanceCents { get; set; }
    public ExceptionStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public string? ResolutionNote { get; set; }
    public long DifferenceCents =>
    ReconciliationCalculator.CalculateDifferenceCents(CalculatedBalanceCents, ReportedBalanceCents);
    // New fileds - ReOpenedAtUtc, ReOpenedNote
    public string? ReopenedNote { get; set; }
    public DateTime? ReopenedAtUtc { get; set; }
    public int Version { get; set; }
}