using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// What a source gets for one character: the character and the ESI readers.
/// </summary>
public sealed record SyncSourceContext(string CharacterId, EsiClient Esi, EsiPageReader Pages);
