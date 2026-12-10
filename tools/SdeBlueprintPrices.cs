#:project ../src/EveIncomeCockpit.Infrastructure/EveIncomeCockpit.Infrastructure.csproj

// Extracts the NPC base price of every published blueprint from CCP's static data export (SDE, JSON Lines zip) into
// the compact file the app ships with. The static data update in the app refreshes it from newer builds.
// Run: dotnet run tools/SdeBlueprintPrices.cs -- <eve-online-static-data-*-jsonl.zip> src/EveIncomeCockpit.Infrastructure/Industry/blueprint-npc-prices.tsv
// Download the zip from https://developers.eveonline.com/static-data (Tranquility, JSON Lines).

using System.Text;

using EveIncomeCockpit.Infrastructure.Industry;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run tools/SdeBlueprintPrices.cs -- <sde-jsonl.zip> <output.tsv>");
    return 2;
}

using var zip = File.OpenRead(args[0]);
var text = SdeBlueprintPriceExtractor.Extract(zip);
File.WriteAllText(args[1], text, new UTF8Encoding(false));
Console.WriteLine($"{BlueprintNpcPrices.Parse(text).Count} blueprint prices of SDE build {SdeRecipeExtractor.BuildOf(text)} written to {args[1]}");
return 0;
