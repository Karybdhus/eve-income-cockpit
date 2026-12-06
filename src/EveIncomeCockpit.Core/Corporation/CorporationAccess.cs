namespace EveIncomeCockpit.Core.Corporation;

/// <summary>
/// The result of the latest role check of one character: its corporation and whether it may read the finances.
/// A failed check or a refused request withdraws the access until the next successful check.
/// </summary>
public sealed record CorporationAccess(long CharacterId, long CorporationId, string CorporationName, IReadOnlyList<string> Roles, bool OpensFinances, DateTimeOffset CheckedAt)
{
    public bool IsDirector => CorporationRoles.IsDirector(Roles);
}
