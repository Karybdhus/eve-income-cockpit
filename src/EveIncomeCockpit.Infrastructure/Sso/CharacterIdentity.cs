namespace EveIncomeCockpit.Infrastructure.Sso;

/// <summary>
/// The verified character behind an access token and the scopes CCP actually granted.
/// </summary>
public sealed record CharacterIdentity(
    string CharacterId,
    string Name,
    string OwnerHash,
    IReadOnlyList<string> GrantedScopes);
