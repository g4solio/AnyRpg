using System.Globalization;
using AnyRpg.Core;
using AnyRpg.Rules;

namespace AnyRpg.Cli;

/// <summary>
/// The console program. It prints the sheet of a character kept in a file,
/// or the steps behind the values named after the file:
/// <code>
/// anyrpg rules/dnd5e characters/dnd5e/fighter.yml
/// anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC Strength
/// </code>
/// With <c>check</c> first, it prints nothing of a sheet: it says whether the rules, and the characters named after them,
/// have a mistake:
/// <code>
/// anyrpg check rules/dnd5e characters/dnd5e
/// </code>
/// With <c>diff</c> first, it says what a change to the rules does to the sheets, and why: it takes the rulebook as it was,
/// the rulebook as it is now, and the characters to read with both. After the sheets it says what none of them can:
/// the layers that changed and no character has, the wires that are new and gone, and what each choice offers now.
/// <code>
/// anyrpg diff old-rules rules/dnd5e characters/dnd5e
/// </code>
/// With <c>lsp</c> first, it is the <see cref="LanguageServer"/> an editor starts, to mark what the check finds as it is typed,
/// to go from the name of a layer to where the layer is written and from the name of a value to where the value starts,
/// to list who uses the name, to rename it wherever it is used, and to show what it is at the mouse:
/// <code>
/// anyrpg lsp rules/dnd5e characters/dnd5e
/// </code>
/// </summary>
public static class Program
{
    // ponytail: a word is taken before the paths are, so a rulebook folder named check or diff is written ./check or ./diff.
    private const string Checking = "check";
    private const string Comparing = "diff";
    private const string Serving = "lsp";

    // How long nothing is typed before the language server checks: a check takes the whole rulebook and every character.
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(300);

    private static readonly string Usage = string.Join(Environment.NewLine,
        "Usage: anyrpg <rulebook folder> <character file> [value ...]",
        "       anyrpg check <rulebook folder> [character file or folder ...]",
        "       anyrpg diff <old rulebook folder> <new rulebook folder> <character file or folder ...>",
        "       anyrpg lsp <rulebook folder> [character file or folder ...]");

    // The title of the values of a sheet. Each line under it is of one value, in the order of the sheet.
    internal const string Values = "Values";

    // The title of the choices still to make. Under it are the lines of each choice, as Lines gives them.
    internal const string Choices = "Still to choose";

    // A YAML file is named either way.
    private static readonly string[] CharacterFileEndings = [".yml", ".yaml"];

    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>
    /// Does what the arguments ask and returns the exit code: 0, or 1 once it has written
    /// to <paramref name="errors"/> what is wrong. Nothing is printed of a sheet that has a mistake.
    /// </summary>
    public static int Run(string[] args, TextWriter output, TextWriter errors)
    {
        try
        {
            return args switch
            {
                [Checking, .. var paths] => Check(paths, output, errors),
                [Comparing, .. var paths] => Diff(paths, output, errors),
                [Serving, .. var paths] => Serve(paths, errors),
                _ => PrintSheet(args, output, errors),
            };
        }
        // A mistake in what a person wrote, and a folder or a file that cannot be opened, are answered
        // with their message. Anything else is a fault of this program, and keeps its stack trace.
        catch (Exception problem) when (problem is MistakeException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine(problem.Message);
            return 1;
        }
    }

    // The language server talks with the editor that started it on the input and the output of the program, in bytes,
    // so nothing else is written there. Its paths are read from the folder the editor has open.
    private static int Serve(string[] paths, TextWriter errors)
    {
        if (paths.Length == 0 || paths.Any(string.IsNullOrWhiteSpace))
        {
            errors.WriteLine(Usage);
            return 1;
        }

        using var input = new BufferedStream(Console.OpenStandardInput());
        using var output = Console.OpenStandardOutput();

        return new LanguageServer(paths, input, output, errors, Quiet).Run();
    }

    private static int PrintSheet(string[] args, TextWriter output, TextWriter errors)
    {
        // An empty path is no path: .NET refuses it as a fault of the caller, and here the caller is a person.
        // A file where the folder goes, or a folder where the file goes, gets a message of .NET that says neither.
        if (args.Length < 2 || args.Take(2).Any(string.IsNullOrWhiteSpace)
            || File.Exists(args[0]) || Directory.Exists(args[1]))
        {
            errors.WriteLine(Usage);
            return 1;
        }

        // Windows keeps names like CON, COM1 and NUL for its devices, and reading one can wait for ever.
        // So the character file is looked for before anything is read, and named whole, as .NET names a folder it cannot find.
        if (!File.Exists(args[1]))
        {
            errors.WriteLine($"There is no file '{Path.GetFullPath(args[1])}'.");
            return 1;
        }

        var rules = Rulebook.Load(args[0]);
        var character = CharacterFile.Load(args[1], rules);
        var values = args.Skip(2).ToList();

        var sections = values.Count == 0
            ? SheetOf(character, rules)
            : values.Select(value => StepsOf(character.Sheet, value)).ToList();

        Print(output, sections);
        return 0;
    }

    // Reads the rules, then each character file as printing its sheet would: so a mistake that shows only when
    // a sheet is worked out, or the choices of a character are looked at, is found too.
    // A check that fails and a choice still open are on the sheet, and are no mistakes.
    private static int Check(string[] paths, TextWriter output, TextWriter errors)
    {
        if (paths.Length == 0 || paths.Any(string.IsNullOrWhiteSpace) || File.Exists(paths[0]))
        {
            errors.WriteLine(Usage);
            return 1;
        }

        if (!AreThere(paths.Skip(1), errors))
            return 1;

        // A mistake in the rules ends the check: no character can be read without them.
        if (RulesOf(paths[0], out var written) is not { } rules)
        {
            foreach (var mistake in written)
                errors.WriteLine(mistake.Message);

            return 1;
        }

        var files = paths.Skip(1).SelectMany(CharacterFiles).ToList();
        var mistakes = 0;

        // Each character file is read on its own, so each one says its first mistake.
        foreach (var (file, name) in files)
        {
            if (Read(() => File.ReadAllText(file), name, rules, character => SheetOf(character, rules)).Mistake is not { } mistake)
                continue;

            errors.WriteLine(mistake);
            mistakes++;
        }

        if (mistakes > 0)
            return 1;

        output.WriteLine(files.Count switch
        {
            0 => "The rules have no mistake.",
            1 => "The rules and 1 character file have no mistake.",
            var count => $"The rules and {count} character files have no mistake.",
        });
        return 0;
    }

    // Reads each character file with the old rules and with the new, and prints what its sheet says differently,
    // under the titles of the sheet. A file with a mistake says it, as the check does, and is not compared.
    // Then it prints what the two rulebooks say differently that a sheet may not show.
    private static int Diff(string[] paths, TextWriter output, TextWriter errors)
    {
        if (paths.Length < 3 || paths.Any(string.IsNullOrWhiteSpace) || paths.Take(2).Any(File.Exists))
        {
            errors.WriteLine(Usage);
            return 1;
        }

        if (!AreThere(paths.Skip(2), errors))
            return 1;

        // Each rule file is read once: what is said of the rules after the sheets is said of the texts the rules were read from,
        // whoever saves a file meanwhile.
        var texts = new Dictionary<string, string>();
        string TextOf(string file) =>
            texts.TryGetValue(Path.GetFullPath(file), out var text) ? text : texts[Path.GetFullPath(file)] = File.ReadAllText(file);

        var old = Rules(paths[0], "old", TextOf);
        var now = Rules(paths[1], "new", TextOf);
        var files = paths.Skip(2).SelectMany(CharacterFiles).ToList();

        // A folder with no character in it is most likely the wrong folder.
        if (files.Count == 0)
        {
            errors.WriteLine("There is no character file to compare.");
            return 1;
        }

        var changed = new List<Section>();
        var mistakes = 0;

        // The layers a character has, by the old rules and by the new.
        var (had, has) = (new HashSet<string>(), new HashSet<string>());
        static Compared With(Character character, Rulebook rules) =>
            new(Said(character, rules), [.. character.Stack().Select(layer => layer.Name)]);

        foreach (var (file, name) in files)
        {
            // The file is read once, and its text with both rulebooks: the two sheets are of one character,
            // whoever saves the file meanwhile. A file that cannot be opened says so once, as the same mistake.
            var text = new Lazy<string>(() => File.ReadAllText(file));
            var was = Read(() => text.Value, name, old, character => With(character, old));
            var @is = Read(() => text.Value, name, now, character => With(character, now));

            had.UnionWith(was.Read?.Has ?? []);
            has.UnionWith(@is.Read?.Has ?? []);

            if (was.Read == null || @is.Read == null)
            {
                // A mistake the file has with both rulebooks is its own, and is said once.
                // One it has with a single rulebook says which: with the new one, the change made it.
                if (was.Mistake == @is.Mistake)
                    errors.WriteLine(was.Mistake);
                else
                    foreach (var (mistake, age) in new[] { (was.Mistake, "old"), (@is.Mistake, "new") })
                        if (mistake != null)
                            errors.WriteLine($"With the {age} rules: {mistake}");

                mistakes++;
                continue;
            }

            var lines = was.Read.Said.Zip(@is.Read.Said, (before, after) => Changes(before, after, why: true)).SelectMany(part => part).ToList();
            if (lines.Count > 0)
                changed.Add(new(name, lines));
        }

        if (changed.Count > 0)
            Print(output, changed);

        // The files with nothing to say are counted, so the reader knows they were read.
        var same = files.Count - mistakes - changed.Count;
        if (same > 0)
        {
            if (changed.Count > 0)
                output.WriteLine();

            var other = same < files.Count ? "other " : "";
            output.WriteLine(same == 1
                ? $"The {other}character file has the same sheet as before."
                : $"The {other}{same} character files have the same sheet as before.");
        }

        // What the sheets cannot say comes after them: it is of the two rulebooks, whoever the characters are.
        Section[] ofTheRules =
        [
            new("Layers no character has", Unseen(old, paths[0], now, paths[1], had, has, TextOf)),
            new("Wires", Wires(old, now)),
            new("What a choice offers", Offers(old, now)),
        ];

        if (ofTheRules.Any(section => section.Lines.Count > 0))
        {
            if (changed.Count > 0 || same > 0)
                output.WriteLine();

            Print(output, ofTheRules);
        }

        return mistakes > 0 ? 1 : 0;
    }

    // The wires that are new and gone, of each layer the two rulebooks have. A wire is what a layer writes of another layer
    // or of a group, worded as a rule file words it: "groups Calling", "requires Squire", "requires one of Scout, Smith",
    // "brings Shield", "adds Shield to Calling", and "chooses Callings from Calling" for what a choice of its own picks from.
    // The layers one of which will do are said in the order of their names, since any will do in whatever order they are written,
    // and one with a comma in its name between quotes, so it is not taken for two.
    // A layer only one rulebook has says none: every wire of it is new, or gone, as the layer is.
    private static List<string> Wires(Rulebook old, Rulebook now)
    {
        static string AnyOf(IEnumerable<string> layers) =>
            string.Join(", ", layers.Distinct().Order(StringComparer.Ordinal).Select(name => name.Contains(',') ? $"\"{name}\"" : name));

        static IEnumerable<string> Of(Layer layer) =>
        [
            .. layer.Groups.Select(group => $"groups {group}"),
            .. layer.Requires.Select(needed => $"requires {needed}"),
            .. layer.RequiresOneOf.Count == 0 ? [] : new[] { $"requires one of {AnyOf(layer.RequiresOneOf)}" },
            .. layer.Brings.Select(brought => $"brings {brought.Name}"),
            .. layer.AddsTo.SelectMany(group => group.Value.Select(added => $"adds {added} to {group.Key}")),
            .. layer.Choices.SelectMany(choice => choice.Ways.SelectMany(way => way.From.Select(from => $"chooses {choice.Name} from {from}"))),
        ];

        var before = WithParts(old).ToDictionary(layer => layer.Name, Of);

        return Columns(WithParts(now)
            .Where(layer => before.ContainsKey(layer.Name))
            .OrderBy(layer => layer.Name, StringComparer.Ordinal)
            .SelectMany(layer => NewAndGone(layer.Name, before[layer.Name], Of(layer))));
    }

    // What each choice the two rulebooks have offers that it did not, and no longer offers. A choice is named as the sheet names it,
    // "Callings, for Base", and offers what a character could be offered: also what any layer of the rules adds to its groups.
    // A choice only one rulebook has says nothing here: the layer that asks it is new, gone or changed.
    private static List<string> Offers(Rulebook old, Rulebook now)
    {
        // A choice is the layer that asks it and its name: two that print the same name are each compared with itself.
        static Dictionary<(string Layer, string Choice), List<string>> Of(Rulebook rules)
        {
            var adding = WithParts(rules).Where(layer => layer.AddsTo.Count > 0).ToList();

            // A layer written in a rule file asks each choice under a name of its own. Should two have one name, they offer together.
            return WithParts(rules)
                .SelectMany(layer => layer.Choices.Select(choice => (Asked: (layer.Name, choice.Name), Choice: choice.Widened(adding))))
                .GroupBy(asked => asked.Asked, asked => asked.Choice)
                .ToDictionary(asked => asked.Key, asked => rules.Layers.Where(option => asked.Any(choice => choice.Allows(option))).Select(option => option.Name).ToList());
        }

        static string Name((string Layer, string Choice) asked) => $"{asked.Choice}, for {asked.Layer}";

        var before = Of(old);

        return Columns(Of(now)
            .Where(choice => before.ContainsKey(choice.Key))
            .OrderBy(choice => Name(choice.Key), StringComparer.Ordinal).ThenBy(choice => choice.Key.Layer, StringComparer.Ordinal)
            .SelectMany(choice => NewAndGone(Name(choice.Key), before[choice.Key], choice.Value)));
    }

    // A row for each thing said now and not before, with "new", then one for each said before and not now, with "gone".
    private static IEnumerable<string[]> NewAndGone(string name, IEnumerable<string> before, IEnumerable<string> now) =>
        now.Except(before).Order(StringComparer.Ordinal).Select(said => new[] { name, "new", said })
            .Concat(before.Except(now).Order(StringComparer.Ordinal).Select(said => new[] { name, "gone", said }));

    // What a diff reads of a character with one rulebook: what its sheet says, and the layers it has.
    private sealed record Compared(List<Part> Said, HashSet<string> Has);

    // The layers the two rulebooks write differently that no character has: no sheet says what their change does.
    // Each says "changed", "new" or "gone", and where it is written: in the new rules, or in the old ones when it is gone.
    // A layer some character had by the old rules alone is not listed, as its sheet says the change, or its file the mistake.
    // A layer is compared as its file writes it, less what says nothing: a comment, and an empty line.
    // The texts are those the rules were read from, which read gives from the whole path of a file.
    // ponytail: the text is compared, not what the engine reads of it. A layer written another way that says the same is listed,
    // and so is a layer for the change of a part written under it. A line of a class outside its levels is of no layer:
    // "counts" changes every level and lists none. Compare the layers as the engine reads them if that misleads.
    private static List<string> Unseen(
        Rulebook old, string oldFolder, Rulebook now, string nowFolder, HashSet<string> had, HashSet<string> has, Func<string, string> read)
    {
        Dictionary<string, (Place? At, string Text)> WrittenBy(Rulebook rules, string folder)
        {
            // The comments are taken out first, so one written nearer the margin than a level does not end the level.
            var texts = new Dictionary<string, string>();
            string TextOf(string file) =>
                texts.TryGetValue(file, out var text) ? text : texts[file] = WithoutComments(read(Path.Combine(Path.GetFullPath(folder), file)));

            return WithParts(rules).ToDictionary(layer => layer.Name, layer => (layer.At, layer.At is { } at
                ? string.Join('\n', Written(TextOf(at.File), at.Line).Where(line => line.Length > 0))
                : ""));
        }

        var (before, after) = (WrittenBy(old, oldFolder), WrittenBy(now, nowFolder));

        var changed = after
            .Where(layer => !has.Contains(layer.Key))
            .Select(layer => (Name: layer.Key, layer.Value.At, What: !before.TryGetValue(layer.Key, out var was) ? "new"
                : was.Text != layer.Value.Text && !had.Contains(layer.Key) ? "changed" : null));
        var gone = before
            .Where(layer => !after.ContainsKey(layer.Key) && !had.Contains(layer.Key))
            .Select(layer => (Name: layer.Key, layer.Value.At, What: (string?)"gone"));

        return Columns(changed.Concat(gone)
            .Where(layer => layer.What != null)
            .OrderBy(layer => layer.At == null).ThenBy(layer => layer.At?.File, StringComparer.Ordinal).ThenBy(layer => layer.At?.Line)
            .ThenBy(layer => layer.Name, StringComparer.Ordinal)
            .Select(layer => new[] { layer.Name, layer.What!, $"{layer.At}" }));
    }

    // A text less its comments, each line at the number it had: a line that is all comment is left with its spaces,
    // and a comment after something is cut from its line. A comment is what YAML reads as one:
    // a line of a text that starts with # is a line of the text, and stays.
    private static string WithoutComments(string text)
    {
        var lines = text.Split('\n');
        var scanner = new YamlDotNet.Core.Scanner(new StringReader(text), skipComments: false);

        while (scanner.MoveNext())
        {
            if (scanner.Current is YamlDotNet.Core.Tokens.Comment { Start: var start })
                lines[start.Line - 1] = lines[start.Line - 1][..(int)(start.Column - 1)];
        }

        return string.Join('\n', lines);
    }

    // Every layer of the rules, and after each the parts written under it, which are layers under names of their own.
    private static IEnumerable<Layer> WithParts(Rulebook rules) =>
        rules.Layers.SelectMany(layer => layer.Parts.Values.Prepend(layer));

    /// <summary>
    /// The lines a text writes of a layer, from the line the layer is written at, all moved to the margin.
    /// A layer written with the keys of its document has the lines between the --- around it, from its first line that is no comment,
    /// with the comment right above that. Another, like a level under its number, has its line and the lines under it
    /// that are further from the margin.
    /// </summary>
    // ponytail: the lines are told by their distance from the margin and not read as YAML, so a comment nearer the margin
    // ends a level there. Ask the YAML reader where the level ends if that is met.
    internal static string[] Written(string text, long line)
    {
        static int Margin(string written) => written.Length - written.TrimStart().Length;
        static bool Says(string written) => written.TrimStart() is not ("" or ['#', ..]);

        var lines = text.Split('\n').Select(written => written.TrimEnd()).ToArray();
        var first = (int)Math.Clamp(line - 1, 0, lines.Length - 1);
        var last = first;
        var margin = Margin(lines[first]);

        // The document the line is in, between the --- around it. Its keys are as far from the margin as its first line that says something:
        // most files write them at the margin, and a file may write them further in.
        var (top, bottom) = (first, first);

        while (top > 0 && !lines[top - 1].StartsWith("---", StringComparison.Ordinal))
            top--;

        while (bottom + 1 < lines.Length && !lines[bottom + 1].StartsWith("---", StringComparison.Ordinal))
            bottom++;

        if (margin > lines[top..(bottom + 1)].Where(Says).Select(Margin).DefaultIfEmpty(margin).First())
        {
            while (last + 1 < lines.Length && (lines[last + 1].Length == 0 || Margin(lines[last + 1]) > margin))
                last++;
        }
        else
        {
            (first, last) = (top, bottom);

            // The first line that says something, and the comment right above it.
            while (first < last && !Says(lines[first]))
                first++;

            while (first > top && lines[first - 1].TrimStart() is ['#', ..])
                first--;
        }

        while (last > first && lines[last].Length == 0)
            last--;

        return [.. lines[first..(last + 1)].Select(written => written[Math.Min(margin, Margin(written))..])];
    }

    // The rules of a folder, or the first mistake of each of its rule files.
    // Reading the rules stops at their first mistake, so the folder is read once more for the first of each file.
    // Should the folder change between the two readings and the second find none, the first mistake is still said.
    // A program with a newer text of a file than the disk gives it with read, from the whole path of the file.
    internal static Rulebook? RulesOf(string folder, out IReadOnlyList<RuleFileException> mistakes, Func<string, string>? read = null)
    {
        mistakes = [];
        try
        {
            return Rulebook.Load(folder, read);
        }
        catch (RuleFileException first)
        {
            mistakes = [.. Rulebook.Mistakes(folder, read).DefaultIfEmpty(first)];
            return null;
        }
    }

    // The two rulebooks of a diff have rule files of the same names, so a mistake in one says which it is in.
    private static Rulebook Rules(string folder, string age, Func<string, string> read)
    {
        try
        {
            return Rulebook.Load(folder, read);
        }
        catch (MistakeException problem)
        {
            throw new MistakeException($"In the {age} rules: {problem.Message}", problem);
        }
    }

    // As for a sheet: a name Windows keeps for a device is looked for before anything is read, and is no file and no folder.
    internal static bool AreThere(IEnumerable<string> characters, TextWriter errors)
    {
        if (characters.FirstOrDefault(path => !File.Exists(path) && !Directory.Exists(path)) is not { } missing)
            return true;

        errors.WriteLine($"There is no file or folder '{Path.GetFullPath(missing)}'.");
        return false;
    }

    // The character files of a path, each with the name a mistake gives it. A file is named without its folder,
    // as its sheet names it. A folder stands for its .yml and .yaml files and those of its subfolders, each named
    // by its path from the folder with a / between folders, as a rule file is, and read in the order of those names:
    // so two files of one name in two subfolders are told apart, and the mistakes read the same on every machine.
    internal static IEnumerable<(string File, string Name)> CharacterFiles(string path) =>
        File.Exists(path)
            ? [(path, Path.GetFileName(path))]
            : Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                .Where(file => CharacterFileEndings.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                .Select(file => (file, Name: Path.GetRelativePath(path, file).Replace(Path.DirectorySeparatorChar, '/')))
                .OrderBy(file => file.Name, StringComparer.Ordinal);

    // What is read of the text of a character file, or the first mistake of the file as the check prints it.
    // The text is asked for here, so a file that cannot be opened is answered like a mistake.
    // The line is where the mistake is written, for a program that goes to it: in the character file itself,
    // or in the rule file named, by the name the rulebook gives it, when the mistake is of a rule.
    internal static (T? Read, string? Mistake, long? Line, string? RuleFile) Read<T>(
        Func<string> text, string name, Rulebook rules, Func<Character, T> read)
        where T : class
    {
        Character character;
        try
        {
            character = CharacterFile.Read(text(), rules);
        }
        // Reading a character file works out no formula, so a mistake found here is in the file itself:
        // it is written again with the name the check gives the file.
        catch (MistakeException problem)
        {
            return problem is RuleFileException written
                ? (null, $"{name}, line {written.Line}: {written.Problem}", written.Line, null)
                : (null, $"{name}: {problem.Message}", null, null);
        }
        // A file that cannot be opened says so with its path whole, and the check goes on with the others.
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return (null, problem.Message, null, null);
        }

        try
        {
            return (read(character), null, null, null);
        }
        // A mistake found when the sheet is worked out names no file, or the rule file of a formula,
        // whatever the character file is called: the character file goes before it.
        // The rule it blames, when it knows one, is where a program goes: the message is printed as it is.
        catch (MistakeException problem)
        {
            return (null, $"{name}: {problem.Message}", problem.At?.Line, problem.At?.File);
        }
    }

    /// <summary>A title, and the lines printed under it.</summary>
    internal record Section(string Title, IReadOnlyList<string> Lines)
    {
        /// <summary>
        /// The things under the title, in the order of the lines: how many lines each one takes, and where it is written.
        /// A feature, a choice or a check is a thing. The console prints the lines and no place: a program that goes there reads these.
        /// </summary>
        public IReadOnlyList<(int Lines, Place? At)> Things { get; init; } = [];
    }

    private static Section Things(string title, IEnumerable<(IReadOnlyList<string> Lines, Place? At)> things)
    {
        var all = things.ToList();

        return new(title, [.. all.SelectMany(thing => thing.Lines)]) { Things = [.. all.Select(thing => (thing.Lines.Count, thing.At))] };
    }

    /// <summary>
    /// What a sheet says under one of its titles: names, each with its text. A number is short, so a change prints it.
    /// A text can run for lines, so a change says only that it changed.
    /// </summary>
    internal record Part(string Title, bool Short, IReadOnlyList<(string Name, string Text)> Says)
    {
        /// <summary>The steps of a value, where the part says the values: from them a diff says why a value changed.</summary>
        public Func<string, IReadOnlyList<Step>>? Steps { get; init; }
    }

    // The sheet as a diff compares it, under the titles it is printed with. A fact is named by its layer.
    // A text is compared as it is printed, and a choice by what its ways still ask, so options that come and go show.
    // A diff reads one character file with two rulebooks, so what the file alone says is the same on both sides
    // and is left out: the facts about the character, and the picks of an answer that no longer fits.
    // The studio compares two saves of the file as well, and asks for them with file.
    internal static List<Part> Said(Character character, Rulebook rules, bool file = false)
    {
        var sheet = character.Sheet;
        string Picked(Choice choice) => file ? $"\n\nnow {string.Join(", ", character.Picks(choice).Select(pick => pick.Name))}" : "";

        List<Part> parts =
        [
            new(Values, true, [.. sheet.Values.Select(value => (value, Text(sheet[value])))])
            {
                Steps = value => sheet.Defines(value) ? sheet.Explain(value) : [],
            },
            new("Features", false,
            [
                .. sheet.Features.Select(feature => ($"{feature.Name} ({feature.Source})", Printed(feature.Description))),
                .. sheet.About.SelectMany(layer => layer.Value.Select(fact => ($"{layer.Key}, {fact.Key}", Printed(fact.Value)))),
            ]),
            new(Choices, false,
            [
                .. character.OpenChoices.Select(choice => ($"{choice.Name}, for {choice.AskedBy}", Asked(choice, character, rules) + Picked(choice))),
            ]),
            new("Checks that fail", false, [.. sheet.FailedChecks.Select(check => ($"{check.Name} ({check.Source})", ""))]),
        ];

        return file ? [new("About", true, [.. character.About.Select(fact => (fact.Key, Printed(fact.Value)))]), .. parts] : parts;
    }

    // A text as the sheet prints it: its lines end one way, and neither the text nor a line of it ends with spaces.
    private static string Printed(string text) => string.Join("\n", LinesOf(text).Select(line => line.TrimEnd()));

    // What a choice still asks, whatever the order the rules list its ways and their options in.
    // The picks of an answer that no longer fits are left out: they are of the character file, the same with both rulebooks.
    private static string Asked(Choice choice, Character character, Rulebook rules) =>
        string.Join("\n\n", WaysOf(choice, character, rules)
            .Select(way => string.Join("\n", way.Options.Select(option => option.Name).Order(StringComparer.Ordinal).Prepend($"pick {way.Picks} of")))
            .Order(StringComparer.Ordinal));

    // What a part says differently, under its title, or nothing: the names of the new sheet in its order,
    // then those only the old sheet has. A name said more than once, like the feature of a layer the character
    // has twice, is compared with all it says.
    // Asked why, a value says it after its numbers: see Why.
    // ponytail: the order is not compared. A rulebook that only moves a value changes no sheet here.
    internal static string[] Changes(Part old, Part now, bool why = false)
    {
        var changed = Changed(old, now);
        var moved = changed.Select(change => change.Name).ToHashSet();

        var lines = Columns(changed.Select(change => why && old.Steps != null && now.Steps != null
            ? [change.Name, Change(change.Was, change.Is, now.Short), Why(old.Steps(change.Name), now.Steps(change.Name), moved)]
            : new[] { change.Name, Change(change.Was, change.Is, now.Short) }));

        return lines.Count == 0 ? [] : Under(now.Title, lines);
    }

    // Why a value changed, from its steps before and after. A step is told by its layer and what it does to the value:
    // the first such step before is the first after, and so on.
    // - A step that does something else, and reads a value that changed, follows that value: "reads StrengthMod".
    // - One that reads none is the cause, and says where its rule is written: "base.yml, line 25: Shield add 3, was add 2".
    // - A step the value did not have is "new", and one it no longer has is "gone", which is written in the old rules.
    //   Of a value that is new or gone, every step is, and none says so again.
    // - With every step the step it was, the cause is their order: "the same steps, in another order".
    //   It counts where steps have a limit: "add 5 up to 40" gives another number before "add 10 up to 42" than after it.
    // Two rules are said, and three values read, with how many more there are.
    // ponytail: a step keeps what it gave and not the formula that gave it. A rule changed together with a value it reads
    // says the value alone, and a step that is new because its "if" now holds is told like one whose rule is new.
    // Keep the formula as it is written on the step to tell these apart.
    private static string Why(IReadOnlyList<Step> was, IReadOnlyList<Step> now, IReadOnlySet<string> moved)
    {
        static string At(Step step) => step.At is { } at ? $"{at}: {step.Source} {What(step)}" : $"{step.Source} {What(step)}";
        static string Some(List<string> said, int most, string between) =>
            string.Join(between, said.Count > most ? [.. said.Take(most), $"and {said.Count - most} more"] : said);

        var before = was.ToLookup(step => (step.Source, step.Operation));
        var after = now.ToLookup(step => (step.Source, step.Operation));
        var rules = new List<string>();
        var read = new List<string>();

        foreach (var rule in after.Select(steps => steps.Key).Union(before.Select(steps => steps.Key)))
        {
            var (old, @new) = (before[rule].ToList(), after[rule].ToList());

            // A step that does what one did before is that step, wherever it stands among those of its layer:
            // a level has two steps of one value once the levels of its class count in it, and the count comes first.
            for (var nth = @new.Count - 1; nth >= 0; nth--)
            {
                if (old.FindIndex(step => What(step) == What(@new[nth])) is >= 0 and var same)
                {
                    old.RemoveAt(same);
                    @new.RemoveAt(nth);
                }
            }

            for (var nth = 0; nth < Math.Max(old.Count, @new.Count); nth++)
            {
                if (nth >= old.Count)
                    rules.Add(At(@new[nth]) + (was.Count == 0 ? "" : ", new"));
                else if (nth >= @new.Count)
                    rules.Add(At(old[nth]) + (now.Count == 0 ? "" : ", gone"));
                else if (What(old[nth]) != What(@new[nth]))
                {
                    if (@new[nth].Reads.Union(old[nth].Reads).Where(moved.Contains).ToList() is { Count: > 0 } followed)
                        read.AddRange(followed);
                    else
                        rules.Add($"{At(@new[nth])}, was {What(old[nth])}");
                }
            }
        }

        static string Does(Step step) => $"{step.Source} {What(step)}";

        if (rules.Count == 0 && read.Count == 0 && !was.Select(Does).SequenceEqual(now.Select(Does)))
            return "the same steps, in another order";

        string[] why = [Some(rules, 2, "; "), read.Count == 0 ? "" : $"reads {Some([.. read.Distinct()], 3, ", ")}"];

        return string.Join("; ", why.Where(said => said.Length > 0));
    }

    // The names a part says something else of, each with all it said before and all it says now.
    internal static List<(string Name, string[] Was, string[] Is)> Changed(Part old, Part now)
    {
        var was = old.Says.ToLookup(said => said.Name, said => said.Text);
        var @is = now.Says.ToLookup(said => said.Name, said => said.Text);

        return [.. now.Says.Select(said => said.Name).Union(old.Says.Select(said => said.Name))
            .Where(name => !was[name].SequenceEqual(@is[name]))
            .Select(name => (name, was[name].ToArray(), @is[name].ToArray()))];
    }

    // "new, 10", "gone, was 2" and "18, was 16" for a number. "new", "gone" and "changed" for a text,
    // and for whatever runs for lines, where it is shown or not.
    private static string Change(string[] old, string[] now, bool shown)
    {
        shown &= !old.Concat(now).Any(text => text.Contains('\n'));

        return (old, now) switch
        {
            ([], _) => shown ? $"new, {now[0]}" : "new",
            (_, []) => shown ? $"gone, was {old[0]}" : "gone",
            _ => shown ? $"{now[0]}, was {old[0]}" : "changed",
        };
    }

    internal static List<Section> SheetOf(Character character, Rulebook rules)
    {
        var sheet = character.Sheet;

        return
        [
            new("About", Table(character.About)),
            new(Values, Columns(sheet.Values.Select(value => new[] { value, Text(sheet[value]) }))),
            Things("Features", FeaturesOf(sheet)),
            Things(Choices, character.OpenChoices.Select(choice => (Listed(Lines(choice, character, rules).Select(line => line.Line)), choice.At))),
            Things("Checks that fail", sheet.FailedChecks.Select(check => (Listed([$"{check.Name} ({check.Source})"]), check.At))),
        ];
    }

    // A value the sheet does not have is a mistake of whoever typed its name, answered like one in a file.
    internal static Section StepsOf(Sheet sheet, string value) =>
        sheet.Defines(value)
            ? new($"{value} {Text(sheet[value])}", Columns(sheet.Explain(value).Select(Cells)))
            : throw new MistakeException($"The sheet has no value named '{value}'.");

    // The facts about a layer are printed once, above the text of its first feature.
    // A layer with facts and no feature on the sheet, like a rope, comes after the features.
    private static List<(IReadOnlyList<string> Lines, Place? At)> FeaturesOf(Sheet sheet)
    {
        var facts = new OrderedDictionary<string, IReadOnlyDictionary<string, string>>(sheet.About);
        var things = new List<(IReadOnlyList<string>, Place?)>();

        foreach (var feature in sheet.Features)
        {
            var about = facts.Remove(feature.Source, out var found) ? Table(found) : [];
            things.Add((Under($"{feature.Name} ({feature.Source})", about.Concat(LinesOf(feature.Description))), feature.At));
        }

        // ponytail: the facts of a layer say no place: the sheet keeps the name of their layer, and not the layer, which says its own.
        // Find the layer by that name when a click on its facts should go to a rope. The studio lists it with the layers.
        foreach (var (layer, about) in facts)
            things.Add((Under(layer, Table(about)), null));

        return things;
    }

    private static IReadOnlyList<string> Listed(IEnumerable<string> lines) => [.. lines];

    private static string[] Under(string name, IEnumerable<string> lines) =>
        [name, .. lines.Select(line => $"  {line}")];

    private static List<string> Table(IReadOnlyDictionary<string, string> texts) =>
        Columns(texts.SelectMany(text => Rows(text.Key, text.Value)));

    // A text of several lines takes a row for each line, so its later lines start under the first.
    private static IEnumerable<string[]> Rows(string name, string text) =>
        LinesOf(text).Select((line, index) => new[] { index == 0 ? name : "", line });

    // The lines of a text can end the way of any machine.
    // A text written with | ends with a line end, which prints no line.
    private static string[] LinesOf(string text) => text.ReplaceLineEndings("\n").TrimEnd().Split('\n');

    // The picks of an answer that no longer fits are still on the sheet, so the first line says them.
    // Each way lists its options, and a way after the first starts with "or". A way with none left says so.
    // The console prints the lines. With a line that is an option comes the layer it offers, for a program that tries it.
    internal static IEnumerable<(string Line, Layer? Option)> Lines(Choice choice, Character character, Rulebook rules)
    {
        var picked = character.Picks(choice).Select(pick => pick.Name).ToList();
        var now = picked.Count == 0 ? "" : $" (now: {string.Join(", ", picked)})";
        var first = $"{choice.Name}, for {choice.AskedBy}{now}:";

        return WaysOf(choice, character, rules).SelectMany((way, index) => way.Options
            .Select(option => ($"  {option.Name}", (Layer?)option))
            .DefaultIfEmpty(("  (none left)", null))
            .Prepend(($"{(index == 0 ? first : "or")} pick {way.Picks} of", null)));
    }

    // What each way of a choice still asks: how many picks, and of which options, in the order of the rules.
    // A layer the character has already is left out, as Choose would refuse it.
    private static IEnumerable<(int Picks, List<Layer> Options)> WaysOf(Choice choice, Character character, Rulebook rules) =>
        choice.Ways.Select(way => (
            character.PicksAsked(choice, way),
            rules.Options(way).Where(option => character.CanPick(choice, option)).ToList()));

    // What is printed of a step: its layer, what it does, and what it read.
    internal static string[] Cells(Step step) =>
    [
        step.Source,
        What(step),
        step.Reads.Count == 0 ? "" : $"reads {string.Join(", ", step.Reads)}",
    ];

    // "add 2", "add 2 up to 20", "at least 21", "times 0.5 round down".
    private static string What(Step step)
    {
        var what = $"{Words(step.Operation)} {Text(step.Amount)}";

        if (step.UpTo is { } cap)
            what += $" up to {Text(cap)}";

        if (step.Round is { } round)
            what += $" round {(round == Rounding.Down ? "down" : "up")}";

        return what;
    }

    private static string Words(Operation operation) => operation switch
    {
        Operation.Add => "add",
        Operation.AtLeast => "at least",
        Operation.AtMost => "at most",
        Operation.Times => "times",
        _ => operation.ToString(),
    };

    // A number is printed the same on every machine: 1.5, with a point. -0 is printed 0,
    // and an endless amount as a rule file writes it.
    private static string Text(double number) => number switch
    {
        0 => "0",
        double.PositiveInfinity => "unlimited",
        double.NegativeInfinity => "-unlimited",
        _ => number.ToString(CultureInfo.InvariantCulture),
    };

    // Lines up the rows of a table: every cell is as wide as the widest of its column.
    private static List<string> Columns(IEnumerable<string[]> rows)
    {
        var table = rows.ToList();
        if (table.Count == 0)
            return [];

        var widths = table[0].Select((_, column) => table.Max(row => row[column].Length)).ToList();

        return table
            .Select(row => string.Join("  ", row.Select((cell, column) => cell.PadRight(widths[column]))))
            .ToList();
    }

    // A section with no line is left out. A blank line parts two sections.
    // No line ends with spaces: an empty line of a text is printed empty, and so is the last cell of a row.
    private static void Print(TextWriter output, IEnumerable<Section> sections)
    {
        var blocks = sections
            .Where(section => section.Lines.Count > 0)
            .Select(section => section.Lines.Select(line => $"  {line}".TrimEnd()).Prepend(section.Title))
            .Select(lines => string.Join(Environment.NewLine, lines));

        output.WriteLine(string.Join(Environment.NewLine + Environment.NewLine, blocks));
    }
}
