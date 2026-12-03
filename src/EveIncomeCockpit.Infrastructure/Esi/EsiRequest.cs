using System.Globalization;
using System.Text;

namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// One GET request against ESI. A character id marks the request as authenticated for that character;
/// without it the request is public and never carries a token.
/// </summary>
public sealed record EsiRequest
{
    public EsiRequest(string path, string rateGroup, string? characterId = null)
    {
        if (!path.StartsWith('/') || path.Contains("..", StringComparison.Ordinal) || path.Contains('?', StringComparison.Ordinal))
        {
            throw new ArgumentException("ESI path must be an absolute path without query.", nameof(path));
        }

        Path = path;
        RateGroup = rateGroup;
        CharacterId = characterId;
    }

    public string Path { get; }

    /// <summary>Local name of the ESI rate limit group this route belongs to.</summary>
    public string RateGroup { get; }

    public string? CharacterId { get; }

    public IReadOnlyDictionary<string, string> Query { get; init; } = new Dictionary<string, string>();

    public bool IsAuthenticated => CharacterId is not null;

    public string CacheKey => $"{Owner}:{RelativeUri}";

    public string RateKey => $"{Owner}:{RateGroup}";

    public string RelativeUri => Query.Count == 0 ? Path : Path + "?" + QueryString();

    public const string PublicOwner = "public";

    private string Owner => CharacterId ?? PublicOwner;

    public EsiRequest WithPage(int page)
    {
        var query = new Dictionary<string, string>(Query)
        {
            ["page"] = page.ToString(CultureInfo.InvariantCulture),
        };

        return this with { Query = query };
    }

    // Sorted so the same request always maps to the same cache entry.
    private string QueryString()
    {
        var builder = new StringBuilder();

        foreach (var (name, value) in Query.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            builder.Append(builder.Length == 0 ? string.Empty : "&");
            builder.Append(Uri.EscapeDataString(name)).Append('=').Append(Uri.EscapeDataString(value));
        }

        return builder.ToString();
    }
}
