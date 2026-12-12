using System.IO.Compression;
using System.Text;

namespace EveIncomeCockpit.Tests.Industry;

/// <summary>Small static data tables in the shape of CCP's export, as one zip or table by table.</summary>
internal static class SdeSamples
{
    // Exports since December 2026 key a blueprint by "_key" only.
    public const string Blueprint =
        """{"_key": 681, "activities": {"manufacturing": {"products": [{"typeID": 165, "quantity": 1}], "materials": [{"typeID": 38, "quantity": 90}]}, "copying": {"time": 1}}}""";

    public const string Schematic =
        """{"_key": 66, "cycleTime": 3600, "name": {"en": "Coolant"}, "pins": [2470], "types": [{"_key": 2390, "isInput": true, "quantity": 40}, {"_key": 3645, "isInput": true, "quantity": 40}, {"_key": 9832, "isInput": false, "quantity": 5}]}""";

    public static Dictionary<string, string> Tables(long build, string blueprint = Blueprint)
    {
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["_sde"] = $"{{\"_key\": \"sde\", \"buildNumber\": {build}}}\n",
            ["blueprints"] = blueprint + "\n",
            ["categories"] = """{"_key": 11, "published": false}""" + "\n" + """{"_key": 18, "published": true}""" + "\n",
            ["groups"] = """{"_key": 101, "categoryID": 18, "name": {"en": "Mining Drone", "de": "Bergbaudrohne"}, "published": true}""" + "\n"
                + """{"_key": 102, "categoryID": 18, "name": {"en": "Old Drone"}, "published": false}""" + "\n"
                + """{"_key": 26, "categoryID": 11, "name": {"en": "Rogue Drone"}, "published": true}""" + "\n",
            ["planetSchematics"] = Schematic + "\n",
        };
    }

    public static byte[] Zip(long build, string blueprint = Blueprint)
    {
        using var buffer = new MemoryStream();

        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (table, content) in Tables(build, blueprint))
            {
                using var writer = new StreamWriter(archive.CreateEntry(table + ".jsonl").Open(), new UTF8Encoding(false));
                writer.Write(content);
            }
        }

        return buffer.ToArray();
    }
}
