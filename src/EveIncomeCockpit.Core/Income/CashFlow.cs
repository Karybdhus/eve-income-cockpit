using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Income;

/// <summary>
/// Sorts journal entries into money in and money out, on the day it moved: a purchase is an expense when it is paid,
/// not when the goods are sold. This is cash, not profit; the profit per category is <see cref="IncomeSummary"/>.
/// </summary>
public static class CashFlow
{
    private static readonly Dictionary<JournalCategory, CashFlowGroup> Receipts = new()
    {
        [JournalCategory.MarketTransaction] = CashFlowGroup.MarketSales,
        [JournalCategory.RattingBounty] = CashFlowGroup.Ratting,
        [JournalCategory.EssRealized] = CashFlowGroup.Ratting,
        [JournalCategory.EssUnvalidated] = CashFlowGroup.Ratting,
        [JournalCategory.IncursionPayout] = CashFlowGroup.Incursions,
        [JournalCategory.FreelanceReward] = CashFlowGroup.Rewards,
        [JournalCategory.NpcReward] = CashFlowGroup.Rewards,
    };

    private static readonly Dictionary<JournalCategory, CashFlowGroup> Payments = new()
    {
        [JournalCategory.MarketTransaction] = CashFlowGroup.Purchases,
        [JournalCategory.LoyaltyStorePayment] = CashFlowGroup.Purchases,
        [JournalCategory.BrokerFee] = CashFlowGroup.Fees,
        [JournalCategory.SalesTax] = CashFlowGroup.Taxes,
        [JournalCategory.RattingTax] = CashFlowGroup.Taxes,
        [JournalCategory.IncursionTax] = CashFlowGroup.Taxes,
        [JournalCategory.FreelanceTax] = CashFlowGroup.Taxes,
        [JournalCategory.NpcRewardTax] = CashFlowGroup.Taxes,
        [JournalCategory.CorporationTax] = CashFlowGroup.Taxes,
        [JournalCategory.IndustryFee] = CashFlowGroup.Industry,
        [JournalCategory.PocoTax] = CashFlowGroup.PlanetaryIndustry,
        [JournalCategory.PlanetaryConstruction] = CashFlowGroup.PlanetaryIndustry,
        [JournalCategory.DonationGiven] = CashFlowGroup.Donations,
    };

    // Journal types whose category alone does not say what was paid for.
    private static readonly Dictionary<string, CashFlowGroup> PaymentTypes = new(StringComparer.Ordinal)
    {
        ["contract_price"] = CashFlowGroup.Purchases,
        ["player_trading"] = CashFlowGroup.Purchases,
        ["reprocessing_tax"] = CashFlowGroup.Industry,
        ["skill_purchase"] = CashFlowGroup.Skills,
        ["insurance"] = CashFlowGroup.OtherExpenses,
    };

    private static readonly HashSet<string> CourierRewards = ["contract_reward_deposited", "contract_reward_refund"];

    /// <param name="entry">The journal entry.</param>
    /// <param name="classification">What the journal rules made of it.</param>
    /// <param name="assignment">The user's decision, which wins over every rule.</param>
    /// <param name="isContractSale">The entry pays a contract whose goods the user delivered.</param>
    /// <param name="isBetweenOwnCharacters">Both parties are the user's own characters.</param>
    public static CashFlowGroup GroupOf(
        JournalEntry entry,
        JournalClassification classification,
        ManualAssignment? assignment = null,
        bool isContractSale = false,
        bool isBetweenOwnCharacters = false)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(classification);

        var amount = entry.Amount ?? 0m;

        if (amount == 0m || assignment is { CountsAsIncome: false })
        {
            return CashFlowGroup.Neutral;
        }

        if (assignment is not null && amount > 0m)
        {
            return assignment.Category == IncomeCategory.Ratting ? CashFlowGroup.Ratting : CashFlowGroup.OtherIncome;
        }

        // Only a direct trade: a buy order names its owner on both sides although the money goes to the market.
        if (isBetweenOwnCharacters && entry.RefType == "player_trading")
        {
            return CashFlowGroup.Neutral;
        }

        return CorrectionOf(entry, classification)
            ?? (amount > 0m ? ReceiptOf(classification, isContractSale) : PaymentOf(entry, classification));
    }

    public static CashFlowSide SideOf(CashFlowGroup group)
    {
        return group switch
        {
            CashFlowGroup.Unresolved => CashFlowSide.Unresolved,
            CashFlowGroup.Neutral => CashFlowSide.Neutral,
            >= CashFlowGroup.Purchases => CashFlowSide.Expense,
            _ => CashFlowSide.Income,
        };
    }

    /// <summary>
    /// The income category whose activity a payment belongs to, for the mixed list: purchases, broker fees and sales
    /// tax are trading. Null for payments that belong to no category, such as skills or donations.
    /// </summary>
    public static IncomeCategory? ActivityOf(CashFlowGroup group, JournalClassification classification)
    {
        ArgumentNullException.ThrowIfNull(classification);

        return group switch
        {
            CashFlowGroup.Purchases when classification.Category == JournalCategory.LoyaltyStorePayment => IncomeCategory.LoyaltyStore,
            CashFlowGroup.MarketSales or CashFlowGroup.Purchases or CashFlowGroup.Fees => IncomeCategory.TradeProfit,
            CashFlowGroup.Taxes when classification.Category == JournalCategory.SalesTax => IncomeCategory.TradeProfit,
            CashFlowGroup.Industry => IncomeCategory.Industry,
            CashFlowGroup.PlanetaryIndustry => IncomeCategory.PlanetaryIndustry,
            _ => null,
        };
    }

    // Groups that hold both signs: money that comes back lowers the expense instead of becoming income. ESI logs a
    // purchase through a buy order only when the order is placed, never when it fills, so the escrow is the expense.
    private static CashFlowGroup? CorrectionOf(JournalEntry entry, JournalClassification classification)
    {
        return classification.Category switch
        {
            JournalCategory.InternalTransfer => CashFlowGroup.Neutral,
            JournalCategory.MarketEscrow => CashFlowGroup.Purchases,
            JournalCategory.FeeRefund => CashFlowGroup.Fees,
            JournalCategory.ContractEscrow => CourierRewards.Contains(entry.RefType) ? CashFlowGroup.CourierRewards : CashFlowGroup.Neutral,
            _ => null,
        };
    }

    private static CashFlowGroup ReceiptOf(JournalClassification classification, bool isContractSale)
    {
        if (isContractSale)
        {
            return CashFlowGroup.ContractSales;
        }

        if (Receipts.TryGetValue(classification.Category, out var group))
        {
            return group;
        }

        return classification.Quality == EvidenceQuality.Unknown ? CashFlowGroup.Unresolved : CashFlowGroup.OtherIncome;
    }

    private static CashFlowGroup PaymentOf(JournalEntry entry, JournalClassification classification)
    {
        return PaymentTypes.TryGetValue(entry.RefType, out var byType)
            ? byType
            : Payments.GetValueOrDefault(classification.Category, CashFlowGroup.OtherExpenses);
    }
}
