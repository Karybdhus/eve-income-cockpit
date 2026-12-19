using System.Globalization;

using EveIncomeCockpit.Infrastructure.Esi;

namespace EveIncomeCockpit.Infrastructure.Sync;

/// <summary>
/// What a source gets for one character: the character and the ESI readers.
/// </summary>
public sealed record SyncSourceContext(string CharacterId, EsiClient Esi, EsiPageReader Pages)
{
    /// <summary>The character id as EVE numbers it.</summary>
    public long EveId => long.Parse(CharacterId, CultureInfo.InvariantCulture);
}
