using System.Globalization;
using System.Text.Json;

using EveIncomeCockpit.Core.Buyback;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>
/// Reads a Janice appraisal. The effective prices already contain the issuer's percentage, so the raw buy total of the
/// variant the appraisal was priced with is read instead, and the percentage is kept apart.
/// </summary>
public static class JaniceJson
{
    public static AppraisalQuote ParseAppraisal(string body, string code)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (root.GetProperty("code").GetString() != code)
            {
                throw new InvalidDataException("Janice answered with another appraisal.");
            }

            var buy = PricesOf(root).GetProperty("totalBuyPrice").GetDecimal();
            var share = root.GetProperty("pricePercentage").GetDecimal();
            var expires = DateTimeOffset.Parse(root.GetProperty("expires").GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

            return buy >= 0m && share > 0m
                ? new AppraisalQuote(code, buy, share, MarketOf(root), expires)
                : throw new InvalidDataException("Janice appraisal without buy value or percentage.");
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or ArgumentNullException)
        {
            throw new InvalidDataException("Janice appraisal is not valid data.", error);
        }
    }

    private static JsonElement PricesOf(JsonElement root)
    {
        return root.GetProperty("pricingVariant").GetString() switch
        {
            "immediate" => root.GetProperty("immediatePrices"),
            "top5percent" => root.GetProperty("top5AveragePrices"),
            _ => throw new InvalidDataException("Unknown Janice pricing variant."),
        };
    }

    private static int? MarketOf(JsonElement root)
    {
        return root.TryGetProperty("market", out var market) && market.ValueKind == JsonValueKind.Object && market.TryGetProperty("id", out var id)
            ? id.GetInt32()
            : null;
    }
}
