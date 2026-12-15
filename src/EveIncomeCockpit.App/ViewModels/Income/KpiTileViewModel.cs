namespace EveIncomeCockpit.App.ViewModels.Income;

/// <summary>
/// One summary tile: a label, the main figure, an optional line of figures behind it, and an explanation that
/// only development builds show. A tile with a <see cref="Hint"/> explains its figure on hover.
/// </summary>
public sealed record KpiTileViewModel(string Label, string Value, string Note, string Detail = "")
{
    public string Hint { get; init; } = "";

    public bool HasHint => Hint.Length > 0;

    /// <summary>Gives a tile whose figure was not fetched the reason on hover; other tiles stay as they are.</summary>
    public KpiTileViewModel ExplainedBy(string reason)
    {
        return Value == UiText.NotFetched ? this with { Hint = reason } : this;
    }
}
