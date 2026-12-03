namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Local rate limit group names of the routes the assets module reads.
/// </summary>
internal static class AssetRoutes
{
    public const string CharacterAssets = "char-assets";
    public const string CharacterMarket = "char-market";
    public const string PublicMarket = "market";
    public const string Universe = "universe";

    /// <summary>
    /// How long a stored asset or order state counts as current for a snapshot: ESI caches assets for an
    /// hour, so anything older means the last read failed and the part is unknown.
    /// </summary>
    public static readonly TimeSpan Freshness = TimeSpan.FromMinutes(90);
}
