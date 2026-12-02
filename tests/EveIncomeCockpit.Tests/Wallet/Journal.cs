using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Tests.Wallet;

/// <summary>
/// Builds synthetic journal entries for tests. Character 1 and 2 are the user's own characters.
/// </summary>
internal static class Journal
{
    public static readonly HashSet<long> Own = [1, 2];

    public static JournalEntry Entry(
        string refType,
        decimal? amount,
        long id = 1,
        long owner = 1,
        long? firstParty = null,
        long? secondParty = null,
        long? contextId = null,
        string? contextIdType = null)
    {
        return new JournalEntry(id, owner, new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero), refType, amount, null,
            firstParty, secondParty, contextId, contextIdType, "synthetic", null, null, null);
    }
}
