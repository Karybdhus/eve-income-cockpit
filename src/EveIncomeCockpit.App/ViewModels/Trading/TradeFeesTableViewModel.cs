using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// The single broker fees of the trading page, newest first.
/// </summary>
public sealed class TradeFeesTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<TradeFeeRowViewModel>("trading.fees", layout);
