using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Core.Contracts;

using static EveIncomeCockpit.Tests.Contracts.ContractSamples;

namespace EveIncomeCockpit.Tests.Contracts;

public sealed class ContractContentsTests
{
    private static readonly ItemType Ice = new(16262, 465, EveIds.CategoryAsteroid, null, "Clear Icicle", "Clear Icicle");
    private static readonly ItemType Coolant = new(9832, 1034, EveIds.CategoryPlanetaryCommodities, null, "Coolant", "Coolant");
    private static readonly ItemType Rifter = new(587, 25, EveIds.CategoryShip, null, "Rifter", "Rifter");
    private static readonly ItemType Salvage = new(25590, 754, 4, null, "Contaminated Nanite Compound", "Contaminated Nanite Compound");
    private static readonly ItemType AncientSalvage = new(30752, 966, 4, null, "Fused Nanomechanical Engines", "Fused Nanomechanical Engines");
    private static readonly ItemType Blueprint = new(24484, 107, EveIds.CategoryBlueprint, null, "Nidhoggur Blueprint", "Nidhoggur Blueprint");
    private static readonly ItemType Datacore = new(20418, 333, 17, null, "Datacore - Electronic Engineering", "Datacore - Electronic Engineering");
    private static readonly ItemType Decryptor = new(34201, 1304, 35, null, "Accelerant Decryptor", "Accelerant Decryptor");
    private static readonly ItemType Injector = new(40520, 1739, 17, null, "Large Skill Injector", "Large Skill Injector");
    private static readonly ItemType Janitor = new(13267, 283, 17, null, "Janitor", "Janitor");
    private static readonly ItemType TakmahlRod = new(23143, 530, 17, null, "Takmahl Diamond Rod", "Takmahl Diamond Rod");

    [Fact]
    public void Ore_minerals_and_moon_materials_are_ore()
    {
        Assert.Equal(ContractContent.Ore, ContractContents.Of([Offered(Veldspar.TypeId, 10), Offered(Mineral.TypeId, 5, 2)], Lookup));
    }

    [Fact]
    public void Ice_is_not_ore_even_though_ccp_files_it_under_asteroids()
    {
        Assert.Equal(ContractContent.Ice, ContractContents.Of([Offered(Ice.TypeId, 10)], Lookup));
    }

    [Theory]
    [InlineData(9832, ContractContent.PlanetaryGoods)]
    [InlineData(3001, ContractContent.Loot)]
    [InlineData(587, ContractContent.Ships)]
    [InlineData(25590, ContractContent.Salvage)]
    [InlineData(30752, ContractContent.Salvage)]
    [InlineData(24484, ContractContent.Blueprints)]
    [InlineData(20418, ContractContent.Hacking)]
    [InlineData(34201, ContractContent.Hacking)]
    [InlineData(13267, ContractContent.Hacking)]
    [InlineData(23143, ContractContent.Hacking)]
    [InlineData(40520, ContractContent.Other)]
    public void Each_item_takes_the_kind_of_its_ccp_group_or_category(int typeId, ContractContent expected)
    {
        Assert.Equal(expected, ContractContents.Of([Offered(typeId, 1)], Lookup));
    }

    [Fact]
    public void Several_kinds_are_mixed_and_requested_items_do_not_count()
    {
        Assert.Equal(ContractContent.Mixed, ContractContents.Of([Offered(Veldspar.TypeId, 10), Offered(Laser.TypeId, 1, 2)], Lookup));
        Assert.Equal(ContractContent.Ore, ContractContents.Of([Offered(Veldspar.TypeId, 10), Asked(Laser.TypeId, 1)], Lookup));
    }

    [Fact]
    public void An_unknown_type_or_no_items_leave_the_content_unknown()
    {
        Assert.Null(ContractContents.Of([Offered(999_999, 1)], Lookup));
        Assert.Null(ContractContents.Of([], Lookup));
    }

    [Theory]
    [InlineData("Buyback https://janice.e-351.com/a/Xy12z", "https://janice.e-351.com/a/Xy12z")]
    [InlineData("twice https://janice.e-351.com/a/Xy12z and https://janice.e-351.com/a/Xy12z", "https://janice.e-351.com/a/Xy12z")]
    [InlineData("two https://janice.e-351.com/a/Aaa and https://janice.e-351.com/a/Bbb", null)]
    [InlineData("http://janice.e-351.com/a/Xy12z", null)]
    [InlineData("https://evil.example/a/Xy12z", null)]
    [InlineData("", null)]
    public void Only_one_distinct_https_janice_link_counts(string title, string? expected)
    {
        Assert.Equal(expected, JaniceLink.Find(title)?.ToString());
    }

    private static ItemType? Lookup(int typeId)
    {
        return new[] { Veldspar, Laser, Mineral, Ice, Coolant, Rifter, Salvage, AncientSalvage, Blueprint, Datacore, Decryptor, Injector, Janitor, TakmahlRod }.FirstOrDefault(type => type.TypeId == typeId);
    }
}
