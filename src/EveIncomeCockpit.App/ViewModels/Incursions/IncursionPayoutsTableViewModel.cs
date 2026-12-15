using EveIncomeCockpit.App.Preferences;

namespace EveIncomeCockpit.App.ViewModels.Incursions;

/// <summary>
/// The incursion payouts of the period, newest first.
/// </summary>
public sealed class IncursionPayoutsTableViewModel(ColumnLayoutStore layout) : PagedRowsViewModel<IncursionPayoutRowViewModel>("incursions.payouts", layout);
