namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// One blueprint of the character's library. ESI marks an original with quantity -1 and runs -1, a copy with
/// quantity -2 and its remaining runs; a positive quantity is a stack of unpacked originals.
/// </summary>
public sealed record OwnedBlueprint(
    long ItemId,
    int TypeId,
    long LocationId,
    string LocationFlag,
    int Quantity,
    int MaterialEfficiency,
    int TimeEfficiency,
    int Runs)
{
    public bool IsCopy => Quantity == -2;

    /// <summary>Remaining runs of a copy; null for originals, which run without limit.</summary>
    public int? RemainingRuns => IsCopy ? Runs : null;
}
