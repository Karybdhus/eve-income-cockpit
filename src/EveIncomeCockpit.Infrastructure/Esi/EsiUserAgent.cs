using System.Net.Http.Headers;

namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// User-Agent sent with every request, as CCP's ESI best practices require:
/// app name and version, a way to reach the developer and the source URL.
/// </summary>
public static class EsiUserAgent
{
    public const string ProductName = "EveIncomeCockpit";
    public const string Contact = "mad-hatter_@gmx.de; eve:Karybdhus; discord:Karybdhus";
    public const string SourceUrl = "https://github.com/Karybdhus/eve-income-cockpit";

    public static void Apply(HttpRequestHeaders headers, string version)
    {
        ArgumentNullException.ThrowIfNull(headers);

        headers.UserAgent.Add(new ProductInfoHeaderValue(ProductName, version));
        headers.UserAgent.Add(new ProductInfoHeaderValue($"({Contact}; +{SourceUrl})"));
    }
}
