namespace EveIncomeCockpit.Core.Buyback;

/// <summary>The result of a buyback check. Passed only says the price and the groups fit the rule.</summary>
public enum BuybackOutcome
{
    Passed,
    Failed,
    NotCheckable,
}

/// <summary>What the price of a check was measured against.</summary>
public enum BuybackBasis
{
    JanicePrices,
    JitaBuyNow,
}

/// <summary>Why a check did not pass, or, as a note, that it was done without Janice because no key is stored.</summary>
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
    JitaPriceUnknown,
    GroupNotTaken,
    RequestsItems,
}

/// <summary>One offered item: its group, how many and the best Jita buy order for one unit, if there is one.</summary>
public sealed record BuybackLine(int GroupId, long Quantity, decimal? JitaBuy);

/// <summary>What the check needs to know about one contract; the lines are null while items or their types are unknown.</summary>
public sealed record BuybackContract(decimal? Price, AppraisalLink Link, IReadOnlyList<BuybackLine>? Lines)
{
    /// <summary>A buyback only hands items to the corporation; asking items back from it is never one.</summary>
    public bool RequestsItems { get; init; }
}

/// <summary>
/// The outcome with every issue found, the most the rule allows to pay in whole ISK, what the price was measured
/// against, and notes that explain why Janice was not used.
/// </summary>
public sealed record BuybackVerdict(BuybackOutcome Outcome, IReadOnlyList<BuybackIssue> Issues, decimal? Allowed, BuybackBasis Basis)
{
    public IReadOnlyList<BuybackIssue> Notes { get; init; } = [];
}

/// <summary>
/// Checks a buyback contract against the Janice appraisal it links to (user, 2026-12-20): the price may be at most the
/// rule's share of its raw Jita buy value, and the appraisal must be for Jita and not expired. A contract without
/// exactly one link is set up wrong and fails like a wrong price. Only without a Janice key are the offered items valued
/// at the best Jita buy orders of now, with a tolerance for prices that moved since the contract was made. Either way
/// every offered group must be taken and nothing may be asked back.
/// </summary>
public static class BuybackCheck
{
    // Issues that leave the check open; every other issue is a finding against the contract.
    private static readonly HashSet<BuybackIssue> Open =
        [BuybackIssue.ItemsUnknown, BuybackIssue.JitaPriceUnknown, BuybackIssue.NotReadYet, BuybackIssue.AppraisalUnreadable];

    /// <summary>
    /// The quote is null when the appraisal was not read; readFailed says Janice was asked and could not answer. The
    /// appraisal must still have been valid when the contract was issued: one that expired later says nothing against it.
    /// </summary>
    public static BuybackVerdict Evaluate(BuybackContract contract, AppraisalQuote? quote, BuybackRules rules, bool hasKey, bool readFailed, DateTimeOffset issuedAt)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(rules);

        if (quote is not null && contract.Link.Code == quote.Code)
        {
            return AgainstAppraisal(contract, quote, rules, issuedAt);
        }

        if (!hasKey)
        {
            var own = AgainstJitaBuy(contract, rules);
            var issues = LinkIssues(contract.Link).Concat(own.Issues).ToList();

            return own with { Outcome = OutcomeOf(issues), Issues = issues, Notes = [BuybackIssue.NoJaniceKey] };
        }

        return WithoutAppraisal(contract, rules, readFailed);
    }

    // With a key only Janice counts: a missing or doubled link fails, an appraisal not read yet keeps the check open.
    private static BuybackVerdict WithoutAppraisal(BuybackContract contract, BuybackRules rules, bool readFailed)
    {
        var issues = LinkIssues(contract.Link);

        if (issues.Count == 0)
        {
            issues.Add(readFailed ? BuybackIssue.AppraisalUnreadable : BuybackIssue.NotReadYet);
        }

        issues.AddRange(ContentIssues(contract, rules));

        return new BuybackVerdict(OutcomeOf(issues), issues, null, BuybackBasis.JanicePrices);
    }

    private static List<BuybackIssue> LinkIssues(AppraisalLink link)
    {
        return link.Kind switch
        {
            AppraisalLinkKind.None => [BuybackIssue.NoAppraisalLink],
            AppraisalLinkKind.Several => [BuybackIssue.SeveralAppraisalLinks],
            _ => [],
        };
    }

    private static BuybackVerdict AgainstAppraisal(BuybackContract contract, AppraisalQuote quote, BuybackRules rules, DateTimeOffset issuedAt)
    {
        var allowed = decimal.Truncate(quote.RawBuyValue * rules.MaxShare);
        var issues = new List<BuybackIssue>();

        if (quote.Expires <= issuedAt)
        {
            issues.Add(BuybackIssue.AppraisalExpired);
        }

        if (quote.MarketId is { } market && market != AppraisalQuote.JitaMarket)
        {
            issues.Add(BuybackIssue.OtherMarket);
        }

        issues.AddRange(PriceIssues(contract.Price, allowed));
        issues.AddRange(ContentIssues(contract, rules));

        return new BuybackVerdict(OutcomeOf(issues), issues, allowed, BuybackBasis.JanicePrices);
    }

    private static BuybackVerdict AgainstJitaBuy(BuybackContract contract, BuybackRules rules)
    {
        var value = contract.Lines is { } lines && lines.All(line => line.JitaBuy is not null)
            ? lines.Sum(line => line.Quantity * line.JitaBuy!.Value)
            : (decimal?)null;
        var issues = ContentIssues(contract, rules);

        if (contract.Lines is not null && value is null)
        {
            issues.Insert(0, BuybackIssue.JitaPriceUnknown);
        }

        if (value is not { } known)
        {
            return new BuybackVerdict(OutcomeOf(issues), issues, null, BuybackBasis.JitaBuyNow);
        }

        var allowed = decimal.Truncate(known * rules.MaxShare);
        var withTolerance = decimal.Truncate(known * rules.MaxShare * (1m + rules.Tolerance));
        issues.InsertRange(0, PriceIssues(contract.Price, withTolerance));

        return new BuybackVerdict(OutcomeOf(issues), issues, allowed, BuybackBasis.JitaBuyNow);
    }

    private static List<BuybackIssue> PriceIssues(decimal? price, decimal limit)
    {
        if (price is not { } known)
        {
            return [BuybackIssue.PriceMissing];
        }

        return decimal.Truncate(known) > limit ? [BuybackIssue.PriceTooHigh] : [];
    }

    private static List<BuybackIssue> ContentIssues(BuybackContract contract, BuybackRules rules)
    {
        var issues = new List<BuybackIssue>();

        if (contract.Lines is not { } lines)
        {
            issues.Add(BuybackIssue.ItemsUnknown);
        }
        else if (!lines.All(line => rules.Takes(line.GroupId)))
        {
            issues.Add(BuybackIssue.GroupNotTaken);
        }

        if (contract.RequestsItems)
        {
            issues.Add(BuybackIssue.RequestsItems);
        }

        return issues;
    }

    private static BuybackOutcome OutcomeOf(List<BuybackIssue> issues)
    {
        if (issues.Count == 0)
        {
            return BuybackOutcome.Passed;
        }

        return issues.All(Open.Contains) ? BuybackOutcome.NotCheckable : BuybackOutcome.Failed;
    }
}
