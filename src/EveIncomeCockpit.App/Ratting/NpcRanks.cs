using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Ratting;
using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.App.Ratting;

/// <summary>
/// How many special NPCs the bounties of a period paid for, by rank. Names do not matter to the user, only how many
/// faction spawns, officers, overseers and capitals died. A type not looked up yet has no rank until the next sync.
/// </summary>
internal sealed class NpcRanks(IReadOnlyDictionary<int, ItemType> types, IReadOnlyDictionary<int, string> groupNames)
{
    public IReadOnlyDictionary<NpcRank, int> CountByRank(IEnumerable<JournalEntry> bounties)
    {
        return bounties
            .SelectMany(entry => BountyKills.Parse(entry.Reason))
            .Select(kill => (Kill: kill, Rank: RankOf(kill.TypeId)))
            .Where(item => item.Rank is not null)
            .GroupBy(item => item.Rank!.Value)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Kill.Count));
    }

    private NpcRank? RankOf(int typeId)
    {
        return types.TryGetValue(typeId, out var type) ? RattingHighlights.RankOf(groupNames.GetValueOrDefault(type.GroupId)) : null;
    }
}
