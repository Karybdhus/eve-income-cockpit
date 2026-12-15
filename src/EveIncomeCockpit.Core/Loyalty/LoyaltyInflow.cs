namespace EveIncomeCockpit.Core.Loyalty;

/// <summary>
/// Loyalty points received and spent, read from balance snapshots and the detected store purchases. Between two
/// snapshots of a character: received = new balance − old balance + points spent on detected purchases in between.
/// A drop that no detected purchase explains is unassigned, never a loss (LP exchanges between corporations and
/// transfers are not in ESI). The first snapshot of a character is the starting point, nothing before it is
/// reconstructed.
/// </summary>
public static class LoyaltyInflow
{
    public const long Concord = 1000125;

    public static IReadOnlyList<LoyaltyReceipt> Of(IEnumerable<LoyaltySnapshot> snapshots, long corporationId, IReadOnlyList<StorePurchase>? purchases = null)
    {
        return Movements(snapshots, purchases ?? [])
            .Where(movement => movement.CorporationId == corporationId && movement.Received > 0)
            .Select(movement => new LoyaltyReceipt(movement.CharacterId, movement.At, movement.Received))
            .ToList();
    }

    /// <summary>Per character, corporation and snapshot interval with any change: received, spent and unassigned points.</summary>
    public static IReadOnlyList<LoyaltyMovement> Movements(IEnumerable<LoyaltySnapshot> snapshots, IReadOnlyList<StorePurchase> purchases)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        ArgumentNullException.ThrowIfNull(purchases);

        return snapshots
            .GroupBy(snapshot => snapshot.CharacterId)
            .SelectMany(character => MovementsOf(character.OrderBy(snapshot => snapshot.At).ToList(), purchases))
            .OrderBy(movement => movement.At)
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

    /// <summary>Points spent on detected purchases of one character and corporation after one moment up to another.</summary>
    public static long SpentBetween(IReadOnlyList<StorePurchase> purchases, long characterId, long corporationId, DateTimeOffset after, DateTimeOffset until)
    {
        ArgumentNullException.ThrowIfNull(purchases);

        return purchases
            .Where(purchase => purchase.CharacterId == characterId && purchase.CorporationId == corporationId && purchase.At > after && purchase.At <= until)
            .Sum(purchase => purchase.LpSpent);
    }

    private static IEnumerable<LoyaltyMovement> MovementsOf(List<LoyaltySnapshot> ordered, IReadOnlyList<StorePurchase> purchases)
    {
        for (var index = 1; index < ordered.Count; index++)
        {
            var before = ordered[index - 1];
            var after = ordered[index];

            foreach (var corporationId in before.PointsByCorporation.Keys.Union(after.PointsByCorporation.Keys).Order())
            {
                var spent = SpentBetween(purchases, after.CharacterId, corporationId, before.At, after.At);
                var net = after.PointsOf(corporationId) - before.PointsOf(corporationId) + spent;

                if (net != 0 || spent != 0)
                {
                    yield return new LoyaltyMovement(after.CharacterId, corporationId, after.At, Math.Max(net, 0), spent, Math.Max(-net, 0));
                }
            }
        }
    }
}

/// <summary>Loyalty points one character received by the time of a snapshot.</summary>
public sealed record LoyaltyReceipt(long CharacterId, DateTimeOffset At, long Points);

/// <summary>What happened to one character's points of one corporation since its previous snapshot.</summary>
public sealed record LoyaltyMovement(long CharacterId, long CorporationId, DateTimeOffset At, long Received, long Spent, long Unassigned);
