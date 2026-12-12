using System.Globalization;

namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>A backup file with the time and reason its name records (cockpit-20261209-090017-before-v24.sqlite).</summary>
public sealed record BackupFile(string Path, string Name, DateTimeOffset CreatedAt, string Reason, long Bytes)
{
    public static BackupFile? Parse(string path)
    {
        var name = System.IO.Path.GetFileName(path);
        var parts = System.IO.Path.GetFileNameWithoutExtension(name).Split('-', 4);

        if (parts.Length < 4
            || !DateTime.TryParseExact(parts[1] + parts[2], "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var created))
        {
            return null;
        }

        return new BackupFile(path, name, new DateTimeOffset(created, TimeSpan.Zero), parts[3], new FileInfo(path).Length);
    }
}
