#:project ../src/EveIncomeCockpit.Infrastructure/EveIncomeCockpit.Infrastructure.csproj

// Extracts the published item types and all solar systems from CCP's static data export (SDE, JSON Lines zip) into
// the compact files the app ships with, so their names need no ESI requests. The static data update in the app
// refreshes both from newer builds.
// Run: dotnet run tools/SdeUniverse.cs -- <eve-online-static-data-*-jsonl.zip> src/EveIncomeCockpit.Infrastructure/Assets
// Download the zip from https://developers.eveonline.com/static-data (Tranquility, JSON Lines).

using System.Text;

using EveIncomeCockpit.Infrastructure.Assets;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run tools/SdeUniverse.cs -- <sde-jsonl.zip> <output folder>");
    return 2;
}

Write(args[0], Path.Combine(args[1], "item-types.tsv"), SdeTypeExtractor.Extract);
Write(args[0], Path.Combine(args[1], "solar-systems.tsv"), SdeSolarSystemExtractor.Extract);
return 0;

static void Write(string zipPath, string outputPath, Func<Stream, string> extract)
{
    using var zip = File.OpenRead(zipPath);
    var text = extract(zip);
    File.WriteAllText(outputPath, text, new UTF8Encoding(false));
    Console.WriteLine($"{text.Count(character => character == '\n') - 1} lines written to {outputPath}");
}
