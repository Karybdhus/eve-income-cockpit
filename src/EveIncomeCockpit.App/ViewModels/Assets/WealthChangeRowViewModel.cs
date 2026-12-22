using Avalonia.Media;

namespace EveIncomeCockpit.App.ViewModels.Assets;

/// <summary>
/// One line beside the wealth history: a kind of wealth, how much it changed in the period, and its bar as a share of
/// the largest change.
/// </summary>
public sealed record WealthChangeRowViewModel(string Name, string Amount, string ExactAmount, double Fraction, IBrush Marker);
