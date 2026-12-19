using System.Globalization;

using EveIncomeCockpit.App.Income;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Mining;

namespace EveIncomeCockpit.App.Mining;

/// <summary>
/// Loads the mining page of a period: what CCP's mining ledger says was mined, valued as an estimate at today's price of
/// its compressed form (ore is compressed before it moves; the raw price stands in where the compressed one is
/// missing), with the raw value beside it, and the mining income the sales of the period proved. <c>ledgerRead</c> tells
/// whether a ledger was ever read, also an empty one; without it only stored entries tell.
/// </summary>
public sealed class MiningReport(MiningLedgerStore ledger, CharacterStore characters, AssetModuleStores stores, IncomeReport income, TimeProvider clock, StaticUniverse? universe = null, Func<bool>? ledgerRead = null)
{
    public TimeProvider Clock => clock;

    /// <summary>The journal's range, widened by the mining ledger, which often reaches further back.</summary>
    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        var journal = income.StoredRange();
        var entries = ledger.All();

        if (entries.Count == 0)
        {
            return journal;
        }

        var oldest = entries.Min(entry => entry.DayStart);
        var newest = entries.Max(entry => entry.DayStart);

        return journal is { } range
            ? (range.Oldest < oldest ? range.Oldest : oldest, range.Newest > newest ? range.Newest : newest)
            : (oldest, newest);
    }

    public MiningReportResult Load(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var entries = ledger.All();
        var prices = stores.Prices.Book();
        var compressed = CompressedOre.Pairs((universe ?? StaticUniverse.None).AllTypes);
        decimal? RawPrice(int typeId) => prices.Find(typeId)?.Price;
        decimal? CompressedPrice(int typeId) => (compressed.TryGetValue(typeId, out var form) ? RawPrice(form) : null) ?? RawPrice(typeId);
        var summary = MiningSummary.Of(entries, period, CompressedPrice);
        var types = stores.Types.All();
        var names = characters.List().ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);
        var systems = stores.Locations.All();
        var proven = income.Load(period).Summary;

        return new MiningReportResult(
            summary,
            summary.ByType.Select(amount => new MinedRow(TypeName(types, (int)amount.Key), amount.Units, amount.Value)).ToList(),
            summary.ByCharacter.Select(amount => new MinedRow(names.GetValueOrDefault(amount.Key, amount.Key.ToString(CultureInfo.InvariantCulture)), amount.Units, amount.Value)).ToList(),
            Systems(entries, period, systems),
            proven.Known.TryGetValue(IncomeCategory.Mining, out var sold) ? sold : null)
        {
            // An empty ledger is a read ledger: nothing mined is 0, not unknown (user, 2026-12-13).
            HasLedger = entries.Count > 0 || ledgerRead?.Invoke() == true,
            RawEstimatedValue = MiningSummary.Of(entries, period, RawPrice).EstimatedValue,
            Course = entries.Count > 0 ? MiningCourse.Of(summary.Days, entries.Min(entry => entry.Date), period, clock.GetUtcNow()) : null,
        };
    }

    private static string TypeName(IReadOnlyDictionary<int, Core.Assets.ItemType> types, int typeId)
    {
        return types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
    }

    private static List<MinedRow> Systems(IReadOnlyList<MiningEntry> entries, ReportingPeriod period, IReadOnlyDictionary<long, string> names)
    {
        return entries
            .Where(entry => period.Contains(entry.DayStart))
            .GroupBy(entry => entry.SolarSystemId)
            .Select(group => new MinedRow(names.GetValueOrDefault(group.Key, group.Key.ToString(CultureInfo.InvariantCulture)), group.Sum(entry => entry.Quantity), null))
            .OrderByDescending(row => row.Units)
            .ToList();
    }
}
