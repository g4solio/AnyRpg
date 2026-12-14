using MyRpg.Core;

namespace MyRpg.Rules;

/// <summary>Every layer found in a folder of rule files, by name.</summary>
public class Rulebook
{
    // A YAML file is named either way.
    private static readonly string[] RuleFiles = [".yml", ".yaml"];

    // What a mistake names as its file when the rules were not read from one.
    private const string NoFile = "rules";

    private readonly Dictionary<string, Layer> _layers = new();
    private readonly HashSet<string> _values = new();

    private Rulebook(IReadOnlyList<RuleFile> files)
    {
        foreach (var layer in files.SelectMany(file => file.Layers))
            if (!_layers.TryAdd(layer.Name, layer))
                throw new MistakeException($"Two layers are named '{layer.Name}'.");

        RefuseUnknownNames();
        RefuseUnknownValues(files);
    }

    /// <summary>Reads every .yml and .yaml file of the folder and of its subfolders.</summary>
    public static Rulebook Load(string folder) =>
        new(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(IsRuleFile)
            .Select(file => new RuleFile(File.ReadAllText(file), Path.GetRelativePath(folder, file)))
            .ToList());

    private static bool IsRuleFile(string file) =>
        RuleFiles.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);

    /// <summary>Reads rules that are not in a file.</summary>
    public static Rulebook Parse(string yaml) => new([new RuleFile(yaml, NoFile)]);

    /// <summary>The layers a choice offers.</summary>
    public IEnumerable<Layer> Options(Choice choice) => _layers.Values.Where(choice.Allows);

    public Layer Layer(string name) =>
        Find(name) ?? throw new KeyNotFoundException(
            $"No layer named '{name}'. Known layers: {string.Join(", ", _layers.Keys)}.");

    // For a reader that says itself where an unknown name is written.
    internal Layer? Find(string name) => _layers.GetValueOrDefault(name);

    // For a reader that refuses a value no layer gives, as a formula of the rules is refused.
    internal bool Gives(string value) => _values.Contains(value);

    // A layer can name layers of another file, so this waits until every file is read.
    private void RefuseUnknownNames()
    {
        var known = _layers.Values.SelectMany(layer => layer.Groups.Prepend(layer.Name)).ToHashSet();

        foreach (var layer in _layers.Values)
        foreach (var name in layer.Parts.Keys.Where(name => !_layers.ContainsKey(name)))
            throw new MistakeException($"{layer.Name} has a part with '{name}', which is no layer.");

        foreach (var choice in _layers.Values.SelectMany(WithParts).SelectMany(layer => layer.Choices))
        foreach (var name in choice.From.Where(name => !known.Contains(name)))
            throw new MistakeException(
                $"{choice.Source} offers '{name}' for {choice.Name}, which is no layer and no group.");
    }

    private static IEnumerable<Layer> WithParts(Layer layer) => layer.Parts.Values.Prepend(layer);

    // A formula can read a value another file gives, so this waits until every file is read too.
    // What the player types in does not count: a value has to start in a layer of the rules.
    private void RefuseUnknownValues(IReadOnlyList<RuleFile> files)
    {
        _values.UnionWith(files.SelectMany(file => file.Values));

        foreach (var formula in files.SelectMany(file => file.Formulas))
            formula.RefuseReadsOutside(_values);
    }
}
