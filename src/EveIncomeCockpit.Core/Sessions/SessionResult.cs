using EveIncomeCockpit.Core.Wallet;

namespace EveIncomeCockpit.Core.Sessions;

/// <summary>
/// What a session earned: the bounties its characters were paid inside the window, net of the bounty taxes booked
/// with them, per hour and per character hour. ESS payouts in the window are shown apart: the bank pays late, so a
/// payout may belong to an earlier session and never counts as the session's own income. Without any bounty the
/// result is unknown, not 0.
/// </summary>
public sealed record SessionResult(ActivitySession Session, TimeSpan Duration, decimal? NetBounties, int BountyPayments, decimal EssInWindow)
{
    public decimal? PerHour => NetBounties is { } net && Duration.TotalHours > 0 ? net / (decimal)Duration.TotalHours : null;

    public decimal? PerCharacterHour => PerHour / Session.Members.Count;

    public static SessionResult Of(ActivitySession session, IEnumerable<(JournalEntry Entry, JournalClassification Classification)> journal, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(journal);

        var members = session.Members.ToHashSet();
        var inWindow = journal
            .Where(item => members.Contains(item.Entry.OwnerCharacterId) && session.Contains(item.Entry.Date, now))
            .Where(item => item.Classification.Quality == EvidenceQuality.Measured && item.Entry.Amount is not null)
            .ToList();
        var bounties = inWindow.Where(item => item.Classification.Category is JournalCategory.RattingBounty or JournalCategory.RattingTax).ToList();
        var ess = inWindow.Where(item => item.Classification.Category == JournalCategory.EssRealized).Sum(item => item.Entry.Amount!.Value);

        return new SessionResult(
            session,
            session.EndOr(now) - session.Start,
            bounties.Count == 0 ? null : bounties.Sum(item => item.Entry.Amount!.Value),
            bounties.Count(item => item.Classification.Category == JournalCategory.RattingBounty),
            ess);
    }
}
