using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.Tests.Assets;

/// <summary>
/// The asset module's stores on one test database.
/// </summary>
internal static class AssetModuleFixture
{
    public static AssetModuleStores Stores(string databasePath)
    {
        return new AssetModuleStores(
            new WalletStore(databasePath),
            new AssetStore(databasePath),
            new MarketOrderStore(databasePath),
            new PriceStore(databasePath),
            new ItemTypeStore(databasePath),
            new LocationNameStore(databasePath),
            new WealthStore(databasePath));
    }
}
