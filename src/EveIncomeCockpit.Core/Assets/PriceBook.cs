namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// Picks one unit price per type: the most precise active Jita price, i.e. the midpoint of a two-sided book or the
/// only side of a one-sided one, even when it is far off the CCP average; outliers level out over time (user,
/// 2026-12-09). The CCP average is only used for types without any Jita order, and for types whose Jita orders
/// say nothing about their value (<see cref="NoJitaPriceTypes"/>), whose Jita orders are ignored.
/// The adjusted price (an industry figure) is never a market price and is not accepted here.
/// A type without any of them stays unpriced instead of becoming 0.
/// A single item can carry its own price that beats its type's: a researched blueprint original priced from public
/// contracts at exactly its ME/TE (user, 2026-12-10).
/// </summary>
public sealed class PriceBook
{
    private readonly Dictionary<int, UnitPrice> _prices = [];
    private readonly IReadOnlyDictionary<long, UnitPrice> _itemPrices;

    public PriceBook(
        IEnumerable<JitaQuote> jita,
        IReadOnlyDictionary<int, decimal> ccpAverages,
        IReadOnlySet<int>? notSoldInJita = null,
        IReadOnlyDictionary<long, UnitPrice>? itemPrices = null)
    {
        _itemPrices = itemPrices ?? new Dictionary<long, UnitPrice>();

        ArgumentNullException.ThrowIfNull(jita);
        ArgumentNullException.ThrowIfNull(ccpAverages);

        var quotes = jita.Where(quote => notSoldInJita?.Contains(quote.TypeId) != true).ToList();

        foreach (var quote in quotes)
        {
            if (quote.Midpoint is { } midpoint)
            {
                _prices[quote.TypeId] = new UnitPrice(quote.TypeId, midpoint, PriceSource.JitaMidpoint);
            }
        }

        foreach (var quote in quotes)
        {
            if (quote.OneSide is { } side && !_prices.ContainsKey(quote.TypeId))
            {
                _prices[quote.TypeId] = new UnitPrice(quote.TypeId, side, PriceSource.JitaOneSide);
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

    /// <summary>The item's own price when it has one, otherwise its type's.</summary>
    public UnitPrice? Find(AssetItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return _itemPrices.GetValueOrDefault(item.ItemId) ?? Find(item.TypeId);
    }
}
