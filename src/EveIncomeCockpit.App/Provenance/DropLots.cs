using System.Globalization;

using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// Turns detected drops into lots. A rejected one is none (it came from an own character). One with a price is a
/// purchase: the user's price wins, else ISK paid to someone else in a direct trade right before it; a price of 0
/// marks a gift. Every other one is found goods at cost 0 ("Loot/Event").
/// </summary>
public sealed class DropLots(
    IReadOnlyDictionary<(int TypeId, DateTimeOffset FirstSeen), (DropCandidate Candidate, bool Confirmed)> decisions,
    IReadOnlyDictionary<(int TypeId, DateTimeOffset FirstSeen), decimal> userPrices,
    IEnumerable<(DateTimeOffset At, decimal Paid)> payments,
    Func<int, decimal?> unitValue)
{
    public const string Prefix = "drop:";

    /// <param name="detected">Drops found across all characters; their lots are shared.</param>
    /// <param name="sharedPool">The pool of drops found across all characters.</param>
    /// <param name="tradingDetected">Drops found across the traders alone.</param>
    /// <param name="tradingPool">The traders' pool; null without traders.</param>
    public IEnumerable<Acquisition> Of(IReadOnlyList<DropCandidate> detected, string sharedPool, IReadOnlyList<DropCandidate> tradingDetected, string? tradingPool)
    {
        ArgumentNullException.ThrowIfNull(detected);
        ArgumentNullException.ThrowIfNull(tradingDetected);

        var shared = AutoDrops.Of(detected, decisions);
        var trading = tradingPool is null ? [] : AutoDrops.Of(tradingDetected, decisions);
        var prices = Prices([.. shared, .. trading]);

        return shared.Select(drop => Lot(drop, sharedPool, prices)).Concat(trading.Select(drop => Lot(drop, tradingPool!, prices)));
    }

    private Dictionary<(int, DateTimeOffset), decimal> Prices(IReadOnlyList<DropCandidate> kept)
    {
        var prices = DropPricing.Of(kept, payments, unitValue).ToDictionary(pair => pair.Key, pair => pair.Value);

        foreach (var (key, price) in userPrices)
        {
            prices[key] = price;
        }

        return prices;
    }

    private static Acquisition Lot(DropCandidate drop, string pool, Dictionary<(int, DateTimeOffset), decimal> prices)
    {
        var id = string.Create(CultureInfo.InvariantCulture, $"{Prefix}{drop.TypeId}:{drop.FirstSeen.UtcTicks}");

        if (prices.TryGetValue((drop.TypeId, drop.FirstSeen), out var price) && price > 0m)
        {
            return new Acquisition(id, drop.TypeId, drop.Quantity, price / drop.Quantity, drop.FirstSeen, LotOrigin.ContractPurchase) { Pool = pool };
        }

        return new Acquisition(id, drop.TypeId, drop.Quantity, 0m, drop.FirstSeen, LotOrigin.Drop) { Pool = pool };
    }
}
