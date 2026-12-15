using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.Incursions;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Incursions;

namespace EveIncomeCockpit.App.ViewModels.Incursions;

/// <summary>
/// The incursion page: net payouts, sites paid, CONCORD LP received and ISK per hour; payouts and LP by day; every
/// payout of the period.
/// </summary>
public sealed partial class IncursionPageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private readonly IncursionReport _report;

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
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Payouts = new IncursionPayoutsTableViewModel(layout);
        Period = new PeriodSelectorViewModel(report.Clock, report.StoredRange());
        Period.Changed += (_, _) => Load();
        Load();
    }

    public PeriodSelectorViewModel Period { get; }

    public IncursionPayoutsTableViewModel Payouts { get; }

    public bool HasLoyaltyInPeriod => LoyaltyColumns.Count > 0;

    public bool ShowNoLoyaltyInPeriod => HasLoyalty && !HasLoyaltyInPeriod;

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

    private void Apply(IncursionReportResult result)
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

    // Without any payout nothing was earned (0); payouts without a session of two sites or more leave the rate unknown.
    private static string PerHourText(IncursionReportResult result, decimal? perHour)
    {
        if (perHour is { } rate)
        {
            return UiText.Isk(rate);
        }

        return result.Payouts.Count == 0 ? UiText.Isk(0m) : UiText.Unknown;
    }

    // Payouts come from the synced wallet: a period without them earned 0. LP stay unknown until a balance was read.
    private static List<KpiTileViewModel> TilesOf(IncursionReportResult result)
    {
        var rated = result.Sessions.Count(session => session.HasRate);
        var perHour = IncursionSession.PerHourOf(result.Sessions);

        return
        [
            new(UiText.IncursionNet, UiText.Isk(result.Net), UiText.IncursionNetNote, UiText.IncursionNetDetail(result.Gross, result.Tax)),
            new(UiText.IncursionSites, UiText.Quantity(result.Sites), UiText.IncursionSitesNote, UiText.IncursionSessionsDetail(result.Sessions.Count)),
            new(UiText.IncursionLoyalty, result.LoyaltyReceived is { } points ? UiText.Quantity(points) + " LP" : UiText.Unknown, UiText.IncursionLoyaltyNote,
                result.LoyaltyBalance is { } balance ? UiText.LoyaltyBalanceDetail(balance) : ""),
            new(UiText.IncursionPerHour, PerHourText(result, perHour), UiText.IncursionPerHourNote,
                result.Sessions.Count > 0 ? UiText.IncursionRatedDetail(rated, result.Sessions.Count) : ""),
        ];
    }
}
