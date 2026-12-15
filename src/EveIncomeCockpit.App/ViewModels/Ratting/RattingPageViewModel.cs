using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Ratting;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Income;
using EveIncomeCockpit.Core.Ratting;

namespace EveIncomeCockpit.App.ViewModels.Ratting;

/// <summary>
/// The ratting page: total, net bounties, ESS payouts and loot sales; the course by day; special drops and special kills counted by rank;
/// every ratting entry of the period.
/// </summary>
public sealed partial class RattingPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{

    public string CourseTitle => UiText.CourseBy(SlotSize);
    public PageLoader Loader { get; } = new();

    private const int HighlightCount = 10;

    private readonly RattingReport _report;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<RattingSlot> _slots = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CourseTitle))]
    private BucketSize _slotSize = BucketSize.Day;

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _drops = [];

    [ObservableProperty]
    private IReadOnlyList<HighlightRowViewModel> _kills = [];

    [ObservableProperty]
    private bool _hasData;

    public RattingPageViewModel(RattingReport report, ColumnLayoutStore layout)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Entries = new RattingEntriesTableViewModel(layout);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public RattingEntriesTableViewModel Entries { get; }

    public bool HasNoDrops => Drops.Count == 0;

    public bool HasNoKills => Kills.Count == 0;

    public void Refresh()
    {
        Period.UpdateStoredRange(_report.StoredRange());
        Load();
    }

    private void Load()
    {
        var period = Period.Current();
        Loader.Run(() => _report.Load(period), Apply);
    }

    private void Apply(RattingReportResult result)
    {
        HasData = result.Balance.Slots.Count > 0;
        Tiles = TilesOf(result);
        Slots = result.Balance.Slots;
        SlotSize = result.Balance.SlotSize;
        Drops = result.Drops.Take(HighlightCount)
            .Select(drop => new HighlightRowViewModel(UiText.Date(drop.FirstSeen), UiText.TradedItem(drop.Item, drop.Quantity), drop.Value is { } value ? UiText.ShortIsk(value) : UiText.NotFetched))
            .ToList();
        Kills = Enum.GetValues<NpcRank>()
            .Where(rank => result.KillsByRank.GetValueOrDefault(rank) > 0)
            .Select(rank => new HighlightRowViewModel("", UiText.NpcRankName(rank), UiText.Quantity(result.KillsByRank[rank])))
            .ToList();
        Entries.SetRows(result.Entries.Select(entry => new RattingEntryRowViewModel(entry)).ToList());
        OnPropertyChanged(nameof(HasNoDrops));
        OnPropertyChanged(nameof(HasNoKills));
    }

    // The figures come from the synced wallet: a period without ratting earned 0.
    private List<KpiTileViewModel> TilesOf(RattingReportResult result)
    {
        var balance = result.Balance;
        static string Amount(decimal value) => UiText.Isk(value);

        return
        [
            new(UiText.RattingTotal, Amount(balance.Total), UiText.RattingTotalNote, UiText.ConsumedGoodsDetail(balance.ConsumedGoods)),
            new(UiText.Bounties, Amount(balance.NetBounties), UiText.BountiesNote, HasData ? UiText.BountiesDetail(balance) : ""),
            new(UiText.EssPayouts, Amount(balance.Ess), UiText.EssPayoutsNote),
            new(UiText.LootSales, Amount(balance.LootSales), UiText.LootSalesNote, UiText.UnsoldDrops(result.UnsoldDropValue)),
            new(UiText.EscalationSales, Amount(balance.EscalationSales), UiText.EscalationSalesNote),
        ];
    }
}
