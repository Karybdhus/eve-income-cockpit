using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>
/// The sales table of the trading page.
/// </summary>
public sealed class TradeTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<TradeItemRowViewModel>("trading.items", layout);
