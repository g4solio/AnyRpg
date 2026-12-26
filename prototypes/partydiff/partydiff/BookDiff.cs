namespace PartyDiff;

/// <summary>A line of a rule file that changed: its number before and after, and its text, as a person wrote it.</summary>
internal sealed record LineChange(int? BeforeLine, int? AfterLine, string? Before, string? After);

/// <summary>A rule file that is new, gone, or has lines that changed.</summary>
internal sealed record FileChange(string File, string Kind, int Lines, IReadOnlyList<LineChange> Changes);

internal enum UnitKind
{
    New,
    Gone,
    Changed,
}

/// <summary>
/// A layer or a part that is new, gone, or says something else: the lines it no longer says and those it says now,
/// where it is written, and where it can come from before and after.
/// </summary>
internal sealed record UnitChange(
    UnitKind Kind,
    string Name,
    Unit? Before,
    Unit? After,
    IReadOnlyList<string> LinesGone,
    IReadOnlyList<string> LinesNew,
    string? Place,
    Reach? ReachBefore,
    Reach? ReachAfter)
{
    public Unit Unit => After ?? Before!;

    /// <summary>Whether a line of its sheet changed: a number it gives, or how.</summary>
    public bool NumbersChanged => LinesGone.Concat(LinesNew).Any(line => line.StartsWith("sheet ", StringComparison.Ordinal));

    /// <summary>Whether a line of its words changed: a feature, or a fact about it.</summary>
    public bool WordsChanged => LinesGone.Concat(LinesNew)
        .Any(line => line.StartsWith("feature ", StringComparison.Ordinal) || line.StartsWith("about ", StringComparison.Ordinal));

    public IReadOnlyList<string> Gained =>
        (ReachAfter?.Offers ?? []).Except(ReachBefore?.Offers ?? []).ToList();

    public IReadOnlyList<string> Lost =>
        (ReachBefore?.Offers ?? []).Except(ReachAfter?.Offers ?? []).ToList();

    public IReadOnlyList<string> Kept =>
        (ReachBefore?.Offers ?? []).Intersect(ReachAfter?.Offers ?? []).ToList();
}

/// <summary>A new layer, the layer of the book it is most like, and where that one is offered and the new one is not.</summary>
internal sealed record LookAlike(string Unit, string Like, int Same, int Of, IReadOnlyList<string> OnlyLike);

/// <summary>A group a changed layer joins that no choice offers, and that no layer was in before: most likely a typo.</summary>
internal sealed record LoneGroup(string Unit, string Group, string? Place);

/// <summary>What changed between two versions of a rulebook: its files, its layers and parts, and where each can come from.</summary>
internal sealed class BookDiff
{
    private BookDiff(Book before, Book after)
    {
        Before = before;
        After = after;
    }

    public Book Before { get; }

    public Book After { get; }

    public List<FileChange> Files { get; } = [];

    public List<UnitChange> Units { get; } = [];

    public List<LookAlike> LookAlikes { get; } = [];

    public List<LoneGroup> LoneGroups { get; } = [];

    /// <summary>The names of the layers and parts that changed, came or went.</summary>
    public IReadOnlySet<string> Changed => Units.Select(unit => unit.Name).ToHashSet();

    public static BookDiff Compare(Book before, Book after)
    {
        var diff = new BookDiff(before, after);
        diff.CompareFiles();
        diff.CompareUnits();
        diff.FindLookAlikes();
        diff.FindLoneGroups();
        return diff;
    }

    private void CompareFiles()
    {
        foreach (var file in After.Text.Files.Keys.Union(Before.Text.Files.Keys).Order(StringComparer.Ordinal))
        {
            var was = Before.Text.Files.GetValueOrDefault(file);
            var now = After.Text.Files.GetValueOrDefault(file);

            if (was == null)
                Files.Add(new FileChange(file, "new", now!.Length, []));
            else if (now == null)
                Files.Add(new FileChange(file, "gone", was.Length, []));
            else if (!was.SequenceEqual(now))
                Files.Add(new FileChange(file, "changed", now.Length, Lines(was, now)));
        }
    }

    // The lines that differ, with the common start and end left out first: most edits touch a line or two of a long file.
    private static List<LineChange> Lines(string[] was, string[] now)
    {
        var start = 0;
        while (start < was.Length && start < now.Length && was[start] == now[start])
            start++;

        var end = 0;
        while (end < was.Length - start && end < now.Length - start && was[^(end + 1)] == now[^(end + 1)])
            end++;

        var a = was[start..^end];
        var b = now[start..^end];
        var changes = new List<LineChange>();
        int i = 0, j = 0;

        foreach (var (x, y) in WordDiff.Common(a, b).Append((a.Length, b.Length)))
        {
            for (; i < x; i++)
                changes.Add(new LineChange(start + i + 1, null, a[i], null));
            for (; j < y; j++)
                changes.Add(new LineChange(null, start + j + 1, null, b[j]));
            i = x + 1;
            j = y + 1;
        }

        return changes;
    }

    private void CompareUnits()
    {
        foreach (var name in After.Units.Keys.Concat(Before.Units.Keys.Where(name => !After.Units.ContainsKey(name))))
        {
            var was = Before.Units.GetValueOrDefault(name);
            var now = After.Units.GetValueOrDefault(name);

            if (was == null)
            {
                Units.Add(new UnitChange(UnitKind.New, name, null, now, [], Formulas.LinesOf(now!.Layer).ToList(),
                    After.Text.Where(now), null, After.ReachOf(now)));
                continue;
            }

            if (now == null)
            {
                Units.Add(new UnitChange(UnitKind.Gone, name, was, null, Formulas.LinesOf(was.Layer).ToList(), [],
                    Before.Text.Where(was), Before.ReachOf(was), null));
                continue;
            }

            var linesBefore = Formulas.LinesOf(was.Layer).ToList();
            var linesAfter = Formulas.LinesOf(now.Layer).ToList();
            var gone = Minus(linesBefore, linesAfter);
            var added = Minus(linesAfter, linesBefore);

            if (gone.Count > 0 || added.Count > 0)
                Units.Add(new UnitChange(UnitKind.Changed, name, was, now, gone, added,
                    After.Text.Where(now, KeyName(added.Concat(gone).First())), Before.ReachOf(was), After.ReachOf(now)));
        }
    }

    // The words of a line's key that name it in the file: "sheet Load" is written "Load:", "groups" as it is.
    private static string KeyName(string line)
    {
        var key = Formulas.KeyOf(line);
        var space = key.IndexOf(' ');
        return key.StartsWith("adds_to", StringComparison.Ordinal) ? "adds_to"
            : key.StartsWith("choose", StringComparison.Ordinal) ? key[(space + 1)..]
            : space < 0 ? key
            : key[(space + 1)..];
    }

    // A list less the items of another, each taken away once.
    private static List<string> Minus(IEnumerable<string> items, IEnumerable<string> away)
    {
        var left = away.GroupBy(item => item).ToDictionary(group => group.Key, group => group.Count());
        var result = new List<string>();

        foreach (var item in items)
        {
            if (left.TryGetValue(item, out var count) && count > 0)
                left[item] = count - 1;
            else
                result.Add(item);
        }

        return result;
    }

    // A new layer of three lines or more is compared with every layer of the book: the one with the most lines in common
    // is "most alike", and the choices that offer it and not the new one are where the new one may have been meant to go.
    private void FindLookAlikes()
    {
        foreach (var change in Units.Where(change => change is { Kind: UnitKind.New, After.Owner: null }))
        {
            var lines = Comparable(change.After!).ToList();
            if (lines.Count < 3)
                continue;

            var best = Before.Units.Values
                .Where(unit => unit.Owner == null)
                .Select(unit => (Unit: unit, Same: Minus(lines, Minus(lines, Comparable(unit))).Count))
                .Where(candidate => candidate.Same >= 2 && candidate.Same * 2 >= lines.Count)
                .OrderByDescending(candidate => candidate.Same)
                .ThenBy(candidate => candidate.Unit.Name, StringComparer.Ordinal)
                .FirstOrDefault();

            if (best.Unit == null)
                continue;

            var onlyLike = Before.ReachOf(best.Unit).Offers.Except(change.ReachAfter!.Offers).ToList();
            LookAlikes.Add(new LookAlike(change.Name, best.Unit.Name, best.Same, lines.Count, onlyLike));
        }
    }

    // What two layers can have in common: each group on its own, and every other line but the words of a feature.
    private static IEnumerable<string> Comparable(Unit unit) =>
        unit.Layer.Groups.Select(group => $"group {group}")
            .Concat(Formulas.LinesOf(unit.Layer).Where(line => !line.StartsWith("groups:", StringComparison.Ordinal)
                                                              && !line.StartsWith("feature ", StringComparison.Ordinal)));

    private void FindLoneGroups()
    {
        var groupsBefore = Before.Units.Values.SelectMany(unit => unit.Layer.Groups).ToHashSet();

        foreach (var change in Units.Where(change => change.After != null))
        foreach (var group in change.After!.Layer.Groups)
        {
            if (!After.Offered.Contains(group) && !groupsBefore.Contains(group))
                LoneGroups.Add(new LoneGroup(change.Name, group, After.Text.Where(change.After, "groups")));
        }
    }
}
