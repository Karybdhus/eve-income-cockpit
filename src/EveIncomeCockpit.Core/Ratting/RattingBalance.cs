using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Ratting;

/// <summary>
/// Ratting income of a period: bounties and the tax taken from them, ESS payouts that reached an own wallet and
/// loot sold and escalations sold to other players, minus bought gate keys and filaments used up in sites. A drop is not a sale: its value only counts once it
/// was sold. Columns without income stay empty; the course shows income only, the used-up goods are in the total.
/// </summary>
public sealed record RattingBalance(decimal Bounties, decimal BountyTax, decimal Ess, decimal LootSales, IReadOnlyList<RattingSlot> Slots)
{
    public decimal NetBounties => Bounties + BountyTax;

    /// <summary>Purchase cost of gate keys and filaments used up in the period, negative.</summary>
    public decimal ConsumedGoods { get; init; }

    /// <summary>Escalations sold to other players, assigned by hand.</summary>
    public decimal EscalationSales { get; init; }

    public BucketSize SlotSize { get; init; } = BucketSize.Day;

    public decimal Total => NetBounties + Ess + LootSales + EscalationSales + ConsumedGoods;

    public static RattingBalance Of(IReadOnlyCollection<RattingIncome> incomes, TimeZoneInfo zone, BucketSize size = BucketSize.Day)
    {
        ArgumentNullException.ThrowIfNull(incomes);
        ArgumentNullException.ThrowIfNull(zone);

        var slots = incomes
            .Where(income => income.Kind != RattingIncomeKind.ConsumedGoods)
            .GroupBy(income => TimeBuckets.StartOf(income.At, size, zone))
            .OrderBy(group => group.Key)
            .Select(group => new RattingSlot(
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
            slots)
        {
            SlotSize = size,
            ConsumedGoods = SumOf(incomes, RattingIncomeKind.ConsumedGoods),
            EscalationSales = SumOf(incomes, RattingIncomeKind.EscalationSale),
        };
    }

    private static decimal SumOf(IEnumerable<RattingIncome> incomes, RattingIncomeKind kind)
    {
        return incomes.Where(income => income.Kind == kind).Sum(income => income.Amount);
    }
}
