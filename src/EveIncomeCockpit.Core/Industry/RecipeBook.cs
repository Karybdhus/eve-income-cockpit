namespace EveIncomeCockpit.Core.Industry;

/// <summary>
/// The recipes by blueprint type and activity. A missing recipe is unknown: no consumption is guessed for it.
/// </summary>
public sealed class RecipeBook(IEnumerable<Recipe> recipes)
{
    private readonly Dictionary<(int, IndustryActivity), Recipe> _recipes = recipes.ToDictionary(recipe => (recipe.BlueprintTypeId, recipe.Activity));

    public int Count => _recipes.Count;

    public Recipe? Find(int blueprintTypeId, IndustryActivity activity)
    {
        return _recipes.GetValueOrDefault((blueprintTypeId, activity));
    }
}
