namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// The money that moved in a period. Income, expenses, unresolved receipts and neutral transfers always add up to the
/// balance of all payments. A group without a payment is missing here, never 0.
/// </summary>
public sealed record CashFlowSummary(IReadOnlyDictionary<CashFlowGroup, decimal> Groups)
{
    public decimal Income => TotalOf(CashFlowSide.Income);

    /// <summary>Negative, like the payments it sums.</summary>
    public decimal Expenses => TotalOf(CashFlowSide.Expense);

    public decimal Unresolved => TotalOf(CashFlowSide.Unresolved);

    public decimal Neutral => TotalOf(CashFlowSide.Neutral);

    public decimal Balance => Groups.Values.Sum();

    public static CashFlowSummary Of(IEnumerable<(CashFlowGroup Group, decimal Amount)> payments)
    {
        ArgumentNullException.ThrowIfNull(payments);

        return new CashFlowSummary(payments
            .GroupBy(payment => payment.Group)
            .ToDictionary(group => group.Key, group => group.Sum(payment => payment.Amount)));
    }

    public decimal TotalOf(CashFlowSide side)
    {
        return Groups.Where(pair => CashFlow.SideOf(pair.Key) == side).Sum(pair => pair.Value);
    }
}
