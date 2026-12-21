namespace AnyRpg.Core;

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
    /// The facts about each layer that gives any, by the name of the layer, in the order of the layers.
    /// A feature names the layer it comes from, so its facts are found by its <see cref="Feature.Source"/>.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> About { get; internal set; } =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();

    /// <summary>
    /// The checks the character does not pass, in the order the layers ask them.
    /// Then the layers a layer requires and the character lacks, as "Requires Squire",
    /// or "Requires Carters, Boatmen or Riders" for a list it needs one of.
    /// </summary>
    public IReadOnlyList<Check> FailedChecks { get; internal set; } = [];

    public bool Defines(string value) => _steps.ContainsKey(value);

    /// <summary>
    /// The steps that make up the value, in the order they are applied: read from top to bottom, they give the value.
    /// Operations come in the order of <see cref="Operation"/>, adds with a cap after the others.
    /// Within one operation the steps keep the order of the layers: the base rules, what the player entered,
    /// then the layers as the character got them. The steps of one layer keep the order of its rules.
    /// Only adds with a cap give another number in another order: each raises what the one before it left.
    /// </summary>
    public IReadOnlyList<Step> Explain(string value) =>
        _steps.TryGetValue(value, out var steps) ? steps : [];

    // Rounded once, after the last step. Two steps that round apart are a mistake the engine reports:
    // until then the first of them says how.
    internal double ValueOrZero(string value)
    {
        var steps = Explain(value);
        var unrounded = steps.Aggregate(0.0, (total, step) => step.ApplyTo(total));

        return steps.Select(step => step.Round).FirstOrDefault(round => round != null) switch
        {
            Rounding.Down => Math.Floor(unrounded),
            Rounding.Up => Math.Ceiling(unrounded),
            _ => unrounded,
        };
    }

    internal void Add(string value, Step step)
    {
        if (!_steps.ContainsKey(value))
            _steps[value] = new List<Step>();

        // Steps arrive in layer order; this is the one place that puts them in operation order.
        var steps = _steps[value];
        var position = steps.FindLastIndex(other => OrderOf(other).CompareTo(OrderOf(step)) <= 0) + 1;
        steps.Insert(position, step);
    }

    // A step without a cap comes before every step with one. The steps with a cap keep the order they arrive in.
    private static (Operation, bool) OrderOf(Step step) => (step.Operation, step.UpTo != null);

    // Equals and not !=, which calls a value that is not a number different from itself: it would never settle.
    internal IEnumerable<string> DifferencesWith(Sheet other) =>
        Values.Union(other.Values)
            .Where(value => Defines(value) != other.Defines(value) || !ValueOrZero(value).Equals(other.ValueOrZero(value)));
}
