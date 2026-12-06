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
    ContractEscrow,
    MarketEscrow,
    FreelanceReward,
    FreelanceTax,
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
    Unclassified,
}
