using System.Text.RegularExpressions;

namespace EveIncomeCockpit.Core.Contracts;

/// <summary>
/// Finds the Janice appraisal link in a contract title. Only one distinct HTTPS link to the Janice host counts;
/// several different links are ambiguous and give none, so a click never opens the wrong appraisal.
/// </summary>
public static partial class JaniceLink
{
    public static Uri? Find(string? title)
    {
        if (string.IsNullOrEmpty(title))
        {
            return null;
        }

        var links = AppraisalPattern().Matches(title).Select(match => match.Value).Distinct(StringComparer.Ordinal).ToList();

        return links.Count == 1 ? new Uri(links[0]) : null;
    }

    [GeneratedRegex(@"https://janice\.e-351\.com/a/[A-Za-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex AppraisalPattern();
}
