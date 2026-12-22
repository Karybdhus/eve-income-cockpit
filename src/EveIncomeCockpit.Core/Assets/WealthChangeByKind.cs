namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// How each kind of wealth changed in a period, sell orders at their asking price included, so the parts add up to the
/// change of the wealth history. Every character is compared with its own baseline, as in <see cref="WealthChange"/>.
/// </summary>
public sealed record WealthChangeByKind(IReadOnlyDictionary<WealthCategory, decimal> Kinds, decimal SellOrders)
{
    public decimal Total => Kinds.Values.Sum() + SellOrders;

    /// <summary>Null as soon as one part of a character was not measured at either end: a partial change would mislead.</summary>
    public static WealthChangeByKind? Of(
        IReadOnlyCollection<WealthSnapshot> atStart,
        IReadOnlyCollection<WealthSnapshot> inside,
        IReadOnlyCollection<WealthSnapshot> atEnd)
    {
        ArgumentNullException.ThrowIfNull(atStart);
        ArgumentNullException.ThrowIfNull(inside);
        ArgumentNullException.ThrowIfNull(atEnd);

        if (atEnd.Count == 0)
        {
            return null;
        }

        var baselines = WealthBaseline.Of(atStart, inside);
        var kinds = new Dictionary<WealthCategory, decimal>();
        var sellOrders = 0m;

        foreach (var end in atEnd)
        {
            if (!baselines.TryGetValue(end.CharacterId, out var start) || start.MissingParts.Count > 0 || end.MissingParts.Count > 0)
            {
                return null;
            }

            Add(kinds, end, 1);
            Add(kinds, start, -1);
            sellOrders += end.SellPending!.Value - start.SellPending!.Value;
        }

        return new WealthChangeByKind(kinds, sellOrders);
    }

    private static void Add(Dictionary<WealthCategory, decimal> kinds, WealthSnapshot snapshot, int sign)
    {
        foreach (var (kind, value) in snapshot.Slices())
        {
            kinds[kind] = kinds.GetValueOrDefault(kind) + (sign * value);
        }
    }
}
