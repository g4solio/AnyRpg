namespace AnyRpg.Core;

/// <summary>
/// What a rule wants done to one value of the sheet, like "add 1 to AC".
/// The amount can be endless, <see cref="double.PositiveInfinity"/>, which a rule file writes unlimited.
/// One that is not a number is a mistake.
/// </summary>
public record Change(string Value, Operation Operation, double Amount)
{
    /// <summary>
    /// For an <see cref="Operation.Add"/>, the cap it adds up to, like "add 2, up to 20".
    /// Without it nothing caps the add. See <see cref="Operation"/>.
    /// </summary>
    public double? UpTo { get; init; }

    /// <summary>How the value is rounded, once every step is applied: see <see cref="Rounding"/>.</summary>
    public Rounding? Round { get; init; }
}
