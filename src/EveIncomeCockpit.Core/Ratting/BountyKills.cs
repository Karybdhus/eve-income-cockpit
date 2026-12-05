using System.Globalization;

namespace EveIncomeCockpit.Core.Ratting;

/// <summary>
/// The NPCs a bounty paid for. CCP writes them into the reason of the bounty entry as "type id: count" pairs,
/// separated by commas. Anything else in the reason is ignored; an unreadable reason means no known kills.
/// </summary>
public static class BountyKills
{
    public static IReadOnlyList<NpcKill> Parse(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return [];
        }

        var kills = new List<NpcKill>();

        foreach (var pair in reason.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = pair.Split(':', StringSplitOptions.TrimEntries);

            if (parts.Length == 2
                && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var typeId)
                && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var count)
                && count > 0)
            {
                kills.Add(new NpcKill(typeId, count));
            }
        }

        return kills;
    }
}
