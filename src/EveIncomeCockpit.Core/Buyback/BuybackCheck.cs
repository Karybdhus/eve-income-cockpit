namespace EveIncomeCockpit.Core.Buyback;

/// <summary>The result of a buyback check. Passed only says the price fits the appraisal and the groups fit the rule.</summary>
public enum BuybackOutcome
{
    Passed,
    Failed,
    NotCheckable,
}

/// <summary>Why a check did not pass.</summary>
public enum BuybackIssue
{
    NoAppraisalLink,
    SeveralAppraisalLinks,
    NoJaniceKey,
    NotReadYet,
    AppraisalUnreadable,
    AppraisalExpired,
    OtherMarket,
    PriceMissing,
    PriceTooHigh,
    ItemsUnknown,
    GroupNotTaken,
    RequestsItems,
}

/// <summary>What the check needs to know about one contract; the item groups are null while items or their types are unknown.</summary>
public sealed record BuybackContract(decimal? Price, AppraisalLink Link, IReadOnlyList<int>? ItemGroups)
{
    /// <summary>A buyback only hands items to the corporation; asking items back from it is never one.</summary>
    public bool RequestsItems { get; init; }
}

/// <summary>The outcome with every issue found and the most the rule allows to pay, in whole ISK.</summary>
public sealed record BuybackVerdict(BuybackOutcome Outcome, IReadOnlyList<BuybackIssue> Issues, decimal? Allowed);

/// <summary>
/// Checks a buyback contract against its Janice appraisal: the price may be at most the rule's share of the raw Jita buy
/// value, both cut to whole ISK; the appraisal must be for Jita and not expired, and every offered group must be taken.
/// </summary>
public static class BuybackCheck
{
    /// <summary>The quote is null when the appraisal was not read; readFailed says Janice was asked and could not answer.</summary>
    public static BuybackVerdict Evaluate(BuybackContract contract, AppraisalQuote? quote, BuybackRules rules, bool hasKey, bool readFailed, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(rules);

        var linkIssue = LinkIssue(contract.Link);

        if (linkIssue is { } noLink)
        {
            return new BuybackVerdict(BuybackOutcome.NotCheckable, [noLink], null);
        }

        if (quote is null)
        {
            var missing = !hasKey ? BuybackIssue.NoJaniceKey : readFailed ? BuybackIssue.AppraisalUnreadable : BuybackIssue.NotReadYet;
            return new BuybackVerdict(BuybackOutcome.NotCheckable, [missing], null);
        }

        var allowed = decimal.Truncate(quote.RawBuyValue * rules.MaxShare);
        var issues = Issues(contract, quote, rules, allowed, now);

        return new BuybackVerdict(OutcomeOf(issues), issues, allowed);
    }

    private static BuybackIssue? LinkIssue(AppraisalLink link)
    {
        return link.Kind switch
        {
            AppraisalLinkKind.None => BuybackIssue.NoAppraisalLink,
            AppraisalLinkKind.Several => BuybackIssue.SeveralAppraisalLinks,
            _ => null,
        };
    }

    private static List<BuybackIssue> Issues(BuybackContract contract, AppraisalQuote quote, BuybackRules rules, decimal allowed, DateTimeOffset now)
    {
        var issues = new List<BuybackIssue>();

        if (quote.Expires <= now)
        {
            issues.Add(BuybackIssue.AppraisalExpired);
        }

        if (quote.MarketId is { } market && market != AppraisalQuote.JitaMarket)
        {
            issues.Add(BuybackIssue.OtherMarket);
        }

        if (contract.Price is not { } price)
        {
            issues.Add(BuybackIssue.PriceMissing);
        }
        else if (decimal.Truncate(price) > allowed)
        {
            issues.Add(BuybackIssue.PriceTooHigh);
        }

        if (contract.ItemGroups is not { } groups)
        {
            issues.Add(BuybackIssue.ItemsUnknown);
        }
        else if (!groups.All(rules.Takes))
        {
            issues.Add(BuybackIssue.GroupNotTaken);
        }

        if (contract.RequestsItems)
        {
            issues.Add(BuybackIssue.RequestsItems);
        }

        return issues;
    }

    // Unknown items keep the check open; every other issue is a finding against the contract.
    private static BuybackOutcome OutcomeOf(List<BuybackIssue> issues)
    {
        if (issues.Count == 0)
        {
            return BuybackOutcome.Passed;
        }

        return issues.All(issue => issue == BuybackIssue.ItemsUnknown) ? BuybackOutcome.NotCheckable : BuybackOutcome.Failed;
    }
}
