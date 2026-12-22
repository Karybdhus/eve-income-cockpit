using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Everything the origin rules read: scans and transactions, contracts, the order archive for broker fees, order readings for telling which order a purchase filled,
/// open orders, the fee basis for telling listing fees apart, frozen opening values, current prices for types not valued yet, drop decisions, which characters trade and industry jobs.
/// </summary>
public sealed record ProvenanceSources(
    ProvenanceSourceStore Scans,
    ContractBook Contracts,
    WalletStore Wallet,
    MarketOrderArchive OrderArchive,
    OrderReadingStore OrderReadings,
    AssetModuleStores Assets,
    OpeningValuationStore Valuations,
    DropDecisionStore DropDecisions,
    FeeBasisStore FeeBasis,
    TradingCharacterStore Traders,
    TimeProvider Clock)
{
    /// <summary>Manufacturing and reaction jobs as FIFO steps; without it industry output stays uncovered.</summary>
    public IndustryInputs? Industry { get; init; }

    /// <summary>The mining ledger; without it mined ore stays uncovered and counts by its item type.</summary>
    public MiningLedgerStore? Mining { get; init; }

    /// <summary>Loyalty point balances and store offers; without them no store purchase is detected.</summary>
    public LoyaltyStores? Loyalty { get; init; }

    /// <summary>Recorded used-up units of watched types; without it nothing is ever counted as used up.</summary>
    public ConsumedGoodsStore? Consumed { get; init; }

    /// <summary>When new used-up units may be recorded; without it they are recorded at every build.</summary>
    public ConsumptionGate? ConsumptionGate { get; init; }
}
