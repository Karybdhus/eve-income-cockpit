using EveIncomeCockpit.Core.Corporation;

namespace EveIncomeCockpit.App.Corporation;

/// <summary>
/// The corporation page for one corporation and period. Corporations appear only while a connected character's latest
/// role check grants finance access; their money is never personal income.
/// </summary>
public sealed record CorporationReportResult(
    IReadOnlyList<CorporationChoice> Corporations,
    CorporationChoice? Selected,
    IReadOnlyList<CorporationDivision> Divisions,
    CorporationSummary Summary,
    IReadOnlyList<CorporationJournalEntry> Latest)
{
    /// <summary>Total of all divisions; null while any division balance is unknown.</summary>
    public decimal? TotalBalance => Divisions.Count > 0 && Divisions.All(division => division.Balance is not null) ? Divisions.Sum(division => division.Balance!.Value) : null;
}

/// <summary>A corporation the page can show, with the characters whose roles grant access.</summary>
public sealed record CorporationChoice(long CorporationId, string Name, IReadOnlyList<string> GrantedBy);
