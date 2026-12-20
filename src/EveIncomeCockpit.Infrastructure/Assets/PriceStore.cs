using EveIncomeCockpit.Core.Assets;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Assets;

/// <summary>
/// The latest Jita quote per type and the latest CCP average prices, shared by all characters.
/// A failed price read keeps the last usable values; nothing is replaced by a made-up 0.
/// </summary>
public sealed class PriceStore(string databasePath)
{
    public void SaveQuote(JitaQuote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);

        SaveQuotes([quote]);
    }

    /// <summary>Stores a batch of quotes in one transaction; each replaces the earlier quote of its type.</summary>
    public void SaveQuotes(IEnumerable<JitaQuote> quotes)
    {
        ArgumentNullException.ThrowIfNull(quotes);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT OR REPLACE INTO jita_quotes VALUES ($type, $bid, $ask, $observed);";

        foreach (var quote in quotes)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("$type", quote.TypeId);
            command.Parameters.AddWithValue("$bid", quote.BestBid is { } bid ? StoredValues.Format(bid) : DBNull.Value);
            command.Parameters.AddWithValue("$ask", quote.BestAsk is { } ask ? StoredValues.Format(ask) : DBNull.Value);
            command.Parameters.AddWithValue("$observed", StoredValues.Format(quote.ObservedAt));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyList<JitaQuote> Quotes()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT type_id, best_bid, best_ask, observed_at FROM jita_quotes;";
        using var reader = command.ExecuteReader();
        var quotes = new List<JitaQuote>();

        while (reader.Read())
        {
            quotes.Add(new JitaQuote(reader.GetInt32(0),
                reader.IsDBNull(1) ? null : StoredValues.ParseDecimal(reader.GetString(1)),
                reader.IsDBNull(2) ? null : StoredValues.ParseDecimal(reader.GetString(2)),
                StoredValues.ParseDate(reader.GetString(3))));
        }

        return quotes;
    }

    public void SaveAverages(IReadOnlyDictionary<int, decimal> averages, DateTimeOffset observedAt)
    {
        ArgumentNullException.ThrowIfNull(averages);

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO ccp_average_prices VALUES ($type, $price, $observed);";

        foreach (var (typeId, price) in averages)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("$type", typeId);
            command.Parameters.AddWithValue("$price", StoredValues.Format(price));
            command.Parameters.AddWithValue("$observed", StoredValues.Format(observedAt));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyDictionary<int, decimal> Averages()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT type_id, average_price FROM ccp_average_prices;";
        using var reader = command.ExecuteReader();
        var averages = new Dictionary<int, decimal>();

        while (reader.Read())
        {
            averages[reader.GetInt32(0)] = StoredValues.ParseDecimal(reader.GetString(1));
        }

        return averages;
    }

    public PriceBook Book()
    {
        return new PriceBook(Quotes(), Averages(), NoJitaPriceTypeIds());
    }

    /// <summary>
    /// Stored types the CCP average prices instead of Jita. A type the app has not named yet keeps its Jita price
    /// until it is stored.
    /// </summary>
    public HashSet<int> NoJitaPriceTypeIds()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT type_id, group_id, category_id FROM item_types;";
        using var reader = command.ExecuteReader();
        var ignored = new HashSet<int>();

        while (reader.Read())
        {
            if (NoJitaPriceTypes.Contains(reader.GetInt32(1), reader.GetInt32(2)))
            {
                ignored.Add(reader.GetInt32(0));
            }
        }

        return ignored;
    }
}
