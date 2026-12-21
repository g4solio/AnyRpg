using AnyRpg.Core;

namespace AnyRpg.Rules;

/// <summary>Every layer found in a folder of rule files, by name.</summary>
public class Rulebook
{
    // A YAML file is named either way.
    private static readonly string[] RuleFiles = [".yml", ".yaml"];

    // What a mistake names as its file when the rules were not read from one.
    private const string NoFile = "rules";

    private readonly Dictionary<string, Layer> _layers = new();
    private readonly HashSet<string> _values;

    // Every layer that can add to a group: the layers, and their parts.
    private readonly List<Layer> _adding;

    private Rulebook(IReadOnlyList<RuleFile> files)
    {
        // When two layers have one name, the mistake says where both are written: the other can be in any file,
        // and the name of a level or of a part is written nowhere whole, so searching for it may not find it.
        var written = new Dictionary<string, string>();

        foreach (var file in files)
        foreach (var (layer, line) in file.Layers)
        {
            if (layer.Name == Character.Player)
                throw new RuleFileException(file.FileName, line,
                    $"'{Character.Player}' is the name of what the player types in, so no layer can have it.");

            // A part is on the sheet under a name of its own, "Knight with Squire", which no layer can have either.
            foreach (var name in layer.Parts.Values.Select(part => part.Name).Prepend(layer.Name))
            {
                if (!written.TryAdd(name, $"{file.FileName}, line {line}"))
                    throw new RuleFileException(file.FileName, line,
                        $"two layers are named '{name}'; the other is at {written[name]}.");
            }

            _layers.Add(layer.Name, layer);
        }

        _values = files.SelectMany(file => file.Values).ToHashSet();
        _adding = _layers.Values.SelectMany(layer => layer.Parts.Values.Prepend(layer))
            .Where(layer => layer.AddsTo.Count > 0).ToList();

        RefuseUnknownNames(files);
        Bring(files);
        RefuseUnknownValues(files);
    }

    /// <summary>
    /// Reads every .yml and .yaml file of the folder and of its subfolders, in the order of their paths from the folder,
    /// so a choice offers its layers in the same order on every machine.
    /// </summary>
    public static Rulebook Load(string folder)
    {
        // "C:" alone is the current folder of drive C, as Windows reads it. Walked as given,
        // the files of its subfolders would be named from C:\, so the folder is made whole first.
        var whole = Path.GetFullPath(folder);

        return new(Directory.EnumerateFiles(whole, "*", SearchOption.AllDirectories)
            .Where(IsRuleFile)
            .OrderBy(file => NameOf(file, whole), StringComparer.Ordinal)
            .Select(file => new RuleFile(File.ReadAllText(file), NameOf(file, whole)))
            .ToList());
    }

    private static bool IsRuleFile(string file) =>
        RuleFiles.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);

    // What a mistake names as the file: its path from the folder, with a / between folders on every machine,
    // so a message reads the same everywhere.
    private static string NameOf(string file, string folder) =>
        Path.GetRelativePath(folder, file).Replace(Path.DirectorySeparatorChar, '/');

    /// <summary>Reads rules that are not in a file.</summary>
    public static Rulebook Parse(string yaml) => new([new RuleFile(yaml, NoFile)]);

    /// <summary>The layers a choice offers, in any of its ways, each once.</summary>
    public IEnumerable<Layer> Options(Choice choice) => _layers.Values.Where(choice.Allows);

    /// <summary>The layers one way of a choice offers.</summary>
    public IEnumerable<Layer> Options(Way way) => _layers.Values.Where(way.Allows);

    // Whether the choice offers the layer to some character: with what any layer of the rules adds to its groups.
    // A saved answer is refused only when no character could have picked it.
    internal bool CanOffer(Choice choice, Layer layer) => choice.Widened(_adding).Allows(layer);

    public Layer Layer(string name) =>
        Find(name) ?? throw new KeyNotFoundException($"No layer named '{name}'.");

    // For a reader that says itself where an unknown name is written.
    internal Layer? Find(string name) => _layers.GetValueOrDefault(name);

    // For a reader that refuses a value no layer gives, as a formula of the rules is refused.
    internal bool Gives(string value) => _values.Contains(value);

    // A layer can name layers of another file, so this waits until every file is read.
    private void RefuseUnknownNames(IReadOnlyList<RuleFile> files)
    {
        var layers = _layers.Keys.ToHashSet();
        var layersAndGroups = _layers.Values.SelectMany(layer => layer.Groups.Prepend(layer.Name))
            .Concat(files.SelectMany(file => file.GroupsAddedTo))
            .ToHashSet();

        // A group is offered when a choice names it, or when it is added to a group that is offered, and so on:
        // a chain of adds_to that ends in a choice. A group added only to itself, or two added only
        // to each other, are offered by no choice.
        var offered = Way.Widened(files.SelectMany(file => file.Offered), _adding).ToHashSet();

        foreach (var file in files)
            file.RefuseUnknownNames(layers, layersAndGroups, offered);
    }

    // A layer can bring a layer of another file, so this waits until every file is read too.
    // A loop can go through many files, so it is looked for once every layer has what it brings.
    private void Bring(IReadOnlyList<RuleFile> files)
    {
        foreach (var file in files)
            file.Bring(_layers);

        foreach (var file in files)
            file.RefuseLayersThatBringThemselves(_layers);
    }

    // A formula can read a value another file gives, and a line can change a value another file starts,
    // so this waits until every file is read too.
    // What the player types in does not count: a value has to start in a layer of the rules.
    private void RefuseUnknownValues(IReadOnlyList<RuleFile> files)
    {
        foreach (var file in files)
            file.RefuseLevelsThatFollowNoValue(_values);

        foreach (var formula in files.SelectMany(file => file.Formulas))
            formula.RefuseReadsOutside(_values);

        var started = files.SelectMany(file => file.Started).ToHashSet();
        foreach (var file in files)
            file.RefuseValuesNothingStarts(started);
    }
}
