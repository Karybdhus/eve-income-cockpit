using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// The single sales of the trading page, newest first.
/// </summary>
public sealed class TradeSalesTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<TradeSaleRowViewModel>("trading.sales", layout);
