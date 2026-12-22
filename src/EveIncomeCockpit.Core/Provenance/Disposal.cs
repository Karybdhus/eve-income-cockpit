namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// A quantity of one item type that left through a sale at one moment, from the seller's pool.
/// </summary>
public sealed record Disposal(string SaleId, int TypeId, long Quantity, DateTimeOffset At)
{
    public string Pool { get; init; } = LotPools.Shared;

    /// <summary>The selling character; null when no character sells (recorded consumption).</summary>
    public long? Seller { get; init; }

    /// <summary>Industry materials: bought units go before free ones (opening stock, mining, drops), each oldest first.</summary>
    public bool BoughtFirst { get; init; }
}
