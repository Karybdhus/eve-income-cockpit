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
    bool IsManualPurpose);

/// <summary>One item line of a contract: name, quantity, whether it is offered or asked for, and today's value.</summary>
public sealed record ContractDetailItem(string Name, long Quantity, bool IsIncluded, decimal? Value);
