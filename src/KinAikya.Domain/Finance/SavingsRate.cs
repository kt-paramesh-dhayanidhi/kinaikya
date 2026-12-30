namespace KinAikya.Domain.Finance;

/// <summary>
/// The family savings rate: (income - expense) / income, held in basis points (1% = 100) so no floating point is involved (NFR-12).
/// Callers pass totals in paise with internal transfers between family accounts already excluded (BR-07, BR-13).
/// The target is the accepted 20% rule of thumb (<c>indian-finance-domain</c> skill); the owner confirms it.
/// </summary>
public static class SavingsRate
{
    /// <summary>20% as basis points.</summary>
    public const int TargetBasisPoints = 2_000;

    /// <summary>
    /// Savings rate in basis points, truncated toward zero. No income gives 0 (not an exception).
    /// Spending more than the income gives a negative rate.
    /// </summary>
    public static long BasisPoints(long incomePaise, long expensePaise)
    {
        Validate(incomePaise, expensePaise);
        if (incomePaise == 0)
            return 0;

        return (long)(((Int128)(incomePaise - expensePaise) * 10_000) / incomePaise);
    }

    /// <summary>
    /// True when the rate is at least the target. The comparison is exact (no rounding), so exactly 20% passes
    /// and one paise less saved fails. No income never meets the target.
    /// </summary>
    public static bool MeetsTarget(long incomePaise, long expensePaise)
    {
        Validate(incomePaise, expensePaise);
        if (incomePaise == 0)
            return false;

        return (Int128)(incomePaise - expensePaise) * 10_000 >= (Int128)TargetBasisPoints * incomePaise;
    }

    private static void Validate(long incomePaise, long expensePaise)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(incomePaise);
        ArgumentOutOfRangeException.ThrowIfNegative(expensePaise);
    }
}
