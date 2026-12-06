using System.Globalization;

using EveIncomeCockpit.Core.Sessions;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Sessions;
using EveIncomeCockpit.Infrastructure.Wallet;

namespace EveIncomeCockpit.App.Sessions;

/// <summary>
/// Starts, enters, ends and deletes sessions and loads every session with its result from the stored journal.
/// </summary>
public sealed class SessionReport(SessionStore sessions, WalletStore wallet, CharacterStore characters, TimeProvider clock)
{
    public TimeProvider Clock => clock;

    public IReadOnlyDictionary<long, string> CharacterNames()
    {
        return characters.List().ToDictionary(character => long.Parse(character.CharacterId, CultureInfo.InvariantCulture), character => character.Name);
    }

    public IReadOnlyList<SessionResult> Load()
    {
        var all = sessions.All();
        var now = clock.GetUtcNow();

        if (all.Count == 0)
        {
            return [];
        }

        var ownIds = CharacterNames().Keys.ToHashSet();
        var journal = wallet.Journal(all.Min(session => session.Start), now.AddSeconds(1))
            .Select(entry => (entry, JournalClassifier.Classify(entry, ownIds)))
            .ToList();

        return all.Select(session => SessionResult.Of(session, journal, now)).ToList();
    }

    public SessionProblem? Start(string name, IReadOnlyList<long> members)
    {
        return Add(new ActivitySession(0, name, clock.GetUtcNow(), null, members));
    }

    public SessionProblem? Enter(string name, DateTimeOffset start, DateTimeOffset end, IReadOnlyList<long> members)
    {
        return Add(new ActivitySession(0, name, start, end, members));
    }

    public void End(long sessionId)
    {
        sessions.End(sessionId, clock.GetUtcNow());
    }

    public void Delete(long sessionId)
    {
        sessions.Delete(sessionId);
    }

    private SessionProblem? Add(ActivitySession planned)
    {
        if (SessionPlan.Check(planned, sessions.All(), clock.GetUtcNow()) is { } problem)
        {
            return problem;
        }

        sessions.Add(planned);

        return null;
    }
}
