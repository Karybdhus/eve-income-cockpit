using EveIncomeCockpit.Core.Provenance;

namespace EveIncomeCockpit.App.Provenance;

/// <summary>
/// One item type owned today, split by origin (<see cref="StockSplit"/>). Cost is the known basis of the units
/// covered by lots; value is today's price for all of them.
/// </summary>
public sealed record StockRow(string ItemName, StockSplit Split, decimal? Cost, decimal? Value)
{
    public long Opening => Split.Opening;

    public long Bought => Split.Bought;

    public long Dropped => Split.Dropped;

    public long Produced => Split.Produced;

    public long Unexplained => Split.Unexplained;

    public long Quantity => Split.Quantity;
}
