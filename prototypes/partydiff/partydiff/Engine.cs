using System.Reflection;
using System.Text.RegularExpressions;
using MyRpg.Core;
using MyRpg.Rules;

namespace PartyDiff;

/// <summary>
/// The two private things of the engine this prototype reads by reflection, as the research probe did.
/// The product gets them public instead: the list of layers (roadmap step 3, for reach) and a character's stack (step 1).
/// </summary>
internal static class Private
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

    private static readonly FieldInfo LayersField = typeof(Rulebook).GetField("_layers", Hidden)
        ?? throw new InvalidOperationException("Rulebook._layers is gone: the engine changed.");

    private static readonly MethodInfo StackMethod = typeof(Character).GetMethod("Stack", Hidden)
        ?? throw new InvalidOperationException("Character.Stack() is gone: the engine changed.");

    public static IReadOnlyDictionary<string, Layer> Layers(Rulebook rules) =>
        (Dictionary<string, Layer>)LayersField.GetValue(rules)!;

    public static IReadOnlyList<Layer> Stack(Character character) =>
        (IReadOnlyList<Layer>)StackMethod.Invoke(character, null)!;
}

/// <summary>
/// What a change is told by: a layer of the rules, or one of its parts. A part is named as the steps of a value
/// show it, "Saddlebags with Pack Mule": it belongs to its owner and waits for a layer.
/// </summary>
internal sealed record Unit(string Name, Layer Layer, Unit? Owner = null, string? WaitsFor = null);

/// <summary>Where a layer can come from: the choices that offer it, the layers that bring it, the layer a part waits for.</summary>
internal sealed record Reach(IReadOnlyList<string> Offers, IReadOnlyList<string> BroughtBy, string? WaitsFor)
{
    public bool Nowhere => Offers.Count == 0 && BroughtBy.Count == 0;
}

/// <summary>A folder of rule files once read, or the engine's message when it does not load, and its files as text.</summary>
internal sealed class Book
{
    private readonly ILookup<string, string> _bringers;

    private Book(string folder, SourceText text, Rulebook? rules, string? mistake)
    {
        Folder = folder;
        Text = text;
        Rules = rules;
        Mistake = mistake;

        var units = new Dictionary<string, Unit>();
        if (rules != null)
        {
            foreach (var layer in Private.Layers(rules).Values)
            {
                var unit = units[layer.Name] = new Unit(layer.Name, layer);
                foreach (var (waitsFor, part) in layer.Parts)
                    units[part.Name] = new Unit(part.Name, part, unit, waitsFor);
            }
        }

        Units = units;

        // As the engine does to refuse a saved pick no character could get: a group holds what any layer adds to it.
        var adding = units.Values.Select(unit => unit.Layer).Where(layer => layer.AddsTo.Count > 0).ToList();
        Choices = units.Values.SelectMany(unit => unit.Layer.Choices).Select(choice => choice.Widened(adding)).ToList();
        Offered = Choices.SelectMany(choice => choice.Ways).SelectMany(way => way.From).ToHashSet();
        _bringers = units.Values
            .SelectMany(unit => unit.Layer.Brings, (unit, brought) => (Brought: brought.Name, By: unit.Name))
            .ToLookup(pair => pair.Brought, pair => pair.By);
    }

    public string Folder { get; }

    public SourceText Text { get; }

    public Rulebook? Rules { get; }

    /// <summary>The engine's own message, when the rules do not load.</summary>
    public string? Mistake { get; }

    /// <summary>Every layer and every part, by name.</summary>
    public IReadOnlyDictionary<string, Unit> Units { get; }

    /// <summary>Every choice of every layer and part, as it could ask any character.</summary>
    public IReadOnlyList<Choice> Choices { get; }

    /// <summary>Every name a choice offers: layers, and groups with what any layer adds to them.</summary>
    public IReadOnlySet<string> Offered { get; }

    public static Book Load(string folder)
    {
        var text = SourceText.Read(folder);

        try
        {
            return new Book(folder, text, Rulebook.Load(folder), null);
        }
        catch (MistakeException mistake)
        {
            return new Book(folder, text, null, mistake.Message);
        }
    }

    /// <summary>Where a unit can come from. A part comes where its owner does, once the layer it waits for is there.</summary>
    public Reach ReachOf(Unit unit)
    {
        if (unit.Owner != null)
            return ReachOf(unit.Owner) with { WaitsFor = unit.WaitsFor };

        var offers = Choices.Where(choice => choice.Allows(unit.Layer))
            .Select(choice => $"{choice.Source} > {choice.Name}")
            .Distinct()
            .ToList();

        return new Reach(offers, _bringers[unit.Name].Distinct().ToList(), null);
    }
}

/// <summary>The rule files of a folder as lines of text, to say where a layer, or a line of it, is written.</summary>
internal sealed partial class SourceText
{
    // A layer is one YAML document of a file; its name is the line "name: ..." at the left edge.
    private readonly Dictionary<string, Document> _documents = new();

    private SourceText(IReadOnlyDictionary<string, string[]> files)
    {
        Files = files;

        foreach (var (file, lines) in files)
        {
            var start = 0;
            for (var i = 0; i <= lines.Length; i++)
            {
                if (i < lines.Length && !Separator().IsMatch(lines[i]))
                    continue;

                for (var j = start; j < i; j++)
                    if (NameLine().Match(lines[j]) is { Success: true } name)
                    {
                        _documents.TryAdd(Unquoted(name.Groups["name"].Value), new Document(file, start, i, j));
                        break;
                    }

                start = i + 1;
            }
        }
    }

    /// <summary>Every rule file, by its path in the folder written with '/', as its lines.</summary>
    public IReadOnlyDictionary<string, string[]> Files { get; }

    public static SourceText Read(string folder) =>
        new(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file).ToLowerInvariant() is ".yml" or ".yaml")
            .OrderBy(file => file, StringComparer.Ordinal)
            .ToDictionary(file => Path.GetRelativePath(folder, file).Replace('\\', '/'), File.ReadAllLines));

    /// <summary>
    /// Where a unit is written: the line of its name, or for a level ("Guide 3") and a part ("Saddlebags with Pack Mule")
    /// the line of its key under <c>levels</c> or <c>with</c>.
    /// </summary>
    public string? Where(Unit unit) => Block(unit) is { } block ? Place(block.File, block.Head) : null;

    /// <summary>Where a key of a unit is written: a value of its sheet, a feature, a fact, or a keyword like <c>groups</c>.</summary>
    public string? Where(Unit unit, string key)
    {
        if (Block(unit) is not { } block)
            return null;

        var lines = Files[block.File];
        var pattern = new Regex($@"^\s*['""]?{Regex.Escape(key)}['""]?\s*:");
        for (var i = block.Start; i < block.End; i++)
            if (pattern.IsMatch(lines[i]))
                return Place(block.File, i);

        return Place(block.File, block.Head);
    }

    /// <summary>The unit a line of a file belongs to, as far as the text tells: its layer, level or part.</summary>
    public string? NameAt(string file, int line)
    {
        var document = _documents.Values.FirstOrDefault(document => document.File == file && document.Start <= line && line < document.End);
        return document == null ? null : _documents.First(pair => pair.Value == document).Key;
    }

    private static string Place(string file, int line) => $"{file}:{line + 1}";

    // The lines of a unit: the head is the line that names it, and the block runs to the end of what it holds.
    private (string File, int Head, int Start, int End)? Block(Unit unit)
    {
        if (unit.Owner != null)
            return _documents.TryGetValue(unit.Owner.Name, out var owner) ? Under(owner, "with", unit.WaitsFor!) : null;

        if (_documents.TryGetValue(unit.Name, out var document))
            return (document.File, document.NameLine, document.Start, document.End);

        // A level is written nowhere whole: "Guide 3" is the key 3 under the levels of Guide.
        if (Level().Match(unit.Name) is { Success: true } level
            && _documents.TryGetValue(level.Groups["layer"].Value, out var levels))
            return Under(levels, "levels", level.Groups["level"].Value);

        return null;
    }

    private (string File, int Head, int Start, int End) Under(Document document, string keyword, string key)
    {
        var lines = Files[document.File];
        var head = document.NameLine;
        var inside = false;

        for (var i = document.Start; i < document.End; i++)
        {
            if (Indent(lines[i]) == 0 && lines[i].StartsWith(keyword + ":", StringComparison.Ordinal))
            {
                inside = true;
                continue;
            }

            if (!inside || !Regex.IsMatch(lines[i], $@"^\s+['""]?{Regex.Escape(key)}['""]?\s*:"))
                continue;

            var end = i + 1;
            while (end < document.End && (IsBlank(lines[end]) || Indent(lines[end]) > Indent(lines[i])))
                end++;

            return (document.File, i, i + 1, end);
        }

        return (document.File, head, document.Start, document.End);
    }

    private static int Indent(string line) => line.Length - line.TrimStart().Length;

    private static bool IsBlank(string line) => line.Trim().Length == 0 || line.TrimStart().StartsWith('#');

    private static string Unquoted(string name) => name.Trim().Trim('"', '\'');

    [GeneratedRegex(@"^---\s*$")]
    private static partial Regex Separator();

    [GeneratedRegex(@"^name:\s*(?<name>.+?)\s*(#.*)?$")]
    private static partial Regex NameLine();

    [GeneratedRegex(@"^(?<layer>.+) (?<level>\d+)$")]
    private static partial Regex Level();

    private sealed record Document(string File, int Start, int End, int NameLine);
}

/// <summary>A choice of a character: who asks, what, whether it is open, what it holds, and each way's count and options.</summary>
internal sealed record ChoiceView(string Source, string Name, bool Open, IReadOnlyList<string> Picked, IReadOnlyList<WayView> Ways)
{
    public string Key => $"{Name}, for {Source}";
}

internal sealed record WayView(int Asked, IReadOnlyList<string> Options);

/// <summary>A character file read with a rulebook: its sheet, its stack and its choices, or the engine's message.</summary>
internal sealed class Member
{
    public required string File { get; init; }

    /// <summary>The name the player wrote, or the file's name.</summary>
    public required string Title { get; init; }

    public string? Mistake { get; init; }

    public Sheet? Sheet { get; init; }

    public IReadOnlyList<Layer> Stack { get; init; } = [];

    /// <summary>The layers of the stack by the name the steps of a value show them with.</summary>
    public IReadOnlyDictionary<string, Layer> BySource { get; init; } = new Dictionary<string, Layer>();

    /// <summary>The layers of the stack by their own name, as a feature names the layer that gives it.</summary>
    public IReadOnlyDictionary<string, Layer> ByName { get; init; } = new Dictionary<string, Layer>();

    /// <summary>The names of the layers and parts of the stack.</summary>
    public IReadOnlySet<string> Names { get; init; } = new HashSet<string>();

    public IReadOnlyList<ChoiceView> Choices { get; init; } = [];

    public static Member Load(string path, Book book)
    {
        var file = Path.GetFileName(path);
        var title = Path.GetFileNameWithoutExtension(path);

        if (book.Rules == null)
            return new Member { File = file, Title = title, Mistake = $"The rules do not load: {book.Mistake}" };

        try
        {
            var character = CharacterFile.Load(path, book.Rules);
            var sheet = character.Sheet;
            var stack = Private.Stack(character);
            var open = character.OpenChoices.Select(choice => (choice.Source, choice.Name)).ToHashSet();

            return new Member
            {
                File = file,
                Title = character.About.GetValueOrDefault("Name", title),
                Sheet = sheet,
                Stack = stack,
                BySource = stack.DistinctBy(layer => layer.Source).ToDictionary(layer => layer.Source),
                ByName = stack.DistinctBy(layer => layer.Name).ToDictionary(layer => layer.Name),
                Names = stack.Select(layer => layer.Name).ToHashSet(),
                Choices = character.Choices
                    .Select(choice => new ChoiceView(
                        choice.Source,
                        choice.Name,
                        open.Contains((choice.Source, choice.Name)),
                        character.Picks(choice).Select(pick => pick.Name).ToList(),
                        choice.Ways.Select(way => new WayView(
                            character.PicksAsked(choice, way),
                            book.Rules.Options(way).Select(option => option.Name).ToList())).ToList()))
                    .ToList(),
            };
        }
        catch (MistakeException mistake)
        {
            return new Member { File = file, Title = title, Mistake = mistake.Message };
        }
    }
}
