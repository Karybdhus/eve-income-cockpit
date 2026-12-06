#:project ../src/EveIncomeCockpit.Infrastructure/EveIncomeCockpit.Infrastructure.csproj

// Extracts manufacturing and reaction recipes from CCP's static data export (SDE, JSON Lines zip) into the
// compact recipe file the app ships with. The app can later fetch newer builds itself after the user agrees.
// Run: dotnet run tools/SdeRecipes.cs -- <eve-online-static-data-*-jsonl.zip> src/EveIncomeCockpit.Infrastructure/Industry/recipes.tsv
// Download the zip from https://developers.eveonline.com/static-data (Tranquility, JSON Lines).

using System.Text;

using EveIncomeCockpit.Infrastructure.Industry;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run tools/SdeRecipes.cs -- <sde-jsonl.zip> <output.tsv>");
    return 2;
}

using var zip = File.OpenRead(args[0]);
var text = SdeRecipeExtractor.Extract(zip);
File.WriteAllText(args[1], text, new UTF8Encoding(false));
Console.WriteLine($"Recipes of SDE build {SdeRecipeExtractor.BuildOf(text)} written to {args[1]}");
return 0;
