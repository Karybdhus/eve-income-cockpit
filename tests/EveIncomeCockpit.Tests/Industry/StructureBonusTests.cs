using EveIncomeCockpit.Core.Industry;

namespace EveIncomeCockpit.Tests.Industry;

public sealed class StructureBonusTests
{
    private const int Raitaru = 35825;
    private const int Sotiyo = 35827;
    private const int Astrahus = 35832;
    private const int Tatara = 35836;

    [Theory]
    [InlineData(1.0, SecurityBand.HighSec)]
    [InlineData(0.45, SecurityBand.HighSec)]
    [InlineData(0.449, SecurityBand.LowSec)]
    [InlineData(0.01, SecurityBand.LowSec)]
    [InlineData(0.0, SecurityBand.NullSecOrWormhole)]
    [InlineData(-1.0, SecurityBand.NullSecOrWormhole)]
    public void Security_status_falls_into_the_band_eve_shows(double security, SecurityBand band)
    {
        Assert.Equal(band, StructureBonus.BandOf((decimal)security));
    }

    [Fact]
    public void An_engineering_complex_without_rig_saves_one_percent_everywhere()
    {
        Assert.Equal(0.99m, StructureBonus.MaterialFactor(Raitaru, RigTier.None, null));
    }

    [Fact]
    public void Security_scales_the_rig_but_not_the_role_bonus()
    {
        Assert.Equal(0.99m * 0.98m, StructureBonus.MaterialFactor(Raitaru, RigTier.Tech1, 0.9m));
        Assert.Equal(0.99m * (1m - 0.038m), StructureBonus.MaterialFactor(Sotiyo, RigTier.Tech1, 0.3m));
        Assert.Equal(0.99m * (1m - 0.0504m), StructureBonus.MaterialFactor(Sotiyo, RigTier.Tech2, -0.2m));
    }

    [Fact]
    public void A_lowsec_tech2_rig_in_an_engineering_complex_multiplies_with_the_role_bonus()
    {
        Assert.Equal(0.944856m, StructureBonus.MaterialFactor(Raitaru, RigTier.Tech2, 0.3m));
    }

    [Fact]
    public void A_reaction_rig_in_a_refinery_scales_less_and_does_nothing_in_high_security()
    {
        Assert.Equal(1m - 0.024m, StructureBonus.MaterialFactor(Tatara, RigTier.Tech2, 0.3m));
        Assert.Equal(1m - 0.022m, StructureBonus.MaterialFactor(Tatara, RigTier.Tech1, -0.4m));
        Assert.Equal(1m, StructureBonus.MaterialFactor(Tatara, RigTier.Tech2, 0.7m));
    }

    [Fact]
    public void A_citadel_has_no_role_bonus_but_its_rig_counts()
    {
        Assert.Equal(1m - 0.0456m, StructureBonus.MaterialFactor(Astrahus, RigTier.Tech2, 0.2m));
    }

    [Fact]
    public void A_rig_in_a_system_of_unknown_security_gives_no_factor()
    {
        Assert.Null(StructureBonus.MaterialFactor(Sotiyo, RigTier.Tech2, null));
    }
}
