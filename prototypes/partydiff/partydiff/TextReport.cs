using System.Text;

namespace PartyDiff;

/// <summary>
/// The report as plain text, for a console or a pull request. In this order: the change, what to look at first,
/// one line per character, each character grouped by cause, then the rulebook: files, layers and where each is offered.
/// </summary>
internal static class TextReport
{
    private const int Width = 118;

    public static string Write(Report report)
    {
        var lines = new List<string>
        {
            $"partydiff {report.Number}  {report.Title}",
            $"The change: {report.Change}" + (report.PartyChange is { } party ? $" {party}" : ""),
            "",
            "LOOK HERE FIRST",
        };

        foreach (var finding in report.Findings)
        {
            lines.AddRange(Wrap($"{finding.Mark} {finding.Text}", "    "));
            foreach (var more in finding.More)
                lines.AddRange(Wrap($"    {more}", "      "));
        }

        if (report.Findings.Count == 0)
            lines.Add("  nothing stands out");

        var changed = report.Party.Count(member => member.Diff.Changed);
        lines.Add("");
        lines.Add($"ON THE PARTY: {Words.Count(report.Party.Count, "character", "characters")}, {changed} changed");
        var rows = report.PartyLines().Select(line => (Who: Words.List(line.Who.Select(diff => diff.Title)), line.Summary)).ToList();
        // Names longer than this go on a line of their own, with what happened under them.
        var width = rows.Select(row => row.Who.Length).Where(length => length <= 28).DefaultIfEmpty(16).Max();
        foreach (var (who, summary) in rows)
        {
            if (who.Length > width)
                lines.Add($"  {who}");
            lines.AddRange(Wrap($"  {(who.Length > width ? "" : who).PadRight(width)}  {summary}", new string(' ', width + 6)));
        }

        foreach (var member in report.Party.Where(member => member.Diff.Changed))
        {
            lines.Add("");
            lines.AddRange(Character(member.Diff));
        }

        lines.Add("");
        lines.AddRange(Rulebook(report));
        lines.Add("");
        lines.Add($"Read both rulebooks, replayed {report.Party.Count * 2} sheets, compared them and found the reach in " +
                  $"{report.Milliseconds.Warm:F0} ms once warm (the first run took {report.Milliseconds.Cold:F0} ms).");

        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    /// <summary>The block of one character: a line that names it, then what changed, grouped by cause.</summary>
    public static IEnumerable<string> Character(CharacterDiff diff)
    {
        var lines = new List<string> { $"-- {diff.Title}, {diff.File} ".PadRight(Width, '-') };

        if (diff.MistakeAfter != null)
            lines.AddRange(Wrap($"  ! {Report.Summary(diff, null!)}", "      "));

        if (diff.LayersJoined.Count > 0)
            lines.AddRange(Wrap($"  + {Words.Count(diff.LayersJoined.Count, "layer", "layers")}: {Words.List(diff.LayersJoined)}", "      "));
        if (diff.LayersLeft.Count > 0)
            lines.AddRange(Wrap($"  - {Words.Count(diff.LayersLeft.Count, "layer", "layers")}: {Words.List(diff.LayersLeft)}", "      "));

        foreach (var cause in diff.Causes)
        {
            var value = cause.Value.Changed ? cause.Value.Line : $"{cause.Value.Value} {Formulas.Number(cause.Value.After)}, the same";
            foreach (var (step, index) in cause.Steps.Select((step, index) => (step, index)))
            {
                var place = step.Place == null ? "" : $"   {step.Place}";
                lines.AddRange(Wrap($"  {(index == 0 ? value : "").PadRight(24)} {step.Line}{place}", "      "));
            }

            if (cause.StepsNow.Count > 0)
                lines.AddRange(Wrap(
                    $"      steps now: {string.Join(" + ", cause.StepsNow.Select(step => $"{step.Source} {Formulas.Operation(step.Operation)} {Formulas.Number(step.Amount)}"))}",
                    "        "));

            if (cause.Readers.Count > 0)
                lines.AddRange(Wrap(
                    $"    and {Words.Count(cause.Readers.Count, "value that reads", "values that read")} it: {string.Join(", ", cause.Readers.Select(reader => reader.Line))}",
                    "      "));

            if (cause.Texts.Count > 0)
                lines.AddRange(Wrap(
                    $"    and {Words.Count(cause.Texts.Count, "text", "texts")}: {string.Join("; ", cause.Texts.Select(text => $"{text.Feature} {text.Short}"))}",
                    "      "));
        }

        foreach (var move in diff.Unexplained)
            lines.Add($"  ? {move.Line}: no changed step found behind it");

        foreach (var text in diff.Rewritten)
            lines.AddRange(Wrap($"  ~ {text.Feature} ({text.Source}), its words changed: {text.Short}", "      "));

        foreach (var text in diff.TextsUnexplained)
            lines.AddRange(Wrap($"  ? {text.Feature} ({text.Source}) {text.Short}: no value found behind it", "      "));

        foreach (var feature in diff.Features)
        {
            var name = feature.Feature == feature.Source ? feature.Feature : $"{feature.Feature} ({feature.Source})";
            lines.AddRange(Wrap($"  {(feature.Added ? "+" : "-")} feature {name}, {feature.Why}: {Words.Cut(feature.Text, 160)}", "      "));
        }

        foreach (var held in diff.Held)
        {
            var named = string.Join(", ", held.Named.Select(move => move.Line));
            var read = string.Join(", ", held.Read.Select(pair => $"{pair.Name} {Formulas.Number(pair.Number)}"));
            lines.AddRange(Wrap($"  ! {held.Value} {Formulas.Number(held.Number)}, the same: its rule names {named}, and read {read} instead", "      "));
            foreach (var text in held.Texts)
                lines.AddRange(Wrap($"      it shows in {text}", "        "));
        }

        foreach (var check in diff.ChecksNowFail)
            lines.Add($"  ! check now fails: {check}");
        foreach (var check in diff.ChecksNowHold)
            lines.Add($"  + check now holds: {check}");

        foreach (var choice in diff.Choices)
            lines.AddRange(Wrap($"  ? {Words.Choice(choice)}", "      "));

        return lines;
    }

    private static IEnumerable<string> Rulebook(Report report)
    {
        var book = report.Book;
        var lines = new List<string> { $"THE RULEBOOK: {report.Rules}" };

        if (book.After.Mistake != null)
            lines.AddRange(Wrap($"  ! The rules after the change do not load: {book.After.Mistake}", "      "));

        foreach (var file in book.Files)
        {
            lines.Add($"  {file.File}, {file.Kind}");
            if (file.Kind == "new")
                lines.AddRange(book.After.Text.Files[file.File].Take(14).Select((line, index) => $"    {index + 1,3}  {line}"));
            foreach (var change in file.Changes.Take(12))
                lines.Add(change.Before != null ? $"    {change.BeforeLine,3} -{change.Before}" : $"    {change.AfterLine,3} +{change.After}");
        }

        foreach (var unit in book.Units)
        {
            var holders = report.Holders(unit.Name);
            lines.Add("");
            lines.AddRange(Wrap(
                $"  {unit.Name}: {Words.Kind(unit.Kind)}, {unit.Place}. " +
                (holders.Count == 0 ? "Nobody in the party has it." : $"On the party: {Words.List(holders)}."),
                "    "));

            foreach (var pair in Pairs(unit))
                lines.AddRange(Wrap($"    {pair}", "      "));

            if (unit.Kind == UnitKind.New)
                lines.AddRange(Wrap($"    Reach: {Report.ReachSentence(unit.Unit, unit.ReachAfter!)}", "      "));
            else if (unit.Kind == UnitKind.Gone)
                lines.AddRange(Wrap($"    Reach before: {Report.ReachSentence(unit.Unit, unit.ReachBefore!)}", "      "));
            else if (unit.Gained.Count + unit.Lost.Count == 0)
                lines.AddRange(Wrap($"    Reach, the same: {Report.ReachSentence(unit.Unit, unit.ReachAfter!)}", "      "));
            else
            {
                if (unit.Lost.Count > 0)
                    lines.AddRange(Wrap($"    No longer offered by: {Words.List(unit.Lost)}", "      "));
                if (unit.Gained.Count > 0)
                    lines.AddRange(Wrap($"    Now offered by: {Words.List(unit.Gained)}", "      "));
                if (unit.Kept.Count > 0)
                    lines.AddRange(Wrap($"    Still offered by: {Words.List(unit.Kept)}", "      "));
            }
        }

        foreach (var like in book.LookAlikes)
            lines.AddRange(Wrap(
                $"  {like.Unit} is most like {like.Like} ({like.Same} of {like.Of} lines the same)" +
                (like.OnlyLike.Count == 0 ? ", and is offered wherever it is." : $"; {like.Like} is offered by {Words.List(like.OnlyLike)} too."),
                "    "));

        return lines;
    }

    // What a changed layer no longer says and says now, a line before its new form when both have one key.
    private static IEnumerable<string> Pairs(UnitChange unit)
    {
        if (unit.Kind != UnitKind.Changed)
            yield break;

        var newByKey = unit.LinesNew.ToLookup(Formulas.KeyOf);
        var paired = new HashSet<string>();

        foreach (var gone in unit.LinesGone)
        {
            var key = Formulas.KeyOf(gone);
            var now = newByKey[key].FirstOrDefault(line => !paired.Contains(line));
            if (now == null)
            {
                yield return $"- {gone}";
                continue;
            }

            paired.Add(now);
            yield return $"{key}: {gone[(key.Length + 2)..]} -> {now[(key.Length + 2)..]}";
        }

        foreach (var now in unit.LinesNew.Where(line => !paired.Contains(line)))
            yield return $"+ {now}";
    }

    /// <summary>Breaks a long line at spaces; the lines after the first start with the indent.</summary>
    public static IEnumerable<string> Wrap(string text, string indent)
    {
        var line = new StringBuilder(text[..(text.Length - text.TrimStart().Length)]);
        var empty = true;

        foreach (var word in text.TrimStart().Split(' '))
        {
            if (!empty && word.Length > 0 && line.Length + 1 + word.Length > Width)
            {
                yield return line.ToString().TrimEnd();
                line.Clear().Append(indent);
                empty = true;
            }

            if (!empty)
                line.Append(' ');
            line.Append(word);
            empty = false;
        }

        yield return line.ToString().TrimEnd();
    }
}
