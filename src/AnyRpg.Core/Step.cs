namespace AnyRpg.Core;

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

    /// <summary>Where the rule that asked for the step is written, when it was read from a file: see <see cref="IRule.At"/>.</summary>
    public Place? At { get; init; }

    internal double ApplyTo(double total) => Operation switch
    {
        // A raise stops at the cap, and a value past the cap keeps what it has: the cap lowers no value.
        // An amount below 0 takes off, as it would without a cap.
        Operation.Add when UpTo is { } cap => Math.Min(total + Amount, Math.Max(total, cap)),
        Operation.Add => total + Amount,
        Operation.AtLeast => Math.Max(total, Amount),
        Operation.AtMost => Math.Min(total, Amount),
        // Nothing multiplied stays nothing, and so does an endless amount multiplied by nothing,
        // which to a computer is no number.
        Operation.Times => total == 0 || Amount == 0 ? 0 : total * Amount,
        _ => throw new ArgumentOutOfRangeException(nameof(Operation), Operation, "Unknown operation.")
    };
}
