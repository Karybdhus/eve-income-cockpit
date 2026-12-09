namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Picks one unit price per type: the Jita midpoint first, otherwise a positive CCP average price, and only without
/// either the single side of a one-sided Jita book. A lone order is easily far off (a lowball buy order on a capital,
/// a joke sell order on a blueprint), so it never overrides the average (user, 2026-12-09).
/// The adjusted price (an industry figure) is never a market price and is not accepted here.
/// A type without any of them stays unpriced instead of becoming 0.
/// A one-sided price, and a midpoint whose CCP average lies far outside the Jita book, is flagged as doubtful but
/// still used: Jita stays the market (user, 2026-12-07), the flag only tells the user which item to check
/// (user, 2026-12-09). An average near or inside a wide gap means real trades fill it (e.g. tracking enhancers sold
/// by the thousand), so a wide spread alone is never flagged.
/// </summary>
public sealed class PriceBook
{
    // An average more than this factor below the best bid or above the best ask flags the midpoint.
    private const decimal DoubtfulFactor = 3m;

    private readonly Dictionary<int, UnitPrice> _prices = [];

    public PriceBook(IEnumerable<JitaQuote> jita, IReadOnlyDictionary<int, decimal> ccpAverages)
    {
        ArgumentNullException.ThrowIfNull(jita);
        ArgumentNullException.ThrowIfNull(ccpAverages);

        var quotes = jita.ToList();

        foreach (var quote in quotes)
        {
            if (quote.Midpoint is { } midpoint)
            {
                var doubtful = IsDoubtful(quote, ccpAverages.GetValueOrDefault(quote.TypeId));
                _prices[quote.TypeId] = new UnitPrice(quote.TypeId, midpoint, PriceSource.JitaMidpoint, doubtful);
            }
        }

        foreach (var (typeId, average) in ccpAverages)
        {
            if (average > 0m && !_prices.ContainsKey(typeId))
            {
                _prices[typeId] = new UnitPrice(typeId, average, PriceSource.CcpAverage);
            }
        }

        foreach (var quote in quotes)
        {
            if (quote.OneSide is { } side && !_prices.ContainsKey(quote.TypeId))
            {
                _prices[quote.TypeId] = new UnitPrice(quote.TypeId, side, PriceSource.JitaOneSide, IsDoubtful: true);
            }
        }
    }

    private static bool IsDoubtful(JitaQuote quote, decimal average)
    {
        return average > 0m && (average * DoubtfulFactor < quote.BestBid || average > quote.BestAsk * DoubtfulFactor);
    }

    public UnitPrice? Find(int typeId)
    {
        return _prices.GetValueOrDefault(typeId);
    }
}
