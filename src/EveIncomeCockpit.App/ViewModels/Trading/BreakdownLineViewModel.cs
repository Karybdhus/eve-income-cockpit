namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>One line of the sum that leads to the trading profit; a total closes the lines above it.</summary>
public sealed record BreakdownLineViewModel(string Label, string Value, bool IsTotal = false);
