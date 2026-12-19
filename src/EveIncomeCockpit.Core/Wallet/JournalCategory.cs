namespace EveIncomeCockpit.Core.Wallet;

/// <summary>
/// What a journal entry is, as far as the journal alone can tell. "Unvalidated" and "unresolved" entries
/// lack the evidence to count as income or cost.
/// </summary>
public enum JournalCategory
{
    EssRealized,
    EssUnvalidated,
    RattingBounty,
    BountyUnvalidated,
    RattingTax,
    BountyTaxUnvalidated,
    InternalTransfer,
    TransferUnresolved,

    /// <summary>ISK given directly to a player who is not an own character, such as a tip: a donation, never a cost.</summary>
    DonationGiven,
    ContractEscrow,
    MarketEscrow,
    FreelanceReward,
    FreelanceTax,

    /// <summary>ISK the game pays for an activity (daily goals, missions, milestones) or an insurance payout.</summary>
    NpcReward,

    /// <summary>Tax booked against an NPC reward, or an insurance premium.</summary>
    NpcRewardTax,
    RewardUnvalidated,

    /// <summary>CONCORD's ISK reward for a completed incursion site, before the corporation tax.</summary>
    IncursionPayout,

    /// <summary>The corporation tax booked against an incursion payout; only set where the tax is paired with its payout.</summary>
    IncursionTax,
    FreelanceUnvalidated,
    MarketTransaction,
    BrokerFee,
    SalesTax,
    FeeUnvalidated,
    PocoTax,

    /// <summary>ISK paid to place or upgrade colony structures: a running cost of planetary industry.</summary>
    PlanetaryConstruction,
    IndustryFee,
    CorporationTax,

    /// <summary>A GM transfer that paid back an earlier broker fee: a cost correction, never income.</summary>
    FeeRefund,

    /// <summary>The ISK part of a loyalty point store purchase: a cost of the store item, never a cost of the period.</summary>
    LoyaltyStorePayment,
    Unclassified,
}
