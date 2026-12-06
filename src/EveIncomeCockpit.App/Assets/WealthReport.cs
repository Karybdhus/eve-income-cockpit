using System.Globalization;

using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Characters;

namespace EveIncomeCockpit.App.Assets;

/// <summary>
/// Loads what the wealth page shows for the chosen characters: the wealth at the end of the period, its
/// history inside the period and the current asset list. All chosen characters count as one whole.
/// </summary>
public sealed class WealthReport(AssetModuleStores stores, CharacterStore characters, ContractBook contracts, TimeProvider clock)
{
    public TimeProvider Clock => clock;

    public (DateTimeOffset Oldest, DateTimeOffset Newest)? StoredRange()
    {
        return stores.Wealth.Range();
    }

    /// <summary>All known characters by id, for the character checkboxes.</summary>
    public IReadOnlyDictionary<string, string> CharacterNames()
    {
        return characters.List().ToDictionary(character => character.CharacterId, character => character.Name);
    }

    /// <summary>Today's wealth of all characters and how it changed in the period, without the asset list (for the overview).</summary>
    public (WealthTotal Current, WealthChange Change) Summary(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var until = period.To < clock.GetUtcNow() ? period.To : clock.GetUtcNow();
        var atEnd = stores.Wealth.LatestPerCharacter(until);

        return (WealthTotal.Combine(stores.Wealth.LatestPerCharacter(clock.GetUtcNow())),
            WealthChange.Of(stores.Wealth.LatestPerCharacter(period.From), stores.Wealth.Between(period.From, until), atEnd));
    }

    public WealthReportResult Load(ReportingPeriod period, decimal threshold, IReadOnlySet<string> included)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(included);

        var until = period.To < clock.GetUtcNow() ? period.To : clock.GetUtcNow();
        var chosen = characters.List().Where(character => included.Contains(character.CharacterId)).ToList();

        var atStart = Only(stores.Wealth.LatestPerCharacter(period.From), included);
        var inside = Only(stores.Wealth.Between(period.From, until), included);
        var atEnd = Only(stores.Wealth.LatestPerCharacter(until), included);
        var from = VisibleStart(period.From, atStart, inside, until);
        var resolution = ResolutionFor(from, until);

        return new WealthReportResult(
            from,
            until,
            WealthChange.Of(atStart, inside, atEnd),
            WealthTotal.Combine(atEnd),
            resolution,
            WealthHistory.Build(atStart, inside, resolution, clock.LocalTimeZone),
            AssetRows(chosen, threshold))
        {
            ContractPending = OpenContractValue(chosen),
        };
    }

    // Pending is the latest known state of open contracts, not a history: it belongs to today, not to the period end.
    private decimal? OpenContractValue(List<CharacterRecord> chosen)
    {
        if (!chosen.Exists(character => contracts.HasRead(character.CharacterId)))
        {
            return null;
        }

        var own = characters.List().Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();
        var issuers = chosen.Select(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture)).ToHashSet();
        var open = contracts.Load(own).Views.Where(view => issuers.Contains(view.Contract.IssuerId));

        return ContractPending.Total(open, own, clock.GetUtcNow());
    }

    // Without any measurement before the period the history starts at the first one; otherwise "all time"
    // would span from the year 1 and a long period would show an empty stretch before the first sync.
    private static DateTimeOffset VisibleStart(
        DateTimeOffset periodStart, List<WealthSnapshot> atStart, List<WealthSnapshot> inside, DateTimeOffset until)
    {
        if (atStart.Count > 0)
        {
            return periodStart;
        }

        return inside.Count > 0 ? inside.Min(snapshot => snapshot.ObservedAt) : until;
    }

    // A single day is shown by the hour; anything longer by the day, so long periods stay readable.
    private static HistoryResolution ResolutionFor(DateTimeOffset from, DateTimeOffset until)
    {
        return until - from <= TimeSpan.FromHours(25) ? HistoryResolution.Hourly : HistoryResolution.Daily;
    }

    private static List<WealthSnapshot> Only(IEnumerable<WealthSnapshot> snapshots, IReadOnlySet<string> included)
    {
        return snapshots.Where(snapshot => included.Contains(snapshot.CharacterId)).ToList();
    }

    private List<AssetListRow> AssetRows(List<CharacterRecord> chosen, decimal threshold)
    {
        var builder = new AssetListBuilder(stores.Types.All(), stores.Locations.All(), stores.Prices.Book(), threshold);

        return chosen
            .SelectMany(character => builder.Rows(character.CharacterId, character.Name, stores.Assets.CurrentItems(character.CharacterId)))
            .OrderByDescending(row => row.Value ?? -1m)
            .ToList();
    }
}
