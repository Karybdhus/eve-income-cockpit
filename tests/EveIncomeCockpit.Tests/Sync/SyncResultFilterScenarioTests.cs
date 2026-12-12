using EveIncomeCockpit.App;
using EveIncomeCockpit.App.ViewModels.Sync;
using EveIncomeCockpit.Core.Sync;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Tests.Sync;

/// <summary>
/// The filters of the sync results on a fixed run, switched like a user. Alpha (1) and Beta (2), nine steps:
/// Alpha journal succeeded, assets failed (network, message "HTTP 502"), contracts wait for a retry, orders partial,
/// industry jobs not permitted. Beta journal succeeded, assets lost the login, contracts pending, blueprints running.
/// Failed: 2 (both assets). Problems: 4 (Alpha assets, contracts, orders; Beta assets). Succeeded: 3. Open: 2.
/// </summary>
public sealed class SyncResultFilterScenarioTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<SyncStep> Steps =
    [
        Step("1", "wallet-journal", SyncStepStatus.Success),
        Step("1", "assets", SyncStepStatus.Error, "NetworkError", "HTTP 502"),
        Step("1", "contracts", SyncStepStatus.Error, "RateLimited", retryAt: Now.AddMinutes(5)),
        Step("1", "market-orders", SyncStepStatus.Partial),
        Step("1", "industry-jobs", SyncStepStatus.ScopeMissing),
        Step("2", "wallet-journal", SyncStepStatus.Success),
        Step("2", "assets", SyncStepStatus.AuthorizationMissing),
        Step("2", "contracts", SyncStepStatus.Pending),
        Step("2", "blueprints", SyncStepStatus.Running),
    ];

    private readonly SyncResultFilterViewModel _filter = new();

    public SyncResultFilterScenarioTests()
    {
        _filter.OfferCharacters([("2", "Beta"), ("1", "Alpha")]);
    }

    [Fact]
    public void Without_a_filter_every_step_shows_and_the_folds_stay_as_the_user_left_them()
    {
        var groups = Characters(_ => false);

        Assert.False(_filter.IsActive);
        Assert.False(_filter.ResetCommand.CanExecute(null));
        Assert.Equal(["1", "2"], groups.Select(group => group.CharacterId));
        Assert.Equal(9, groups.Sum(group => group.Steps.Count));
        Assert.All(groups, group => Assert.False(group.IsExpanded));
        Assert.Equal(9, Sources().Sum(group => group.Rows.Count));
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(2, 2)]
    [InlineData(3, 1)]
    [InlineData(4, 3)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    public void Every_status_choice_keeps_its_rows_in_the_run_and_the_data_state(int option, int expected)
    {
        _filter.SelectedStatus = _filter.StatusOptions[option];

        Assert.True(_filter.IsActive);
        Assert.Equal(expected, Characters(_ => false).Sum(group => group.Steps.Count));
        Assert.Equal(expected, Sources().Sum(group => group.Rows.Count));
    }

    [Fact]
    public void Failed_shows_both_lost_assets_opened_and_hides_the_rest()
    {
        _filter.SelectedStatus = _filter.StatusOptions[2];

        var groups = Characters(_ => false);

        Assert.All(groups, group => Assert.True(group.IsExpanded));
        Assert.Equal([UiText.SourceName("assets"), UiText.SourceName("assets")], groups.SelectMany(group => group.Steps).Select(row => row.Source));
        Assert.Equal(UiText.CharacterSyncSummary("Alpha", SyncProgress.Of(Steps.Take(5).Select(step => (step.Status, step.RetryAt is not null)))), groups[0].Summary);
    }

    [Fact]
    public void A_character_without_a_matching_row_disappears()
    {
        _filter.SelectedStatus = _filter.StatusOptions[3];

        var groups = Characters(_ => false);

        Assert.Equal("1", Assert.Single(groups).CharacterId);
        Assert.Equal(UiText.SourceName("contracts"), Assert.Single(groups[0].Steps).Source);
        Assert.Equal("Alpha", Assert.Single(Sources()).Name);
    }

    [Fact]
    public void Character_status_and_search_combine()
    {
        _filter.SelectedCharacter = _filter.CharacterOptions[2];
        Assert.Equal("Beta", _filter.SelectedCharacter.Label);
        Assert.Equal(4, Characters(_ => false).Sum(group => group.Steps.Count));

        _filter.SelectedStatus = _filter.StatusOptions[2];
        Assert.Equal(UiText.SourceName("assets"), Assert.Single(Assert.Single(Characters(_ => false)).Steps).Source);

        _filter.SelectedStatus = _filter.StatusOptions[0];
        _filter.Search = UiText.SourceName("blueprints").ToUpperInvariant();
        Assert.Equal(UiText.SourceName("blueprints"), Assert.Single(Assert.Single(Sources()).Rows).Source);
    }

    [Fact]
    public void The_search_also_finds_the_technical_message()
    {
        _filter.Search = " 502 ";

        var row = Assert.Single(Assert.Single(Characters(_ => false)).Steps);

        Assert.Equal("HTTP 502", row.Detail);
    }

    [Fact]
    public void Reset_clears_every_filter_and_notifies_once_per_change()
    {
        var changes = 0;
        _filter.Changed += (_, _) => changes++;
        _filter.Search = "assets";
        _filter.SelectedStatus = _filter.StatusOptions[1];
        _filter.SelectedCharacter = _filter.CharacterOptions[1];

        Assert.True(_filter.ResetCommand.CanExecute(null));
        _filter.ResetCommand.Execute(null);

        Assert.False(_filter.IsActive);
        Assert.Equal(6, changes);
        Assert.Equal(9, Characters(_ => false).Sum(group => group.Steps.Count));
    }

    [Fact]
    public void A_refresh_keeps_the_chosen_character_and_falls_back_when_it_left()
    {
        _filter.SelectedCharacter = _filter.CharacterOptions[2];
        _filter.SelectedCharacter = null!;
        Assert.Equal("2", _filter.SelectedCharacter.CharacterId);

        _filter.OfferCharacters([("1", "Alpha"), ("2", "Beta"), ("3", "Gamma")]);
        Assert.Equal("2", _filter.SelectedCharacter.CharacterId);
        Assert.Equal(4, _filter.CharacterOptions.Count);

        _filter.OfferCharacters([("1", "Alpha")]);
        Assert.Null(_filter.SelectedCharacter.CharacterId);
        Assert.False(_filter.IsActive);
    }

    [Fact]
    public void Folds_made_under_a_filter_do_not_replace_the_users_own()
    {
        var folds = new SyncFoldState();
        var shown = SyncResultGroups.Characters(Steps, NameOf, _filter, folds.OpenFor(_filter.IsActive, filterChanged: false));
        shown[0].IsExpanded = true;

        folds.Remember(shown);
        _filter.SelectedStatus = _filter.StatusOptions[1];
        shown = SyncResultGroups.Characters(Steps, NameOf, _filter, folds.OpenFor(_filter.IsActive, filterChanged: true));
        Assert.All(shown, group => Assert.True(group.IsExpanded));

        shown[1].IsExpanded = false;
        folds.Remember(shown);
        shown = SyncResultGroups.Characters(Steps, NameOf, _filter, folds.OpenFor(_filter.IsActive, filterChanged: false));
        Assert.Equal([true, false], shown.Select(group => group.IsExpanded));

        folds.Remember(shown);
        _filter.SelectedStatus = _filter.StatusOptions[0];
        shown = SyncResultGroups.Characters(Steps, NameOf, _filter, folds.OpenFor(_filter.IsActive, filterChanged: true));
        Assert.Equal([true, false], shown.Select(group => group.IsExpanded));
    }

    private static string NameOf(string id)
    {
        return id == "1" ? "Alpha" : "Beta";
    }

    private IReadOnlyList<SyncCharacterViewModel> Characters(Func<string, bool> isOpen)
    {
        return SyncResultGroups.Characters(Steps, NameOf, _filter, _filter.IsActive ? _ => true : isOpen);
    }

    private IReadOnlyList<SyncSourceGroupViewModel> Sources()
    {
        return SyncResultGroups.Sources(Steps.Select(step => new SyncSourceState(step, null)).ToList(), NameOf, _filter);
    }

    private static SyncStep Step(string character, string source, SyncStepStatus status, string? errorKind = null, string? message = null, DateTimeOffset? retryAt = null)
    {
        return new SyncStep(1, character, source, status, Now, errorKind, message, retryAt);
    }
}
