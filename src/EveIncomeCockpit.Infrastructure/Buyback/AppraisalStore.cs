using EveIncomeCockpit.Core.Buyback;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>Janice appraisals read so far. An appraisal never changes, so it is kept and never read again.</summary>
public sealed class AppraisalStore(string databasePath, TimeProvider clock)
{
    public void Save(AppraisalQuote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO janice_appraisals VALUES ($code, $buy, $share, $market, $expires, $read);";
        command.Parameters.AddWithValue("$code", quote.Code);
        command.Parameters.AddWithValue("$buy", StoredValues.Format(quote.RawBuyValue));
        command.Parameters.AddWithValue("$share", StoredValues.Format(quote.PriceShare));
        command.Parameters.AddWithValue("$market", quote.MarketId is { } market ? market : DBNull.Value);
        command.Parameters.AddWithValue("$expires", StoredValues.Format(quote.Expires));
        command.Parameters.AddWithValue("$read", StoredValues.Format(clock.GetUtcNow()));
        command.ExecuteNonQuery();
    }

    public IReadOnlyDictionary<string, AppraisalQuote> All()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT code, raw_buy_value, price_share, market_id, expires FROM janice_appraisals;";
        using var reader = command.ExecuteReader();
        var quotes = new Dictionary<string, AppraisalQuote>(StringComparer.Ordinal);

        while (reader.Read())
        {
            var code = reader.GetString(0);
            quotes[code] = new AppraisalQuote(code, StoredValues.ParseDecimal(reader.GetString(1)), StoredValues.ParseDecimal(reader.GetString(2)),
                reader.IsDBNull(3) ? null : reader.GetInt32(3), StoredValues.ParseDate(reader.GetString(4)));
        }

        return quotes;
    }
}
