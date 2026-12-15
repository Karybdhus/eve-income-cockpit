using System.Globalization;

using EveIncomeCockpit.Core.Loyalty;
using EveIncomeCockpit.Infrastructure.Storage;

namespace EveIncomeCockpit.Infrastructure.Loyalty;

/// <summary>
/// The offers of the loyalty point stores, one set per fetch that changed them. Required items are kept as
/// "type:quantity" pairs separated by ";".
/// </summary>
public sealed class LoyaltyOfferStore(string databasePath)
{
    /// <summary>Stores the offers unless they equal the newest stored set of the corporation; true when stored.</summary>
    public bool SaveIfChanged(long corporationId, DateTimeOffset fetchedAt, IReadOnlyList<LoyaltyOffer> offers)
    {
        ArgumentNullException.ThrowIfNull(offers);

        var newest = Catalog().Newest(corporationId);

        if (newest is not null && Same(newest.Offers, offers))
        {
            return false;
        }

        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var transaction = connection.BeginTransaction();
        var fetched = StoredValues.Format(fetchedAt);

        using (var set = connection.CreateCommand())
        {
            set.CommandText = "INSERT OR IGNORE INTO loyalty_offer_sets (corporation_id, fetched_at) VALUES ($corporation, $fetched);";
            set.Parameters.AddWithValue("$corporation", corporationId);
            set.Parameters.AddWithValue("$fetched", fetched);
            set.ExecuteNonQuery();
        }

        foreach (var offer in offers)
        {
            Insert(connection, fetched, offer with { CorporationId = corporationId });
        }

        transaction.Commit();

        return true;
    }

    /// <summary>Every item type an offer gives or requires; the static data names nearly all of them without a request.</summary>
    public IReadOnlyList<int> ItemTypes()
    {
        var catalog = Catalog();

        return catalog.Corporations
            .SelectMany(catalog.Sets)
            .SelectMany(set => set.Offers)
            .SelectMany(offer => offer.RequiredItems.Select(item => item.TypeId).Append(offer.TypeId))
            .Distinct()
            .ToList();
    }

    public OfferCatalog Catalog()
    {
        using var connection = SqliteConnections.OpenReadWrite(databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.corporation_id, s.fetched_at, o.offer_id, o.type_id, o.quantity, o.lp_cost, o.isk_cost, o.required_items
            FROM loyalty_offer_sets s
            LEFT JOIN loyalty_offers o ON o.corporation_id = s.corporation_id AND o.fetched_at = s.fetched_at
            ORDER BY s.corporation_id, s.fetched_at, o.offer_id;
            """;
        using var reader = command.ExecuteReader();
        var sets = new Dictionary<(long Corporation, string Fetched), List<LoyaltyOffer>>();

        while (reader.Read())
        {
            var key = (reader.GetInt64(0), reader.GetString(1));
            var offers = sets.TryGetValue(key, out var known) ? known : sets[key] = [];

            if (!reader.IsDBNull(2))
            {
                offers.Add(new LoyaltyOffer(key.Item1, reader.GetInt64(2), reader.GetInt32(3), reader.GetInt64(4), reader.GetInt64(5),
                    StoredValues.ParseDecimal(reader.GetString(6)), ParseItems(reader.GetString(7))));
            }
        }

        return new OfferCatalog(sets.Select(set => new OfferSet(set.Key.Corporation, StoredValues.ParseDate(set.Key.Fetched), set.Value)).ToList());
    }

    private static void Insert(Microsoft.Data.Sqlite.SqliteConnection connection, string fetched, LoyaltyOffer offer)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO loyalty_offers (corporation_id, fetched_at, offer_id, type_id, quantity, lp_cost, isk_cost, required_items)
            VALUES ($corporation, $fetched, $offer, $type, $quantity, $lp, $isk, $items);
            """;
        command.Parameters.AddWithValue("$corporation", offer.CorporationId);
        command.Parameters.AddWithValue("$fetched", fetched);
        command.Parameters.AddWithValue("$offer", offer.OfferId);
        command.Parameters.AddWithValue("$type", offer.TypeId);
        command.Parameters.AddWithValue("$quantity", offer.Quantity);
        command.Parameters.AddWithValue("$lp", offer.LpCost);
        command.Parameters.AddWithValue("$isk", StoredValues.Format(offer.IskCost));
        command.Parameters.AddWithValue("$items", FormatItems(offer.RequiredItems));
        command.ExecuteNonQuery();
    }

    private static bool Same(IReadOnlyList<LoyaltyOffer> stored, IReadOnlyList<LoyaltyOffer> fetched)
    {
        return stored.Count == fetched.Count
            && stored.OrderBy(offer => offer.OfferId).Zip(fetched.OrderBy(offer => offer.OfferId))
                .All(pair => pair.First.OfferId == pair.Second.OfferId && pair.First.SameDealAs(pair.Second with { CorporationId = pair.First.CorporationId }));
    }

    private static string FormatItems(IReadOnlyList<OfferItem> items)
    {
        return string.Join(';', items.Select(item => string.Create(CultureInfo.InvariantCulture, $"{item.TypeId}:{item.Quantity}")));
    }

    private static List<OfferItem> ParseItems(string text)
    {
        return text.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split(':'))
            .Select(parts => new OfferItem(int.Parse(parts[0], CultureInfo.InvariantCulture), long.Parse(parts[1], CultureInfo.InvariantCulture)))
            .ToList();
    }
}
