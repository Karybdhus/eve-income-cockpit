using Avalonia.Media;

namespace EveIncomeCockpit.App.Theming;

/// <summary>
/// Simple line icons for the sidebar, drawn on a 24×24 grid and stroked in the text colour,
/// so they follow every theme. Own drawings, no third-party icon set.
/// </summary>
public static class NavigationIcons
{
    public static Geometry Overview { get; } = Parse("M3,3H10V10H3Z M14,3H21V10H14Z M3,14H10V21H3Z M14,14H21V21H14Z");

    public static Geometry Income { get; } = Parse("M12,3 L21,8 L12,13 L3,8 Z M3,12 L12,17 L21,12 M3,16 L12,21 L21,16");

    public static Geometry Assets { get; } = Parse("M12,2 L21,7 V17 L12,22 L3,17 V7 Z M3,7 L12,12 L21,7 M12,12 V22");

    public static Geometry Contracts { get; } = Parse("M6,2 H14 L19,7 V22 H6 Z M14,2 V7 H19 M9,12 H16 M9,16 H16");

    // A warehouse with stacked crates.
    public static Geometry Stock { get; } = Parse("M3,21 V9 L12,3 L21,9 V21 M7,21 V13 H17 V21 M7,17 H17 M12,13 V21");

    public static Geometry Trading { get; } = Parse("M4,8 H19 M15,4 L19,8 L15,12 M20,16 H5 M9,12 L5,16 L9,20");

    public static Geometry Industry { get; } = Parse("M3,21 V11 L8,14 V11 L13,14 V11 L18,14 V3 H21 V21 Z");

    public static Geometry Sessions { get; } = Parse("M12,3 A9,9 0 1,1 11.99,3 Z M12,7 V12 L15,15");

    // Crosshairs.
    public static Geometry Ratting { get; } = Parse("M12,5 A7,7 0 1,1 11.99,5 Z M12,2 V8 M12,16 V22 M2,12 H8 M16,12 H22");

    // A shield with a star: CONCORD's fight against the invasion.
    public static Geometry Incursions { get; } = Parse("M12,2 L20,5 V11 C20,16 16.5,20 12,22 C7.5,20 4,16 4,11 V5 Z M12,8 L13.2,11 H16 L13.8,12.8 L14.6,16 L12,14.2 L9.4,16 L10.2,12.8 L8,11 H10.8 Z");

    // A shopping bag with an LP star.
    public static Geometry LoyaltyStore { get; } = Parse("M5,8 H19 L18,21 H6 Z M9,8 V6 C9,3 15,3 15,6 V8 M12,11 L12.9,13.4 H15.4 L13.4,14.9 L14.1,17.4 L12,15.9 L9.9,17.4 L10.6,14.9 L8.6,13.4 H11.1 Z");

    // A pickaxe over a rock.
    public static Geometry Mining { get; } = Parse("M4,20 L13,11 M9,6 C12,3 17,3 20,6 C17,5 13,6 11,8 Z M14,21 L17,15 L22,17 L21,21 Z");

    public static Geometry Planets { get; } = Parse("M12,5 A7,7 0 1,1 11.99,5 Z M2,15 C8,10 16,8 22,9");

    public static Geometry Corporation { get; } = Parse("M4,21 V5 H14 V21 M14,10 H20 V21 M2,21 H22 M7,9 H11 M7,13 H11 M7,17 H11");

    // A clipboard with a check mark: contracts that were checked.
    public static Geometry Buyback { get; } = Parse("M8,4 H16 V7 H8 Z M6,5 H4 V21 H20 V5 H18 M8,14 L11,17 L16,11");

    public static Geometry Characters { get; } = Parse("M12,4 A4,4 0 1,1 11.99,4 Z M4,21 C4,16 8,14 12,14 C16,14 20,16 20,21");

    public static Geometry Sync { get; } = Parse("M20,12 A8,8 0 1,1 17.66,6.34 M20,3 V8 H15");

    public static Geometry Settings { get; } = Parse("M4,6 H20 M4,12 H20 M4,18 H20 M9,4 V8 M15,10 V14 M7,16 V20");

    private static Geometry Parse(string path)
    {
        return Geometry.Parse(path);
    }
}
