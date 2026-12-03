using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Provenance;

/// <summary>
/// The table of today's stock by item on the origin page.
/// </summary>
public sealed class LotTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<StockRowViewModel>("provenance.stock", layout);
