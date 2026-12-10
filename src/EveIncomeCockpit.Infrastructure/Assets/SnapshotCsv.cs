using System.Text;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// Reads the CSV files of the public contract snapshot (RFC 4180: quoted fields may hold commas, doubled quotes and
/// line breaks) row by row, so a 30 MB file is never held in memory. Fields are looked up by header name.
/// </summary>
public sealed class SnapshotCsv(TextReader reader)
{
    private Dictionary<string, int>? _columns;

    public IEnumerable<IReadOnlyDictionary<string, string>> Rows()
    {
        while (ReadRecord() is { } fields)
        {
            if (_columns is null)
            {
                _columns = fields.Select((name, index) => (name, index)).ToDictionary(pair => pair.name, pair => pair.index);
                continue;
            }

            yield return _columns.ToDictionary(column => column.Key, column => column.Value < fields.Count ? fields[column.Value] : "");
        }
    }

    private List<string>? ReadRecord()
    {
        if (reader.Peek() < 0)
        {
            return null;
        }

        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;

        while (reader.Read() is var next and >= 0)
        {
            var character = (char)next;

            if (quoted)
            {
                quoted = ReadQuoted(character, field);
                continue;
            }

            if (character == '"')
            {
                quoted = true;
            }
            else if (character == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else if (character == '\n')
            {
                break;
            }
            else if (character != '\r')
            {
                field.Append(character);
            }
        }

        fields.Add(field.ToString());

        return fields;
    }

    // Returns whether the field is still quoted: a doubled quote is a literal quote, a single one ends the quoting.
    private bool ReadQuoted(char character, StringBuilder field)
    {
        if (character != '"')
        {
            field.Append(character);

            return true;
        }

        if (reader.Peek() == '"')
        {
            reader.Read();
            field.Append('"');

            return true;
        }

        return false;
    }
}
