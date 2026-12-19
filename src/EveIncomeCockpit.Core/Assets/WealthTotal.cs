namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Wealth over several characters, each with its latest snapshot. The secured total is unknown if any
/// character's is; <see cref="KnownSecured"/> then shows the measured part, labelled as partial.
/// Unpriced stacks and blueprints are counted apart: blueprints never have a market price.
/// </summary>
public sealed record WealthTotal(
    decimal? Secured,
    decimal KnownSecured,
    decimal? Pending,
    IReadOnlyDictionary<WealthCategory, decimal> Slices,
    IReadOnlyDictionary<string, IReadOnlyList<WealthPart>> MissingParts,
    int UnpricedStacks,
    int Blueprints)
{
    /// <summary>The characters with at least one unmeasured part, in snapshot order.</summary>
    public IReadOnlyList<string> IncompleteCharacters => MissingParts.Keys.ToList();

    public static WealthTotal Combine(IReadOnlyCollection<WealthSnapshot> snapshots)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        var slices = new Dictionary<WealthCategory, decimal>();

        foreach (var (category, value) in snapshots.SelectMany(snapshot => snapshot.Slices()))
        {
            slices[category] = slices.GetValueOrDefault(category) + value;
        }

        var incomplete = snapshots.Where(snapshot => snapshot.MissingParts.Count > 0)
            .ToDictionary(snapshot => snapshot.CharacterId, snapshot => snapshot.MissingParts);
        var allSecured = snapshots.Count > 0 && snapshots.All(snapshot => snapshot.Secured is not null);
        var allPending = snapshots.Count > 0 && snapshots.All(snapshot => snapshot.SellPending is not null);

        return new WealthTotal(
            allSecured ? snapshots.Sum(snapshot => snapshot.Secured!.Value) : null,
            slices.Values.Sum(),
            allPending ? snapshots.Sum(snapshot => snapshot.SellPending!.Value) : null,
            slices,
            incomplete,
            snapshots.Sum(snapshot => snapshot.Assets?.UnpricedStacks ?? 0),
            snapshots.Sum(snapshot => snapshot.Assets?.Blueprints ?? 0));
    }
}
