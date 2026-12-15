using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Sync;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Esi;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Sync;

public sealed class SyncSourceCatalogTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();

    public void Dispose()
    {
        _database.Dispose();
    }

    [Fact]
    public void Every_module_the_user_can_select_has_a_source()
    {
        var owned = Catalog().Select(source => source.OwningModule).ToHashSet();

        Assert.All(Enum.GetValues<DataModule>(), module => Assert.Contains(module, owned));
    }

    [Fact]
    public void Every_source_has_a_name_for_the_sync_page()
    {
        Assert.All(Catalog(), source => Assert.NotEqual(source.Id, EveIncomeCockpit.App.UiText.SourceName(source.Id)));
    }

    [Fact]
    public void A_module_requests_exactly_the_scopes_its_sources_use()
    {
        var sources = Catalog();

        foreach (var module in Enum.GetValues<DataModule>())
        {
            var used = sources
                .Where(source => source.OwningModule == module)
                .SelectMany(source => source.RequiredScopes)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal);

            Assert.Equal(used, ModuleScopes.For(module).Order(StringComparer.Ordinal));
        }
    }

    private IReadOnlyList<ISyncSource> Catalog()
    {
        var path = _database.FilePath;
        var clock = new ManualClock();
        var wallet = new WalletStore(path);
        var stores = new AssetModuleStores(wallet, new AssetStore(path), new MarketOrderStore(path), new PriceStore(path),
            new ItemTypeStore(path), new LocationNameStore(path), new WealthStore(path));

        return SyncSourceCatalog.Create(
            stores, new ContractStore(path), new MarketOrderArchive(path), new FeeBasisStore(path, clock), IndustryStores.Open(path, clock),
            new MiningLedgerStore(path), new ColonyStore(path), new CorporationStore(path), BuybackStores.Open(path, clock), LoyaltyStores.Open(path), clock, StaticUniverse.None);
    }
}
