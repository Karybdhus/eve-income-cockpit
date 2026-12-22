using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Core.Trading;

/// <summary>
/// What the readings of one order prove about its trades: how many units it can have traded by a moment, and whether
/// it could trade there and then at all. Without readings nothing is ruled out.
/// </summary>
internal sealed class OrderProgress(IReadOnlyCollection<OrderReading> readings)
{
    private const string StationRange = "station";

    /// <summary>The most units the order can have traded up to that moment.</summary>
    public long MostTradedBy(DateTimeOffset at, long volumeTotal)
    {
        var unitsStillLeft = readings
            .Where(reading => reading.State != MarketOrderState.Open || reading.LastSeen >= at)
            .Select(reading => reading.UnitsLeft)
            .DefaultIfEmpty(0)
            .Max();

        return volumeTotal - unitsStillLeft;
    }

    public bool WasClosedBefore(DateTimeOffset at)
    {
        return readings.Any(reading => reading.State != MarketOrderState.Open && reading.FirstSeen < at);
    }

    /// <summary>An order with station range only trades at its own station.</summary>
    public bool Reaches(long orderLocation, long tradeLocation)
    {
        return orderLocation == tradeLocation || !readings.Any(reading => reading.Range == StationRange);
    }
}
