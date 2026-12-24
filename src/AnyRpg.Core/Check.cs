namespace AnyRpg.Core;

/// <summary>
/// Something the rules ask of a character, like "Strength is at most 20", and the layer that asks it.
/// A check stops nothing: the sheet is worked out all the same, and lists the checks that do not hold.
/// </summary>
public record Check(string Name, Func<SheetReader, bool> Holds, string Source)
{
    /// <summary>Where the check is written, when a file writes it.</summary>
    public Place? At { get; init; }
}
