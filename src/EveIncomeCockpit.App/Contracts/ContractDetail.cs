using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// Everything the contract detail shows: the contract itself, its items with today's value, the proven
/// payment and how the receipt counts as income. Values stay null where unknown, never 0.
/// </summary>
public sealed record ContractDetail(
    ContractView View,
    string Partner,
    IReadOnlyList<ContractDetailItem> Items,
    string? PaidBy,
    ContractIncome? Income,
    bool IsManualPurpose)
{
    /// <summary>The percent of the Jita value the read Janice appraisal of the title asks for, when one was read.</summary>
    public decimal? AppraisalShare { get; init; }
}

/// <summary>One item line of a contract: name, quantity, whether it is offered or asked for, and today's value.</summary>
public sealed record ContractDetailItem(string Name, long Quantity, bool IsIncluded, decimal? Value)
{
    /// <summary>The lines of a contract's items, the most valuable first; unknown types keep their id as name.</summary>
    public static List<ContractDetailItem> Of(IEnumerable<ContractItem> items, IReadOnlyDictionary<int, ItemType> types, PriceBook prices)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(prices);

        return items.Select(item => new ContractDetailItem(NameOf(item.TypeId, types), item.Quantity, item.IsIncluded, prices.Find(item.TypeId)?.Price * item.Quantity))
            .OrderByDescending(item => item.Value ?? -1m)
            .ToList();
    }

    private static string NameOf(int typeId, IReadOnlyDictionary<int, ItemType> types)
    {
        return types.TryGetValue(typeId, out var type) ? type.Name(UiText.IsGerman) : typeId.ToString(CultureInfo.InvariantCulture);
    }
}
