namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// A quantity of one item type that left through a sale at one moment.
/// </summary>
public sealed record Disposal(string SaleId, int TypeId, long Quantity, DateTimeOffset At);
