using EveIncomeCockpit.Infrastructure.Buyback;

namespace EveIncomeCockpit.Tests.Buyback;

public sealed class JaniceJsonTests
{
    [Fact]
    public void The_raw_buy_total_of_the_priced_variant_is_read_with_the_percentage_apart()
    {
        var quote = JaniceJson.ParseAppraisal(Appraisal("immediate"), "abc");

        Assert.Equal((1_000_000.5m, 0.9m, 2), (quote.RawBuyValue, quote.PriceShare, quote.MarketId));
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero), quote.Expires);
    }

    [Fact]
    public void A_top_five_appraisal_uses_the_top_five_average()
    {
        Assert.Equal(990_000m, JaniceJson.ParseAppraisal(Appraisal("top5percent"), "abc").RawBuyValue);
    }

    [Theory]
    [InlineData("other")]
    [InlineData("unknown")]
    public void Another_code_or_an_unknown_variant_is_invalid(string variantOrCode)
    {
        var body = variantOrCode == "other" ? Appraisal("immediate") : Appraisal(variantOrCode);
        var code = variantOrCode == "other" ? "xyz" : "abc";

        Assert.Throws<InvalidDataException>(() => JaniceJson.ParseAppraisal(body, code));
    }

    internal static string Appraisal(string variant, string code = "abc", decimal buy = 1_000_000.5m, string expires = "2026-12-09T12:00:00Z")
    {
        return $$$"""
            {"code":"{{{code}}}","pricePercentage":0.9,"pricingVariant":"{{{variant}}}","expires":"{{{expires}}}","market":{"id":2,"name":"Jita 4-4"},
             "effectivePrices":{"totalBuyPrice":900000.45},"immediatePrices":{"totalBuyPrice":{{{buy.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}},
             "top5AveragePrices":{"totalBuyPrice":990000}}
            """;
    }
}
