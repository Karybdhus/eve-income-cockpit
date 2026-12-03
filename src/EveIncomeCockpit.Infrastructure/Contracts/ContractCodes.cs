using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.Infrastructure.Contracts;

/// <summary>
/// ESI's spelling of contract types and states, used in responses and in the database alike.
/// A value ESI adds later is read as unknown instead of rejecting the whole list.
/// </summary>
internal static class ContractCodes
{
    private static readonly Dictionary<string, ContractType> Types = new(StringComparer.Ordinal)
    {
        ["item_exchange"] = ContractType.ItemExchange,
        ["auction"] = ContractType.Auction,
        ["courier"] = ContractType.Courier,
        ["loan"] = ContractType.Loan,
        ["unknown"] = ContractType.Unknown,
    };

    private static readonly Dictionary<string, ContractStatus> States = new(StringComparer.Ordinal)
    {
        ["outstanding"] = ContractStatus.Outstanding,
        ["in_progress"] = ContractStatus.InProgress,
        ["finished_issuer"] = ContractStatus.FinishedIssuer,
        ["finished_contractor"] = ContractStatus.FinishedContractor,
        ["finished"] = ContractStatus.Finished,
        ["cancelled"] = ContractStatus.Cancelled,
        ["rejected"] = ContractStatus.Rejected,
        ["failed"] = ContractStatus.Failed,
        ["deleted"] = ContractStatus.Deleted,
        ["reversed"] = ContractStatus.Reversed,
        ["unknown"] = ContractStatus.Unknown,
    };

    public static ContractType ParseType(string code)
    {
        return Types.GetValueOrDefault(code, ContractType.Unknown);
    }

    public static ContractStatus ParseStatus(string code)
    {
        return States.GetValueOrDefault(code, ContractStatus.Unknown);
    }

    public static string Code(ContractType type)
    {
        return Types.First(pair => pair.Value == type).Key;
    }

    public static string Code(ContractStatus status)
    {
        return States.First(pair => pair.Value == status).Key;
    }
}
