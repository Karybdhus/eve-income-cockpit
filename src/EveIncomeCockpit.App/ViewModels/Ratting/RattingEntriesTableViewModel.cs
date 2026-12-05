using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Ratting;

/// <summary>
/// The ratting entries of the period, newest first.
/// </summary>
public sealed class RattingEntriesTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<RattingEntryRowViewModel>("ratting.entries", layout);
