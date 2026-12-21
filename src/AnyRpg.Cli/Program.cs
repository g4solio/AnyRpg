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
/// </summary>
public static class Program
{
    // ponytail: the word is taken before the paths are, so a rulebook folder named check is written ./check.
    private const string Checking = "check";

    private static readonly string Usage = string.Join(Environment.NewLine,
        "Usage: anyrpg <rulebook folder> <character file> [value ...]",
        "       anyrpg check <rulebook folder> [character file or folder ...]");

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
            return args is [Checking, .. var paths] ? Check(paths, output, errors) : PrintSheet(args, output, errors);
        }
        // A mistake in what a person wrote, and a folder or a file that cannot be opened, are answered
        // with their message. Anything else is a fault of this program, and keeps its stack trace.
        catch (Exception problem) when (problem is MistakeException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine(problem.Message);
            return 1;
        }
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

        // As for a sheet: a name Windows keeps for a device is looked for before anything is read, and is no file and no folder.
        var missing = paths.Skip(1).FirstOrDefault(path => !File.Exists(path) && !Directory.Exists(path));
        if (missing != null)
        {
            errors.WriteLine($"There is no file or folder '{Path.GetFullPath(missing)}'.");
            return 1;
        }

        // A mistake in the rules ends the check: no character can be read without them.
        var rules = Rulebook.Load(paths[0]);
        var files = paths.Skip(1).SelectMany(CharacterFiles).ToList();
        var mistakes = 0;

        // Each character file is read on its own, so each one says its first mistake.
        foreach (var (file, name) in files)
        {
            if (MistakeIn(file, name, rules) is not { } mistake)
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

    // The character files of a path, each with the name a mistake gives it. A file is named without its folder,
    // as its sheet names it. A folder stands for its .yml and .yaml files and those of its subfolders, each named
    // by its path from the folder with a / between folders, as a rule file is, and read in the order of those names:
    // so two files of one name in two subfolders are told apart, and the mistakes read the same on every machine.
    private static IEnumerable<(string File, string Name)> CharacterFiles(string path) =>
        File.Exists(path)
            ? [(path, Path.GetFileName(path))]
            : Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                .Where(file => CharacterFileEndings.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                .Select(file => (file, Name: Path.GetRelativePath(path, file).Replace(Path.DirectorySeparatorChar, '/')))
                .OrderBy(file => file.Name, StringComparer.Ordinal);

    // The first mistake of a character file, as the check prints it, or null when it has none.
    private static string? MistakeIn(string file, string name, Rulebook rules)
    {
        Character character;
        try
        {
            character = CharacterFile.Load(file, rules);
        }
        // Reading a character file works out no formula, so a mistake found here is in the file itself:
        // it is written again with the name the check gives the file.
        catch (MistakeException problem)
        {
            return problem is RuleFileException written
                ? $"{name}, line {written.Line}: {written.Problem}"
                : $"{name}: {problem.Message}";
        }
        // A file that cannot be opened says so with its path whole, and the check goes on with the others.
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return problem.Message;
        }

        try
        {
            SheetOf(character, rules);
            return null;
        }
        // A mistake found when the sheet is worked out names no file, or the rule file of a formula,
        // whatever the character file is called: the character file goes before it.
        catch (MistakeException problem)
        {
            return $"{name}: {problem.Message}";
        }
    }

    /// <summary>A title, and the lines printed under it.</summary>
    private record Section(string Title, IReadOnlyList<string> Lines);

    private static List<Section> SheetOf(Character character, Rulebook rules)
    {
        var sheet = character.Sheet;

        return
        [
            new("About", Table(character.About)),
            new("Values", Columns(sheet.Values.Select(value => new[] { value, Text(sheet[value]) }))),
            new("Features", FeaturesOf(sheet)),
            new("Still to choose", character.OpenChoices.SelectMany(choice => Lines(choice, character, rules)).ToList()),
            new("Checks that fail", sheet.FailedChecks.Select(check => $"{check.Name} ({check.Source})").ToList()),
        ];
    }

    // A value the sheet does not have is a mistake of whoever typed its name, answered like one in a file.
    private static Section StepsOf(Sheet sheet, string value) =>
        sheet.Defines(value)
            ? new($"{value} {Text(sheet[value])}", Columns(sheet.Explain(value).Select(Cells)))
            : throw new MistakeException($"The sheet has no value named '{value}'.");

    // The facts about a layer are printed once, above the text of its first feature.
    // A layer with facts and no feature on the sheet, like a rope, comes after the features.
    private static List<string> FeaturesOf(Sheet sheet)
    {
        var facts = new OrderedDictionary<string, IReadOnlyDictionary<string, string>>(sheet.About);
        var lines = new List<string>();

        foreach (var feature in sheet.Features)
        {
            var about = facts.Remove(feature.Source, out var found) ? Table(found) : [];
            lines.AddRange(Under($"{feature.Name} ({feature.Source})", about.Concat(LinesOf(feature.Description))));
        }

        foreach (var (layer, about) in facts)
            lines.AddRange(Under(layer, Table(about)));

        return lines;
    }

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
    // Each way lists its options, and a way after the first starts with "or".
    // A layer the character has already is left out, as Choose would refuse it, and a way with none left says so.
    private static IEnumerable<string> Lines(Choice choice, Character character, Rulebook rules)
    {
        var picked = character.Picks(choice).Select(pick => pick.Name).ToList();
        var now = picked.Count == 0 ? "" : $" (now: {string.Join(", ", picked)})";
        var first = $"{choice.Name}, for {choice.AskedBy}{now}:";

        return choice.Ways.SelectMany((way, index) => rules.Options(way)
            .Where(option => character.CanPick(choice, option))
            .Select(option => $"  {option.Name}")
            .DefaultIfEmpty("  (none left)")
            .Prepend($"{(index == 0 ? first : "or")} pick {character.PicksAsked(choice, way)} of"));
    }

    private static string[] Cells(Step step) =>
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
