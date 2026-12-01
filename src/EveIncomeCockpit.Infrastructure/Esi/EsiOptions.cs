namespace EveIncomeCockpit.Infrastructure.Esi;

/// <summary>
/// Fixed ESI settings. The compatibility date pins the response format the app was built against.
/// </summary>
public sealed record EsiOptions
{
    public Uri BaseUri { get; init; } = new("https://esi.evetech.net");

    public DateOnly CompatibilityDate { get; init; } = new(2026, 8, 18);

    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>Spacing between contract calls of one character (CCP throttles them to 20 per 10 s).</summary>
    public TimeSpan ContractSpacing { get; init; } = TimeSpan.FromMilliseconds(600);
}
