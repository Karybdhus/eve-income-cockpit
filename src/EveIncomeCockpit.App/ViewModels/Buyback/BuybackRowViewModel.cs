using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Buyback;
using EveIncomeCockpit.App.ViewModels.Contracts;
using EveIncomeCockpit.Core.Buyback;

namespace EveIncomeCockpit.App.ViewModels.Buyback;

/// <summary>One buyback contract with its check; an open contract expiring within 48 hours is marked.</summary>
public sealed class BuybackRowViewModel(BuybackRow row, Action<Uri> openInBrowser)
{
    public ContractSummaryViewModel Summary { get; } = new($"{UiText.StatusName(row.Contract.Status)} · {row.Issuer}", row.Contract, row.Items, row.Quote?.PriceShare);

    public long ContractId { get; } = row.ContractId;

    public string Issuer { get; } = row.Issuer;

    public string Location { get; } = row.Location;

    public string Expires { get; } = UiText.DateTime(row.Expires);

    public DateTimeOffset ExpiresSort { get; } = row.Expires;

    public bool IsUrgent { get; } = row.Urgent;

    public string Price { get; } = row.Price is { } price ? UiText.TableIsk(price) : UiText.NotFetched;

    // Unknown amounts sort below every known one.
    public decimal PriceSort { get; } = row.Price ?? decimal.MinValue;

    public string Basis { get; } = UiText.BuybackBasisName(row.Verdict.Basis);

    public string Result { get; } = UiText.BuybackOutcomeName(row.Verdict.Outcome);

    public int ResultSort { get; } = (int)row.Verdict.Outcome;

    public bool IsPassed { get; } = row.Verdict.Outcome == BuybackOutcome.Passed;

    public bool IsFailed { get; } = row.Verdict.Outcome == BuybackOutcome.Failed;

    // The allowed amount only matters when the price is above it, so it is named there instead of in a column.
    public string Issues { get; } = string.Join(", ", row.Verdict.Issues.Concat(row.Verdict.Notes)
        .Select(issue => issue == BuybackIssue.PriceTooHigh && row.Verdict.Allowed is { } allowed ? UiText.BuybackPriceAbove(allowed) : UiText.BuybackIssueText(issue))
        .Concat(row.Quote is { } quote ? [UiText.BuybackAppraisalShare(quote.PriceShare)] : []));

    public Uri? AppraisalUrl { get; } = row.Link.Url is { } url ? new Uri(url) : null;

    public bool HasAppraisal => AppraisalUrl is not null;

    public IRelayCommand OpenAppraisalCommand => new RelayCommand(() => openInBrowser(AppraisalUrl!), () => HasAppraisal);
}
