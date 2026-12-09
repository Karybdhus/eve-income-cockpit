namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Picks one unit price per type: the Jita midpoint first, otherwise a positive CCP average price, and only without
/// either the single side of a one-sided Jita book. A lone order is easily far off (a lowball buy order on a capital,
/// a joke sell order on a blueprint), so it never overrides the average (user, 2026-12-09).
/// The adjusted price (an industry figure) is never a market price and is not accepted here.
/// A type without any of them stays unpriced instead of becoming 0.
/// </summary>
public sealed class PriceBook
{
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
                _prices[quote.TypeId] = new UnitPrice(quote.TypeId, midpoint, PriceSource.JitaMidpoint);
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
                _prices[quote.TypeId] = new UnitPrice(quote.TypeId, side, PriceSource.JitaOneSide);
            }
        }
    }

    public UnitPrice? Find(int typeId)
    {
        return _prices.GetValueOrDefault(typeId);
    }
}
