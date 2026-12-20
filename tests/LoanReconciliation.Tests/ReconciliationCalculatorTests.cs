using LoanReconciliation.Core;

namespace LoanReconciliation.Tests;

public class ReconciliationCalculatorTests
{
    [Fact]
    public void CalculateDiffCents_ReportedHigher_ReturnPositiveDiff()
    {
        long diff = ReconciliationCalculator.CalculateDifferenceCents(1200, 1201);

        Assert.Equal(1, diff);
        Assert.True(ReconciliationCalculator.ShouldCreateException(diff));
    }

    [Fact]
    public void CalculateDiffCents_ReportedLower_ReturnNegativeDiff()
    {
        long diff = ReconciliationCalculator.CalculateDifferenceCents(1200, 1199);

        Assert.Equal(-1, diff);
        Assert.True(ReconciliationCalculator.ShouldCreateException(diff));
    }

    [Fact]
    public void CalculateDiffCents_ReturnZeroDiff()
    {
        long diff = ReconciliationCalculator.CalculateDifferenceCents(1200, 1200);

        Assert.Equal(0, diff);
        Assert.False(ReconciliationCalculator.ShouldCreateException(diff));
    }
}
