namespace MyRpg.Core;

/// <summary>The numbers of a character, each one with the story of where it comes from.</summary>
public class Sheet
{
    private readonly OrderedDictionary<string, List<Step>> _steps = new();

    internal Sheet()
    {
    }

    /// <summary>The names of the values, in the order the rules first mention them: the base rules come first.</summary>
    public IEnumerable<string> Values => _steps.Keys;

    public double this[string value] => Defines(value)
        ? ValueOrZero(value)
        : throw new KeyNotFoundException($"The sheet has no value named '{value}'.");

    /// <summary>What the character can do, in the order the layers grant it.</summary>
    public IReadOnlyList<Feature> Features { get; internal set; } = [];

    /// <summary>
    /// The checks the character does not pass, in the order the layers ask them.
    /// Then the layers a layer requires and the character lacks, as "Requires Squire".
    /// </summary>
    public IReadOnlyList<Check> FailedChecks { get; internal set; } = [];

    public bool Defines(string value) => _steps.ContainsKey(value);

    /// <summary>
    /// The steps that make up the value, in the order they are applied: read from top to bottom, they give the value.
    /// Operations come in the order of <see cref="Operation"/>. Within one operation the layers keep their order:
    /// the base rules, what the player entered, then the layers as the character got them.
    /// </summary>
    public IReadOnlyList<Step> Explain(string value) =>
        _steps.TryGetValue(value, out var steps) ? steps : [];

    internal double ValueOrZero(string value) =>
        Explain(value).Aggregate(0.0, (total, step) => step.ApplyTo(total));

    internal void Add(string value, Step step)
    {
        if (!_steps.ContainsKey(value))
            _steps[value] = new List<Step>();

        // Steps arrive in layer order; this is the one place that puts them in operation order.
        var steps = _steps[value];
        var position = steps.FindLastIndex(other => other.Operation <= step.Operation) + 1;
        steps.Insert(position, step);
    }

    // Equals and not !=, which calls a value that is not a number different from itself: it would never settle.
    internal IEnumerable<string> DifferencesWith(Sheet other) =>
        Values.Union(other.Values)
            .Where(value => Defines(value) != other.Defines(value) || !ValueOrZero(value).Equals(other.ValueOrZero(value)));
}
