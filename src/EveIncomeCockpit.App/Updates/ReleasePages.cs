namespace EveIncomeCockpit.App.Updates;

/// <summary>Where the app's releases are published.</summary>
public static class ReleasePages
{
    public const string RepositoryUrl = "https://github.com/Karybdhus/eve-income-cockpit";

    public static Uri Notes(string version)
    {
        return new Uri($"{RepositoryUrl}/releases/tag/v{version}");
    }
}
