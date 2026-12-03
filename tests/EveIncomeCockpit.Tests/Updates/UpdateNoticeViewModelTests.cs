using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.App.ViewModels;

namespace EveIncomeCockpit.Tests.Updates;

public sealed class UpdateNoticeViewModelTests
{
    private int _restarts;
    private readonly UpdateNoticeViewModel _notice;

    public UpdateNoticeViewModelTests()
    {
        _notice = new UpdateNoticeViewModel(() => _restarts++);
    }

    [Fact]
    public void A_downloaded_version_offers_a_restart_and_its_release_notes()
    {
        _notice.ShowResult(UpdateResult.ReadyAfterRestart("0.2.2"), reportEveryOutcome: false);

        Assert.True(_notice.IsVisible);
        Assert.Contains("0.2.2", _notice.Message, StringComparison.Ordinal);
        Assert.True(_notice.CanRestart);
        Assert.Equal(new Uri("https://github.com/Karybdhus/eve-income-cockpit/releases/tag/v0.2.2"), _notice.ReleaseNotesUrl);

        _notice.RestartCommand.Execute(null);
        Assert.Equal(1, _restarts);
    }

    [Fact]
    public void An_installed_update_is_reported_until_dismissed()
    {
        _notice.ShowInstalled("0.2.2");

        Assert.Equal(UiText.UpdateInstalled("0.2.2"), _notice.Message);
        Assert.True(_notice.CanDismiss);
        Assert.False(_notice.CanRestart);
        Assert.True(_notice.HasReleaseNotes);

        _notice.DismissCommand.Execute(null);
        Assert.False(_notice.IsVisible);
        Assert.False(_notice.HasReleaseNotes);
    }

    [Fact]
    public void Up_to_date_and_failures_stay_silent_in_normal_use()
    {
        _notice.ShowResult(UpdateResult.UpToDate, reportEveryOutcome: false);
        Assert.False(_notice.IsVisible);

        _notice.ShowResult(UpdateResult.CheckFailed, reportEveryOutcome: false);
        Assert.False(_notice.IsVisible);
    }

    [Fact]
    public void A_blocked_start_shows_every_outcome_of_the_check()
    {
        _notice.ShowChecking();
        Assert.Equal(UiText.UpdateChecking, _notice.Message);

        _notice.ShowResult(UpdateResult.UpToDate, reportEveryOutcome: true);
        Assert.Equal(UiText.UpdateNothingNewer, _notice.Message);

        _notice.ShowResult(UpdateResult.CheckFailed, reportEveryOutcome: true);
        Assert.Equal(UiText.UpdateCheckFailed, _notice.Message);

        _notice.ShowResult(UpdateResult.NotInstalled, reportEveryOutcome: true);
        Assert.False(_notice.IsVisible);
    }
}
