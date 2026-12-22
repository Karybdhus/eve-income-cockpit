namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

/// <summary>
/// All schema migrations in order. Migrations are additive and never edited after release.
/// </summary>
public static class MigrationCatalog
{
    public static IReadOnlyList<Migration> All { get; } =
    [
        V001AppSettings.Migration,
        V002Characters.Migration,
        V003EsiCache.Migration,
        V004SyncRuns.Migration,
        V005Wallet.Migration,
        V006ManualAssignments.Migration,
        V007Assets.Migration,
        V008Contracts.Migration,
        V009TradingEvidence.Migration,
        V010FeeBasis.Migration,
        V011GroupNames.Migration,
        V012Industry.Migration,
        V013Mining.Migration,
        V014Consumption.Migration,
        V015Colonies.Migration,
        V016Corporation.Migration,
        V017Sessions.Migration,
        V018ConsumedBeforeTracking.Migration,
        V019StructureNameMisses.Migration,
        V020StructureFacts.Migration,
        V021Buyback.Migration,
        V022BuybackTolerance.Migration,
        V023ColonyCycles.Migration,
        V024EsiCacheBodies.Migration,
        V025Loyalty.Migration,
        V026LoyaltyOffers.Migration,
        V027DropPrices.Migration,
        V028OrderReadings.Migration,
    ];
}
