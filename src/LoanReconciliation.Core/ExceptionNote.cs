namespace LoanReconciliation.Core;

public class ExceptionNote
{
    public int Id { get; set; }
    public int ExceptionId { get; set; }
    public string Note { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}