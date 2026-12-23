using LoanReconciliation.Core;

public class CheckLoanResponse
{
    public bool Created { get; set; }
    public ReconciliationException? ReconciliationException { get; set; }
}