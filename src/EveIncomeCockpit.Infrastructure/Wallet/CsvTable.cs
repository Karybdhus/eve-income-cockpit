using System.Text;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// A comma separated file with a header line, read as RFC 4180: fields may be quoted, a quoted field may hold
/// commas, line breaks and doubled quotes. Values are looked up by column name, so the column order may vary.
/// </summary>
internal sealed class CsvTable
{
    private readonly Dictionary<string, int> _columns;

    private CsvTable(List<string> header, List<List<string>> rows)
    {
        _columns = header.Select((name, index) => (name.Trim(), index)).ToDictionary(pair => pair.Item1, pair => pair.index, StringComparer.Ordinal);
        Rows = rows;
    }

    public IReadOnlyList<List<string>> Rows { get; }

    public bool Has(string column) => _columns.ContainsKey(column);

    public string Value(List<string> row, string column)
    {
        ArgumentNullException.ThrowIfNull(row);

        return _columns.TryGetValue(column, out var index) && index < row.Count ? row[index] : "";
    }

    public static CsvTable Read(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var records = Records(reader.ReadToEnd()).Where(record => !(record.Count == 1 && record[0].Length == 0)).ToList();

        return records.Count == 0 ? new CsvTable([], []) : new CsvTable(records[0], records.Skip(1).ToList());
    }

    private static IEnumerable<List<string>> Records(string text)
    {
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];

            if (quoted)
            {
                if (character != '"')
                {
                    field.Append(character);
                }
                else if (index + 1 < text.Length && text[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    quoted = false;
                }

                continue;
            }

            switch (character)
            {
                case '"':
                    quoted = true;
                    break;
                case ',':
                    record.Add(field.ToString());
                    field.Clear();
                    break;
                case '\n':
                    record.Add(field.ToString().TrimEnd('\r'));
                    field.Clear();
                    yield return record;
                    record = [];
                    break;
                default:
                    field.Append(character);
                    break;
            }
        }

        if (field.Length > 0 || record.Count > 0)
        {
            record.Add(field.ToString().TrimEnd('\r'));
            yield return record;
        }
    }
}
