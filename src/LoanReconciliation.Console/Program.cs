using LoanReconciliation.Core;

long diff = ReconciliationCalculator.CalculateDifferenceCents(120000, 120100);
if (ReconciliationCalculator.ShouldCreateException(diff))
{
    Console.WriteLine("There is diff");
}
else
{
    Console.WriteLine("There is no diff");
}
