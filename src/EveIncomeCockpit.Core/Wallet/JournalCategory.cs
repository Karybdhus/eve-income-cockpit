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
    IndustryFee,
    CorporationTax,
    Unclassified,
}
