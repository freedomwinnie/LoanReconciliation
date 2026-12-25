using LoanReconciliation.Core;

public class PostNoteResponse
{
    public bool Created { get; set; }
    public ExceptionNote? ExceptionNote { get; set; }
}