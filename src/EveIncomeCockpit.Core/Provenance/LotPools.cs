namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Which purchases may cover which sales. Opening stock and drops are shared by all characters, because goods move
/// between them by direct trade, which ESI does not show. Purchases belong to the trading characters together or
/// to the single character that bought them, so a miner's ore never uses up the ore a trader bought.
/// </summary>
public sealed class LotPools(IReadOnlySet<long> tradingCharacterIds)
{
    public const string Shared = "shared";

    private const string Trading = "trading";

    public string Of(long characterId)
    {
        return tradingCharacterIds.Contains(characterId) ? Trading : "character:" + characterId.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
