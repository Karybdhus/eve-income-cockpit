using EveIncomeCockpit.Core.Incursions;

namespace EveIncomeCockpit.App.Incursions;

/// <summary>
/// The incursion page of one period. <see cref="LoyaltyReceived"/> and <see cref="LoyaltyBalance"/> are null until a
/// loyalty point balance was read: then they are unknown, not 0.
/// </summary>
public sealed record IncursionReportResult(
    IReadOnlyList<IncursionPayoutRow> Payouts,
    IReadOnlyList<IncursionSession> Sessions,
    IReadOnlyList<(DateOnly Day, decimal Net)> PayoutsByDay,
    IReadOnlyList<(DateOnly Day, decimal Points)> LoyaltyByDay,
    long? LoyaltyReceived,
    long? LoyaltyBalance)
{
    public decimal Gross => Payouts.Sum(row => row.Payout.Gross ?? 0m);

    public decimal Tax => Payouts.Sum(row => row.Payout.Tax);

    public decimal Net => Payouts.Sum(row => row.Payout.Net);

    /// <summary>Paid sites: every payout of every character, a tax without its payout is none.</summary>
    public int Sites => Payouts.Count(row => row.Payout.Gross is not null);
}

/// <summary>One payout of the table with the name of the character paid.</summary>
public sealed record IncursionPayoutRow(IncursionPayout Payout, string Character);
