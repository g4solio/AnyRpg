namespace AnyRpg.Core;

/// <summary>
/// A question a layer asks the player, and the ways to answer it. Most questions have one way.
/// One with more, like two small things or one big one, takes an answer that fits one of its ways whole.
/// See docs/rule-files.md, "Choices".
/// </summary>
public record Choice(string Name, IReadOnlyList<Way> Ways, string Source)
{
    /// <summary>
    /// Which copy of its layer asks it, from 0, when the layer stacks and the character has it more than once:
    /// each copy answers its own choices. The copies are counted in the order of the character's layers.
    /// </summary>
    public int Copy { get; init; }

    /// <summary>Where the choice is written, when a file writes it.</summary>
    public Place? At { get; init; }

    /// <summary>The layer that asks, as a message names it: "Boon", and "Boon (2)" for its second copy.</summary>
    public string AskedBy => Copy == 0 ? Source : $"{Source} ({Copy + 1})";

    /// <summary>Whether any of its ways offers the layer.</summary>
    public bool Allows(Layer layer) => Ways.Any(way => way.Allows(layer));

    /// <summary>The choice with each way as the layers of a character make it: see <see cref="Way.Widened"/>.</summary>
    public Choice Widened(IReadOnlyCollection<Layer> layers) =>
        this with { Ways = Ways.Select(way => way.Widened(layers)).ToList() };
}
