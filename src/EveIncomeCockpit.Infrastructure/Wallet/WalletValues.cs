using System.Globalization;

namespace EveIncomeCockpit.Infrastructure.Wallet;

/// <summary>
/// Exact text formats for stored wallet values: invariant decimals and UTC round-trip timestamps,
/// so text comparison in SQL orders timestamps correctly.
/// </summary>
internal static class WalletValues
{
    public static string Format(decimal value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    public static string Format(DateTimeOffset value)
    {
        return value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
    }

    public static decimal ParseDecimal(string value)
    {
        return decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    public static DateTimeOffset ParseDate(string value)
    {
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
    }
}
