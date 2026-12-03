namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One summary tile: a label, the main figure, an optional line of figures behind it, and an explanation that
/// only development builds show.
/// </summary>
public sealed record KpiTileViewModel(string Label, string Value, string Note, string Detail = "")
{
    public bool HasDetail => Detail.Length > 0;
}
