using System.Globalization;

namespace EveIncomeCockpit.App.Updates;

/// <summary>
/// Whether the update check also offers pre-releases (betas). Until 1.0 every release is a pre-release, so a 0.x
/// installation follows them unless the user chose otherwise. From 1.0 on only stable releases arrive by default,
/// except for an installed beta (a version with a suffix such as 1.1.0-beta.1), which keeps following betas.
/// </summary>
public static class UpdateChannel
{
    public static bool WantsBetas(bool? chosen, string installedVersion)
    {
        return chosen ?? IsBeta(installedVersion);
    }

    private static bool IsBeta(string version)
    {
        if (version.Contains('-', StringComparison.Ordinal))
        {
            return true;
        }

        var major = version.Split('.', '+')[0];

        return !int.TryParse(major, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1;
    }
}
