namespace AnyRpg.Core;

/// <summary>A rule that always adds the same amount, whatever the sheet says.</summary>
public record ConstantRule(string Value, double Amount) : IRule
{
    public Place? At { get; init; }

    public IEnumerable<Change> Apply(SheetReader sheet) => [new Change(Value, Operation.Add, Amount)];
}
