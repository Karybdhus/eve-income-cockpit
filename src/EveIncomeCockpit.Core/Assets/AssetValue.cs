namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The valued assets of one scan. <see cref="Total"/> covers priced stacks only; unpriced stacks and
/// blueprints are counted so the total is never mistaken for complete. Blueprints are never part of the wealth:
/// originals carry their NPC value in the blueprint library only (user, 2026-12-10). <see cref="FallbackTotal"/>
/// is the part of the total priced with CCP averages, included once, not added on top.
/// </summary>
public sealed record AssetValue(
    decimal Total,
    decimal FallbackTotal,
    IReadOnlyDictionary<WealthCategory, decimal> ByCategory,
    int PricedStacks,
    int UnpricedStacks,
    int Blueprints)
{
    public bool IsFullyPriced => UnpricedStacks == 0 && Blueprints == 0;
}
