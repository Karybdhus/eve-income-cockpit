using EveIncomeCockpit.Infrastructure.Settings;

namespace EveIncomeCockpit.App.Updates;

/// <summary>
/// Remembers which version ran last, so the first start after an update can say that it happened.
/// </summary>
public sealed class InstalledVersionLog(AppSettingsStore store)
{
    private const string LastRunVersionKey = "app.last-run-version";

    /// <summary>
    /// Records <paramref name="currentVersion"/> as the running version and returns it when it differs from
    /// the version that ran before; a first start has nothing to report.
    /// </summary>
    public string? RecordStart(string currentVersion)
    {
        var lastRun = store.Get(LastRunVersionKey);

        if (lastRun == currentVersion)
        {
            return null;
        }

        store.Set(LastRunVersionKey, currentVersion);

        return lastRun is null ? null : currentVersion;
    }
}
