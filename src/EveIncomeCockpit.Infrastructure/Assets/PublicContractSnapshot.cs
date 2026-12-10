using System.Formats.Tar;
using System.Globalization;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Sync;

using ICSharpCode.SharpZipLib.BZip2;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Reads EVE Ref's public contract snapshot (a tar.bz2 of CSV files mirroring ESI's public contract endpoints).
/// Only item lines of the wanted types are kept, together with every line count per contract, so a bundle that
/// holds a wanted blueprint among other items is still recognised as a bundle.
/// </summary>
public static class PublicContractSnapshot
{
    public static (IReadOnlyList<PublicContract> Contracts, IReadOnlyList<PublicContractItem> Items) Read(Stream archive, IReadOnlySet<int> wantedTypes)
    {
        ArgumentNullException.ThrowIfNull(archive);
        ArgumentNullException.ThrowIfNull(wantedTypes);

        using var bzip = new BZip2InputStream(archive) { IsStreamOwner = false };
        using var tar = new TarReader(bzip);
        List<PublicContract>? contracts = null;
        List<PublicContractItem>? items = null;

        while (tar.GetNextEntry() is { } entry)
        {
            if (entry.DataStream is null)
            {
                continue;
            }

            using var text = new StreamReader(entry.DataStream);

            if (entry.Name.EndsWith("contracts.csv", StringComparison.Ordinal) && !entry.Name.EndsWith("_contracts.csv", StringComparison.Ordinal))
            {
                contracts = new SnapshotCsv(text).Rows().Select(ContractOf).ToList();
            }
            else if (entry.Name.EndsWith("contract_items.csv", StringComparison.Ordinal))
            {
                items = WantedItems(new SnapshotCsv(text).Rows(), wantedTypes);
            }
        }

        if (contracts is null || items is null)
        {
            throw new SyncImportException("The public contract snapshot lacks its contracts or items.");
        }

        return (contracts, items);
    }

    // Lines of other types only matter as a sign of a bundle; they are kept as a placeholder line of type 0.
    private static List<PublicContractItem> WantedItems(IEnumerable<IReadOnlyDictionary<string, string>> rows, IReadOnlySet<int> wantedTypes)
    {
        var wanted = new List<PublicContractItem>();
        var others = new HashSet<long>();

        foreach (var row in rows)
        {
            var item = ItemOf(row);

            if (wantedTypes.Contains(item.TypeId))
            {
                wanted.Add(item);
            }
            else
            {
                others.Add(item.ContractId);
            }
        }

        var bundles = wanted.Select(item => item.ContractId).Where(others.Contains).Distinct();

        return [.. wanted, .. bundles.Select(contractId => new PublicContractItem(contractId, 0, 1, true, false, null, null))];
    }

    private static PublicContract ContractOf(IReadOnlyDictionary<string, string> row)
    {
        return new PublicContract(
            Long(row["contract_id"]),
            row["type"] == "item_exchange",
            decimal.Parse(row["price"], NumberStyles.Float, CultureInfo.InvariantCulture),
            DateTimeOffset.Parse(row["date_expired"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));
    }

    private static PublicContractItem ItemOf(IReadOnlyDictionary<string, string> row)
    {
        return new PublicContractItem(
            Long(row["contract_id"]),
            int.Parse(row["type_id"], CultureInfo.InvariantCulture),
            Long(row["quantity"]),
            row["is_included"] == "true",
            row["is_blueprint_copy"] == "true",
            OptionalInt(row["material_efficiency"]),
            OptionalInt(row["time_efficiency"]));
    }

    private static long Long(string value)
    {
        return long.Parse(value, CultureInfo.InvariantCulture);
    }

    private static int? OptionalInt(string value)
    {
        return value.Length == 0 ? null : int.Parse(value, CultureInfo.InvariantCulture);
    }
}
