namespace EveIncomeCockpit.Core.Sessions;

/// <summary>
/// Checks a new session before it is stored: it needs characters, a window that ends after it starts and lies not
/// in the future, and no clash with another session of the same characters.
/// </summary>
public static class SessionPlan
{
    public static SessionProblem? Check(ActivitySession planned, IReadOnlyList<ActivitySession> existing, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(planned);
        ArgumentNullException.ThrowIfNull(existing);

        if (planned.Members.Count == 0)
        {
            return SessionProblem.NoCharacters;
        }

        if (planned.Start > now || planned.End > now || planned.End <= planned.Start)
        {
            return SessionProblem.InvalidWindow;
        }

        return existing.Any(session => session.Id != planned.Id && session.ClashesWith(planned, now)) ? SessionProblem.Overlap : null;
    }
}

/// <summary>Why a session cannot be stored.</summary>
public enum SessionProblem
{
    NoCharacters,
    InvalidWindow,
    Overlap,
}
