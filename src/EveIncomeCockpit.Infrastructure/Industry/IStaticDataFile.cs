namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// A file the static data update writes besides the recipes. It is rebuilt only when one of its SDE tables changed,
/// so an update downloads only those tables.
/// </summary>
public interface IStaticDataFile
{
    string DownloadedPath { get; }

    /// <summary>The SDE tables the file is extracted from, without "_sde", which every update fetches.</summary>
    IReadOnlyList<string> Tables { get; }

    /// <exception cref="InvalidDataException">The export lacks what this file needs.</exception>
    string Extract(Stream zip);

    void Reload();
}
