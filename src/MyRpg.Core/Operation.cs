namespace MyRpg.Core;

/// <summary>
/// What a change does to a value.
/// Operations are applied in the order they are listed here, whatever the order of the layers:
/// first every Add, then every AtLeast, then every AtMost, then every Times.
/// An Add with a cap, <see cref="Change.UpTo"/>, comes after every Add without one, the lowest cap first.
/// </summary>
public enum Operation
{
    /// <summary>Adds the amount to the value: with a cap, only what fits under it, and it never lowers the value.</summary>
    Add,

    /// <summary>Raises the value to the amount, if it is lower.</summary>
    AtLeast,

    /// <summary>Lowers the value to the amount, if it is higher.</summary>
    AtMost,

    /// <summary>Multiplies the value by the amount.</summary>
    Times,
}
