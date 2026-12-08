using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Buyback;

/// <summary>The buyback contracts, one page at a time.</summary>
public sealed partial class BuybackTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<BuybackRowViewModel>("buyback-v2", layout)
{
    [ObservableProperty]
    private BuybackRowViewModel? _selectedRow;
}
