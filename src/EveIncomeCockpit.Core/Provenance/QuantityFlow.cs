namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// A proven movement of one item type across the account's border: positive for purchases, negative for sales.
/// Moves between own characters are not flows; they cancel out in the account total.
/// </summary>
public sealed record QuantityFlow(DateTimeOffset At, long Quantity);
