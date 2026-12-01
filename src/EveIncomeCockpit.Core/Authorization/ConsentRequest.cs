namespace EveIncomeCockpit.Core.Authorization;

/// <summary>
/// The scopes to ask CCP for in one login. Built only through the two factory methods so that
/// no code path can request scopes the user did not select a module for (CCP developer agreement).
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
    /// "Grant permissions" for a connected character: exactly the scopes of its selected modules,
    /// all in one login. The new token replaces the old one, so deselected modules lose their scopes.
    /// </summary>
    public static ConsentRequest ForSelectedModules(IEnumerable<DataModule> selected, string characterId)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentException.ThrowIfNullOrWhiteSpace(characterId);

        return new ConsentRequest(ModuleScopes.RequiredFor(selected), characterId);
    }
}
