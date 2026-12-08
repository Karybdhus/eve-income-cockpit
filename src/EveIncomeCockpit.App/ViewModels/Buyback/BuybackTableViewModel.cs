using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Buyback;

/// <summary>The buyback contracts, one page at a time.</summary>
public sealed class BuybackTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<BuybackRowViewModel>("buyback-v2", layout);
