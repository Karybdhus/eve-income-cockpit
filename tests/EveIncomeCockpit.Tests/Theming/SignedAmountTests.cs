using EveIncomeCockpit.App.Views;

namespace EveIncomeCockpit.Tests.Theming;

public sealed class SignedAmountTests
{
    [Theory]
    [InlineData("-857,36 ISK", -1)]
    [InlineData("-3,9 Mrd", -1)]
    [InlineData("< -999 %", -1)]
    [InlineData("−5 Mio", -1)]
    [InlineData("1.002.431.021 ISK", 1)]
    [InlineData("6,8 %", 1)]
    [InlineData("0", 0)]
    [InlineData("0,00 ISK", 0)]
    [InlineData("unbekannt", 0)]
    [InlineData("", 0)]
    [InlineData(null, 0)]
    public void The_sign_comes_from_the_shown_number(string? text, int sign)
    {
        Assert.Equal(sign, SignedAmount.SignOf(text));
    }
}
