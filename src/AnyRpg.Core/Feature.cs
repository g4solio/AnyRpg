namespace AnyRpg.Core;

/// <summary>
/// Something a character can do, in words rather than numbers, and the layer that grants it.
/// A description can follow the sheet, like "Regain 1d10 + 4 hit points." at level 4: the layer then says how
/// with <see cref="Describe"/>, and the sheet lists the feature with its description worked out.
/// A feature can hold only at times, like one that asks for no armor: the layer then says when
/// with <see cref="Condition"/>, and the sheet lists the feature only while it holds.
/// A layer on the character more than once lists its features with each copy. A feature can be one for all of them:
/// the layer then says so with <see cref="Once"/>, and the sheet lists it once.
/// </summary>
public record Feature(string Name, string Description, string Source)
{
    /// <summary>Whether the character has the feature, on the settled sheet. Without it the feature always holds.</summary>
    public Func<SheetReader, bool>? Condition { get; init; }

    /// <summary>Works the description out from the settled sheet. Without it the description stays as it is.</summary>
    public Func<SheetReader, string>? Describe { get; init; }

    /// <summary>Whether the sheet lists the feature once, however many copies of its layer the character has.</summary>
    public bool Once { get; init; }

    /// <summary>Where the feature is written, when a file writes it.</summary>
    public Place? At { get; init; }
}
