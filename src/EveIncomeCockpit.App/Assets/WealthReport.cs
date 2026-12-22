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

    /// <summary>Today's wealth of all characters, what they offer for sale and the change in the period, without the asset list (for the overview).</summary>
    public WealthSummary Summary(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var until = period.To < clock.GetUtcNow() ? period.To : clock.GetUtcNow();
        var current = WealthTotal.Combine(stores.Wealth.LatestPerCharacter(clock.GetUtcNow()));
        var change = WealthChange.Of(
            stores.Wealth.LatestPerCharacter(period.From), stores.Wealth.Between(period.From, until), stores.Wealth.LatestPerCharacter(until));

        return new WealthSummary(current, PendingOf(current, characters.List(), isCurrent: true), change);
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

        var current = WealthTotal.Combine(atEnd);

        return new WealthReportResult(
            from,
            until,
            WealthChange.Of(atStart, inside, atEnd),
            WealthChangeByKind.Of(atStart, inside, atEnd),
            current,
            PendingOf(current, chosen, isCurrent: period.To >= clock.GetUtcNow()),
            resolution,
            WealthHistory.BuildWithStart(atStart, inside, resolution, clock.LocalTimeZone),
            AssetRows(chosen, threshold));
    }

    // Pending is the latest known state of open contracts, not a history: it belongs to today, not to the period end.
    private List<ContractView>? OpenContracts(IReadOnlyList<CharacterRecord> chosen)
    {
        if (!chosen.Any(character => contracts.HasRead(character.CharacterId)))
        {
            return null;
        }

        var own = characters.List().Select(character => character.EveId).ToHashSet();
        var issuers = chosen.Select(character => character.EveId).ToHashSet();
        var now = clock.GetUtcNow();

        return contracts.Load(own).Views
            .Where(view => issuers.Contains(view.Contract.IssuerId) && ContractPending.IsPending(view, own, now))
            .ToList();
    }

    // The orders and prices are today's, so a past period end gets no market value.
    private PendingWealth PendingOf(WealthTotal total, IReadOnlyList<CharacterRecord> chosen, bool isCurrent)
    {
        var open = OpenContracts(chosen);

        return new PendingWealth(total.Pending, open?.Sum(view => view.Contract.Price!.Value))
        {
            MarketValue = isCurrent ? OfferedMarketValue(chosen, open ?? []) : null,
        };
    }

    private decimal? OfferedMarketValue(IReadOnlyList<CharacterRecord> chosen, List<ContractView> open)
    {
        // A contract whose items were not read yet has no known goods.
        if (open.Exists(view => view.Items is null))
        {
            return null;
        }

        var listed = chosen
            .SelectMany(character => stores.Orders.Current(character.CharacterId)?.Orders ?? [])
            .Where(order => !order.IsBuyOrder)
            .Select(order => (order.TypeId, order.VolumeRemain));
        var contracted = open.SelectMany(view => view.Items!).Where(item => item.IsIncluded).Select(item => (item.TypeId, item.Quantity));

        return OfferedGoods.MarketValue(listed.Concat(contracted), stores.Prices.Book(), stores.Types.All().GetValueOrDefault);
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
