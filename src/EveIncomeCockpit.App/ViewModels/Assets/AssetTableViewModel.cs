using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Assets;

/// <summary>
/// The asset table of the wealth page.
/// </summary>
public sealed class AssetTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<AssetRowViewModel>("assets.list", layout);
