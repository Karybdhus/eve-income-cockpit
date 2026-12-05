namespace EveIncomeCockpit.App.ViewModels.Ratting;

/// <summary>One line of a highlight list: when, what, and a value or rank on the right.</summary>
public sealed record HighlightRowViewModel(string At, string Text, string Value);
