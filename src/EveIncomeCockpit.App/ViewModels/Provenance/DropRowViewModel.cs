using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using EveIncomeCockpit.App.Provenance;

namespace EveIncomeCockpit.App.ViewModels.Provenance;

/// <summary>
/// One drop in a list. Its origin can be set to a gift or loot (cost 0), a purchase for a total ISK amount, or goods
/// from an own character (no drop); the page reloads after a decision.
/// </summary>
public sealed partial class DropRowViewModel(DropRow row, Action<DropRow, bool>? decide = null, Action<DropRow, decimal>? setPrice = null) : ObservableObject
{
    public string Date { get; } = UiText.DateTime(row.Candidate.FirstSeen);

    public string Item { get; } = row.ItemName;

    public string Quantity { get; } = UiText.Quantity(row.Candidate.Quantity);

    public string Value { get; } = row.Value is { } value ? UiText.ShortIsk(value) : UiText.NoPrice;

    public string Paid { get; } = row.PaidPrice is { } paid ? UiText.DropBoughtFor(paid) : "";

    public bool IsBought { get; } = row.PaidPrice is not null;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BuyCommand))]
    private string _priceText = row.PaidPrice is { } price ? price.ToString("0", CultureInfo.InvariantCulture) : "";

    [RelayCommand]
    private void Edit()
    {
        IsEditing = !IsEditing;
    }

    [RelayCommand]
    private void Gift()
    {
        setPrice?.Invoke(row, 0m);
    }

    [RelayCommand(CanExecute = nameof(CanBuy))]
    private void Buy()
    {
        if (ParseIsk(PriceText) is { } total)
        {
            setPrice?.Invoke(row, total);
        }
    }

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

    private bool CanBuy()
    {
        return ParseIsk(PriceText) > 0m;
    }

    // Accepts a plain amount with any thousands separators ("12.500.000") or a short one with k, m or b ("12,5m").
    private static decimal? ParseIsk(string text)
    {
        var trimmed = text.Trim().ToUpperInvariant().Replace(" ", "", StringComparison.Ordinal);
        var factor = trimmed.EndsWith('K') ? 1_000m : trimmed.EndsWith('M') ? 1_000_000m : trimmed.EndsWith('B') ? 1_000_000_000m : 1m;
        var number = factor == 1m ? trimmed.Replace(".", "", StringComparison.Ordinal).Replace(",", "", StringComparison.Ordinal) : trimmed[..^1].Replace(',', '.');

        return decimal.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) && amount > 0m ? amount * factor : null;
    }
}
