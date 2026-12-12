using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Characters;

namespace EveIncomeCockpit.App.Overview;

/// <summary>
/// One hint per character whose wealth is unknown, naming what is missing and why, so the player knows whether to
/// change the character (module, permission, login) or simply sync again.
/// </summary>
public static class WealthGapHints
{
    public static IEnumerable<OverviewHint> Of(WealthTotal wealth, IReadOnlyList<CharacterRecord> characters)
    {
        ArgumentNullException.ThrowIfNull(wealth);

        var known = characters.ToDictionary(character => character.CharacterId);

        // A removed character keeps old snapshots but cannot be fixed, so it gets no hint.
        return wealth.MissingParts
            .Where(gap => known.ContainsKey(gap.Key))
            .Select(gap => (Character: known[gap.Key], Parts: gap.Value))
            .OrderBy(gap => gap.Character.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(gap => HintFor(gap.Character, gap.Parts))
            .ToList();
    }

    public static WealthGapCause CauseOf(CharacterRecord character, IReadOnlyList<WealthPart> parts)
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(parts);

        if (!character.EnabledModules.Contains(DataModule.Assets))
        {
            return WealthGapCause.ModuleOff;
        }

        if (!character.IsConnected)
        {
            return WealthGapCause.LoggedOut;
        }

        return parts.Any(part => !character.GrantedScopes.Contains(ScopeOf(part)))
            ? WealthGapCause.MissingPermission
            : WealthGapCause.NotRead;
    }

    private static OverviewHint HintFor(CharacterRecord character, IReadOnlyList<WealthPart> parts)
    {
        var cause = CauseOf(character, parts);
        var target = cause == WealthGapCause.NotRead ? HintTarget.Sync : HintTarget.Characters;

        return new OverviewHint(UiText.HintWealthGap(character.Name, parts, cause), IsWarning: false, target);
    }

    private static string ScopeOf(WealthPart part)
    {
        return part switch
        {
            WealthPart.Wallet => EsiScopes.Wallet,
            WealthPart.Assets => EsiScopes.Assets,
            _ => EsiScopes.MarketOrders,
        };
    }
}

/// <summary>Why a character's wealth is unknown, in the order it is checked.</summary>
public enum WealthGapCause
{
    ModuleOff,
    LoggedOut,
    MissingPermission,
    NotRead,
}
