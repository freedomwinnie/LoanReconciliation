namespace LoanReconciliation.Core;

public class AuditRecord
{
    public int Id { get; set; }
    public int ExceptionId { get; set; }
    public AuditAction Action { get; set; }
    public string Note { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public string? Actor { get; set; }
}