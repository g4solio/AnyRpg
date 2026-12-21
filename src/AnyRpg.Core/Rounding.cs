namespace AnyRpg.Core;

/// <summary>
/// How a value is rounded to a whole number, once every step is applied, like a speed halved and rounded down.
/// The steps of one value that say how all say the same: see <see cref="Change.Round"/>.
/// </summary>
public enum Rounding
{
    Down,
    Up,
}
