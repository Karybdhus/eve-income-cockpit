using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.Core.Mining;

/// <summary>
/// What was mined in a period: units and their estimated value by day, ore type and character. The value is an
/// estimate at today's price, wealth and never income: mining earns only when the ore is sold. A type without a
/// price leaves its value unknown, and the totals say how many units that affects instead of counting them as 0.
/// </summary>
public sealed record MiningSummary(
    IReadOnlyList<MiningDay> Days,
    IReadOnlyList<MinedAmount> ByType,
    IReadOnlyList<MinedAmount> ByCharacter,
    long Units,
    decimal EstimatedValue,
    long UnitsWithoutPrice)
{
    public int CharacterCount => ByCharacter.Count;

    public static MiningSummary Of(IEnumerable<MiningEntry> entries, ReportingPeriod period, Func<int, decimal?> unitPrice)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(unitPrice);

        var inPeriod = entries.Where(entry => period.Contains(entry.DayStart)).ToList();
        decimal? ValueOf(MiningEntry entry) => unitPrice(entry.TypeId) * entry.Quantity;

        return new MiningSummary(
            inPeriod.GroupBy(entry => entry.Date).OrderBy(group => group.Key)
                .Select(group => new MiningDay(group.Key, group.Sum(entry => ValueOf(entry) ?? 0m), group.Sum(entry => entry.Quantity)))
                .ToList(),
            Amounts(inPeriod, entry => entry.TypeId, ValueOf),
            Amounts(inPeriod, entry => entry.CharacterId, ValueOf),
            inPeriod.Sum(entry => entry.Quantity),
            inPeriod.Sum(entry => ValueOf(entry) ?? 0m),
            inPeriod.Where(entry => ValueOf(entry) is null).Sum(entry => entry.Quantity));
    }

    private static List<MinedAmount> Amounts(List<MiningEntry> entries, Func<MiningEntry, long> key, Func<MiningEntry, decimal?> valueOf)
    {
        return entries
            .GroupBy(key)
            .Select(group => new MinedAmount(
                group.Key,
                group.Sum(entry => entry.Quantity),
                group.All(entry => valueOf(entry) is not null) ? group.Sum(entry => valueOf(entry)!.Value) : null))
            .OrderByDescending(amount => amount.Value ?? 0m)
            .ThenByDescending(amount => amount.Units)
            .ToList();
    }
}

/// <summary>Units mined on one day and their estimated value (units without a price add nothing).</summary>
public sealed record MiningDay(DateOnly Date, decimal EstimatedValue, long Units);

/// <summary>Units mined of one ore type or by one character; the value is unknown when a price is missing.</summary>
public sealed record MinedAmount(long Key, long Units, decimal? Value);
