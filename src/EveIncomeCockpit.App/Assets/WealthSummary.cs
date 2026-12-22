using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.App.Assets;

/// <summary>
/// The wealth figures of the overview: today's secured wealth, what is offered for sale and the change in the period.
/// </summary>
public sealed record WealthSummary(WealthTotal Current, PendingWealth Pending, WealthChange Change);
