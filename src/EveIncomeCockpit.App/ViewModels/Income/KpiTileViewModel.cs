namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One summary tile: a label, the main figure and a short explanation below it.
/// </summary>
public sealed record KpiTileViewModel(string Label, string Value, string Note);
