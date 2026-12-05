using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Everything the origin rules read: scans and transactions, contracts, the order archive for broker fees,
/// open orders, the fee basis for telling listing fees apart, frozen opening values, current prices for types not valued yet, drop decisions and which characters trade.
/// </summary>
public sealed record ProvenanceSources(
    ProvenanceSourceStore Scans,
    ContractBook Contracts,
    WalletStore Wallet,
    MarketOrderArchive OrderArchive,
    AssetModuleStores Assets,
    OpeningValuationStore Valuations,
    DropDecisionStore DropDecisions,
    FeeBasisStore FeeBasis,
    TradingCharacterStore Traders,
    TimeProvider Clock);
