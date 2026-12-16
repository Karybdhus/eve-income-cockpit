using EveIncomeCockpit.App.Ratting;

namespace EveIncomeCockpit.App.ViewModels.Ratting;

/// <summary>One ratting entry in the table.</summary>
public sealed class RattingEntryRowViewModel(RattingEntryRow row)
{
    public string At { get; } = UiText.DateTime(row.At);

    public DateTimeOffset AtSort { get; } = row.At;

    public string Character { get; } = row.Character;

    public string Kind { get; } = UiText.RattingKindName(row.Kind);

    public string Amount { get; } = UiText.TableIsk(row.Amount);

    public decimal AmountSort { get; } = row.Amount;
}
