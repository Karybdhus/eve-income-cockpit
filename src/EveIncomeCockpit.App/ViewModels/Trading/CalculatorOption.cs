namespace EveIncomeCockpit.App.ViewModels.Trading;

/// <summary>One choice in a fee calculator list; the label is what the list shows.</summary>
public sealed record CalculatorOption<T>(string Label, T Value)
{
    public override string ToString()
    {
        return Label;
    }
}
