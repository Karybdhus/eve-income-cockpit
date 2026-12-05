using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Ratting;

/// <summary>
/// What the ratting page lifts out. Drops of storyline, faction, officer, deadspace or abyssal meta groups, and any
/// drop worth at least 50 million at Jita. Kills by the NPC's group name, which CCP keeps consistent across factions
/// ("... Commander Battleship", "... Officer", "Deadspace Overseer", "... Dreadnought").
/// </summary>
public static class RattingHighlights
{
    public const decimal DropValueThreshold = 50_000_000m;

    private static readonly HashSet<int> SpecialMetaGroups =
    [
        EveIds.MetaGroupStoryline,
        EveIds.MetaGroupFaction,
        EveIds.MetaGroupOfficer,
        EveIds.MetaGroupDeadspace,
        EveIds.MetaGroupAbyssal,
    ];

    private static readonly (string Word, NpcRank Rank)[] RankWords =
    [
        ("Officer", NpcRank.Officer),
        ("Overseer", NpcRank.Overseer),
        ("Commander", NpcRank.Commander),
        ("Dreadnought", NpcRank.Capital),
        ("Carrier", NpcRank.Capital),
        ("Titan", NpcRank.Capital),
    ];

    /// <param name="type">The dropped type; unknown types can only qualify by value.</param>
    /// <param name="value">Jita value of the whole drop; null when no price is known.</param>
    public static bool IsSpecialDrop(ItemType? type, decimal? value)
    {
        return value >= DropValueThreshold || type?.MetaGroupId is { } metaGroup && SpecialMetaGroups.Contains(metaGroup);
    }

    public static NpcRank? RankOf(string? groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName))
        {
            return null;
        }

        foreach (var (word, rank) in RankWords)
        {
            if (groupName.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                return rank;
            }
        }

        return null;
    }
}
