using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// The stores the assets module reads from and writes to.
/// </summary>
public sealed record AssetModuleStores(
    WalletStore Wallet,
    AssetStore Assets,
    MarketOrderStore Orders,
    PriceStore Prices,
    ItemTypeStore Types,
    LocationNameStore Locations,
    WealthStore Wealth);
