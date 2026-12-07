using EveIncomeCockpit.Core.Buyback;

namespace EveIncomeCockpit.Tests.Buyback;

/// <summary>An appraisal with a raw Jita buy value of 1,000,000.99 ISK: at 90 % the corp pays at most 900,000 ISK.</summary>
public sealed class BuybackCheckTests
{
    private const int Ore = 450;
    private const int Ships = 25;
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly AppraisalLink Link = new(AppraisalLinkKind.One, "abc");
    private static readonly AppraisalQuote Quote = new("abc", 1_000_000.99m, 0.9m, AppraisalQuote.JitaMarket, Now.AddDays(2));

    [Fact]
    public void A_price_up_to_the_share_of_the_raw_buy_value_passes()
    {
        var verdict = Check(new BuybackContract(900_000.95m, Link, [Ore]));

        Assert.Equal((BuybackOutcome.Passed, 900_000m), (verdict.Outcome, verdict.Allowed));
    }

    [Fact]
    public void One_whole_isk_above_fails()
    {
        var verdict = Check(new BuybackContract(900_001m, Link, [Ore]));

        Assert.Equal(BuybackOutcome.Failed, verdict.Outcome);
        Assert.Equal([BuybackIssue.PriceTooHigh], verdict.Issues);
    }

    [Fact]
    public void Another_corp_rule_moves_the_limit()
    {
        var rules = BuybackRules.Default with { MaxShare = 0.95m };

        Assert.Equal(BuybackOutcome.Passed, BuybackCheck.Evaluate(new BuybackContract(950_000m, Link, [Ore]), Quote, rules, true, false, Now).Outcome);
    }

    [Fact]
    public void Expired_or_other_market_appraisals_and_refused_groups_fail()
    {
        var quote = Quote with { Expires = Now, MarketId = 3 };
        var rules = BuybackRules.Default with { BlockedGroups = new HashSet<int> { Ships } };

        var verdict = BuybackCheck.Evaluate(new BuybackContract(1m, Link, [Ore, Ships]), quote, rules, true, false, Now);

        Assert.Equal([BuybackIssue.AppraisalExpired, BuybackIssue.OtherMarket, BuybackIssue.GroupNotTaken], verdict.Issues);
    }

    [Fact]
    public void An_allow_list_refuses_every_other_group()
    {
        var rules = BuybackRules.Default with { AllowedGroups = new HashSet<int> { Ore } };

        var verdict = BuybackCheck.Evaluate(new BuybackContract(1m, Link, [Ships]), Quote, rules, true, false, Now);

        Assert.Equal([BuybackIssue.GroupNotTaken], verdict.Issues);
    }

    [Fact]
    public void Asking_items_from_the_corporation_fails()
    {
        var verdict = Check(new BuybackContract(1m, Link, [Ore]) { RequestsItems = true });

        Assert.Equal([BuybackIssue.RequestsItems], verdict.Issues);
    }

    [Fact]
    public void Unknown_items_keep_a_fitting_price_open_instead_of_green()
    {
        var verdict = Check(new BuybackContract(1m, Link, null));

        Assert.Equal((BuybackOutcome.NotCheckable, BuybackIssue.ItemsUnknown), (verdict.Outcome, verdict.Issues.Single()));
    }

    [Theory]
    [InlineData(false, false, BuybackIssue.NoJaniceKey)]
    [InlineData(true, false, BuybackIssue.NotReadYet)]
    [InlineData(true, true, BuybackIssue.AppraisalUnreadable)]
    public void Without_an_appraisal_nothing_is_green_or_red(bool hasKey, bool readFailed, BuybackIssue issue)
    {
        var verdict = BuybackCheck.Evaluate(new BuybackContract(1m, Link, [Ore]), null, BuybackRules.Default, hasKey, readFailed, Now);

        Assert.Equal((BuybackOutcome.NotCheckable, issue), (verdict.Outcome, verdict.Issues.Single()));
    }

    [Fact]
    public void A_contract_without_one_link_is_not_checkable()
    {
        var verdict = Check(new BuybackContract(1m, AppraisalLink.None, [Ore]));

        Assert.Equal((BuybackOutcome.NotCheckable, BuybackIssue.NoAppraisalLink), (verdict.Outcome, verdict.Issues.Single()));
    }

    private static BuybackVerdict Check(BuybackContract contract)
    {
        return BuybackCheck.Evaluate(contract, Quote, BuybackRules.Default, hasKey: true, readFailed: false, Now);
    }
}
