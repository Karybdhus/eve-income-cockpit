using Avalonia;
using Avalonia.Controls;

namespace EveIncomeCockpit.App.Views;

/// <summary>
/// Colours a money cell by its sign: incoming green, outgoing red, zero and unknown in the text colour. Set on table
/// columns of flows (profit, fees, costs, amounts) through the "signed" cell class, never on prices or stock values.
/// </summary>
public static class SignedAmount
{
    public static readonly AttachedProperty<bool> IsSignedProperty =
        AvaloniaProperty.RegisterAttached<TextBlock, bool>("IsSigned", typeof(SignedAmount));

    static SignedAmount()
    {
        IsSignedProperty.Changed.AddClassHandler<TextBlock>((block, _) => Update(block));
        TextBlock.TextProperty.Changed.AddClassHandler<TextBlock>((block, _) => Update(block));
    }

    public static bool GetIsSigned(TextBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);

        return block.GetValue(IsSignedProperty);
    }

    public static void SetIsSigned(TextBlock block, bool value)
    {
        ArgumentNullException.ThrowIfNull(block);

        block.SetValue(IsSignedProperty, value);
    }

    /// <summary>-1 for an outgoing amount, 1 for an incoming one, 0 for zero or text without a number.</summary>
    public static int SignOf(string? text)
    {
        var digit = text?.IndexOfAny("0123456789".ToCharArray()) ?? -1;

        if (digit < 0)
        {
            return 0;
        }

        var number = text![digit..];

        if (number.All(character => character is '0' or '.' or ',' or ' ' or '%' || char.IsLetter(character)))
        {
            return 0;
        }

        return text.AsSpan(0, digit).IndexOfAny('-', '−') >= 0 ? -1 : 1;
    }

    private static void Update(TextBlock block)
    {
        var sign = GetIsSigned(block) ? SignOf(block.Text) : 0;

        block.Classes.Set("positive", sign > 0);
        block.Classes.Set("negative", sign < 0);
    }
}
