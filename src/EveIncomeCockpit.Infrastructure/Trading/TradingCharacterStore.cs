using System.Globalization;

using EveIncomeCockpit.Infrastructure.Settings;

namespace EveIncomeCockpit.Infrastructure.Trading;

/// <summary>
/// Which own characters the user marked as traders. Their purchases form one pool; every other character keeps
/// its purchases to itself. Nobody is a trader until the user says so.
/// </summary>
public sealed class TradingCharacterStore(AppSettingsStore settings)
{
    private const string SettingName = "trading.characters";

    public IReadOnlySet<long> All()
    {
        var stored = settings.Get(SettingName);

        return string.IsNullOrWhiteSpace(stored)
            ? new HashSet<long>()
            : stored.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(id => long.Parse(id, CultureInfo.InvariantCulture)).ToHashSet();
    }

    public void Set(long characterId, bool isTrader)
    {
        var traders = All().ToHashSet();

        if (isTrader)
        {
            traders.Add(characterId);
        }
        else
        {
            traders.Remove(characterId);
        }

        settings.Set(SettingName, string.Join(',', traders.Order().Select(id => id.ToString(CultureInfo.InvariantCulture))));
    }
}
