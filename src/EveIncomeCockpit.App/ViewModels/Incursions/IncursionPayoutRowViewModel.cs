using EveIncomeCockpit.App.Incursions;

namespace EveIncomeCockpit.App.ViewModels.Incursions;

/// <summary>One incursion payout in the table. A tax without its payout has no gross amount and no site type.</summary>
public sealed class IncursionPayoutRowViewModel(IncursionPayoutRow row)
{
    public string At { get; } = UiText.DateTime(row.Payout.At);

    public DateTimeOffset AtSort { get; } = row.Payout.At;

    public string Character { get; } = row.Character;

    public string Gross { get; } = row.Payout.Gross is { } gross ? UiText.Isk(gross) : UiText.Unknown;

    public decimal? GrossSort { get; } = row.Payout.Gross;

    public string Tax { get; } = UiText.Isk(row.Payout.Tax);

    public decimal TaxSort { get; } = row.Payout.Tax;

    public string Net { get; } = UiText.Isk(row.Payout.Net);

    public decimal NetSort { get; } = row.Payout.Net;

    public string Site { get; } = UiText.IncursionSiteName(row.Payout.Site);
}
