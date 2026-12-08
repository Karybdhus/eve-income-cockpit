namespace EveIncomeCockpit.Core.Buyback;

/// <summary>
/// A corporation's buyback rule: the most it pays as a share of the Jita buy value, and optionally which item groups it
/// takes. An empty allow list allows every group that is not blocked. The tolerance only applies when the items are
/// valued at today's Jita prices, because those moved since the contract was made.
/// </summary>
public sealed record BuybackRules(decimal MaxShare, IReadOnlySet<int> AllowedGroups, IReadOnlySet<int> BlockedGroups)
{
    public static BuybackRules Default { get; } = new(0.90m, new HashSet<int>(), new HashSet<int>());

    public decimal Tolerance { get; init; } = 0.02m;

    /// <summary>A share is above 0 and at most 100 %, with at most four decimals (two in percent).</summary>
    public static bool IsValidShare(decimal share)
    {
        return share > 0m && share <= 1m && decimal.Round(share, 4) == share;
    }

    /// <summary>A tolerance is between 0 and 20 %, with at most four decimals (two in percent).</summary>
    public static bool IsValidTolerance(decimal tolerance)
    {
        return tolerance >= 0m && tolerance <= 0.2m && decimal.Round(tolerance, 4) == tolerance;
    }

    public bool Takes(int groupId)
    {
        return !BlockedGroups.Contains(groupId) && (AllowedGroups.Count == 0 || AllowedGroups.Contains(groupId));
    }
}
