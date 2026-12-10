using EveIncomeCockpit.Infrastructure.Assets;

namespace EveIncomeCockpit.Tests.Assets;

public sealed class SnapshotCsvTests
{
    [Fact]
    public void Quoted_fields_keep_commas_quotes_and_line_breaks()
    {
        const string text = "contract_id,title,price\r\n1,\"BPO, perfect \"\"10/20\"\"\nline two\",5.0\n2,,7.5";
        using var reader = new StringReader(text);

        var rows = new SnapshotCsv(reader).Rows().ToList();

        Assert.Equal(2, rows.Count);
        Assert.Equal("BPO, perfect \"10/20\"\nline two", rows[0]["title"]);
        Assert.Equal("5.0", rows[0]["price"]);
        Assert.Equal("", rows[1]["title"]);
        Assert.Equal("7.5", rows[1]["price"]);
    }
}
