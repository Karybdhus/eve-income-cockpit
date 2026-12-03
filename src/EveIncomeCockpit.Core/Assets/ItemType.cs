namespace EveIncomeCockpit.Core.Assets;

/// <summary>
/// What the app knows about an item type: its group, category and meta group (faction, officer, ...).
/// Names are kept per UI language because CCP translates them.
/// </summary>
public sealed record ItemType(int TypeId, int GroupId, int CategoryId, int? MetaGroupId, string NameEnglish, string NameGerman)
{
    public string Name(bool german)
    {
        return german ? NameGerman : NameEnglish;
    }
}
