using System.Globalization;
using MyRpg.Core;
using YamlDotNet.RepresentationModel;

namespace MyRpg.Rules;

/// <summary>
/// A rule file, once read: the layers written in it, the formulas they hold and the values they give.
/// <code>
/// name: Dwarf
/// sheet:
///   Constitution: { add: 2 }
/// </code>
/// Everything a rule file can say is described in docs/rule-files.md.
/// </summary>
internal class RuleFile : YamlFile
{
    private static readonly string[] NextToLevels = [Keywords.Name, Keywords.Levels, Keywords.Counts];

    private readonly List<Formula> _formulas = [];
    private readonly HashSet<string> _values = [];

    // The names of layers that parts wait for, that layers require or bring and that choices offer,
    // where they are written. They can be layers of another file, so they are checked once every file is read.
    private readonly List<(string Layer, YamlNode Name)> _parts = [];
    private readonly List<(string Layer, YamlNode Name)> _requires = [];
    private readonly List<(string Layer, YamlNode Name, List<Layer> Brought)> _brings = [];
    private readonly List<(Choice Choice, YamlNode Name)> _options = [];

    public RuleFile(string yaml, string file) : base(file)
    {
        Layers = Documents(yaml).SelectMany(LayersOf).ToList();
    }

    /// <summary>
    /// The layers of the file, each with the line of its name.
    /// Every level of a layer is at the line of the layer's name.
    /// </summary>
    public IReadOnlyList<(Layer Layer, long Line)> Layers { get; }

    /// <summary>
    /// Every formula of the file. What they read is checked once all the files are read:
    /// a formula can read a value another file gives.
    /// </summary>
    public IReadOnlyList<Formula> Formulas => _formulas;

    /// <summary>The values the layers of the file give: those of every sheet, and those its levels count in.</summary>
    public IReadOnlySet<string> Values => _values;

    /// <summary>
    /// Refuses a part that waits for no layer, a layer that requires or brings no layer,
    /// and a choice that offers no layer and no group.
    /// </summary>
    public void RefuseUnknownNames(IReadOnlySet<string> layers, IReadOnlySet<string> layersAndGroups)
    {
        foreach (var (layer, name) in _parts.Where(part => !layers.Contains(Text(part.Name))))
            throw Problem(name, $"{layer} has a part with '{Text(name)}', which is no layer.");

        foreach (var (layer, name) in _requires.Where(required => !layers.Contains(Text(required.Name))))
            throw Problem(name, $"{layer} requires '{Text(name)}', which is no layer.");

        foreach (var (layer, name, _) in _brings.Where(brought => !layers.Contains(Text(brought.Name))))
            throw Problem(name, $"{layer} brings '{Text(name)}', which is no layer.");

        foreach (var (choice, name) in _options.Where(option => !layersAndGroups.Contains(Text(option.Name))))
            throw Problem(name,
                $"{choice.Source} offers '{Text(name)}' for {choice.Name}, which is no layer and no group.");
    }

    /// <summary>Gives every layer of the file the layers it brings, once the layers of every file are known.</summary>
    public void Bring(IReadOnlyDictionary<string, Layer> layers)
    {
        foreach (var (_, name, brought) in _brings)
            brought.Add(layers[Text(name)]);
    }

    /// <summary>
    /// Refuses a layer that brings itself, directly or through the layers it brings: laying it out would never end.
    /// It looks at what the layers bring, so it waits until every file has given its layers theirs.
    /// </summary>
    public void RefuseLayersThatBringThemselves(IReadOnlyDictionary<string, Layer> layers)
    {
        foreach (var (layer, name, _) in _brings.Where(brought => LeadsTo(layers[Text(brought.Name)], brought.Layer, [])))
            throw Problem(name, $"{layer} brings '{Text(name)}', which leads back to {layer}.");
    }

    // A layer already looked at is not followed again, so a loop that the layer is no part of ends too.
    private static bool LeadsTo(Layer layer, string name, HashSet<string> seen) =>
        layer.Name == name || (seen.Add(layer.Name) && layer.Brings.Any(brought => LeadsTo(brought, name, seen)));

    private IEnumerable<(Layer, long)> LayersOf(YamlNode document)
    {
        var layer = Mapping(document,
            Keywords.Name, Keywords.Groups, Keywords.Stacks, Keywords.Requires, Keywords.Brings,
            Keywords.Sheet, Keywords.Features, Keywords.Checks, Keywords.Choose, Keywords.With,
            Keywords.Levels, Keywords.Counts);
        var nameNode = Required(layer, Keywords.Name);
        var name = Text(nameNode);
        layer.Children.TryGetValue(Keywords.Counts, out var counts);

        if (!layer.Children.TryGetValue(Keywords.Levels, out var levels))
            return counts == null
                ? [(ReadLayer(name, layer), nameNode.Start.Line)]
                : throw Problem(counts, $"'{Keywords.Counts}' goes only next to '{Keywords.Levels}'.");

        var misplaced = layer.Children.Keys.FirstOrDefault(key => !NextToLevels.Contains(Text(key)));
        if (misplaced != null)
            throw Problem(misplaced,
                $"next to '{Keywords.Levels}' go only '{Keywords.Name}' and '{Keywords.Counts}'; " +
                "everything else goes inside a level.");

        var counted = counts == null ? [] : Names(counts);
        _values.UnionWith(counted);

        return Levels(name, levels, counted).Select(level => (level, nameNode.Start.Line));
    }

    // Every level becomes a layer of its own, which adds 1 to each value the file says its levels count in.
    private IEnumerable<Layer> Levels(string name, YamlNode node, IReadOnlyList<string> counts)
    {
        var levels = ByNumber(node);
        var topLevel = levels.Keys.DefaultIfEmpty().Max();
        IRule[] counters = [.. counts.Select(value => new ConstantRule(value, 1))];

        // A level the file skips still counts as a level.
        for (var level = 1; level <= topLevel; level++)
            yield return ReadLayer($"{name} {level}", PartContent(levels.GetValueOrDefault(level)), counters);
    }

    // 1 and 01 are two keys to YAML, and one level.
    private Dictionary<int, YamlNode> ByNumber(YamlNode levels)
    {
        var byNumber = new Dictionary<int, YamlNode>();

        foreach (var (key, content) in Mapping(levels).Children)
        {
            var level = Count(key, "a level");
            if (!byNumber.TryAdd(level, content))
                throw Problem(key, $"level {level} is written twice.");
        }

        return byNumber;
    }

    private IReadOnlyDictionary<string, Layer> Parts(YamlNode parts, string name)
    {
        var waiting = Mapping(parts).Children;
        _parts.AddRange(waiting.Keys.Select(key => (name, key)));

        return waiting.ToDictionary(
            part => Text(part.Key),
            part => ReadLayer($"{name} {Keywords.With} {Text(part.Key)}", PartContent(part.Value)));
    }

    private IReadOnlyList<string> Requires(YamlNode required, string name)
    {
        var layers = Items(required).ToList();
        _requires.AddRange(layers.Select(layer => (name, layer)));

        return layers.Select(Text).ToList();
    }

    // A layer holds the layers it brings themselves, and they can be layers of another file.
    // So the list starts empty, and Bring fills it once every file is read.
    private IReadOnlyList<Layer> Brings(YamlNode brought, string name)
    {
        var layers = new List<Layer>();
        _brings.AddRange(Items(brought).Select(layer => (name, layer, layers)));

        return layers;
    }

    // A level and a part of a layer hold the same things.
    private YamlMappingNode PartContent(YamlNode? node) =>
        node is null or YamlScalarNode { Value: "" }
            ? new YamlMappingNode()
            : Mapping(node,
                Keywords.Requires, Keywords.Brings, Keywords.Sheet, Keywords.Features, Keywords.Checks, Keywords.Choose);

    private Layer ReadLayer(string name, YamlMappingNode content, params IRule[] counters)
    {
        var rules = content.Children.TryGetValue(Keywords.Sheet, out var sheet) ? Rules(sheet) : [];

        return new Layer(name, [.. counters, .. rules])
        {
            Features = content.Children.TryGetValue(Keywords.Features, out var features) ? Features(features, name) : [],
            Checks = content.Children.TryGetValue(Keywords.Checks, out var checks) ? Checks(checks, name) : [],
            Choices = content.Children.TryGetValue(Keywords.Choose, out var choices) ? Choices(choices, name) : [],
            Groups = content.Children.TryGetValue(Keywords.Groups, out var groups) ? Names(groups) : [],
            Stacks = content.Children.TryGetValue(Keywords.Stacks, out var stacks) && TrueOrFalse(stacks),
            Requires = content.Children.TryGetValue(Keywords.Requires, out var required) ? Requires(required, name) : [],
            Brings = content.Children.TryGetValue(Keywords.Brings, out var brought) ? Brings(brought, name) : [],
            Parts = content.Children.TryGetValue(Keywords.With, out var parts)
                ? Parts(parts, name)
                : new Dictionary<string, Layer>(),
        };
    }

    private IReadOnlyList<Feature> Features(YamlNode features, string source) =>
        Mapping(features).Children
            .Select(line => Feature(Text(line.Key), line.Value, source))
            .ToList();

    // A feature is its description alone, or a text with the condition the feature holds under:
    //   Defense: { text: You gain +1 to AC., if: WearingArmor == 1 }
    private Feature Feature(string name, YamlNode node, string source)
    {
        if (node is YamlScalarNode)
            return Feature(name, node, condition: null, source);

        var options = Mapping(node, Keywords.Text, Keywords.Condition);
        var condition = options.Children.TryGetValue(Keywords.Condition, out var formula) ? Formula(formula) : null;

        return Feature(name, Required(options, Keywords.Text), condition, source);
    }

    // A description can hold formulas in braces, which wait for a sheet to be worked out on.
    private Feature Feature(string name, YamlNode description, Formula? condition, string source)
    {
        var text = new FormulaText(Text(description), FileName, description.Start.Line);
        _formulas.AddRange(text.Formulas);

        return new Feature(name, Text(description), source)
        {
            Describe = text.On,
            Condition = condition == null ? null : condition.IsTrue,
        };
    }

    private IReadOnlyList<Check> Checks(YamlNode checks, string source) =>
        Mapping(checks).Children
            .Select(line => new Check(Text(line.Key), Formula(line.Value).IsTrue, source))
            .ToList();

    private IReadOnlyList<Choice> Choices(YamlNode choices, string source) =>
        Mapping(choices).Children.Select(line => Choice(Text(line.Key), line.Value, source)).ToList();

    private Choice Choice(string name, YamlNode node, string source)
    {
        var choice = Mapping(node, Keywords.Pick, Keywords.From);
        var pick = Pick(Required(choice, Keywords.Pick));
        var from = Items(Required(choice, Keywords.From));

        var asked = new Choice(name, pick, from.Select(Text).ToList(), source);
        _options.AddRange(from.Select(option => (asked, option)));

        return asked;
    }

    // A plain number is checked as the rules are read; a formula once it has a sheet to read.
    private Func<SheetReader, double> Pick(YamlNode node)
    {
        if (!double.TryParse(Text(node), CultureInfo.InvariantCulture, out _))
            return Formula(node).Number;

        var count = Count(node, $"'{Keywords.Pick}'");
        return _ => count;
    }

    private IReadOnlyList<string> Names(YamlNode node) => Items(node).Select(Text).ToList();

    private IReadOnlyList<IRule> Rules(YamlNode sheet) =>
        Mapping(sheet).Children.Select(line => Rule(Text(line.Key), line.Value)).ToList();

    private IRule Rule(string value, YamlNode node)
    {
        _values.Add(value);

        if (node is YamlScalarNode)
            return new FormulaRule(value, Operation.Add, Formula(node));

        var options = Mapping(node, [.. Keywords.Operations.Keys, Keywords.Condition]);
        var operations = options.Children.Where(option => Keywords.Operations.ContainsKey(Text(option.Key))).ToList();

        if (operations.Count != 1)
            throw Problem(options, $"expected exactly one of: {string.Join(", ", Keywords.Operations.Keys)}.");

        var (operation, amount) = operations.Single();
        var condition = options.Children.TryGetValue(Keywords.Condition, out var formula) ? Formula(formula) : null;

        return new FormulaRule(value, Keywords.Operations[Text(operation)], Formula(amount), condition);
    }

    private Formula Formula(YamlNode node)
    {
        var formula = new Formula(Text(node), FileName, node.Start.Line);
        _formulas.Add(formula);

        return formula;
    }

    private bool TrueOrFalse(YamlNode node) =>
        bool.TryParse(Text(node), out var answer) ? answer : throw Problem(node, "expected true or false here.");

    // Read the same on every machine, whatever its language writes a sign as.
    private int Count(YamlNode node, string what) =>
        int.TryParse(Text(node), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) && count >= 1
            ? count
            : throw Problem(node, $"{what} must be a number, starting from 1.");
}
