namespace MyRpg.Core;

/// <summary>
/// One way to answer a choice: pick this many layers out of the ones on offer.
/// <code>
///   Monk 1
///     |
///     +-- choose "Skills", pick 2, from:
///           |
///           +-- "Stealth Proficiency"  -->  the layer with that name
///           +-- "Skill Proficiency"    -->  every layer in that group
/// </code>
/// So a name in <see cref="From"/> stands for one layer, or for all the layers of a group.
/// <see cref="Pick"/> reads the settled sheet, so how many to pick can grow with a level.
/// See docs/rule-files.md, "Choices".
/// </summary>
public record Way(Func<SheetReader, double> Pick, IReadOnlyList<string> From)
{
    public bool Allows(Layer layer) => From.Contains(layer.Name) || layer.Groups.Any(From.Contains);
}
