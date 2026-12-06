using EveIncomeCockpit.App.Colonies;
using EveIncomeCockpit.Core.Colonies;

namespace EveIncomeCockpit.App.ViewModels.Colonies;

/// <summary>One colony line: planet, owner and type, extraction state and when the game last updated it.</summary>
public sealed record ColonyRowViewModel(string Planet, string Detail, string State, string Updated, bool IsExpired)
{
    public static ColonyRowViewModel Of(ColonyRow row, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(row);

        return new ColonyRowViewModel(
            row.Planet,
            UiText.ColonyDetail(row.Character, row.PlanetType, row.UpgradeLevel),
            UiText.ColonyStateText(row.Status, now),
            UiText.ColonyUpdated(row.LastUpdate),
            row.Status.State == ColonyState.Expired);
    }
}
