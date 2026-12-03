namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// One personal contract as ESI last reported it. Money values stay null where ESI sent none.
/// </summary>
public sealed record Contract(
    long ContractId,
    ContractType Type,
    ContractStatus Status,
    long IssuerId,
    long IssuerCorporationId,
    long AssigneeId,
    long AcceptorId,
    bool ForCorporation,
    decimal? Price,
    decimal? Reward,
    decimal? Collateral,
    DateTimeOffset DateIssued,
    DateTimeOffset DateExpired,
    DateTimeOffset? DateCompleted,
    long? StartLocationId,
    string Title)
{
    public bool IsOpen => Status is ContractStatus.Outstanding or ContractStatus.InProgress;
}
