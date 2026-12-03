using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// Validates the skill, standing, station and corporation responses the fee basis is read from.
/// </summary>
public static class EsiFeeBasisJson
{
    private static readonly HashSet<string> NpcStandingTypes = ["npc_corp", "faction"];

    /// <summary>Active level per skill id; skills the character has not trained are missing (level 0).</summary>
    public static IReadOnlyDictionary<int, int> ParseSkillLevels(string body)
    {
        var dto = Parse<SkillsDto>(body, "skills");

        if (dto.Skills is null || dto.Skills.Any(skill => skill is null || skill.SkillId <= 0 || skill.ActiveSkillLevel is < 0 or > 5))
        {
            throw new SyncImportException("ESI skills without valid skill ids or levels.");
        }

        return dto.Skills.GroupBy(skill => skill!.SkillId).ToDictionary(group => group.Key, group => group.Max(skill => skill!.ActiveSkillLevel));
    }

    /// <summary>Raw standings towards NPC corporations and factions; agent standings do not affect fees.</summary>
    public static IReadOnlyDictionary<long, decimal> ParseNpcStandings(string body)
    {
        var standings = EsiAssetJson.ParseList<StandingDto>(body, "standings");

        if (standings.Exists(standing => standing.FromId <= 0 || string.IsNullOrEmpty(standing.FromType) || standing.Standing is < -10m or > 10m))
        {
            throw new SyncImportException("ESI standing without source or with an impossible value.");
        }

        return standings
            .Where(standing => NpcStandingTypes.Contains(standing.FromType!))
            .GroupBy(standing => standing.FromId)
            .ToDictionary(group => group.Key, group => group.First().Standing);
    }

    public static long ParseStationOwner(string body)
    {
        var dto = Parse<StationDto>(body, "station");

        return dto.Owner is > 0 ? dto.Owner.Value : throw new SyncImportException("Station without owner.");
    }

    public static long? ParseCorporationFaction(string body)
    {
        var dto = Parse<CorporationDto>(body, "corporation");

        return dto.FactionId is > 0 ? dto.FactionId : null;
    }

    private static T Parse<T>(string body, string what)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body, EsiAssetJson.Options) ?? throw new SyncImportException($"ESI {what} is empty.");
        }
        catch (JsonException error)
        {
            throw new SyncImportException($"ESI {what} is not valid data.", error);
        }
    }

    private sealed record SkillsDto(IReadOnlyList<SkillDto?>? Skills);

    private sealed record SkillDto(int SkillId, int ActiveSkillLevel);

    private sealed record StandingDto(long FromId, string? FromType, decimal Standing);

    private sealed record StationDto(long? Owner);

    private sealed record CorporationDto(long? FactionId);
}
