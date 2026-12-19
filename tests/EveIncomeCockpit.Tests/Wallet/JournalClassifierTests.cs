using EveIncomeCockpit.Core.Wallet;

using static EveIncomeCockpit.Tests.Wallet.Journal;

namespace EveIncomeCockpit.Tests.Wallet;

public sealed class JournalClassifierTests
{
    [Theory]
    [InlineData("bounty_prizes", 1000, JournalCategory.RattingBounty, EvidenceQuality.Measured)]
    [InlineData("bounty_prizes", -5, JournalCategory.BountyUnvalidated, EvidenceQuality.Unknown)]
    [InlineData("bounty_prize_corporation_tax", -100, JournalCategory.RattingTax, EvidenceQuality.Measured)]
    [InlineData("npc_bounty_security_tax", 50, JournalCategory.BountyTaxUnvalidated, EvidenceQuality.Unknown)]
    [InlineData("brokers_fee", -10, JournalCategory.BrokerFee, EvidenceQuality.Measured)]
    [InlineData("brokers_fee", 10, JournalCategory.FeeUnvalidated, EvidenceQuality.Unknown)]
    [InlineData("transaction_tax", -3, JournalCategory.SalesTax, EvidenceQuality.Measured)]
    [InlineData("market_transaction", 500, JournalCategory.MarketTransaction, EvidenceQuality.Partial)]
    [InlineData("planetary_export_tax", -20, JournalCategory.PocoTax, EvidenceQuality.Measured)]
    [InlineData("planetary_construction", -50, JournalCategory.PlanetaryConstruction, EvidenceQuality.Measured)]
    [InlineData("planetary_construction", 50, JournalCategory.FeeUnvalidated, EvidenceQuality.Unknown)]
    [InlineData("manufacturing", -20, JournalCategory.IndustryFee, EvidenceQuality.Measured)]
    [InlineData("freelance_jobs_reward", 300, JournalCategory.FreelanceReward, EvidenceQuality.Measured)]
    [InlineData("freelance_jobs_reward_corporation_tax", -30, JournalCategory.FreelanceTax, EvidenceQuality.Measured)]
    [InlineData("daily_challenge_reward_corporation_tax", -1, JournalCategory.CorporationTax, EvidenceQuality.Partial)]
    [InlineData("daily_goal_payouts", 150, JournalCategory.NpcReward, EvidenceQuality.Measured)]
    [InlineData("agent_mission_reward", -1, JournalCategory.RewardUnvalidated, EvidenceQuality.Unknown)]
    [InlineData("project_discovery_tax", -15, JournalCategory.NpcRewardTax, EvidenceQuality.Measured)]
    [InlineData("insurance", 9000, JournalCategory.NpcReward, EvidenceQuality.Measured)]
    [InlineData("insurance", -900, JournalCategory.NpcRewardTax, EvidenceQuality.Measured)]
    [InlineData("corporate_reward_payout", 10395000, JournalCategory.NpcReward, EvidenceQuality.Measured)]
    [InlineData("corporate_reward_tax", -1039500, JournalCategory.NpcRewardTax, EvidenceQuality.Measured)]
    [InlineData("market_escrow", 2000, JournalCategory.MarketEscrow, EvidenceQuality.Measured)]
    [InlineData("contract_collateral_refund", 2000, JournalCategory.ContractEscrow, EvidenceQuality.Measured)]
    [InlineData("something_new_from_ccp", 1000, JournalCategory.Unclassified, EvidenceQuality.Unknown)]
    public void Entries_are_classified_by_type_and_sign(string refType, int amount, JournalCategory category, EvidenceQuality quality)
    {
        var result = JournalClassifier.Classify(Entry(refType, amount), Own);

        Assert.Equal(new JournalClassification(category, quality), result);
    }

    [Fact]
    public void Ess_counts_only_with_a_system_context()
    {
        var realized = Entry("ess_escrow_transfer", 5000, contextId: 30000142, contextIdType: "system_id");
        var withoutSystem = Entry("ess_escrow_transfer", 5000);

        Assert.Equal(JournalCategory.EssRealized, JournalClassifier.Classify(realized, Own).Category);
        Assert.Equal(JournalCategory.EssUnvalidated, JournalClassifier.Classify(withoutSystem, Own).Category);
    }

    [Fact]
    public void Money_between_own_characters_is_internal_and_from_others_unresolved()
    {
        var internalTransfer = Entry("player_donation", 1_000_000, firstParty: 2, secondParty: 1);
        var fromStranger = Entry("player_donation", 1_000_000, firstParty: 99, secondParty: 1);

        Assert.Equal(JournalCategory.InternalTransfer, JournalClassifier.Classify(internalTransfer, Own).Category);
        Assert.Equal(JournalCategory.TransferUnresolved, JournalClassifier.Classify(fromStranger, Own).Category);
    }

    [Fact]
    public void Isk_given_to_a_stranger_is_a_donation_but_money_from_one_stays_unresolved()
    {
        var tip = Entry("player_donation", -20_000_000, firstParty: 1, secondParty: 99);
        var corpPayment = Entry("corporation_account_withdrawal", -1_000_000, firstParty: 1, secondParty: 99);

        Assert.Equal((JournalCategory.DonationGiven, EvidenceQuality.Measured), (JournalClassifier.Classify(tip, Own).Category, JournalClassifier.Classify(tip, Own).Quality));
        Assert.Equal(JournalCategory.TransferUnresolved, JournalClassifier.Classify(corpPayment, Own).Category);
    }

    [Fact]
    public void A_missing_amount_never_counts_as_a_receipt()
    {
        var result = JournalClassifier.Classify(Entry("bounty_prizes", null), Own);

        Assert.Equal(EvidenceQuality.Unknown, result.Quality);
    }
}
