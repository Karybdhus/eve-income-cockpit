namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// A file the static data update writes besides the recipes, extracted from the same downloaded export, so the
/// export is fetched only once.
/// </summary>
public interface IStaticDataFile
{
    string DownloadedPath { get; }

    /// <exception cref="InvalidDataException">The export lacks what this file needs.</exception>
    string Extract(Stream zip);

    void Reload();
}
