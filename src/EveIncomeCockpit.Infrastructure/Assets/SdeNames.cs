namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>Names from the static data export as the line-based static data files can hold them.</summary>
public static class SdeNames
{
    // A tab or line break in a name would break the line format.
    public static string Clean(string? name)
    {
        return (name ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ').Trim();
    }
}
