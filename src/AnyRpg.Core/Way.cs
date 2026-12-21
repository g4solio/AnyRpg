namespace AnyRpg.Core;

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

    /// <summary>
    /// The way as the layers of a character make it: a group in <see cref="From"/> holds too
    /// what those layers add to it, and what they add to that in turn.
    /// <code>
    ///   from: Cleric Spell List
    ///           |
    ///           +-- Cleric 1 adds 1st-Level Cleric Spell
    ///           +-- Cleric 3 adds 2nd-Level Cleric Spell
    /// </code>
    /// See docs/rule-files.md, "A group a layer adds to".
    /// </summary>
    public Way Widened(IEnumerable<Layer> layers) => this with { From = Widened(From, layers) };

    /// <summary>The names, and what the layers add to each one, and to that in turn: each name once.</summary>
    public static IReadOnlyList<string> Widened(IEnumerable<string> names, IEnumerable<Layer> layers)
    {
        var added = layers.SelectMany(layer => layer.AddsTo)
            .SelectMany(group => group.Value, (group, name) => (Group: group.Key, Name: name))
            .ToLookup(addition => addition.Group, addition => addition.Name);

        var widened = new List<string>();
        var waiting = new Queue<string>(names);

        // A name already in is not followed again, so two groups that add each other end too.
        while (waiting.TryDequeue(out var name))
        {
            if (widened.Contains(name))
                continue;

            widened.Add(name);
            foreach (var more in added[name])
                waiting.Enqueue(more);
        }

        return widened;
    }
}
