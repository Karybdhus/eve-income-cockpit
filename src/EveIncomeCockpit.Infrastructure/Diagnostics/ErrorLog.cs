using System.Globalization;
using System.Text.RegularExpressions;

namespace EveIncomeCockpit.Infrastructure.Diagnostics;

/// <summary>
/// Writes unexpected errors to one text file per day in the data folder, so a tester can send what happened.
/// Keeps the newest files only, caps each file and masks anything that looks like a token or an authorization code.
/// Logging never throws: a full disk or a locked file must not turn one error into a crash.
/// </summary>
public sealed partial class ErrorLog(string folder, TimeProvider clock)
{
    public const int KeptFiles = 14;
    public const long MaxFileBytes = 2 * 1024 * 1024;

    private readonly Lock _lock = new();

    public string Folder => folder;

    public void Write(string context, Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);

        Write(context, error.ToString());
    }

    public void Write(string context, string details)
    {
        var now = clock.GetUtcNow();
        var entry = $"{now.ToString("yyyy-MM-dd HH:mm:ss'Z'", CultureInfo.InvariantCulture)} {context}{Environment.NewLine}{Mask(details)}{Environment.NewLine}{Environment.NewLine}";

        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(folder);
                var path = FileFor(now);

                if (!File.Exists(path) || new FileInfo(path).Length < MaxFileBytes)
                {
                    File.AppendAllText(path, entry);
                }

                RemoveOldFiles();
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                // Nothing sensible is left to do: the error itself is still shown to the user.
            }
        }
    }

    public string FileFor(DateTimeOffset at)
    {
        return Path.Combine(folder, $"errors-{at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.log");
    }

    /// <summary>Hides bearer tokens, JWTs, refresh tokens and authorization codes in a text.</summary>
    public static string Mask(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var masked = Jwt().Replace(text, "[token]");
        masked = Bearer().Replace(masked, "Bearer [token]");

        return SecretParameter().Replace(masked, match => match.Groups[1].Value + "=[hidden]");
    }

    private void RemoveOldFiles()
    {
        var old = Directory.GetFiles(folder, "errors-*.log").Order(StringComparer.Ordinal).SkipLast(KeptFiles);

        foreach (var file in old)
        {
            File.Delete(file);
        }
    }

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+")]
    private static partial Regex Jwt();

    [GeneratedRegex(@"Bearer\s+\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Bearer();

    [GeneratedRegex(@"\b(code|refresh_token|access_token|code_verifier|token)=[^&\s""']+", RegexOptions.IgnoreCase)]
    private static partial Regex SecretParameter();
}
