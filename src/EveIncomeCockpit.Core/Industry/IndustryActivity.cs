namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// The industry activities by their ESI activity id. Unlisted ids stay possible as raw values.
/// </summary>
public enum IndustryActivity
{
    Manufacturing = 1,
    TimeEfficiencyResearch = 3,
    MaterialEfficiencyResearch = 4,
    Copying = 5,
    Invention = 8,
    Reaction = 9,
}
