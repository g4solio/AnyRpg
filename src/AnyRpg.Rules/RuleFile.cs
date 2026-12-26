using System.Globalization;
using AnyRpg.Core;
using YamlDotNet.RepresentationModel;

namespace AnyRpg.Rules;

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
    private static readonly string[] NextToLevels = [Keywords.Name, Keywords.Levels, Keywords.Counts, Keywords.Follows];

    private readonly List<Formula> _formulas = [];
    private readonly HashSet<string> _values = [];

    // The values a line starts, and the lines that change a value, with their layer: a line that changes a value
    // no layer of any file starts is most likely a typo, so it waits like the names.
    private readonly List<(string Value, Place At)> _started = [];
    private readonly List<(string Layer, YamlNode Value)> _changed = [];

    // The names of layers that parts wait for, that layers require or bring and that choices offer,
    // where they are written. They can be layers of another file, so they are checked once every file is read.
    private readonly List<(string Layer, YamlNode Name)> _parts = [];
    private readonly List<(string Layer, YamlNode Name)> _requires = [];
    private readonly List<(string Layer, YamlNode Name, List<Layer> Brought)> _brings = [];
    private readonly List<(string Layer, string Choice, YamlNode Name)> _options = [];
    // Each group a layer adds to, with what it adds: an empty list too, so a typo in the group is still caught.
    private readonly List<(string Layer, YamlNode Group, IReadOnlyList<YamlNode> Names)> _added = [];

    // The values that levels follow, where they are written. Another file can give one, so they wait like the names.
    private readonly List<(string Layer, YamlNode Value)> _follows = [];

    public RuleFile(string yaml, string file) : base(file)
    {
        Layers = Documents(yaml).SelectMany(LayersOf).Select(Placed).ToList();
    }

    // A layer is written where its name is, unless it knows better: a level is where its number is.
    private (Layer, long) Placed((Layer Layer, long Line) read) =>
        (read.Layer with { At = read.Layer.At ?? new(FileName, read.Line) }, read.Line);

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
    /// The values the layers of the file start, each where it is written: with a bare formula, like <c>Grit: 0</c>,
    /// with <c>at_least</c>, or as its levels count in. The other lines change a value some layer starts.
    /// </summary>
    public IEnumerable<(string Value, Place At)> Started => _started;

    /// <summary>The groups the layers of the file add to.</summary>
    public IEnumerable<string> GroupsAddedTo => _added.Select(added => Text(added.Group));

    /// <summary>The names the choices of the file offer, as they are written.</summary>
    public IEnumerable<string> Offered => _options.Select(option => Text(option.Name));

    /// <summary>
    /// Refuses a part that waits for no layer, a layer that requires or brings no layer,
    /// a choice that offers no layer and no group, a layer that adds what is no layer and no group,
    /// and one that adds to a group no choice offers, by name or through the groups it is added to:
    /// most likely a typo in its name.
    /// </summary>
    public void RefuseUnknownNames(
        IReadOnlySet<string> layers, IReadOnlySet<string> layersAndGroups, IReadOnlySet<string> offered)
    {
        foreach (var (layer, name) in _parts.Where(part => !layers.Contains(Text(part.Name))))
            throw Problem(name, $"{layer} has a part with '{Text(name)}', which is no layer.");

        foreach (var (layer, name) in _requires.Where(required => !layers.Contains(Text(required.Name))))
            throw Problem(name, $"{layer} requires '{Text(name)}', which is no layer.");

        foreach (var (layer, name, _) in _brings.Where(brought => !layers.Contains(Text(brought.Name))))
            throw Problem(name, $"{layer} brings '{Text(name)}', which is no layer.");

        foreach (var (layer, choice, name) in _options.Where(option => !layersAndGroups.Contains(Text(option.Name))))
            throw Problem(name, $"{layer} offers '{Text(name)}' for {choice}, which is no layer and no group.");

        foreach (var (layer, group, _) in _added.Where(added => !offered.Contains(Text(added.Group))))
            throw Problem(group, $"{layer} adds to '{Text(group)}', which no choice offers.");

        foreach (var (layer, group, names) in _added)
        foreach (var name in names.Where(name => !layersAndGroups.Contains(Text(name))))
            throw Problem(name, $"{layer} adds '{Text(name)}' to {Text(group)}, which is no layer and no group.");
    }

    /// <summary>
    /// Gives every layer of the file the layers it brings, once the layers of every file are known.
    /// A name that is no layer brings nothing: the file has said so, when the mistakes are listed,
    /// and the layers it does bring still count for a file that brings itself through them.
    /// </summary>
    public void Bring(IReadOnlyDictionary<string, Layer> layers)
    {
        foreach (var (_, name, brought) in _brings)
        {
            if (layers.TryGetValue(Text(name), out var layer))
                brought.Add(layer);
        }
    }

    /// <summary>
    /// Refuses a layer that brings itself, directly or through the layers it brings and their parts:
    /// laying it out would never end.
    /// It looks at what the layers bring, so it waits until every file has given its layers theirs.
    /// </summary>
    public void RefuseLayersThatBringThemselves(IReadOnlyDictionary<string, Layer> layers)
    {
        foreach (var (layer, name, _) in _brings.Where(brought => LeadsTo(layers[Text(brought.Name)], brought.Layer, [])))
            throw Problem(name, $"{layer} brings '{Text(name)}', which leads back to {layer}.");
    }

    /// <summary>Refuses levels that follow what no layer gives: most likely a typo in the name of a value.</summary>
    public void RefuseLevelsThatFollowNoValue(IReadOnlySet<string> values)
    {
        foreach (var (layer, value) in _follows.Where(followed => !values.Contains(Text(followed.Value))))
            throw Problem(value, $"{layer} follows '{Text(value)}', which no layer defines.");
    }

    /// <summary>
    /// Refuses a line that adds to a value, caps or multiplies it, when no layer of the rules starts it:
    /// <c>Strenght: { add: 1 }</c> would start a new value, and nothing would say so.
    /// </summary>
    public void RefuseValuesNothingStarts(IReadOnlySet<string> started)
    {
        foreach (var (layer, value) in _changed.Where(changed => !started.Contains(Text(changed.Value))))
            throw Problem(value, $"{layer} changes '{Text(value)}', which no layer starts.");
    }

    // A layer already looked at is not followed again, so a loop that the layer is no part of ends too.
    // A layer leads to its parts too: each copy of a layer has its parts, so a part that brings back its own layer
    // would join once more each time the stack is laid out.
    private static bool LeadsTo(Layer layer, string name, HashSet<string> seen) =>
        layer.Name == name
        || (seen.Add(layer.Name) && layer.Brings.Concat(layer.Parts.Values).Any(next => LeadsTo(next, name, seen)));

    private IEnumerable<(Layer, long)> LayersOf(YamlNode document)
    {
        if (IsCharacterFile(document))
            throw Problem(document, "this is a character file, not a rule file: keep it out of the rulebook folder.");

        if (IsTableFile(document))
            throw Problem(document, "this is the file of a table, not a rule file: keep the table out of the rulebook folder.");

        var layer = Mapping(document,
            Keywords.Name, Keywords.Groups, Keywords.AddsTo, Keywords.Stacks, Keywords.Requires, Keywords.Brings, Keywords.About,
            Keywords.Sheet, Keywords.Features, Keywords.Checks, Keywords.Choose, Keywords.With,
            Keywords.Levels, Keywords.Counts, Keywords.Follows);
        var nameNode = Required(layer, Keywords.Name);
        var name = Text(nameNode);
        layer.Children.TryGetValue(Keywords.Counts, out var counts);
        layer.Children.TryGetValue(Keywords.Follows, out var follows);

        if (!layer.Children.TryGetValue(Keywords.Levels, out var levels))
        {
            var lost = layer.Children.Keys.FirstOrDefault(key => Text(key) is Keywords.Counts or Keywords.Follows);

            return lost == null
                ? [(ReadLayer(name, layer), nameNode.Start.Line)]
                : throw Problem(lost, $"'{Text(lost)}' goes only next to '{Keywords.Levels}'.");
        }

        var misplaced = layer.Children.Keys.FirstOrDefault(key => !NextToLevels.Contains(Text(key)));
        if (misplaced != null)
            throw Problem(misplaced,
                $"next to '{Keywords.Levels}' go only '{Keywords.Name}', '{Keywords.Counts}' and '{Keywords.Follows}'; " +
                "everything else goes inside a level.");

        if (follows != null)
            return counts == null
                ? Following(name, levels, follows).Select(level => (level, nameNode.Start.Line))
                : throw Problem(follows,
                    $"levels that follow a value count nothing: '{Keywords.Follows}' and '{Keywords.Counts}' do not go together.");

        // The word counts, and not what it holds: a list written under it starts on the next line.
        var written = layer.Children.Keys.FirstOrDefault(key => Text(key) == Keywords.Counts);

        var counted = counts == null ? [] : Counted(counts, name);
        _values.UnionWith(counted);

        if (written != null)
            _started.AddRange(counted.Select(value => (value, PlaceOf(written))));

        return Levels(name, levels, counted, written == null ? null : PlaceOf(written)).Select(level => (level, nameNode.Start.Line));
    }

    // Every file of the rulebook folder is read as rules, a character file kept there too.
    // It always writes base, and only the words of a character file.
    private bool IsCharacterFile(YamlNode document) =>
        document is YamlMappingNode file
        && file.Children.ContainsKey(CharacterFile.Base)
        && file.Children.Keys.All(key => CharacterFile.Words.Contains(Text(key)));

    // So is the file of a table, when the folder of the table is kept in a rulebook folder. It writes its book, and nothing else.
    private static bool IsTableFile(YamlNode document) =>
        document is YamlMappingNode { Children.Count: 1 } file && file.Children.ContainsKey(TableFile.Book);

    // Every level would add 2 to a value counted twice: most likely a slip, like a key written twice.
    private IReadOnlyList<string> Counted(YamlNode counts, string name)
    {
        var counted = new HashSet<string>();

        var twice = Items(counts).FirstOrDefault(value => !counted.Add(Text(value)));
        if (twice != null)
            throw Problem(twice, $"{name} counts '{Text(twice)}' twice.");

        return Items(counts).Select(ValueName).ToList();
    }

    // Every level becomes a layer of its own, which adds 1 to each value the file says its levels count in.
    // Each level counts where the file says what its levels count: that one place is of them all.
    private IEnumerable<Layer> Levels(string name, YamlNode node, IReadOnlyList<string> counts, Place? at)
    {
        var levels = ByNumber(node);
        var topLevel = levels.Keys.DefaultIfEmpty().Max();
        IRule[] counters = [.. counts.Select(value => new ConstantRule(value, 1) { At = at })];

        // A level the file skips still counts as a level. It is written nowhere, so it says no place of its own.
        for (var level = 1; level <= topLevel; level++)
            yield return levels.TryGetValue(level, out var written)
                ? ReadLayer($"{name} {level}", PartContent(written.Content), counters) with { At = PlaceOf(written.Number) }
                : ReadLayer($"{name} {level}", PartContent(null), counters);
    }

    // Nobody takes a level that follows a value: the layer brings every level the file writes,
    // and what a level holds counts only once the value has reached it.
    // ponytail: the level itself is on the character whatever the value, so a part that waits for it
    // or a layer that requires it does not wait for the value. Make the level come and go with the value
    // if a rulebook ever needs that.
    private IEnumerable<Layer> Following(string name, YamlNode node, YamlNode value)
    {
        _follows.Add((name, value));

        var levels = ByNumber(node)
            .OrderBy(level => level.Key)
            .Select(level => Reached($"{name} {level.Key}", level.Value.Content, AtLeast(Text(value), level.Key))
                with { At = PlaceOf(level.Value.Number) })
            .ToList();

        return [new Layer(name, []) { Brings = levels }, .. levels];
    }

    // No formula: the value is read by its name, whatever it looks like, so a value can be named 1.
    // That name is checked once every file is read, like the names a formula reads.
    private static Func<SheetReader, bool> AtLeast(string value, int level) => sheet => sheet[value] >= level;

    // A level that follows a value holds a sheet and features: it asks, requires and brings nothing.
    // Each line and each feature waits for the value, and then keeps the condition of its own.
    // The value is asked first: that condition can read what the level gives, which is not on the sheet before.
    // A line is shown, and its condition reported, as the file writes it: the wait is written nowhere.
    private Layer Reached(string name, YamlNode? node, Func<SheetReader, bool> reached)
    {
        var content = Content(node, Keywords.Sheet, Keywords.Features);
        var rules = content.Children.TryGetValue(Keywords.Sheet, out var sheet) ? Rules(sheet, name) : [];
        var features = content.Children.TryGetValue(Keywords.Features, out var written) ? Features(written, name) : [];

        return new Layer(name, [.. rules.Select(rule => rule with { Reached = reached })])
        {
            Features = [.. features.Select(feature => feature with { Condition = Both(reached, feature.Condition) })],
        };
    }

    private static Func<SheetReader, bool> Both(Func<SheetReader, bool> first, Func<SheetReader, bool>? second) =>
        second == null ? first : sheet => first(sheet) && second(sheet);

    // 1 and 01 are two keys to YAML, and one level. Each level keeps its number as it is written, which is its place.
    private Dictionary<int, (YamlNode Number, YamlNode Content)> ByNumber(YamlNode levels)
    {
        var byNumber = new Dictionary<int, (YamlNode, YamlNode)>();

        foreach (var (key, content) in Mapping(levels).Children)
        {
            var level = Count(key, "a level");
            if (!byNumber.TryAdd(level, (key, content)))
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
            part => ReadLayer($"{name} {Keywords.With} {Text(part.Key)}", PartContent(part.Value)) with { At = PlaceOf(part.Key) });
    }

    // requires: Squire, or a list: [Squire, Oath]. The list can hold a one_of too, which RequiresOneOf reads.
    private IReadOnlyList<string> Requires(YamlNode required, string name) =>
        Requires(Items(required).Where(item => item is not YamlMappingNode).ToList(), name);

    private IReadOnlyList<string> Requires(IReadOnlyList<YamlNode> layers, string name)
    {
        _requires.AddRange(layers.Select(layer => (name, layer)));

        return layers.Select(Text).ToList();
    }

    // requires: { one_of: [Carters, Boatmen, Riders] }, alone or in a list next to the layers needed all of:
    //   requires: [Squire, { one_of: [Iron Oath, Silver Oath] }]
    // A layer holds one list of layers any of which will do, so a list holds one one_of.
    private IReadOnlyList<string> RequiresOneOf(YamlNode required, string name)
    {
        var oneOf = Items(required).OfType<YamlMappingNode>().ToList();
        if (oneOf.Count == 0)
            return [];

        if (oneOf.Count > 1)
            throw Problem(oneOf[1], $"{name} requires a second '{Keywords.OneOf}': a list holds only one.");

        var list = Required(Mapping(oneOf[0], Keywords.OneOf), Keywords.OneOf);
        if (!Items(list).Any())
            throw Problem(list, $"{name} requires one of an empty list.");

        return Requires(Items(list).ToList(), name);
    }

    // What is added can be layers and groups of another file, so the names wait like those of the choices.
    private Dictionary<string, IReadOnlyList<string>> AddsTo(YamlNode node, string name)
    {
        var groups = Mapping(node).Children;
        foreach (var (group, added) in groups)
            _added.Add((name, group, Items(added).ToList()));

        return groups.ToDictionary(group => Text(group.Key), group => Names(group.Value));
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
        Content(node,
            Keywords.AddsTo, Keywords.Requires, Keywords.Brings, Keywords.About,
            Keywords.Sheet, Keywords.Features, Keywords.Checks, Keywords.Choose);

    // A level or a part with nothing written in it holds nothing.
    private YamlMappingNode Content(YamlNode? node, params string[] allowedKeys) =>
        node is null or YamlScalarNode { Value: "" } ? new YamlMappingNode() : Mapping(node, allowedKeys);

    private Layer ReadLayer(string name, YamlMappingNode content, params IRule[] counters)
    {
        var rules = content.Children.TryGetValue(Keywords.Sheet, out var sheet) ? Rules(sheet, name) : [];
        content.Children.TryGetValue(Keywords.Requires, out var required);

        return new Layer(name, [.. counters, .. rules])
        {
            About = content.Children.TryGetValue(Keywords.About, out var about) ? Facts(about) : [],
            Features = content.Children.TryGetValue(Keywords.Features, out var features) ? Features(features, name) : [],
            Checks = content.Children.TryGetValue(Keywords.Checks, out var checks) ? Checks(checks, name) : [],
            Choices = content.Children.TryGetValue(Keywords.Choose, out var choices) ? Choices(choices, name) : [],
            Groups = content.Children.TryGetValue(Keywords.Groups, out var groups) ? Names(groups) : [],
            AddsTo = content.Children.TryGetValue(Keywords.AddsTo, out var addsTo)
                ? AddsTo(addsTo, name)
                : new Dictionary<string, IReadOnlyList<string>>(),
            Stacks = content.Children.TryGetValue(Keywords.Stacks, out var stacks) && TrueOrFalse(stacks),
            Requires = required == null ? [] : Requires(required, name),
            RequiresOneOf = required == null ? [] : RequiresOneOf(required, name),
            Brings = content.Children.TryGetValue(Keywords.Brings, out var brought) ? Brings(brought, name) : [],
            Parts = content.Children.TryGetValue(Keywords.With, out var parts)
                ? Parts(parts, name)
                : new Dictionary<string, Layer>(),
        };
    }

    // Kept in the order they are written, which is the order they are shown in.
    private OrderedDictionary<string, string> Facts(YamlNode about) =>
        new(Mapping(about).Children.Select(line => KeyValuePair.Create(Text(line.Key), Text(line.Value))));

    private IReadOnlyList<Feature> Features(YamlNode features, string source) =>
        Mapping(features).Children
            .Select(line => Feature(Text(line.Key), line.Value, source) with { At = PlaceOf(line.Key) })
            .ToList();

    // A feature is its description alone, or a text with the condition the feature holds under,
    // and whether a layer on the character more than once lists it once:
    //   Defense: { text: You gain +1 to AC., if: WearingArmor == 1 }
    private Feature Feature(string name, YamlNode node, string source)
    {
        if (node is YamlScalarNode)
            return Feature(name, node, condition: null, source);

        var options = Mapping(node, Keywords.Text, Keywords.Condition, Keywords.Once);
        var condition = options.Children.TryGetValue(Keywords.Condition, out var formula) ? Formula(formula) : null;

        return Feature(name, Required(options, Keywords.Text), condition, source) with
        {
            Once = options.Children.TryGetValue(Keywords.Once, out var once) && TrueOrFalse(once),
        };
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
            .Select(line => new Check(Text(line.Key), Formula(line.Value).IsTrue, source) { At = PlaceOf(line.Key) })
            .ToList();

    private IReadOnlyList<Choice> Choices(YamlNode choices, string source) =>
        Mapping(choices).Children.Select(line => Choice(Text(line.Key), line.Value, source) with { At = PlaceOf(line.Key) }).ToList();

    // A choice is one way to answer it, or a list of ways.
    private Choice Choice(string name, YamlNode node, string source)
    {
        var ways = Items(node).Select(way => Way(way, name, source)).ToList();

        return ways.Count > 0
            ? new Choice(name, ways, source)
            : throw Problem(node, $"{source} asks for {name} with no way to answer it.");
    }

    private Way Way(YamlNode node, string choice, string source)
    {
        var way = Mapping(node, Keywords.Pick, Keywords.From);
        var pick = Pick(Required(way, Keywords.Pick));
        var offered = Required(way, Keywords.From);
        var from = Items(offered).ToList();
        if (from.Count == 0)
            throw Problem(offered, $"{source} asks for {choice} from an empty list.");

        _options.AddRange(from.Select(option => (source, choice, option)));

        return new Way(pick, from.Select(Text).ToList());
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

    // A formula reads unlimited as the word for an endless amount, so a value named so could never be read.
    // Unlimited, with a capital, is an ordinary name.
    private string ValueName(YamlNode node) =>
        Text(node) == Keywords.Unlimited
            ? throw Problem(node, $"'{Keywords.Unlimited}' is the word for an endless amount, so no value can have it.")
            : Text(node);

    private IReadOnlyList<FormulaRule> Rules(YamlNode sheet, string layer) =>
        Mapping(sheet).Children.Select(line => Rule(line.Key, line.Value, layer)).ToList();

    private FormulaRule Rule(YamlNode key, YamlNode node, string layer)
    {
        var value = ValueName(key);
        _values.Add(value);

        if (node is YamlScalarNode)
        {
            _started.Add((value, PlaceOf(key)));
            return new FormulaRule(value, Operation.Add, Amount(node, value)) { At = PlaceOf(key) };
        }

        var options = Mapping(node, Keywords.Line);
        var operations = options.Children.Where(option => Keywords.Operations.ContainsKey(Text(option.Key))).ToList();

        if (operations.Count != 1)
            throw Problem(options, $"expected exactly one of: {string.Join(", ", Keywords.Operations.Keys)}.");

        var (written, amount) = operations.Single();
        var operation = Keywords.Operations[Text(written)];

        if (operation == Operation.AtLeast)
            _started.Add((value, PlaceOf(key)));
        else
            _changed.Add((layer, key));

        var condition = options.Children.TryGetValue(Keywords.Condition, out var formula) ? Formula(formula) : null;
        var cap = options.Children.TryGetValue(Keywords.UpTo, out var upTo) ? upTo : null;
        var round = options.Children.TryGetValue(Keywords.Round, out var way) ? way : null;

        if (cap != null && operation != Operation.Add)
            throw Problem(cap, $"'{Keywords.UpTo}' goes only with '{Keywords.Add}'.");

        if (round != null && operation != Operation.Times)
            throw Problem(round, $"'{Keywords.Round}' goes only with '{Keywords.Times}'.");

        return new FormulaRule(value, operation, Amount(amount, value), condition)
        {
            UpTo = cap == null ? null : Amount(cap, value),
            Round = round == null ? null : Rounding(round),
            At = PlaceOf(key),
        };
    }

    // A line reads the sheet of the pass before, so an amount or a cap that reads the value of its own line
    // reads back its own change: Speed: { add: -floor(Speed / 2) } stops at 20 where 15 is meant,
    // and Stamina: { add: Stamina } never stops. Its if may read the value: Guard: { at_least: 6, if: Guard > 0 }.
    // ponytail: only a line that reads its own value directly is refused. One that reads it through other values,
    // like Speed: { add: -Half } with Half: floor(Speed / 2), can still stop at a wrong number.
    // Follow what the values read if a rulebook ever writes such a loop.
    private Formula Amount(YamlNode node, string value)
    {
        var formula = Formula(node);
        formula.RefuseReads(value);

        return formula;
    }

    private Place PlaceOf(YamlNode node) => new(FileName, node.Start.Line);

    private Rounding Rounding(YamlNode node) =>
        Keywords.Roundings.TryGetValue(Text(node), out var rounding)
            ? rounding
            : throw Problem(node, $"expected {string.Join(" or ", Keywords.Roundings.Keys)} here.");

    private Formula Formula(YamlNode node)
    {
        var formula = new Formula(Text(node), FileName, node.Start.Line);
        _formulas.Add(formula);

        return formula;
    }

    private bool TrueOrFalse(YamlNode node) =>
        bool.TryParse(Text(node), out var answer) ? answer : throw Problem(node, "expected true or false here.");

    // Read the same on every machine, whatever its language writes a sign as.
    // A count is written as people count, 2 and not 2.0: the message says so, since 2.0 is whole too.
    private int Count(YamlNode node, string what) =>
        int.TryParse(Text(node), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) && count >= 1
            ? count
            : throw Problem(node, $"{what} must be a whole number like 2, written without a point, starting from 1.");
}
