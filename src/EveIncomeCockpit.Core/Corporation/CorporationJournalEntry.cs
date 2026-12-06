namespace EveIncomeCockpit.Core.Corporation;

/// <summary>
/// One entry of a corporation wallet division. Corporation money is never personal income.
/// </summary>
public sealed record CorporationJournalEntry(
    long Id,
    long CorporationId,
    int Division,
    DateTimeOffset Date,
    string RefType,
    decimal? Amount,
    long? FirstPartyId,
    long? SecondPartyId,
    string Description)
{
    /// <summary>A transfer between two divisions of the same corporation moves money, it neither earns nor spends it.</summary>
    public bool IsInternal => FirstPartyId == CorporationId && SecondPartyId == CorporationId;
}
