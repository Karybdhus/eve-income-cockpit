using EveIncomeCockpit.Core.Colonies;
using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Tests.Industry;

public sealed class RecipeUpdateTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("eic-recipes-").FullName;

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void The_extractor_keeps_manufacturing_and_names_the_build()
    {
        var text = SdeRecipeExtractor.Extract(new MemoryStream(SdeSamples.Zip(9_999_999)));

        Assert.Equal(9_999_999, SdeRecipeExtractor.BuildOf(text));
        Assert.Equal(new RecipeLine(38, 90), RecipeCatalog.Parse(text).Find(681, IndustryActivity.Manufacturing)!.Materials.Single());
    }

    [Fact]
    public void Older_exports_with_blueprint_type_ids_still_work_and_an_unknown_shape_is_invalid_data()
    {
        var older = SdeSamples.Blueprint.Replace("\"_key\"", "\"blueprintTypeID\"", StringComparison.Ordinal);
        var text = SdeRecipeExtractor.Extract(new MemoryStream(SdeSamples.Zip(9_999_999, older)));

        Assert.NotNull(RecipeCatalog.Parse(text).Find(681, IndustryActivity.Manufacturing));
        Assert.Throws<InvalidDataException>(() => SdeRecipeExtractor.Extract(new MemoryStream(SdeSamples.Zip(9_999_999, """{"activities": {}}"""))));
    }

    [Fact]
    public void Without_a_download_the_shipped_recipes_are_used()
    {
        var library = new RecipeLibrary(_folder);

        Assert.True(library.Current.Count > 4_000);
        Assert.Equal(RecipeCatalog.ShippedBuild, library.Build);
    }

    [Fact]
    public void A_newer_download_replaces_the_shipped_recipes()
    {
        WriteDownload(RecipeCatalog.ShippedBuild + 1);
        var library = new RecipeLibrary(_folder);

        Assert.Equal(1, library.Current.Count);
        Assert.Equal(RecipeCatalog.ShippedBuild + 1, library.Build);
    }

    [Fact]
    public void An_older_or_damaged_download_is_ignored()
    {
        WriteDownload(RecipeCatalog.ShippedBuild - 1);
        Assert.Equal(RecipeCatalog.ShippedBuild, Loaded().Build);

        File.WriteAllText(Path.Combine(_folder, RecipeLibrary.FileName), SdeRecipeExtractor.HeaderPrefix + "99999999.\nbroken line\n");
        Assert.Equal(RecipeCatalog.ShippedBuild, Loaded().Build);
    }

    [Fact]
    public void The_shipped_schematics_cover_every_factory_recipe_of_the_game()
    {
        var schematics = PlanetSchematicCatalog.Parse(PlanetSchematicCatalog.Shipped);

        Assert.Equal(68, schematics.Count);
        Assert.Equal(new SchematicItem(9832, 5), schematics[66].Output);
        Assert.Equal(PlanetSchematicCatalog.ShippedBuild, RecipeCatalog.ShippedBuild);
    }

    private RecipeLibrary Loaded()
    {
        var library = new RecipeLibrary(_folder);
        library.Reload();

        return library;
    }

    private void WriteDownload(long build)
    {
        File.WriteAllText(Path.Combine(_folder, RecipeLibrary.FileName), SdeRecipeExtractor.Extract(new MemoryStream(SdeSamples.Zip(build))));
    }
}
