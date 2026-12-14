namespace MyRpg.Core;

/// <summary>
/// A named group of rules a character can have: a race, a class level, a feat, an item.
/// </summary>
public record Layer(string Name, IReadOnlyList<IRule> Rules)
{
    /// <summary>What the layer lets the character do.</summary>
    public IReadOnlyList<Feature> Features { get; init; } = [];

    /// <summary>What the layer asks the player to pick.</summary>
    public IReadOnlyList<Choice> Choices { get; init; } = [];

    /// <summary>What the layer asks of the character that has it.</summary>
    public IReadOnlyList<Check> Checks { get; init; } = [];

    /// <summary>
    /// The kinds of layer this is, like "Skill Proficiency", or "Wizard Spell" and "Sorcerer Spell" together.
    /// A choice can offer a whole group.
    /// </summary>
    public IReadOnlyList<string> Groups { get; init; } = [];

    /// <summary>
    /// The names of the layers this one needs on the character too, like a squire for a knight.
    /// Without one, the sheet is worked out all the same, and lists it with the checks that fail.
    /// </summary>
    public IReadOnlyList<string> Requires { get; init; } = [];

    /// <summary>Whether a character can have this layer more than once, like +1 to an ability score.</summary>
    public bool Stacks { get; init; }

    /// <summary>
    /// The parts of this layer that wait for another layer, by the name of the layer each one waits for.
    /// The part of a monastic tradition with "Monk 6" joins the character once Monk 6 is on it.
    /// </summary>
    public IReadOnlyDictionary<string, Layer> Parts { get; init; } = new Dictionary<string, Layer>();

    /// <summary>The layer that asked for this one, when it was picked for a choice.</summary>
    public string? AskedBy { get; init; }

    /// <summary>
    /// How the steps of a value show this layer. A picked layer comes with the layer that asked for it:
    /// "Monk 4: Strength +1".
    /// </summary>
    public string Source => AskedBy == null ? Name : $"{AskedBy}: {Name}";
}
