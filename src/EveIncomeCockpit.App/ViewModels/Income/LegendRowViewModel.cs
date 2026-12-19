using Avalonia.Media;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One line next to the pie: category, amount and share, or "unknown" with a hatched marker. The amount is
/// short so the category names keep their room next to the pie; the exact amount is the hover hint.
/// </summary>
public sealed record LegendRowViewModel(string Name, string Amount, string Share, IBrush Marker, bool IsUnknown, string? ExactAmount = null);
