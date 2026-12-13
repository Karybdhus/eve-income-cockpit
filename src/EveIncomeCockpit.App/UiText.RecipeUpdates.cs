namespace EveIncomeCockpit.App;

/// <summary>
/// Text shown in the sync bar while newer static game data is installed before a sync.
/// </summary>
public static partial class UiText
{
    public static string StaticDataUpdating(int percent)
    {
        return percent < 100
            ? T($"Aktualisiere Spieldaten … {percent} %", $"Updating game data … {percent} %")
            : T("Lese Spieldaten ein …", "Reading game data …");
    }
}
