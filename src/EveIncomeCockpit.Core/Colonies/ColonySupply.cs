namespace EveIncomeCockpit.Core.Colonies;

/// <summary>
/// Estimates how long the stored inputs of a colony feed its running factories. Every input is balanced on its own:
/// stock in any pin, minus what the factories use, plus what running extractors and the colony's own factories add.
/// Extractor supply stops at the extractor's end. Storage limits and the routing between pins are left out.
/// </summary>
public static class ColonySupply
{
    /// <returns>The moment the first input runs out, null when none does, and that input.</returns>
    public static (DateTimeOffset? Until, int? TypeId) Estimate(Colony colony, IReadOnlyList<PlanetSchematic> running)
    {
        ArgumentNullException.ThrowIfNull(colony);
        ArgumentNullException.ThrowIfNull(running);

        var stock = colony.Pins.SelectMany(pin => pin.Contents).GroupBy(content => content.TypeId)
            .ToDictionary(group => group.Key, group => (decimal)group.Sum(content => content.Amount));
        var made = running.GroupBy(schematic => schematic.Output.TypeId)
            .ToDictionary(group => group.Key, group => group.Sum(schematic => schematic.PerHour(schematic.Output.Quantity)));
        var extractors = colony.Pins
            .Where(pin => pin.IsExtractor && pin.Extraction is not null && pin.ExpiryTime > colony.LastUpdate)
            .ToList();
        (double Hours, int TypeId)? shortest = null;

        foreach (var input in running.SelectMany(schematic => schematic.Inputs.Select(item => (item.TypeId, PerHour: schematic.PerHour(item.Quantity))))
            .GroupBy(item => item.TypeId))
        {
            var hours = HoursLeft(
                stock.GetValueOrDefault(input.Key),
                input.Sum(item => item.PerHour) - made.GetValueOrDefault(input.Key),
                extractors.Where(pin => pin.ProductTypeId == input.Key).ToList(),
                colony.LastUpdate);

            if (hours is { } left && (shortest is null || left < shortest.Value.Hours))
            {
                shortest = (left, input.Key);
            }
        }

        return shortest is { } found ? (colony.LastUpdate.AddHours(found.Hours), found.TypeId) : (null, null);
    }

    // Two phases: while the extractors run they add their yield; after the earliest end only the rest is left.
    private static double? HoursLeft(decimal stock, decimal netUse, List<ColonyPin> extractors, DateTimeOffset update)
    {
        var extracted = extractors.Sum(pin => pin.Extraction!.PerHour);

        if (extracted == 0m)
        {
            return netUse > 0m ? (double)(stock / netUse) : null;
        }

        var withExtraction = netUse - extracted;
        var extractionHours = (decimal)(extractors.Min(pin => pin.ExpiryTime!.Value) - update).TotalHours;

        if (withExtraction > 0m && stock / withExtraction <= extractionHours)
        {
            return (double)(stock / withExtraction);
        }

        var stockAtEnd = stock - (withExtraction * extractionHours);

        return netUse > 0m ? (double)(extractionHours + (stockAtEnd / netUse)) : null;
    }
}
