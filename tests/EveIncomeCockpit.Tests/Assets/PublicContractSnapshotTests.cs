using System.Formats.Tar;
using System.Text;

using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Assets;

using ICSharpCode.SharpZipLib.BZip2;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class PublicContractSnapshotTests
{
    private const string Contracts = """
        collateral,contract_id,date_expired,price,title,type
        0.0,1,2026-12-20T00:00:00Z,300000000.0,"BPO, perfect",item_exchange
        0.0,2,2026-12-20T00:00:00Z,500000000.0,bundle,item_exchange
        """;

    private const string Items = """
        is_blueprint_copy,is_included,item_id,material_efficiency,quantity,record_id,runs,time_efficiency,type_id,contract_id
        "",true,11,10,1,1,,20,681,1
        "",true,12,10,1,2,,20,681,2
        "",true,13,,5,3,,,34,2
        """;

    // The unwanted line of contract 2 still marks it as a bundle, so only contract 1 prices the original.
    [Fact]
    public void Only_wanted_types_are_kept_and_a_bundle_stays_a_bundle()
    {
        using var archive = Archive(("meta.json", "{}"), ("contracts.csv", Contracts), ("contract_items.csv", Items));

        var (contracts, items) = PublicContractSnapshot.Read(archive, new HashSet<int> { 681 });
        var lowest = BlueprintOffers.Lowest(contracts, items, new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal(2, contracts.Count);
        Assert.Equal(300_000_000m, Assert.Single(lowest).Value);
    }

    internal static MemoryStream Archive(params (string Name, string Text)[] files)
    {
        var tar = new MemoryStream();

        using (var writer = new TarWriter(tar, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach (var (name, text) in files)
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(Encoding.UTF8.GetBytes(text)) });
            }
        }

        tar.Position = 0;
        var compressed = new MemoryStream();
        BZip2.Compress(tar, compressed, isStreamOwner: false, level: 9);
        compressed.Position = 0;

        return compressed;
    }
}
