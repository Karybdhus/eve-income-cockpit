namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// One item type across all of the user's characters: the measured account totals and the proven flows across the
/// account's border. Drop detection and the measured planetary output both read it.
/// </summary>
public sealed record AccountLevel(int TypeId, IReadOnlyList<QuantityPoint> Points, IReadOnlyList<QuantityFlow> Flows);
