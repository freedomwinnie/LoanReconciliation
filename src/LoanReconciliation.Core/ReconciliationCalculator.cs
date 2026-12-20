namespace LoanReconciliation.Core;

public static class ReconciliationCalculator
{
    public static long CalculateDifferenceCents(long calculatedBalanceCents, long reportedBalanceCents)
    {
        return reportedBalanceCents - calculatedBalanceCents;
    }

    public static bool ShouldCreateException(long differenceCents)
    {
        if (differenceCents != 0)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
}
