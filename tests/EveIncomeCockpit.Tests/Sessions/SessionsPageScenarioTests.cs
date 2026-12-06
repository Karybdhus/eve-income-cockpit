using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Sessions;
using EveIncomeCockpit.App.ViewModels.Sessions;
using EveIncomeCockpit.Core.Sessions;
using EveIncomeCockpit.Core.Wallet;
using EveIncomeCockpit.Infrastructure.Characters;
using EveIncomeCockpit.Infrastructure.Sessions;
using EveIncomeCockpit.Infrastructure.Storage;
using EveIncomeCockpit.Infrastructure.Storage.Migrations;
using EveIncomeCockpit.Infrastructure.Wallet;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Sessions;

/// <summary>
/// "Now" moves. Alpha and Beta are connected; Alpha earns bounties of 1,000 at 18:20 and 600 at 19:40 on 9 Dec. The
/// page is driven like a user: tick characters, start, end, enter afterwards, delete.
/// </summary>
public sealed class SessionsPageScenarioTests : IDisposable
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 9, 18, 0, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _database = new();
    private readonly MovingClock _clock = new(Evening);
    private readonly SessionsPageViewModel _page;

    public SessionsPageScenarioTests()
    {
        new DatabaseMigrator(MigrationCatalog.All, new DatabaseBackup(_clock)).Migrate(_database.FilePath);
        _database.Execute("INSERT INTO characters (character_id, name, owner_hash, granted_scopes, is_connected, connected_at) VALUES "
            + "('1', 'Alpha', 'owner', '[]', 1, '2026-11-20T00:00:00Z'), ('2', 'Beta', 'owner', '[]', 1, '2026-11-20T00:00:00Z');");
        var wallet = new WalletStore(_database.FilePath);
        wallet.SaveJournal([Bounty(1, Evening.AddMinutes(20), 1_000m), Bounty(2, Evening.AddMinutes(100), 600m)]);

        var report = new SessionReport(new SessionStore(_database.FilePath), wallet, new CharacterStore(_database.FilePath, _clock), _clock);
        _page = new SessionsPageViewModel(report);
    }

    [Fact]
    public void A_started_session_runs_until_ended_and_then_keeps_its_result()
    {
        _page.Characters.Single(toggle => toggle.Name == "Alpha").IsSelected = true;
        _page.Name = "Haven";
        _page.StartCommand.Execute(null);

        _clock.Now = Evening.AddMinutes(30);
        _page.Refresh();
        var running = Assert.Single(_page.Running);
        Assert.Equal(UiText.Isk(1_000m), running.Earned);

        _clock.Now = Evening.AddHours(1);
        running.EndCommand.Execute(null);
        _clock.Now = Evening.AddHours(3);
        _page.Refresh();

        Assert.Empty(_page.Running);
        var finished = Assert.Single(_page.Finished);
        Assert.Equal("Haven", finished.Name);
        Assert.Equal(UiText.Isk(1_000m), finished.Earned);
        Assert.Equal(UiText.SessionPerHour(1_000m, 1_000m), finished.PerHour);
    }

    [Fact]
    public void An_entered_session_counts_its_window_and_a_clash_is_refused()
    {
        _clock.Now = Evening.AddHours(4);
        _page.Characters.Single(toggle => toggle.Name == "Alpha").IsSelected = true;
        _page.FromTime = "19:00";
        _page.ToTime = "20:00";
        _page.EnterCommand.Execute(null);

        Assert.False(_page.HasProblem);
        Assert.Equal(UiText.Isk(600m), Assert.Single(_page.Finished).Earned);

        _page.FromTime = "19:30";
        _page.ToTime = "21:00";
        _page.EnterCommand.Execute(null);

        Assert.Equal(UiText.SessionProblemText(SessionProblem.Overlap), _page.Problem);
        Assert.Single(_page.Finished);

        _page.Finished[0].DeleteCommand.Execute(null);

        Assert.True(_page.HasNoFinished);
    }

    [Fact]
    public void Starting_without_a_character_or_with_a_bad_time_explains_why()
    {
        _page.StartCommand.Execute(null);

        Assert.Equal(UiText.SessionProblemText(SessionProblem.NoCharacters), _page.Problem);

        _page.FromTime = "7 Uhr";
        _page.EnterCommand.Execute(null);

        Assert.Equal(UiText.InvalidSessionTime, _page.Problem);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static JournalEntry Bounty(long id, DateTimeOffset at, decimal amount)
    {
        return new JournalEntry(id, 1, at, "bounty_prizes", amount, null, null, null, null, null, "synthetic", null, null, null);
    }

    private sealed class MovingClock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }
}
