using EveIncomeCockpit.App.Contracts;
using EveIncomeCockpit.App.Industry;
using EveIncomeCockpit.App.Provenance;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Provenance;
using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Trading;

namespace EveIncomeCockpit.Tests.Provenance;

/// <summary>
/// Builds the origin book on one test database.
/// </summary>
internal static class ProvenanceFixture
{
    public static ProvenanceBook Book(string databasePath, ContractBook contracts, AssetModuleStores stores, TimeProvider clock, ConsumptionGate? gate = null)
    {
        return new ProvenanceBook(new ProvenanceSources(
            new ProvenanceSourceStore(databasePath), contracts, stores.Wallet, new MarketOrderArchive(databasePath), new OrderReadingStore(databasePath), stores,
            new OpeningValuationStore(databasePath), new DropDecisionStore(databasePath, clock), new FeeBasisStore(databasePath, clock),
            new TradingCharacterStore(new AppSettingsStore(databasePath, clock)), clock)
        {
            Industry = new IndustryInputs(IndustryStores.Open(databasePath, clock), RecipeCatalog.Load, stores.Wallet, stores.Locations),
            Mining = new MiningLedgerStore(databasePath),
            Consumed = new ConsumedGoodsStore(databasePath),
            ConsumptionGate = gate,
            Loyalty = LoyaltyStores.Open(databasePath),
        });
    }
}
