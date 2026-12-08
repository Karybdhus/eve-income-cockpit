#:project ../src/EveIncomeCockpit.Infrastructure/EveIncomeCockpit.Infrastructure.csproj

// Extracts every published item group from CCP's static data export (SDE, JSON Lines zip) into the compact group
// file the app ships with. The recipe update in the app refreshes it from newer builds.
// Run: dotnet run tools/SdeGroups.cs -- <eve-online-static-data-*-jsonl.zip> src/EveIncomeCockpit.Infrastructure/Assets/item-groups.tsv
// Download the zip from https://developers.eveonline.com/static-data (Tranquility, JSON Lines).

using System.Text;

using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Industry;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run tools/SdeGroups.cs -- <sde-jsonl.zip> <output.tsv>");
    return 2;
}

using var zip = File.OpenRead(args[0]);
var text = SdeGroupExtractor.Extract(zip);
File.WriteAllText(args[1], text, new UTF8Encoding(false));
Console.WriteLine($"{ItemGroupCatalog.Parse(text).Count} groups of SDE build {SdeRecipeExtractor.BuildOf(text)} written to {args[1]}");
return 0;
