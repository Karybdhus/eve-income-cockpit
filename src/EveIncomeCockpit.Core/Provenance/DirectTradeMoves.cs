namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// ESI records a direct trade only as a journal entry without items, so the items are read from the asset scans of
/// both characters around it: what one character lost and the other gained of the same type in that span moved
/// between them. The smaller of both changes counts, so a sale or a purchase on only one side is never taken for a
/// trade.
/// </summary>
public static class DirectTradeMoves
{
    public static IReadOnlyList<ItemMove> Between(long first, StockBracket firstStock, long second, StockBracket secondStock, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(firstStock);
        ArgumentNullException.ThrowIfNull(secondStock);

        var typeIds = firstStock.BeforeQuantities.Keys.Concat(firstStock.AfterQuantities.Keys).Distinct().OrderBy(typeId => typeId);
        var moves = new List<ItemMove>();

        foreach (var typeId in typeIds)
        {
            var firstChange = firstStock.Change(typeId);
            var secondChange = secondStock.Change(typeId);

            if (firstChange < 0 && secondChange > 0)
            {
                moves.Add(new ItemMove(first, second, typeId, Math.Min(-firstChange, secondChange), at));
            }
            else if (secondChange < 0 && firstChange > 0)
            {
                moves.Add(new ItemMove(second, first, typeId, Math.Min(-secondChange, firstChange), at));
            }
        }

        return moves;
    }
}
