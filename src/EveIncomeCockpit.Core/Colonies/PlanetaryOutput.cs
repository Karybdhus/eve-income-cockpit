using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// What the colonies actually delivered, measured in the assets (user, 2026-12-11): ESI shows neither customs offices
/// nor launchpads, but planetary goods that appear in the assets without a purchase, contract or opening stock were
/// picked up from the colonies, and goods that vanish without a sale or job went back to them (own goods fed to the
/// factories and bought inputs alike, so bought material is taken off by its receipt). Only measurements where every
/// character holding the type was read within one sync round count; others may show a move between characters twice.
/// </summary>
public static class PlanetaryOutput
{
    private static readonly TimeSpan SyncRound = TimeSpan.FromMinutes(10);

    public static PlanetaryOutputResult Of(IReadOnlyList<AccountLevel> levels, DateTimeOffset from, DateTimeOffset to)
    {
        ArgumentNullException.ThrowIfNull(levels);

        var movements = new List<PlanetaryMovement>();
        DateTimeOffset? firstSettled = null;
        DateTimeOffset? lastSettled = null;

        foreach (var level in levels)
        {
            var settled = Settled(level);

            if (settled.Count == 0)
            {
                continue;
            }

            firstSettled = Earliest(firstSettled, settled[0].At);
            lastSettled = Latest(lastSettled, settled[^1].At);

            if (Movement(level.TypeId, settled, from, to) is { } movement)
            {
                movements.Add(movement);
            }
        }

        return new PlanetaryOutputResult(movements, Observed(firstSettled, lastSettled, from, to));
    }

    // Each settled measurement with the account quantity corrected by every proven flow up to then.
    private static List<(DateTimeOffset At, long Level)> Settled(AccountLevel level)
    {
        return level.Points
            .Where(point => point.HoldersMeasuredSince is not { } oldest || oldest >= point.At - SyncRound)
            .OrderBy(point => point.At)
            .Select(point => (point.At, point.Quantity - level.Flows.Where(flow => flow.At <= point.At).Sum(flow => flow.Quantity)))
            .ToList();
    }

    private static PlanetaryMovement? Movement(int typeId, List<(DateTimeOffset At, long Level)> settled, DateTimeOffset from, DateTimeOffset to)
    {
        long pickedUp = 0;
        long returned = 0;

        for (var index = 1; index < settled.Count; index++)
        {
            if (settled[index].At <= from || settled[index].At > to)
            {
                continue;
            }

            var change = settled[index].Level - settled[index - 1].Level;
            pickedUp += Math.Max(0, change);
            returned += Math.Max(0, -change);
        }

        return pickedUp > 0 || returned > 0 ? new PlanetaryMovement(typeId, pickedUp, returned) : null;
    }

    // The part of the period that measurements cover; null when none falls inside it.
    private static TimeSpan? Observed(DateTimeOffset? first, DateTimeOffset? last, DateTimeOffset from, DateTimeOffset to)
    {
        if (first is null || last is null)
        {
            return null;
        }

        var start = first.Value > from ? first.Value : from;
        var end = last.Value < to ? last.Value : to;

        return end > start ? end - start : null;
    }

    private static DateTimeOffset Earliest(DateTimeOffset? current, DateTimeOffset candidate)
    {
        return current is { } value && value < candidate ? value : candidate;
    }

    private static DateTimeOffset Latest(DateTimeOffset? current, DateTimeOffset candidate)
    {
        return current is { } value && value > candidate ? value : candidate;
    }
}

/// <summary>Units of one planetary good picked up from the colonies and brought back to them in a period.</summary>
public sealed record PlanetaryMovement(int TypeId, long PickedUp, long Returned)
{
    public long Net => PickedUp - Returned;
}

/// <summary>The movements of a period and how much of it the measurements cover; null when none does.</summary>
public sealed record PlanetaryOutputResult(IReadOnlyList<PlanetaryMovement> Movements, TimeSpan? Observed)
{
    public static PlanetaryOutputResult None { get; } = new([], null);
}
