using CommunityToolkit.Mvvm.ComponentModel;

using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Contracts;

/// <summary>
/// The contract table; the selected row opens the detail next to it.
/// </summary>
public sealed partial class ContractTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<ContractRowViewModel>("contracts.list", layout)
{
    [ObservableProperty]
    private ContractRowViewModel? _selectedRow;
}
