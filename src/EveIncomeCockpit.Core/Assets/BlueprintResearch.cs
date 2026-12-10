namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// A blueprint original type at one research level. Only an offer at exactly this level prices it (user, 2026-12-10).
/// </summary>
public sealed record BlueprintResearch(int TypeId, int MaterialEfficiency, int TimeEfficiency);
