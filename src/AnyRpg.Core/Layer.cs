namespace AnyRpg.Core;

/// <summary>
/// A named group of rules a character can have: a race, a class level, a feat, an item.
/// </summary>
public record Layer(string Name, IReadOnlyList<IRule> Rules)
{
    /// <summary>Facts about the layer itself, by name, like the range of a spell. They are shown, and no rule reads them.</summary>
    public IReadOnlyDictionary<string, string> About { get; init; } = new Dictionary<string, string>();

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
    /// What the layer adds to groups, by group: layers and other groups. A choice of the character that offers
    /// one of those groups then offers what is added too, like the spells of a level a class reaches.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> AddsTo { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>
    /// The names of the layers this one needs on the character too, like a squire for a knight.
    /// Without one, this layer gives nothing, and the sheet lists the one missing with the checks that fail.
    /// </summary>
    public IReadOnlyList<string> Requires { get; init; } = [];

    /// <summary>
    /// The names of layers of which this one needs at least one on the character, like a pass any of three guilds can stamp.
    /// Without any of them, this layer gives nothing, and the sheet lists them with the checks that fail. Empty, it needs none.
    /// </summary>
    public IReadOnlyList<string> RequiresOneOf { get; init; } = [];

    /// <summary>
    /// The layers that come with this one, like the two skills of a background.
    /// They are on the character as long as this one is, right after it.
    /// </summary>
    public IReadOnlyList<Layer> Brings { get; init; } = [];

    /// <summary>Whether a character can have this layer more than once, like +1 to an ability score.</summary>
    public bool Stacks { get; init; }

    /// <summary>
    /// The parts of this layer that wait for another layer, by the name of the layer each one waits for.
    /// The part of a monastic tradition with "Monk 6" joins the character once Monk 6 is on it.
    /// </summary>
    public IReadOnlyDictionary<string, Layer> Parts { get; init; } = new Dictionary<string, Layer>();

    /// <summary>
    /// Where the layer is written, when a file writes it: the line of its name. A level is where its number is,
    /// and a part where the layer it waits for is named.
    /// </summary>
    public Place? At { get; init; }

    /// <summary>The layer this one came with: the one that asked for it in a choice, or that brought it.</summary>
    public string? CameWith { get; init; }

    /// <summary>
    /// How the steps of a value show this layer. A layer picked for a choice comes with the layer that asked for it,
    /// "Monk 4: Strength +1", and a layer that another brings with that one, "Acolyte: Insight Proficiency".
    /// </summary>
    public string Source => CameWith == null ? Name : $"{CameWith}: {Name}";
}
