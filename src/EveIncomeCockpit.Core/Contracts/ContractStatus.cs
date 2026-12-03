namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// The contract states ESI reports. A status alone never proves that money was paid.
/// </summary>
public enum ContractStatus
{
    Unknown,
    Outstanding,
    InProgress,
    FinishedIssuer,
    FinishedContractor,
    Finished,
    Cancelled,
    Rejected,
    Failed,
    Deleted,
    Reversed,
}
