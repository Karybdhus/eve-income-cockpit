using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Incursions;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Income;

namespace EveIncomeCockpit.App.ViewModels.Incursions;

/// <summary>
/// The incursion page: net payouts, sites paid and CONCORD LP received; payouts and LP by day; every
/// payout of the period.
/// </summary>
public sealed partial class IncursionPageViewModel : PeriodReportPageViewModel<IncursionReportResult>
{
    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<ChartColumn> _payoutColumns = [];

    [ObservableProperty]
    private IReadOnlyList<ChartColumn> _loyaltyColumns = [];

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private bool _hasLoyalty;

    public IncursionPageViewModel(IncursionReport report, ColumnLayoutStore layout)
        : base(report)
    {
        ArgumentNullException.ThrowIfNull(report);

        Payouts = new IncursionPayoutsTableViewModel(layout);
        Load();
    }

    public IncursionPayoutsTableViewModel Payouts { get; }

    public bool HasLoyaltyInPeriod => LoyaltyColumns.Count > 0;

    public bool ShowNoLoyaltyInPeriod => HasLoyalty && !HasLoyaltyInPeriod;

    protected override void Apply(IncursionReportResult result)
    {
        HasData = result.Payouts.Count > 0;
        HasLoyalty = result.LoyaltyReceived is not null;
        Tiles = TilesOf(result);
        PayoutColumns = Columns(result.PayoutsByDay);
        LoyaltyColumns = Columns(result.LoyaltyByDay);
        Payouts.SetRows(result.Payouts.OrderByDescending(row => row.Payout.At).Select(row => new IncursionPayoutRowViewModel(row)).ToList());
        OnPropertyChanged(nameof(HasLoyaltyInPeriod));
        OnPropertyChanged(nameof(ShowNoLoyaltyInPeriod));
    }

    private static List<ChartColumn> Columns(IReadOnlyList<(DateOnly Day, decimal Value)> days)
    {
        return days.Select(day => new ChartColumn(day.Day.ToDateTime(TimeOnly.MinValue), day.Value)).ToList();
    }

    // Payouts come from the synced wallet: a period without them earned 0. LP are "not fetched" until a balance was read.
    private static List<KpiTileViewModel> TilesOf(IncursionReportResult result)
    {
        return
        [
            new(UiText.IncursionNet, UiText.Isk(result.Net), UiText.IncursionNetNote, UiText.IncursionNetDetail(result.Gross, result.Tax)),
            new(UiText.IncursionSites, UiText.Quantity(result.Sites), UiText.IncursionSitesNote),
            new(UiText.IncursionLoyalty, result.LoyaltyReceived is { } points ? UiText.Quantity(points) + " LP" : UiText.NotFetched, UiText.IncursionLoyaltyNote,
                result.LoyaltyBalance is { } balance ? UiText.LoyaltyBalanceDetail(balance) : "")
            {
                Hint = UiText.IncursionLoyaltyHint,
            },
        ];
    }
}
