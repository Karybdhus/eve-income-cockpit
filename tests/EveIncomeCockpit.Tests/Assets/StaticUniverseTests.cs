using EveIncomeCockpit.Infrastructure.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class StaticUniverseTests
{
    private readonly StaticUniverse _universe = new(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

    [Fact]
    public void The_shipped_files_name_types_in_both_languages_and_npcs_whose_bounties_name_them()
    {
        var tritanium = _universe.Type(34)!;
        var npc = _universe.Type(2012)!;

        Assert.Equal(("Tritanium", "Tritanium", 4), (tritanium.NameEnglish, tritanium.NameGerman, tritanium.CategoryId));
        Assert.Equal(11, npc.CategoryId);
        Assert.Null(_universe.Type(int.MaxValue));
    }

    [Fact]
    public void The_shipped_files_know_every_solar_system_with_its_security()
    {
        var jita = _universe.System(30000142)!;

        Assert.Equal(("Jita", 10000002L), (jita.Name, jita.RegionId));
        Assert.InRange(jita.Security, 0.94m, 0.95m);
        Assert.Null(_universe.System(1));
    }
}
