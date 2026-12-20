using EveIncomeCockpit.Core.Buyback;

namespace EveIncomeCockpit.Tests.Buyback;

/// <summary>
/// An appraisal with a raw Jita buy value of 1,000,000.99 ISK: at 90 % the corp pays at most 900,000 ISK. Without it,
/// 1000 units at a best Jita bid of 1000 ISK give 900,000 ISK, and the default 2 % tolerance accepts up to 918,000 ISK.
/// </summary>
public sealed class BuybackCheckTests
{
    private const int Ore = 450;
    private const int Ships = 25;
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly AppraisalLink Link = new(AppraisalLinkKind.One, "abc");
    private static readonly BuybackLine OreLine = new(Ore, 1, null);
    private static readonly BuybackLine ShipLine = new(Ships, 1, null);
    private static readonly AppraisalQuote Quote = new("abc", 1_000_000.99m, 0.9m, AppraisalQuote.JitaMarket, Now.AddDays(2));

    [Fact]
    public void A_price_up_to_the_share_of_the_raw_buy_value_passes()
    {
        var verdict = Check(new BuybackContract(900_000.95m, Link, [OreLine]));

        Assert.Equal((BuybackOutcome.Passed, 900_000m), (verdict.Outcome, verdict.Allowed));
    }

    [Fact]
    public void One_whole_isk_above_fails()
    {
        var verdict = Check(new BuybackContract(900_001m, Link, [OreLine]));

        Assert.Equal(BuybackOutcome.Failed, verdict.Outcome);
        Assert.Equal([BuybackIssue.PriceTooHigh], verdict.Issues);
    }

    [Fact]
    public void Another_corp_rule_moves_the_limit()
    {
        var rules = BuybackRules.Default with { MaxShare = 0.95m };

        Assert.Equal(BuybackOutcome.Passed, BuybackCheck.Evaluate(new BuybackContract(950_000m, Link, [OreLine]), Quote, rules, true, false, Now).Outcome);
    }

    [Fact]
    public void Expired_or_other_market_appraisals_and_refused_groups_fail()
    {
        var quote = Quote with { Expires = Now, MarketId = 3 };
        var rules = BuybackRules.Default with { BlockedGroups = new HashSet<int> { Ships } };

        var verdict = BuybackCheck.Evaluate(new BuybackContract(1m, Link, [OreLine, ShipLine]), quote, rules, true, false, Now);

        Assert.Equal([BuybackIssue.AppraisalExpired, BuybackIssue.OtherMarket, BuybackIssue.GroupNotTaken], verdict.Issues);
    }

    [Fact]
    public void An_appraisal_that_expired_after_the_contract_was_issued_still_counts()
    {
        var quote = Quote with { Expires = Now.AddSeconds(1) };

        var verdict = BuybackCheck.Evaluate(new BuybackContract(900_000m, Link, [OreLine]), quote, BuybackRules.Default, true, false, Now);

        Assert.Equal(BuybackOutcome.Passed, verdict.Outcome);
    }

    [Fact]
    public void An_allow_list_refuses_every_other_group()
    {
        var rules = BuybackRules.Default with { AllowedGroups = new HashSet<int> { Ore } };

        var verdict = BuybackCheck.Evaluate(new BuybackContract(1m, Link, [ShipLine]), Quote, rules, true, false, Now);

        Assert.Equal([BuybackIssue.GroupNotTaken], verdict.Issues);
    }

    [Fact]
    public void Asking_items_from_the_corporation_fails()
    {
        var verdict = Check(new BuybackContract(1m, Link, [OreLine]) { RequestsItems = true });

        Assert.Equal([BuybackIssue.RequestsItems], verdict.Issues);
    }

    [Fact]
    public void Unknown_items_keep_a_fitting_price_open_instead_of_green()
    {
        var verdict = Check(new BuybackContract(1m, Link, null));

        Assert.Equal((BuybackOutcome.NotCheckable, BuybackIssue.ItemsUnknown), (verdict.Outcome, verdict.Issues.Single()));
    }

    [Fact]
    public void Without_a_janice_key_the_items_are_valued_at_jita_buy_and_the_reason_is_noted()
    {
        var verdict = OwnCheck(new BuybackContract(918_000.9m, Link, [new BuybackLine(Ore, 1_000, 1_000m)]));

        Assert.Equal((BuybackOutcome.Passed, 900_000m, BuybackBasis.JitaBuyNow), (verdict.Outcome, verdict.Allowed, verdict.Basis));
        Assert.Equal([BuybackIssue.NoJaniceKey], verdict.Notes);
    }

    // With a key only Janice counts (user, 2026-12-20); Jita prices never stand in for an appraisal not read yet.
    [Theory]
    [InlineData(false, BuybackIssue.NotReadYet)]
    [InlineData(true, BuybackIssue.AppraisalUnreadable)]
    public void With_a_key_an_unread_appraisal_keeps_the_check_open(bool readFailed, BuybackIssue reason)
    {
        var verdict = BuybackCheck.Evaluate(new BuybackContract(900_000m, Link, [new BuybackLine(Ore, 1_000, 1_000m)]), null, BuybackRules.Default, true, readFailed, Now);

        Assert.Equal((BuybackOutcome.NotCheckable, (decimal?)null, BuybackBasis.JanicePrices), (verdict.Outcome, verdict.Allowed, verdict.Basis));
        Assert.Equal([reason], verdict.Issues);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_contract_without_exactly_one_janice_link_is_set_up_wrong_and_fails(bool hasKey)
    {
        var lines = new List<BuybackLine> { new(Ore, 1_000, 1_000m) };

        var none = BuybackCheck.Evaluate(new BuybackContract(900_000m, AppraisalLink.None, lines), null, BuybackRules.Default, hasKey, false, Now);
        var several = BuybackCheck.Evaluate(new BuybackContract(900_000m, new AppraisalLink(AppraisalLinkKind.Several, null), lines), null, BuybackRules.Default, hasKey, false, Now);

        Assert.Equal((BuybackOutcome.Failed, BuybackIssue.NoAppraisalLink), (none.Outcome, none.Issues[0]));
        Assert.Equal((BuybackOutcome.Failed, BuybackIssue.SeveralAppraisalLinks), (several.Outcome, several.Issues[0]));
    }

    [Fact]
    public void Above_the_tolerance_the_own_check_fails()
    {
        var verdict = OwnCheck(new BuybackContract(918_001m, Link, [new BuybackLine(Ore, 1_000, 1_000m)]));

        Assert.Equal([BuybackIssue.PriceTooHigh], verdict.Issues);
        Assert.Equal([BuybackIssue.NoJaniceKey], verdict.Notes);
    }

    [Fact]
    public void A_corp_without_tolerance_allows_exactly_its_share()
    {
        var rules = BuybackRules.Default with { Tolerance = 0m };

        var verdict = BuybackCheck.Evaluate(new BuybackContract(900_001m, Link, [new BuybackLine(Ore, 1_000, 1_000m)]), null, rules, false, false, Now);

        Assert.Equal(BuybackOutcome.Failed, verdict.Outcome);
    }

    [Fact]
    public void An_item_without_a_jita_bid_keeps_the_own_check_open_but_a_refused_group_still_fails()
    {
        var rules = BuybackRules.Default with { BlockedGroups = new HashSet<int> { Ships } };
        var lines = new List<BuybackLine> { new(Ore, 1_000, 1_000m), new(Ore, 1, null) };

        var open = BuybackCheck.Evaluate(new BuybackContract(1m, Link, lines), null, rules, false, false, Now);
        var refused = BuybackCheck.Evaluate(new BuybackContract(1m, Link, [.. lines, new BuybackLine(Ships, 1, 5m)]), null, rules, false, false, Now);

        Assert.Equal((BuybackOutcome.NotCheckable, (decimal?)null), (open.Outcome, open.Allowed));
        Assert.Equal([BuybackIssue.JitaPriceUnknown], open.Issues);
        Assert.Equal([BuybackIssue.JitaPriceUnknown, BuybackIssue.GroupNotTaken], refused.Issues);
    }

    [Fact]
    public void A_read_appraisal_wins_over_jita_buy()
    {
        var verdict = Check(new BuybackContract(900_000m, Link, [new BuybackLine(Ore, 1, 1m)]));

        Assert.Equal((BuybackOutcome.Passed, BuybackBasis.JanicePrices), (verdict.Outcome, verdict.Basis));
        Assert.Empty(verdict.Notes);
    }

    private static BuybackVerdict Check(BuybackContract contract)
    {
        return BuybackCheck.Evaluate(contract, Quote, BuybackRules.Default, hasKey: true, readFailed: false, Now);
    }

    private static BuybackVerdict OwnCheck(BuybackContract contract)
    {
        return BuybackCheck.Evaluate(contract, null, BuybackRules.Default, hasKey: false, readFailed: false, Now);
    }
}
