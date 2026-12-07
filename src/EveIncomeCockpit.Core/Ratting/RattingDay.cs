namespace EveIncomeCockpit.Core.Ratting;

/// <summary>Ratting income of one local day: bounties after tax, ESS payouts, loot sales and escalation sales.</summary>
public sealed record RattingDay(DateOnly Day, decimal Bounties, decimal Ess, decimal Loot)
{
    public decimal Escalations { get; init; }

    public decimal Total => Bounties + Ess + Loot + Escalations;
}
