namespace EveIncomeCockpit.Core.Provenance;

/// <summary>
/// Matches unused lots to what is actually owned today. Items used up without a sale (industry, losses,
/// consumption) leave no record, so lots beyond today's quantity are dropped oldest first, the same order
/// FIFO uses for sales. A type owned today beyond its lots stays unexplained instead of being invented.
/// </summary>
public static class Holdings
{
    public static IReadOnlyList<Acquisition> Trim(IReadOnlyList<Acquisition> remaining, IReadOnlyDictionary<int, long> ownedToday)
    {
        ArgumentNullException.ThrowIfNull(remaining);
        ArgumentNullException.ThrowIfNull(ownedToday);

        var trimmed = new List<Acquisition>();

        foreach (var lots in remaining.GroupBy(lot => lot.TypeId))
        {
            var left = ownedToday.GetValueOrDefault(lots.Key);

            foreach (var lot in lots.OrderByDescending(lot => lot.At).ThenByDescending(lot => lot.SourceId, StringComparer.Ordinal))
            {
                var kept = Math.Min(left, lot.Quantity);

                if (kept > 0)
                {
                    trimmed.Add(lot with { Quantity = kept });
                    left -= kept;
                }
            }
        }

        return trimmed;
    }
}
