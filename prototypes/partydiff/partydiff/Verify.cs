using System.Diagnostics;

namespace PartyDiff;

/// <summary>
/// Checks every sheet partydiff works out against what the console program prints for the same character on the same
/// rules: every value, every feature's text, every open choice with its counts, every failed check, and the message of a
/// file that does not load. Pass criterion 4 of the prototype.
/// </summary>
internal static class Verify
{
    public static int Run(IReadOnlyList<string> cases, string myrpg, string output)
    {
        var lines = new List<string>();
        var failures = 0;

        foreach (var folder in cases)
        {
            var thisCase = Case.Read(folder);
            var books = (Before: Book.Load(thisCase.Before), After: Book.Load(thisCase.After));

            foreach (var (before, after) in thisCase.Party)
            foreach (var (side, rules, file, book) in new[] { ("before", thisCase.Before, before, books.Before), ("after", thisCase.After, after, books.After) })
            {
                var problems = Compare(Member.Load(file, book), book, Console(myrpg, rules, file), out var counted);
                failures += problems.Count;
                var label = $"{Path.GetFileName(folder)} {Path.GetFileName(file)} {side}";
                lines.Add(problems.Count == 0 ? $"same    {label}: {counted}" : $"DIFFERS {label}: {string.Join(" | ", problems)}");
            }
        }

        lines.Add(failures == 0
            ? $"Every sheet is the console's: {lines.Count} sheets, read by both."
            : $"{failures} differences.");
        Directory.CreateDirectory(output);
        File.WriteAllLines(Path.Combine(output, "verify.txt"), lines);
        foreach (var line in lines.TakeLast(1))
            System.Console.WriteLine(line);

        return failures == 0 ? 0 : 1;
    }

    private sealed record Printed(int Exit, string Output, string Errors);

    private static Printed Console(string myrpg, string rules, string file)
    {
        var start = new ProcessStartInfo(myrpg) { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(rules);
        start.ArgumentList.Add(file);

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        return new Printed(process.ExitCode, output.Result, errors.Result);
    }

    private static List<string> Compare(Member member, Book book, Printed printed, out string counted)
    {
        var problems = new List<string>();
        counted = "";

        var mistake = book.Rules == null ? book.Mistake : member.Mistake;
        if (mistake != null)
        {
            if (printed.Exit != 1 || printed.Errors.Trim() != mistake)
                problems.Add($"mistake '{mistake}', the console: exit {printed.Exit}, '{printed.Errors.Trim()}'");
            counted = $"does not load, both say: {mistake}";
            return problems;
        }

        if (printed.Exit != 0)
        {
            problems.Add($"the console fails: {printed.Errors.Trim()}");
            return problems;
        }

        var sections = Sections(printed.Output);
        var sheet = member.Sheet!;

        // Every value, as the console writes it.
        var values = sections.GetValueOrDefault("Values", [])
            .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(cells => cells[0], cells => cells[^1]);
        foreach (var value in sheet.Values)
            if (values.GetValueOrDefault(value) != Formulas.Number(sheet[value]))
                problems.Add($"{value} {Formulas.Number(sheet[value])}, the console {values.GetValueOrDefault(value) ?? "none"}");
        if (values.Count != sheet.Values.Count())
            problems.Add($"{sheet.Values.Count()} values, the console {values.Count}");

        // Every feature: its name and layer in the same order, and its text at the end of what the console prints under it.
        var blocks = Blocks(sections.GetValueOrDefault("Features", []));
        for (var i = 0; i < sheet.Features.Count; i++)
        {
            var feature = sheet.Features[i];
            var text = feature.Description.ReplaceLineEndings("\n").TrimEnd().Split('\n').Select(line => line.TrimEnd()).ToList();
            if (i >= blocks.Count || blocks[i].Head != $"{feature.Name} ({feature.Source})")
                problems.Add($"feature {i + 1} is {feature.Name} ({feature.Source}), the console {(i < blocks.Count ? blocks[i].Head : "none")}");
            else if (!blocks[i].Body.TakeLast(text.Count).SequenceEqual(text))
                problems.Add($"{feature.Name}: '{string.Join(" / ", text)}', the console '{string.Join(" / ", blocks[i].Body)}'");
        }

        // Every open choice, with what each of its ways asks for and how many options it has.
        var open = member.Choices.Where(choice => choice.Open).ToList();
        var asked = Blocks(sections.GetValueOrDefault("Still to choose", []));
        var expected = open.SelectMany(choice => choice.Ways.Select((way, index) =>
            (Head: index == 0 ? $"{choice.Name}, for {choice.Source}" : "or", way.Asked, Options: way.Options.Count))).ToList();
        if (expected.Count != asked.Count)
            problems.Add($"{expected.Count} ways of open choices, the console {asked.Count}");
        foreach (var (want, got) in expected.Zip(asked))
            if (!got.Head.StartsWith(want.Head, StringComparison.Ordinal) || !got.Head.EndsWith($"pick {want.Asked} of", StringComparison.Ordinal)
                || got.Body.Count != want.Options)
                problems.Add($"{want.Head}: pick {want.Asked} of {want.Options}, the console {got.Head} {got.Body.Count}");

        // Every check that fails.
        var failed = sheet.FailedChecks.Select(check => $"{check.Name} ({check.Source})").ToList();
        if (!failed.SequenceEqual(sections.GetValueOrDefault("Checks that fail", [])))
            problems.Add($"failed checks {string.Join(", ", failed)}, the console {string.Join(", ", sections.GetValueOrDefault("Checks that fail", []))}");

        counted = $"{values.Count} values, {sheet.Features.Count} features, {Words.Count(open.Count, "open choice", "open choices")}, " +
                  $"{Words.Count(failed.Count, "failed check", "failed checks")}";
        return problems;
    }

    // The console prints a title, then its lines two spaces in; a blank line parts two sections.
    private static Dictionary<string, List<string>> Sections(string output)
    {
        var sections = new Dictionary<string, List<string>>();
        List<string>? lines = null;

        foreach (var line in output.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.Length > 0 && line[0] != ' ')
                sections[line] = lines = [];
            else if (line.StartsWith("  ", StringComparison.Ordinal))
                lines?.Add(line[2..]);
            else if (line.Length == 0)
                lines?.Add("");
        }

        // An empty line inside a text stays; those that part the sections go.
        foreach (var section in sections.Values)
            while (section.Count > 0 && section[^1].Length == 0)
                section.RemoveAt(section.Count - 1);

        return sections;
    }

    // Lines of a section that start at its edge, each with the lines two more spaces in under it.
    private static List<(string Head, List<string> Body)> Blocks(List<string> lines)
    {
        var blocks = new List<(string Head, List<string> Body)>();
        foreach (var line in lines)
        {
            if (line.StartsWith("  ", StringComparison.Ordinal) && blocks.Count > 0)
                blocks[^1].Body.Add(line[2..]);
            else if (line.Length == 0 && blocks.Count > 0)
                blocks[^1].Body.Add("");
            else
                blocks.Add((line, []));
        }

        return blocks;
    }
}
