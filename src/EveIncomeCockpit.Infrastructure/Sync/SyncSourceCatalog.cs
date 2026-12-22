using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Mining;
using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Buyback;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Contracts;
using EveIncomeCockpit.Infrastructure.Corporation;
using EveIncomeCockpit.Infrastructure.Industry;
using EveIncomeCockpit.Infrastructure.Loyalty;
using EveIncomeCockpit.Infrastructure.Mining;
using EveIncomeCockpit.Infrastructure.Trading;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// All sync sources the app has. Kept apart from the scope list on purpose. Modules add their sources here.
/// The order matters: sources of one character run one after another in this order.
/// </summary>
public static class SyncSourceCatalog
{
    /// <summary>Buyback contracts need Jita prices only without a Janice key; with one, their appraisals are read.</summary>
    public static IReadOnlyList<ISyncSource> Create(
        AssetModuleStores stores, ContractStore contracts, MarketOrderArchive orderArchive, OrderReadingStore orderReadings, FeeBasisStore feeBasis, IndustryStores industry, MiningLedgerStore mining, ColonyStore colonies, CorporationStore corporation, BuybackStores buyback, LoyaltyStores loyalty,
        JaniceClient janice, TimeProvider clock, StaticUniverse universe)
    {
        ArgumentNullException.ThrowIfNull(stores);
        ArgumentNullException.ThrowIfNull(contracts);
        ArgumentNullException.ThrowIfNull(industry);
        ArgumentNullException.ThrowIfNull(buyback);

        // The mining page values raw ore at its compressed price, so those prices are fetched with the raw ones.
        var compressed = new Lazy<IReadOnlyDictionary<int, int>>(() => CompressedOre.Pairs(universe.AllTypes));

        return
        [
            new WalletBalanceSource(stores.Wallet),
            new WalletJournalSource(stores.Wallet),
            new WalletTransactionSource(stores.Wallet),
            new ItemTypeSource(stores.Types, "transaction-item-types", DataModule.Income, stores.Wallet.TransactionTypesOf, universe),
            new ItemTypeSource(stores.Types, "bounty-npc-types", DataModule.Income, stores.Wallet.BountyNpcTypesOf, universe),
            new ItemTypeSource(stores.Types, "skill-types", DataModule.Income, stores.Wallet.SkillTypesOf, universe),
            new ContractSource(contracts, clock),
            new ItemTypeSource(stores.Types, "contract-item-types", DataModule.Contracts, contracts.ItemTypesOf, universe),
            new JitaPriceSource(stores.Prices, "buyback-prices", DataModule.Contracts, characterId => janice.HasKey ? [] : contracts.OpenBuybackTypesOf(characterId), clock),
            new JaniceAppraisalSource(janice, "buyback-appraisals", DataModule.Contracts, () => OpenOwnBuybackTitles(contracts), clock),
            new IndustryJobSource(industry.Jobs, clock),
            new BlueprintSource(industry.Blueprints, clock),
            new ItemTypeSource(stores.Types, "industry-item-types", DataModule.Industry, characterId => industry.Jobs.TypesOf(characterId).Concat(industry.Blueprints.TypesOf(characterId)), universe),
            new MiningLedgerSource(mining, clock),
            new ItemTypeSource(stores.Types, "mining-item-types", DataModule.Mining, mining.TypesOf, universe),
            new MiningSystemNameSource(stores.Locations, mining, universe),
            new JitaPriceSource(stores.Prices, "mining-prices", DataModule.Mining, characterId => WithCompressedForms(mining.TypesOf(characterId), compressed.Value), clock),
            new LoyaltyPointsSource(loyalty.Balances),
            new LoyaltyOffersSource(loyalty.Balances, loyalty.Offers, buyback.Names, clock),
            new ItemTypeSource(stores.Types, "loyalty-item-types", DataModule.Incursions, _ => loyalty.Offers.ItemTypes(), universe),
            new ColonySource(colonies, clock),
            new ItemTypeSource(stores.Types, "colony-item-types", DataModule.PlanetaryIndustry, colonies.TypesOf, universe),
            new ColonyNameSource(stores.Locations, colonies, universe),
            new JitaPriceSource(stores.Prices, "colony-prices", DataModule.PlanetaryIndustry, colonies.TypesOf, clock),
            new CorporationSource(corporation, clock),
            new CorporationContractSource(buyback.Contracts, corporation, buyback.Names, stores.Locations, clock),
            new ItemTypeSource(stores.Types, "corporation-contract-item-types", DataModule.Corporation, _ => buyback.Contracts.ItemTypes(), universe),
            new JitaPriceSource(stores.Prices, "corporation-buyback-prices", DataModule.Corporation, _ => janice.HasKey ? [] : buyback.Contracts.OpenOfferedTypes(), clock),
            new JaniceAppraisalSource(janice, "corporation-buyback-appraisals", DataModule.Corporation, () => OpenCorporationTitles(buyback), clock),
            new AssetSource(stores.Assets, clock),
            new MarketOrderSource(stores.Orders, clock),
            new MarketOrderHistorySource(orderArchive, orderReadings, clock),
            new FeeBasisSource(feeBasis),
            new StationOwnerSource(feeBasis, orderArchive),
            new ItemTypeSource(stores.Types, stores.Assets, stores.Orders, universe),
            new LocationNameSource(stores.Locations, stores.Assets, universe),
            new StructureNameSource(stores.Locations, stores.Assets, stores.Orders, industry.Jobs, clock, universe, buyback.Contracts.StartsIssuedBy),
            new JitaPriceSource(stores.Prices, stores.Assets, clock),
            new WealthSnapshotSource(stores, clock),
        ];
    }

    // Item exchanges the user's own characters offer to their corporation, as the buyback page lists them.
    private static IEnumerable<string> OpenOwnBuybackTitles(ContractStore contracts)
    {
        return contracts.All()
            .Select(entry => entry.Contract)
            .Where(contract => contract.IsOpen && contract.Type == ContractType.ItemExchange
                && contract.AssigneeId == contract.IssuerCorporationId && !contract.ForCorporation)
            .Select(contract => contract.Title);
    }

    private static IEnumerable<string> OpenCorporationTitles(BuybackStores buyback)
    {
        return buyback.Contracts.All().Where(entry => entry.Contract.IsOpen).Select(entry => entry.Contract.Title);
    }

    private static IEnumerable<int> WithCompressedForms(IReadOnlyList<int> mined, IReadOnlyDictionary<int, int> compressed)
    {
        return mined.Concat(mined.Where(compressed.ContainsKey).Select(typeId => compressed[typeId]));
    }
}
