using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.App.ViewModels.Income;

namespace EveIncomeCockpit.App.ViewModels.Provenance;

/// <summary>
/// The stock page: today's stock by item and origin, the latest drops (detected without
/// confirmation, each can be marked as bought, a gift or from an own character), those marked as from an own character, and the best drop sales. It shows the current state, so it has no period; search and the origin filter narrow the table.
/// </summary>
public sealed partial class ProvenancePageViewModel : ViewModelBase, ILoadingPage, IRefreshOnShow
{
    public PageLoader Loader { get; } = new();

    private readonly ProvenanceReport _report;

    [ObservableProperty]
    private IReadOnlyList<KpiTileViewModel> _tiles = [];

    [ObservableProperty]
    private IReadOnlyList<DropRowViewModel> _rejectedDrops = [];

    [ObservableProperty]
    private IReadOnlyList<DropRowViewModel> _confirmedDrops = [];

    [ObservableProperty]
    private IReadOnlyList<DropSaleRowViewModel> _dropSales = [];

    public ProvenancePageViewModel(ProvenanceReport report, ColumnLayoutStore layout)
    {
        ArgumentNullException.ThrowIfNull(report);

        _report = report;
        Stock = new StockSectionViewModel(layout);
        Refresh();
    }

    public StockSectionViewModel Stock { get; }

    public void Refresh()
    {
        Loader.Run(() => _report.Load(), Apply);
    }

    private void Apply(ProvenanceReportResult result)
    {
        Tiles =
        [
            new(UiText.OpeningStockValue, UiText.Isk(result.OpeningValueToday), UiText.OpeningStockValueNote,
                UiText.OpeningDetail(result.OpeningValueAtStart, result.OpeningValueToday)),
            new(UiText.PurchaseLots, UiText.Isk(result.PurchaseCost), UiText.PurchaseLotsNote, UiText.PurchaseDetail(result.PurchaseValueToday)),
            new(UiText.ConfirmedDrops, UiText.Isk(result.ConfirmedDropValue), UiText.ConfirmedDropsNote),
            new(UiText.UnexplainedStock, UiText.Quantity(result.UnexplainedTypes), UiText.UnexplainedStockNote),
        ];
        RejectedDrops = result.RejectedDrops.Select(drop => new DropRowViewModel(drop, Decide, SetPrice)).ToList();
        ConfirmedDrops = result.ConfirmedDrops.Select(drop => new DropRowViewModel(drop, Decide, SetPrice)).ToList();
        DropSales = result.TopDropSales.Select(sale => new DropSaleRowViewModel(sale)).ToList();
        Stock.Show(result.Stock);
    }

    private void Decide(DropRow drop, bool confirmed)
    {
        _report.Decide(drop.Candidate, confirmed);
        Refresh();
    }

    private void SetPrice(DropRow drop, decimal totalPrice)
    {
        _report.SetPrice(drop.Candidate, totalPrice);
        Refresh();
    }
}
