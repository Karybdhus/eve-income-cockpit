namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// One character's item quantities per type at the last measurement before a moment and at the first one after it.
/// </summary>
public sealed record StockBracket(
    DateTimeOffset Before, IReadOnlyDictionary<int, long> BeforeQuantities, DateTimeOffset After, IReadOnlyDictionary<int, long> AfterQuantities)
{
    public long Change(int typeId)
    {
        return AfterQuantities.GetValueOrDefault(typeId) - BeforeQuantities.GetValueOrDefault(typeId);
    }
}
