using EveIncomeCockpit.App;
using EveIncomeCockpit.App.ViewModels;

namespace EveIncomeCockpit.Tests.Updates;

public sealed class RecipeUpdateNoticeViewModelTests
{
    private int _downloads;

    [Fact]
    public void Nothing_is_shown_or_downloaded_before_a_newer_build_is_offered()
    {
        var notice = new RecipeUpdateNoticeViewModel(Record);

        Assert.False(notice.IsVisible);
        Assert.Equal(0, _downloads);
    }

    [Fact]
    public async Task The_download_starts_only_when_the_user_agrees()
    {
        var notice = new RecipeUpdateNoticeViewModel(Record);
        notice.Offer(3_772_124);

        Assert.Equal(UiText.RecipeUpdateOffered(3_772_124), notice.Message);
        Assert.True(notice.CanDownload);
        Assert.Equal(0, _downloads);

        await notice.DownloadCommand.ExecuteAsync(null);

        Assert.Equal(1, _downloads);
        Assert.Equal(RecipeUpdateState.Done, notice.State);
        Assert.Equal(UiText.RecipeUpdateDone(3_772_125), notice.Message);
        Assert.False(notice.CanDownload);
    }

    [Fact]
    public void Later_hides_the_offer_without_downloading()
    {
        var notice = new RecipeUpdateNoticeViewModel(Record);
        notice.Offer(3_772_124);

        notice.DismissCommand.Execute(null);

        Assert.False(notice.IsVisible);
        Assert.Equal(0, _downloads);
    }

    [Fact]
    public async Task A_failed_download_can_be_retried()
    {
        var notice = new RecipeUpdateNoticeViewModel((_, _) => throw new HttpRequestException("offline"));
        notice.Offer(3_772_124);

        await notice.DownloadCommand.ExecuteAsync(null);

        Assert.Equal(RecipeUpdateState.Failed, notice.State);
        Assert.Equal(UiText.RecipeUpdateFailed, notice.Message);
        Assert.True(notice.CanDownload);
    }

    // Installs a release one build later than offered, as when CCP published again in between.
    private Task<long> Record(IProgress<int> progress, CancellationToken cancellationToken)
    {
        _downloads++;

        return Task.FromResult(3_772_125L);
    }
}
