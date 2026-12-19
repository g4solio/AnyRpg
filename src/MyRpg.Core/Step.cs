namespace MyRpg.Core;

/// <summary>
/// One step in the making of a value: which layer asked for it, what it does,
/// and which values the rule read to decide.
/// </summary>
public record Step(string Source, Operation Operation, double Amount, IReadOnlyCollection<string> Reads)
{
    /// <summary>The cap of an add, as the change gave it: see <see cref="Change.UpTo"/>.</summary>
    public double? UpTo { get; init; }

    /// <summary>How the value is rounded, as the change gave it: see <see cref="Change.Round"/>.</summary>
    public Rounding? Round { get; init; }

    internal double ApplyTo(double total) => Operation switch
    {
        // What fits under the cap, and never less than the value was: it never lowers one, whatever the amount.
        Operation.Add when UpTo is { } cap => Math.Max(total, Math.Min(total + Amount, cap)),
        Operation.Add => total + Amount,
        Operation.AtLeast => Math.Max(total, Amount),
        Operation.AtMost => Math.Min(total, Amount),
        // Nothing multiplied stays nothing, and so does an endless amount multiplied by nothing,
        // which to a computer is no number.
        Operation.Times => total == 0 || Amount == 0 ? 0 : total * Amount,
        _ => throw new ArgumentOutOfRangeException(nameof(Operation), Operation, "Unknown operation.")
    };
}
