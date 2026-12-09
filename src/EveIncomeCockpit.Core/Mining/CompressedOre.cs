using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Mining;

/// <summary>
/// Pairs each mined ore, ice, moon ore and gas type with its compressed form. CCP's mining ledger reports the raw
/// type, but in null security ore is compressed before it moves, so its value is the compressed price. Compression
/// keeps the quantity (1 raw unit gives 1 compressed unit, only the volume shrinks); the pair is found by CCP's
/// naming "Compressed &lt;name&gt;".
/// </summary>
public static class CompressedOre
{
    private const string Prefix = "Compressed ";
    private const int GroupHarvestableCloud = 711;

    public static IReadOnlyDictionary<int, int> Pairs(IEnumerable<ItemType> types)
    {
        ArgumentNullException.ThrowIfNull(types);

        var all = types.ToList();
        var compressedByName = all
            .Where(type => type.NameEnglish.StartsWith(Prefix, StringComparison.Ordinal))
            .GroupBy(type => type.NameEnglish[Prefix.Length..], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().TypeId, StringComparer.Ordinal);

        return all
            .Where(type => type.CategoryId == EveIds.CategoryAsteroid || type.GroupId == GroupHarvestableCloud)
            .Where(type => compressedByName.ContainsKey(type.NameEnglish))
            .ToDictionary(type => type.TypeId, type => compressedByName[type.NameEnglish]);
    }
}
