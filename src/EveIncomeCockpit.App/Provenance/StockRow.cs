namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// One item type owned today, split by origin. <see cref="Unexplained"/> is owned beyond every known lot
/// (industry, mining, an unconfirmed drop, a mixed contract). Cost is the known basis of the explained
/// units; value is today's price for all of them.
/// </summary>
public sealed record StockRow(string ItemName, long Opening, long Bought, long Dropped, long Unexplained, decimal? Cost, decimal? Value)
{
    public long Quantity => Opening + Bought + Dropped + Unexplained;
}
