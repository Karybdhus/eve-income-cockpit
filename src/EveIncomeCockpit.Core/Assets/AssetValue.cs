namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// The valued assets of one scan. <see cref="Total"/> covers priced stacks only; unpriced stacks and
/// blueprint copies are counted so the total is never mistaken for complete. <see cref="FallbackTotal"/>
/// is the part of the total priced with CCP averages, included once, not added on top.
/// </summary>
public sealed record AssetValue(
    decimal Total,
    decimal FallbackTotal,
    IReadOnlyDictionary<WealthCategory, decimal> ByCategory,
    int PricedStacks,
    int UnpricedStacks,
    int BlueprintCopies)
{
    public bool IsFullyPriced => UnpricedStacks == 0 && BlueprintCopies == 0;
}
