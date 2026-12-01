using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.Infrastructure.Characters;

/// <summary>
/// A known character as stored locally. Tokens are not part of this record on purpose.
/// </summary>
public sealed record CharacterRecord(
    string CharacterId,
    string Name,
    string OwnerHash,
    IReadOnlyList<string> GrantedScopes,
    bool IsConnected,
    DateTimeOffset ConnectedAt,
    IReadOnlyList<DataModule> EnabledModules);
