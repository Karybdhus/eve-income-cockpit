using Avalonia.Media;

namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One line next to the pie: category, amount and share, or "unknown" with a hatched marker.
/// </summary>
public sealed record LegendRowViewModel(string Name, string Amount, string Share, IBrush Marker, bool IsUnknown);
