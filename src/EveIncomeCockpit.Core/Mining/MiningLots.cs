using System.Globalization;

using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.Core.Mining;

/// <summary>
/// Mined ore as lots: proven own production that cost nothing, so its sale price after fees is mining income.
/// A lot dates from the start of its day, because the ledger tells no time and a sale later that day may use it.
/// It belongs to the miner's pool, so a trader's bought ore is never mixed up with it.
/// </summary>
public static class MiningLots
{
    public static IReadOnlyList<Acquisition> Of(IEnumerable<MiningEntry> entries, LotPools pools)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(pools);

        return entries
            .Where(entry => entry.Quantity > 0)
            .Select(entry => new Acquisition(SourceId(entry), entry.TypeId, entry.Quantity, 0m, entry.DayStart, LotOrigin.Mining)
            {
                Pool = pools.Of(entry.CharacterId),
            })
            .ToList();
    }

    private static string SourceId(MiningEntry entry)
    {
        return string.Create(CultureInfo.InvariantCulture, $"mined:{entry.CharacterId}:{entry.Date:yyyy-MM-dd}:{entry.SolarSystemId}:{entry.TypeId}");
    }
}
