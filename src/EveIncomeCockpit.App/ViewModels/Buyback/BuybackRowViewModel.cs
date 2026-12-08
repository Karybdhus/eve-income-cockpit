using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Buyback;
using EveIncomeCockpit.Core.Buyback;

namespace EveIncomeCockpit.App.ViewModels.Buyback;

/// <summary>One buyback contract with its check; an open contract expiring within 48 hours is marked.</summary>
public sealed class BuybackRowViewModel(BuybackRow row, Action<Uri> openInBrowser)
{
    public string Issuer { get; } = row.Issuer;

    public string Location { get; } = row.Location;

    public string Expires { get; } = UiText.DateTime(row.Expires);

    public DateTimeOffset ExpiresSort { get; } = row.Expires;

    public bool IsUrgent { get; } = row.Urgent;

    public string Price { get; } = row.Price is { } price ? UiText.TableIsk(price) : UiText.Unknown;

    // Unknown amounts sort below every known one.
    public decimal PriceSort { get; } = row.Price ?? decimal.MinValue;

    public string Allowed { get; } = row.Verdict.Allowed is { } allowed ? UiText.TableIsk(allowed) : UiText.Unknown;

    public decimal AllowedSort { get; } = row.Verdict.Allowed ?? decimal.MinValue;

    public string Basis { get; } = UiText.BuybackBasisName(row.Verdict.Basis);

    public string Result { get; } = UiText.BuybackOutcomeName(row.Verdict.Outcome);

    public int ResultSort { get; } = (int)row.Verdict.Outcome;

    public bool IsPassed { get; } = row.Verdict.Outcome == BuybackOutcome.Passed;

    public bool IsFailed { get; } = row.Verdict.Outcome == BuybackOutcome.Failed;

    public string Issues { get; } = string.Join(", ", row.Verdict.Issues.Concat(row.Verdict.Notes).Select(UiText.BuybackIssueText)
        .Concat(row.Quote is { } quote ? [UiText.BuybackAppraisalShare(quote.PriceShare)] : []));

    public Uri? AppraisalUrl { get; } = row.Link.Url is { } url ? new Uri(url) : null;

    public bool HasAppraisal => AppraisalUrl is not null;

    public IRelayCommand OpenAppraisalCommand => new RelayCommand(() => openInBrowser(AppraisalUrl!), () => HasAppraisal);
}
