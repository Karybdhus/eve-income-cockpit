namespace EveIncomeCockpit.Core.Ratting;

/// <summary>One amount of ratting income: a bounty, the tax taken from it (negative), an ESS payout or a loot sale.</summary>
public sealed record RattingIncome(DateTimeOffset At, RattingIncomeKind Kind, decimal Amount)
{
    /// <summary>
    /// A journal entry as ratting income. A bounty pays the net after corporation tax and names the withheld tax
    /// in its tax field, so it becomes the gross bounty and the tax; the two add up to the wallet delta.
    /// </summary>
    public static IEnumerable<RattingIncome> FromJournal(DateTimeOffset at, RattingIncomeKind kind, decimal amount, decimal? withheldTax)
    {
        if (kind == RattingIncomeKind.Bounty && withheldTax is > 0m and var tax)
        {
            return [new RattingIncome(at, kind, amount + tax), new RattingIncome(at, RattingIncomeKind.BountyTax, -tax)];
        }

        return [new RattingIncome(at, kind, amount)];
    }
}
