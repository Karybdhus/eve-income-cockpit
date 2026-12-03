namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Picks one unit price per type: the Jita midpoint first, otherwise a positive CCP average price.
/// The adjusted price (an industry figure) is never a market price and is not accepted here.
/// A type without either stays unpriced instead of becoming 0.
/// </summary>
public sealed class PriceBook
{
    private readonly Dictionary<int, UnitPrice> _prices = [];

    public PriceBook(IEnumerable<JitaQuote> jita, IReadOnlyDictionary<int, decimal> ccpAverages)
    {
        ArgumentNullException.ThrowIfNull(jita);
        ArgumentNullException.ThrowIfNull(ccpAverages);

        foreach (var quote in jita)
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
    }

    public UnitPrice? Find(int typeId)
    {
        return _prices.GetValueOrDefault(typeId);
    }
}
