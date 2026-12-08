#:project ../src/EveIncomeCockpit.Infrastructure/EveIncomeCockpit.Infrastructure.csproj

// Extracts every planetary factory schematic from CCP's static data export (SDE, JSON Lines zip) into the compact schematic
// file the app ships with. The recipe update in the app refreshes it from newer builds.
// Run: dotnet run tools/SdeSchematics.cs -- <eve-online-static-data-*-jsonl.zip> src/EveIncomeCockpit.Infrastructure/Colonies/planet-schematics.tsv
// Download the zip from https://developers.eveonline.com/static-data (Tranquility, JSON Lines).

using System.Text;

using EveIncomeCockpit.Infrastructure.Colonies;
using EveIncomeCockpit.Infrastructure.Industry;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run tools/SdeSchematics.cs -- <sde-jsonl.zip> <output.tsv>");
    return 2;
}

using var zip = File.OpenRead(args[0]);
var text = SdeSchematicExtractor.Extract(zip);
File.WriteAllText(args[1], text, new UTF8Encoding(false));
Console.WriteLine($"{PlanetSchematicCatalog.Parse(text).Count} schematics of SDE build {SdeRecipeExtractor.BuildOf(text)} written to {args[1]}");
return 0;
