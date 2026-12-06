namespace EveIncomeCockpit.Core.Corporation;

/// <summary>
/// One of the seven wallet divisions with its name (null when unnamed or unknown) and its latest balance (null when
/// never read).
/// </summary>
public sealed record CorporationDivision(int Division, string? Name, decimal? Balance);
