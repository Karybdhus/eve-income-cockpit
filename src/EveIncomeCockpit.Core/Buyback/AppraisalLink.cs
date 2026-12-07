using System.Net;
using System.Text.RegularExpressions;

namespace EveIncomeCockpit.Core.Buyback;

/// <summary>What the contract text says about its Janice appraisal.</summary>
public enum AppraisalLinkKind
{
    None,
    One,
    Several,
}

/// <summary>The Janice appraisal a contract text links to; <see cref="Code"/> is set only for exactly one distinct link.</summary>
public sealed record AppraisalLink(AppraisalLinkKind Kind, string? Code)
{
    public const string Host = "janice.e-351.com";

    private static readonly Regex Urls = new(@"https?://[^\s<>""']+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly Regex AppraisalPath = new("^/a/([A-Za-z0-9]{1,32})/?$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public static AppraisalLink None { get; } = new(AppraisalLinkKind.None, null);

    /// <summary>The page of the appraisal, for the user to open.</summary>
    public string? Url => Code is null ? null : $"https://{Host}/a/{Code}";

    // Only HTTPS on the exact host without user, password or port counts, so look-alike hosts and redirects never pass.
    public static AppraisalLink Find(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var codes = Urls.Matches(WebUtility.HtmlDecode(text))
            .Select(match => CodeOf(match.Value.TrimEnd(')', ',', '.', ';', ']', '}')))
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return codes.Count switch
        {
            0 => None,
            1 => new AppraisalLink(AppraisalLinkKind.One, codes[0]),
            _ => new AppraisalLink(AppraisalLinkKind.Several, null),
        };
    }

    private static string? CodeOf(string candidate)
    {
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var exact = uri.Scheme == Uri.UriSchemeHttps
            && string.Equals(uri.Host, Host, StringComparison.OrdinalIgnoreCase)
            && uri.UserInfo.Length == 0
            && uri.IsDefaultPort;
        var path = AppraisalPath.Match(uri.AbsolutePath);

        return exact && path.Success ? path.Groups[1].Value : null;
    }
}
