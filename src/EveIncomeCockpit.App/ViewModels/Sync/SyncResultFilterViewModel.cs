using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EveIncomeCockpit.App.ViewModels.Sync;

/// <summary>
/// The column filters of the sync results: a search over source, status and message, one character and one
/// status group. The current run and the data state share it, so a filter stays when the user switches tabs.
/// </summary>
public sealed partial class SyncResultFilterViewModel : ObservableObject
{
    private SyncCharacterFilterOption _selectedCharacter = SyncCharacterFilterOption.Everyone;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsActive))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    private string _search = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsActive))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    private SyncStatusFilterOption _selectedStatus;

    [ObservableProperty]
    private IReadOnlyList<SyncCharacterFilterOption> _characterOptions = [SyncCharacterFilterOption.Everyone];

    public SyncResultFilterViewModel()
    {
        StatusOptions = SyncStatusFilterOption.All;
        _selectedStatus = StatusOptions[0];
    }

    /// <summary>Raised after any filter changed.</summary>
    public event EventHandler? Changed;

    public IReadOnlyList<SyncStatusFilterOption> StatusOptions { get; }

    // Written by hand: the combo box sends null while its list is replaced, which must not drop the choice.
    public SyncCharacterFilterOption SelectedCharacter
    {
        get => _selectedCharacter;
        set
        {
            if (value is null || value == _selectedCharacter)
            {
                return;
            }

            SetProperty(ref _selectedCharacter, value);
            OnPropertyChanged(nameof(IsActive));
            ResetCommand.NotifyCanExecuteChanged();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool IsActive => Search.Trim().Length > 0 || SelectedStatus != StatusOptions[0] || SelectedCharacter.CharacterId is not null;

    public bool Matches(ISyncResultRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return SelectedCharacter.Matches(row) && SelectedStatus.Matches(row) && MatchesSearch(row);
    }

    /// <summary>
    /// Offers the characters of the shown data, sorted by name. The list is only replaced when it changed, so the
    /// open combo box does not flicker on every refresh; a chosen character that left the data falls back to all.
    /// </summary>
    public void OfferCharacters(IEnumerable<(string CharacterId, string Name)> characters)
    {
        ArgumentNullException.ThrowIfNull(characters);

        List<SyncCharacterFilterOption> options =
        [
            SyncCharacterFilterOption.Everyone,
            .. characters.OrderBy(character => character.Name, StringComparer.CurrentCulture)
                .Select(character => new SyncCharacterFilterOption(character.CharacterId, character.Name)),
        ];

        if (options.SequenceEqual(CharacterOptions))
        {
            return;
        }

        var selected = SelectedCharacter;
        CharacterOptions = options;
        SelectedCharacter = options.Find(option => option.CharacterId == selected.CharacterId) ?? options[0];
        OnPropertyChanged(nameof(SelectedCharacter));
    }

    partial void OnSearchChanged(string value)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    partial void OnSelectedStatusChanged(SyncStatusFilterOption value)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand(CanExecute = nameof(IsActive))]
    private void Reset()
    {
        Search = "";
        SelectedStatus = StatusOptions[0];
        SelectedCharacter = SyncCharacterFilterOption.Everyone;
    }

    private bool MatchesSearch(ISyncResultRow row)
    {
        var search = Search.Trim();

        return search.Length == 0
            || row.Source.Contains(search, StringComparison.CurrentCultureIgnoreCase)
            || row.Status.Contains(search, StringComparison.CurrentCultureIgnoreCase)
            || (row.Detail?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false);
    }
}
