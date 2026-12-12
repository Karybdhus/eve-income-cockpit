namespace EveIncomeCockpit.Core.Ratting;

/// <summary>Ratting income of one chart column (an hour, day or week): bounties after tax, ESS payouts, loot and escalation sales.</summary>
public sealed record RattingSlot(DateTime Start, decimal Bounties, decimal Ess, decimal Loot)
{
    public decimal Escalations { get; init; }

    public decimal Total => Bounties + Ess + Loot + Escalations;
}
