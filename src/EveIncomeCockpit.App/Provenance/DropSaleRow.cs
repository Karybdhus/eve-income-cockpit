namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// A market sale of dropped units: when, what, how many, and what they earned before fees.
/// </summary>
public sealed record DropSaleRow(DateTimeOffset At, string ItemName, long Quantity, decimal Revenue);
