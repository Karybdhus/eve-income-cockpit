using EveIncomeCockpit.App.Incursions;

namespace EveIncomeCockpit.App.ViewModels.Incursions;

/// <summary>One incursion payout in the table.</summary>
public sealed class IncursionPayoutRowViewModel(IncursionPayoutRow row)
{
    public string At { get; } = UiText.DateTime(row.Payout.At);

    public DateTimeOffset AtSort { get; } = row.Payout.At;

    public string Character { get; } = row.Character;

    public string Gross { get; } = UiText.TableIsk(row.Payout.Gross);

    public decimal GrossSort { get; } = row.Payout.Gross;

    public string Tax { get; } = UiText.TableIsk(row.Payout.Tax);

    public decimal TaxSort { get; } = row.Payout.Tax;

    public string Net { get; } = UiText.TableIsk(row.Payout.Net);

    public decimal NetSort { get; } = row.Payout.Net;

    public string Site { get; } = UiText.IncursionSiteName(row.Payout.Site);
}
