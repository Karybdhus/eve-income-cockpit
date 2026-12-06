using EveIncomeCockpit.Core.Industry;
using EveIncomeCockpit.Infrastructure.Industry;

namespace EveIncomeCockpit.Tests.Industry;

public sealed class MaterialNeedTests
{
    [Theory]
    [InlineData(24_000, 1, 10, "1", 21_600)]
    [InlineData(86, 10, 10, "0.94842", 735)]
    [InlineData(100, 1, 0, "0.95001", 95)]
    [InlineData(1, 10, 10, "0.94842", 10)]
    public void The_need_is_rounded_to_hundredths_then_up_and_never_below_one_per_run(long basePerRun, int runs, int me, string factor, long expected)
    {
        Assert.Equal(expected, MaterialNeed.Of(basePerRun, runs, me, decimal.Parse(factor, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void An_impossible_material_efficiency_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MaterialNeed.Of(10, 1, 11, 1m));
    }

    [Fact]
    public void The_shipped_recipes_hold_manufacturing_and_reactions()
    {
        var book = RecipeCatalog.Load();

        var recipe = book.Find(683, IndustryActivity.Manufacturing);
        Assert.NotNull(recipe);
        Assert.Equal(new RecipeLine(582, 1), recipe.Products.Single());
        Assert.Contains(new RecipeLine(34, 24_000), recipe.Materials);
        Assert.Null(book.Find(683, IndustryActivity.Reaction));
        Assert.True(book.Count > 4_000);
    }
}
