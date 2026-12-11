using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Provenance;

namespace EveIncomeCockpit.App.ViewModels.Provenance;

/// <summary>
/// One drop in a list. A drop can be marked as none and a rejected one restored; the page reloads after a decision.
/// </summary>
public sealed partial class DropRowViewModel(DropRow row, Action<DropRow, bool>? decide = null)
{
    public string Date { get; } = UiText.DateTime(row.Candidate.FirstSeen);

    public string Item { get; } = row.ItemName;

    public string Quantity { get; } = UiText.Quantity(row.Candidate.Quantity);

    public string Value { get; } = row.Value is { } value ? UiText.ShortIsk(value) : UiText.NoPrice;

    [RelayCommand]
    private void Confirm()
    {
        decide?.Invoke(row, true);
    }

    [RelayCommand]
    private void Reject()
    {
        decide?.Invoke(row, false);
    }
}
