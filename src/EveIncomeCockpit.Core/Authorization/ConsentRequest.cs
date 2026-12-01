namespace EveIncomeCockpit.Core.Authorization;

/// <summary>
/// The scopes to ask CCP for in one login. Built only through the two factory methods so that
/// no code path can request scopes up front (CCP developer agreement, incremental consent).
/// </summary>
public sealed class ConsentRequest
{
    private ConsentRequest(IReadOnlyList<string> scopes, string? boundCharacterId)
    {
        Scopes = scopes;
        BoundCharacterId = boundCharacterId;
    }

    public IReadOnlyList<string> Scopes { get; }

    /// <summary>The character that must log in again; null for a first login.</summary>
    public string? BoundCharacterId { get; }

    /// <summary>First login: identity only, no data scopes.</summary>
    public static ConsentRequest IdentityOnly()
    {
        return new ConsentRequest([], boundCharacterId: null);
    }

    /// <summary>
    /// Enabling a module for an existing character: its scopes plus everything already granted,
    /// because a new token replaces the old one and must not lose earlier consent.
    /// </summary>
    public static ConsentRequest ForModule(DataModule module, string characterId, IEnumerable<string> grantedScopes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(characterId);

        var known = ModuleScopes.AllKnown();
        var retained = grantedScopes.Where(known.Contains);
        var scopes = ModuleScopes.For(module).Concat(retained).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);

        return new ConsentRequest(scopes.ToList(), characterId);
    }
}
