namespace MyRpg.Core;

/// <summary>
/// A question a layer asks the player, and the ways to answer it. Most questions have one way.
/// One with more, like two small things or one big one, takes an answer that fits one of its ways whole.
/// See docs/rule-files.md, "Choices".
/// </summary>
public record Choice(string Name, IReadOnlyList<Way> Ways, string Source)
{
    /// <summary>Whether any of its ways offers the layer.</summary>
    public bool Allows(Layer layer) => Ways.Any(way => way.Allows(layer));

    /// <summary>The choice with each way as the layers of a character make it: see <see cref="Way.Widened"/>.</summary>
    public Choice Widened(IReadOnlyCollection<Layer> layers) =>
        this with { Ways = Ways.Select(way => way.Widened(layers)).ToList() };
}
