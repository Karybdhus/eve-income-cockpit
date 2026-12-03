using EveIncomeCockpit.Core.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class PrimePiecesTests
{
    private const decimal Threshold = PrimePieces.DefaultThreshold;

    [Fact]
    public void Ships_implants_injectors_and_blueprint_originals_are_prime_whatever_their_value()
    {
        Assert.True(IsPrime(AssetSamples.Type(587, EveIds.CategoryShip)));
        Assert.True(IsPrime(AssetSamples.Type(19540, EveIds.CategoryImplant, groupId: 300)));
        Assert.True(IsPrime(AssetSamples.Type(EveIds.TypeLargeSkillInjector, 17)));
        Assert.True(IsPrime(AssetSamples.Type(EveIds.TypeSmallSkillInjector, 17)));
        Assert.True(IsPrime(AssetSamples.Type(1000, EveIds.CategoryBlueprint)));
    }

    [Fact]
    public void Boosters_and_blueprint_copies_are_not_prime_by_kind()
    {
        var copy = AssetSamples.InStation(1, 1000, 1, copy: true);

        Assert.False(IsPrime(AssetSamples.Type(10151, EveIds.CategoryImplant, groupId: EveIds.GroupBooster)));
        Assert.False(PrimePieces.IsPrime(copy, AssetSamples.Type(1000, EveIds.CategoryBlueprint), null, Threshold));
    }

    [Theory]
    [InlineData(EveIds.MetaGroupFaction)]
    [InlineData(EveIds.MetaGroupOfficer)]
    [InlineData(EveIds.MetaGroupDeadspace)]
    [InlineData(EveIds.MetaGroupAbyssal)]
    public void Rare_modules_are_prime(int metaGroup)
    {
        Assert.True(IsPrime(AssetSamples.Type(2048, EveIds.CategoryModule, metaGroupId: metaGroup)));
    }

    [Fact]
    public void Faction_ammunition_and_ordinary_modules_are_not_prime_below_the_threshold()
    {
        Assert.False(IsPrime(AssetSamples.Type(21894, 8, metaGroupId: EveIds.MetaGroupFaction)));
        Assert.False(IsPrime(AssetSamples.Type(2048, EveIds.CategoryModule, metaGroupId: 1)));
        Assert.False(IsPrime(null));
    }

    [Fact]
    public void Any_stack_worth_the_threshold_is_prime()
    {
        var ammo = AssetSamples.Type(21894, 8);
        var stack = AssetSamples.InStation(1, 21894, 50_000);

        Assert.True(PrimePieces.IsPrime(stack, ammo, Threshold, Threshold));
        Assert.False(PrimePieces.IsPrime(stack, ammo, Threshold - 0.01m, Threshold));
        Assert.True(PrimePieces.IsPrime(stack, ammo, 5_000_000m, 1_000_000m));
    }

    private static bool IsPrime(ItemType? type)
    {
        return PrimePieces.IsPrime(AssetSamples.InStation(1, type?.TypeId ?? 1, 1), type, 1m, Threshold);
    }
}
