using EveIncomeCockpit.Core.Contracts;
using EveIncomeCockpit.Core.Income;

namespace EveIncomeCockpit.App.Contracts;

/// <summary>
/// One contract as the contract page lists it. Paid is null while no payment is proven; the income
/// category is null when the contract is no income or its items are unknown. Content is a short summary of the
/// items and Kind its sort of goods; the partner says who is on the other side. Costs are the contract's fees and,
/// for a courier job the user gave to someone else, the reward paid.
/// </summary>
public sealed record ContractListRow(
    long ContractId,
    DateTimeOffset Issued,
    ContractPurpose Purpose,
    ContractStatus Status,
    string Characters,
    decimal? Amount,
    decimal? Paid,
    bool IsPaymentConflict,
    bool IsPending,
    IncomeCategory? Category,
    bool IsMixed,
    bool ItemsUnknown,
    string Content,
    string Partner,
    ContractContent? Kind,
    decimal? Collateral,
    decimal Costs,
    ContractDetail Detail);
