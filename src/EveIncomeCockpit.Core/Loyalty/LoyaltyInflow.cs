namespace EveIncomeCockpit.Core.Loyalty;

/// <summary>
/// Loyalty points received, read from balance snapshots: a higher balance than at the character's previous snapshot
/// counts as received at the later snapshot; a lower one was spent and counts nothing. The first snapshot of a
/// character is the starting point, nothing before it is reconstructed. Points earned and spent between two snapshots
/// cancel out, so the inflow is a lower bound.
/// </summary>
public static class LoyaltyInflow
{
    public const long Concord = 1000125;

    public static IReadOnlyList<LoyaltyReceipt> Of(IEnumerable<LoyaltySnapshot> snapshots, long corporationId)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        return snapshots
            .GroupBy(snapshot => snapshot.CharacterId)
            .SelectMany(character => ReceiptsOf(character.OrderBy(snapshot => snapshot.At).ToList(), corporationId))
            .OrderBy(receipt => receipt.At)
            .ToList();
    }

    /// <summary>The newest balance of every character, summed.</summary>
    public static long CurrentBalance(IEnumerable<LoyaltySnapshot> snapshots, long corporationId)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        return snapshots
            .GroupBy(snapshot => snapshot.CharacterId)
            .Sum(character => character.MaxBy(snapshot => snapshot.At)!.PointsOf(corporationId));
    }

    private static IEnumerable<LoyaltyReceipt> ReceiptsOf(List<LoyaltySnapshot> ordered, long corporationId)
    {
        for (var index = 1; index < ordered.Count; index++)
        {
            var increase = ordered[index].PointsOf(corporationId) - ordered[index - 1].PointsOf(corporationId);

            if (increase > 0)
            {
                yield return new LoyaltyReceipt(ordered[index].CharacterId, ordered[index].At, increase);
            }
        }
    }
}

/// <summary>Loyalty points one character received by the time of a snapshot.</summary>
public sealed record LoyaltyReceipt(long CharacterId, DateTimeOffset At, long Points);
