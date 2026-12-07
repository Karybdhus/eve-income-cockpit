namespace EveIncomeCockpit.Core.Ratting;

/// <summary>
/// Ratting income of a period: bounties and the tax taken from them, ESS payouts that reached an own wallet and
/// loot sold and escalations sold to other players, minus bought gate keys and filaments used up in sites. A drop is not a sale: its value only counts once it
/// was sold. Days without income stay empty; the course by day shows income only, the used-up goods are in the total.
/// </summary>
public sealed record RattingBalance(decimal Bounties, decimal BountyTax, decimal Ess, decimal LootSales, IReadOnlyList<RattingDay> Days)
{
    public decimal NetBounties => Bounties + BountyTax;

    /// <summary>Purchase cost of gate keys and filaments used up in the period, negative.</summary>
    public decimal ConsumedGoods { get; init; }

    /// <summary>Escalations sold to other players, assigned by hand.</summary>
    public decimal EscalationSales { get; init; }

    public decimal Total => NetBounties + Ess + LootSales + EscalationSales + ConsumedGoods;

    public static RattingBalance Of(IReadOnlyCollection<RattingIncome> incomes, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(incomes);
        ArgumentNullException.ThrowIfNull(zone);

        var days = incomes
            .Where(income => income.Kind != RattingIncomeKind.ConsumedGoods)
            .GroupBy(income => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(income.At, zone).Date))
            .OrderBy(group => group.Key)
            .Select(group => new RattingDay(
                group.Key,
                SumOf(group, RattingIncomeKind.Bounty) + SumOf(group, RattingIncomeKind.BountyTax),
                SumOf(group, RattingIncomeKind.Ess),
                SumOf(group, RattingIncomeKind.Loot))
            {
                Escalations = SumOf(group, RattingIncomeKind.EscalationSale),
            })
            .ToList();

        return new RattingBalance(
            SumOf(incomes, RattingIncomeKind.Bounty),
            SumOf(incomes, RattingIncomeKind.BountyTax),
            SumOf(incomes, RattingIncomeKind.Ess),
            SumOf(incomes, RattingIncomeKind.Loot),
            days)
        {
            ConsumedGoods = SumOf(incomes, RattingIncomeKind.ConsumedGoods),
            EscalationSales = SumOf(incomes, RattingIncomeKind.EscalationSale),
        };
    }

    private static decimal SumOf(IEnumerable<RattingIncome> incomes, RattingIncomeKind kind)
    {
        return incomes.Where(income => income.Kind == kind).Sum(income => income.Amount);
    }
}
