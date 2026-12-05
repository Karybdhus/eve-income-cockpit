namespace EveIncomeCockpit.Core.Ratting;

/// <summary>
/// Ratting income of a period: bounties and the tax taken from them, ESS payouts that reached an own wallet and
/// loot sold. A drop is not a sale: its value only counts once it was sold. Days without income stay empty.
/// </summary>
public sealed record RattingBalance(decimal Bounties, decimal BountyTax, decimal Ess, decimal LootSales, IReadOnlyList<RattingDay> Days)
{
    public decimal NetBounties => Bounties + BountyTax;

    public decimal Total => NetBounties + Ess + LootSales;

    public static RattingBalance Of(IReadOnlyCollection<RattingIncome> incomes, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(incomes);
        ArgumentNullException.ThrowIfNull(zone);

        var days = incomes
            .GroupBy(income => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(income.At, zone).Date))
            .OrderBy(group => group.Key)
            .Select(group => new RattingDay(
                group.Key,
                SumOf(group, RattingIncomeKind.Bounty) + SumOf(group, RattingIncomeKind.BountyTax),
                SumOf(group, RattingIncomeKind.Ess),
                SumOf(group, RattingIncomeKind.Loot)))
            .ToList();

        return new RattingBalance(
            SumOf(incomes, RattingIncomeKind.Bounty),
            SumOf(incomes, RattingIncomeKind.BountyTax),
            SumOf(incomes, RattingIncomeKind.Ess),
            SumOf(incomes, RattingIncomeKind.Loot),
            days);
    }

    private static decimal SumOf(IEnumerable<RattingIncome> incomes, RattingIncomeKind kind)
    {
        return incomes.Where(income => income.Kind == kind).Sum(income => income.Amount);
    }
}
