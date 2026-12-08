namespace EveIncomeCockpit.Core.Assets;

/// <summary>An item group of the game with its category; names are kept per UI language because CCP translates them.</summary>
public sealed record ItemGroup(int GroupId, int CategoryId, string NameEnglish, string NameGerman)
{
    public string Name(bool german)
    {
        return german ? NameGerman : NameEnglish;
    }
}
