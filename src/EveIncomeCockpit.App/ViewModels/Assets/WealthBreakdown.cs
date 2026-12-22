using EveIncomeCockpit.App.Assets;
using EveIncomeCockpit.App.Charts;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;

namespace EveIncomeCockpit.App.ViewModels.Assets;

/// <summary>
/// Turns combined wealth into tiles, pie slices and legend lines. Pending sell orders are a tile, not a
/// slice: they are not secured wealth. An incomplete total is labelled and shows only its known part.
/// </summary>
public static class WealthBreakdown
{
    public static IReadOnlyList<KpiTileViewModel> Tiles(WealthTotal total, PendingWealth pending)
    {
        ArgumentNullException.ThrowIfNull(total);
        ArgumentNullException.ThrowIfNull(pending);

        var secured = total.Secured is { } value
            ? new KpiTileViewModel(UiText.SecuredWealth, UiText.Isk(value), UiText.SecuredWealthNote)
            : new KpiTileViewModel(UiText.SecuredWealth, UiText.NotFetched, Incomplete(total)) { Hint = Incomplete(total) };
        var wallet = total.Slices.TryGetValue(WealthCategory.Wallet, out var balance) ? UiText.Isk(balance) : UiText.NotFetched;

        return
        [
            secured,
            PendingTile(pending),
            new KpiTileViewModel(UiText.WalletBalance, wallet, UiText.WalletBalanceNote).ExplainedBy(UiText.NotFetchedReason(DataModule.Income)),
            new(UiText.UnpricedItems, UiText.Quantity(total.UnpricedStacks), UiText.UnpricedItemsNote, UiText.UnpricedBlueprints(total.Blueprints)),
        ];
    }

    /// <summary>
    /// What is offered for sale, the same tile on the overview and the wealth page. Open contracts add to the sell
    /// orders once read; before that the tile says it lacks them instead of guessing.
    /// </summary>
    public static KpiTileViewModel PendingTile(PendingWealth pending)
    {
        ArgumentNullException.ThrowIfNull(pending);

        var note = pending.Contracts is { } open ? UiText.PendingWealthWithContracts(open) : UiText.PendingWealthNote;

        return new KpiTileViewModel(UiText.PendingWealth, UiText.IskOrNotFetched(pending.Total), "", UiText.MarketValueDetail(pending.MarketValue)) { Hint = note }.ExplainedBy(UiText.NotFetchedReason(DataModule.Assets));
    }

    public static IReadOnlyList<PieSlice> Slices(WealthTotal total)
    {
        ArgumentNullException.ThrowIfNull(total);

        return total.Slices.Select(pair => new PieSlice((double)Math.Max(pair.Value, 0m), WealthColors.For(pair.Key))).ToList();
    }

    public static IReadOnlyList<LegendRowViewModel> Legend(WealthTotal total)
    {
        ArgumentNullException.ThrowIfNull(total);

        var positive = total.Slices.Values.Where(value => value > 0m).Sum();
        var known = total.Slices
            .OrderByDescending(pair => pair.Value)
            .Select(pair => new LegendRowViewModel(
                UiText.WealthCategoryName(pair.Key),
                UiText.ShortIsk(pair.Value),
                positive > 0m && pair.Value > 0m ? UiText.TablePercent(pair.Value / positive) : "",
                WealthColors.For(pair.Key),
                IsUnknown: false,
                UiText.TableIsk(pair.Value)));
        var unknown = Enum.GetValues<WealthCategory>()
            .Where(category => !total.Slices.ContainsKey(category) && IsMeasuredPart(category))
            .Select(category => new LegendRowViewModel(
                UiText.WealthCategoryName(category), UiText.NotFetched, "", WealthColors.For(category), IsUnknown: true));

        return [.. known, .. unknown];
    }

    // Asset categories without items are simply empty; wallet and escrow are always measured parts.
    private static bool IsMeasuredPart(WealthCategory category)
    {
        return category is WealthCategory.Wallet or WealthCategory.BuyOrderEscrow;
    }

    private static string Incomplete(WealthTotal total)
    {
        return total.IncompleteCharacters.Count == 0
            ? UiText.NoWealthData
            : UiText.WealthMissing(total.IncompleteCharacters.Count) + " " + UiText.Isk(total.KnownSecured);
    }

    /// <summary>
    /// The change in the period as one line; says so when some character was first measured inside it.
    /// Empty when the change is unknown.
    /// </summary>
    public static string Change(WealthReportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Change.Amount is not { } amount)
        {
            return "";
        }

        return result.Change.FromFirstMeasurement ? UiText.WealthChangeSinceFirst(amount) : UiText.WealthChangeSince(amount, result.From);
    }
}
