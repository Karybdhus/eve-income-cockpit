using Avalonia.Media;

namespace EveIncomeCockpit.App.Charts;

/// <summary>
/// One positive share of a pie chart.
/// </summary>
public sealed record PieSlice(double Value, IBrush Brush);
