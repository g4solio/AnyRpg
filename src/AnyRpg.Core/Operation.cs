namespace AnyRpg.Core;

/// <summary>
/// What a change does to a value.
/// Operations are applied in the order they are listed here, whatever the order of the layers:
/// first every Add, then every AtLeast, then every AtMost, then every Times.
/// An Add with a cap, <see cref="Change.UpTo"/>, comes after every Add without one, in the order of the layers.
/// </summary>
public enum Operation
{
    /// <summary>Adds the amount to the value. A cap stops a raise there, and lowers no value.</summary>
    Add,

    /// <summary>Raises the value to the amount, if it is lower.</summary>
    AtLeast,

    /// <summary>Lowers the value to the amount, if it is higher.</summary>
    AtMost,

    /// <summary>Multiplies the value by the amount.</summary>
    Times,
}
