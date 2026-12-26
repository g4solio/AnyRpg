namespace PartyDiff;

/// <summary>A finding worth a look: an alert ("!"), something likely wrong or surprising, or a note ("i").</summary>
internal sealed record Finding(bool Alert, string Text, IReadOnlyList<string> More)
{
    public string Mark => Alert ? "!" : "i";
}

/// <summary>A character of the party, read before and after, and what changed on it.</summary>
internal sealed record PartyMember(Member Before, Member After, CharacterDiff Diff);

/// <summary>
/// Everything partydiff says about one change: what changed in the rules, what to look at first, and the party.
/// The text and the page say the same things, in the same order. No word in here is about one game.
/// </summary>
internal sealed class Report
{
    public required string Number { get; init; }

    public required string Title { get; init; }

    public required string Rules { get; init; }

    public required BookDiff Book { get; init; }

    public required IReadOnlyList<PartyMember> Party { get; init; }

    /// <summary>How long it took: the first run, then the best of the runs after it.</summary>
    public (double Cold, double Warm) Milliseconds { get; set; }

    public List<Finding> Findings { get; } = [];

    public static Report Make(string number, string title, string rules, BookDiff book, IReadOnlyList<PartyMember> party)
    {
        var report = new Report { Number = number, Title = title, Rules = rules, Book = book, Party = party };
        report.Find();
        return report;
    }

    /// <summary>The change in one line: the files, and the layers they hold that are new, gone or changed.</summary>
    public string Change
    {
        get
        {
            var files = Book.Files.Select(file => file.Kind switch
            {
                "changed" => $"{file.File} line {string.Join(", ", file.Changes.Select(change => change.AfterLine ?? change.BeforeLine).Distinct())} changed",
                _ => $"{file.File} is {file.Kind}",
            });
            var units = Book.Units.GroupBy(unit => unit.Kind)
                .Select(group => $"{Words.Count(group.Count(), "layer", "layers")} {Words.Kind(group.Key)}: {Words.List(group.Select(unit => unit.Name), 3)}");
            var text = $"{Words.List(files, 2)}. {string.Join("; ", units)}.";
            return Book.Units.Count == 0 ? $"{Words.List(files, 2)}. No layer changed." : text;
        }
    }

    /// <summary>The character files that differ too, when the change also gives the party something: one line, or null.</summary>
    public string? PartyChange
    {
        get
        {
            // What a file adds is a layer of its own: not a part, nor a layer that came with another (named "X: Y").
            var added = Party.Select(member => member.Diff.LayersJoined
                    .Where(source => !source.Contains(": ") && Book.After.Units.TryGetValue(source, out var unit) && unit.Owner == null)
                    .ToList())
                .Where(layers => layers.Count > 0)
                .ToList();
            return added.Count == 0
                ? null
                : $"{Words.Count(added.Count, "character file adds", "character files add")} {Words.List(added.SelectMany(layers => layers).Distinct())}.";
        }
    }

    private void Find()
    {
        Alerts();
        Notes();
    }

    private void Alerts()
    {
        if (Book.After.Mistake != null)
            Add(true, $"The rules no longer load: {Book.After.Mistake}");

        foreach (var member in Party.Where(member => member.Diff.MistakeAfter != null && member.Diff.MistakeBefore == null))
            Add(true, $"{member.Diff.Title} no longer loads: {member.Diff.MistakeAfter}");

        foreach (var member in Party.Where(member => member.Diff.MistakeAfter == null && member.Diff.MistakeBefore != null))
            Add(false, $"{member.Diff.Title} loads now. Before: {member.Diff.MistakeBefore}");

        foreach (var member in Party)
        foreach (var check in member.Diff.ChecksNowFail)
            Add(true, $"{member.Diff.Title}: a check now fails: {check}");

        foreach (var unit in Book.Units.Where(unit => unit.Lost.Count > 0))
            Add(true, $"{unit.Name} is no longer offered by {Words.List(unit.Lost)}.",
                unit.Kept.Count > 0 ? [$"Still offered by {Words.List(unit.Kept)}, which name it."] : ["Nothing offers it now."]);

        foreach (var lone in Book.LoneGroups)
            Add(true, $"{lone.Unit} joins the group '{lone.Group}' ({lone.Place}), which no choice offers and no layer was in before.");

        foreach (var unit in Book.Units.Where(unit => Holders(unit.Name).Count == 0 && unit.Kind != UnitKind.Gone))
            Add(true, $"Nobody in the party has {unit.Name} ({unit.Place}).", [ReachSentence(unit.Unit, unit.ReachAfter!)]);

        foreach (var like in Book.LookAlikes.Where(like => like.OnlyLike.Count > 0))
            Add(true, $"{like.Unit} is not offered where {like.Like} is, the layer of the book most like it " +
                      $"({like.Same} of {like.Of} lines the same): {Words.List(like.OnlyLike)}.");

        // A value that did not follow, and that a text of the sheet shows: the player sees it.
        Held(shown: true);

        var unchanged = Party.Select(member => member.Diff).Where(diff => diff is { Changed: false, Has.Count: > 0 });
        foreach (var same in unchanged.GroupBy(diff => (Has: Words.List(diff.Has), Waiting: Waiting(diff))))
            Add(true, same, (names, many) =>
                $"{names} {(many ? "have" : "has")} {same.Key.Has} and {(many ? "do" : "does")} not change{Waiting(same.First(), many ? "they do" : "it does")}.");
    }

    private void Held(bool shown)
    {
        foreach (var member in Party)
        foreach (var held in member.Diff.Held.Where(held => held.Texts.Count > 0 == shown))
        {
            var named = string.Join(", ", held.Named.Select(move => $"{move.Value}, which moved {Formulas.Number(move.Before)} -> {Formulas.Number(move.After)}"));
            var read = Words.List(held.Read.Select(pair => $"{pair.Name} {Formulas.Number(pair.Number)}"));
            var more = new List<string>
            {
                $"Its rule, in {held.Source}: {held.Formula}",
                $"It read {read}, not {Words.List(held.Named.Select(move => move.Value))}." +
                (held.Texts.Count > 0 ? $" It shows in {string.Join("; ", held.Texts)}" : ""),
            };
            Add(shown, $"{member.Diff.Title}: {held.Value} {Formulas.Number(held.Number)}, the same, though its rule names {named}.", more);
        }
    }

    private void Notes()
    {
        var causes = Party.SelectMany(member => member.Diff.Causes.Select(cause => (member.Diff, Cause: cause))).ToList();
        foreach (var group in causes.GroupBy(pair => (pair.Cause.Value.Value, Sources: string.Join(", ", pair.Cause.Steps.Select(step => step.Source).Distinct()))))
        {
            var values = group.Sum(pair => (pair.Cause.Value.Changed ? 1 : 0) + pair.Cause.Readers.Count);
            var texts = group.Sum(pair => pair.Cause.Texts.Count);
            var place = group.SelectMany(pair => pair.Cause.Steps).Select(step => step.Place).FirstOrDefault(found => found != null);
            var moves = values == 0 && texts == 0 ? "moves nothing: another step gives more" : $"moves {Words.Count(values, "value", "values")}" +
                (texts > 0 ? $" and {Words.Count(texts, "text", "texts")}" : "");
            Add(false, $"{group.Key.Value} ({group.Key.Sources}{(place == null ? "" : $", {place}")}) {moves} on {Words.Count(group.Count(), "character", "characters")}.");
        }

        // A new step that joins a sum of other steps: the whole sum is shown, since it can count twice what another gives.
        foreach (var (diff, cause) in causes.Where(pair => pair.Cause.StepsNow.Count > 2))
            Add(false, $"{diff.Title}: {cause.Value.Line}, now the sum of {string.Join(" + ", cause.StepsNow.Select(step => $"{step.Source} {Formulas.Number(step.Amount)}"))}.");

        if (Party.All(member => member.Diff.ValuesMoved == 0 && member.Diff.MistakeAfter == null) && Book.Units.Count > 0)
        {
            var wordsOnly = Book.Units.Where(unit => unit.Kind == UnitKind.New && unit.LinesNew.All(line => !line.StartsWith("sheet ", StringComparison.Ordinal)))
                .Select(unit => unit.Name).ToList();
            Add(false, "No value of the party moves." + (wordsOnly.Count > 0
                ? $" {Words.List(wordsOnly)} {(wordsOnly.Count == 1 ? "has" : "have")} no line of sheet: {(wordsOnly.Count == 1 ? "its" : "their")} words are yours to judge."
                : ""));
        }

        foreach (var unit in Book.Units.Where(unit => unit is { Kind: UnitKind.Changed, NumbersChanged: true, WordsChanged: false }))
        {
            var features = unit.After!.Layer.Features;
            if (features.Count > 0)
                Add(false, $"Words of {unit.Name} that did not change, though its numbers did:",
                    features.Select(feature => $"{feature.Name}: \"{Words.Cut(feature.Description, 100)}\"").ToList());
        }

        foreach (var member in Party)
        foreach (var choice in member.Diff.Choices)
            Add(false, $"{member.Diff.Title}: {Words.Choice(choice)}");

        // A value that did not follow, and that no text shows: worth knowing, less likely to surprise a player.
        Held(shown: false);

        foreach (var unit in Book.Units.Where(unit => unit is { Kind: UnitKind.New, After.Owner: null } && unit.ReachAfter!.Nowhere && Holders(unit.Name).Count > 0))
            Add(false, $"{unit.Name} is in no group a choice offers, and nothing brings it: only a character file adds it.");

        foreach (var member in Party)
        {
            foreach (var move in member.Diff.Unexplained)
                Add(true, $"{member.Diff.Title}: {move.Line}, and partydiff found no changed step behind it.");
            foreach (var text in member.Diff.TextsUnexplained)
                Add(true, $"{member.Diff.Title}: {text.Feature} moved ({text.Short}), and partydiff found no value behind it.");
        }
    }

    private void Add(bool alert, string text, IReadOnlyList<string>? more = null) =>
        Findings.Add(new Finding(alert, text, more ?? []));

    // The same finding on several characters is said once, with every name: "Wren and Ash have ... ".
    private void Add(bool alert, IEnumerable<CharacterDiff> who, Func<string, bool, string> text)
    {
        var names = who.Select(diff => diff.Title).ToList();
        if (names.Count > 0)
            Add(alert, text(Words.List(names), names.Count > 1));
    }

    /// <summary>The characters of the party that have the layer or part, before or after.</summary>
    public IReadOnlyList<string> Holders(string unit) =>
        Party.Where(member => member.Diff.Has.Contains(unit)).Select(member => member.Diff.Title).ToList();

    /// <summary>Where a layer can come from, in a sentence.</summary>
    public static string ReachSentence(Unit unit, Reach reach)
    {
        var parts = new List<string>();
        if (reach.WaitsFor != null)
            parts.Add($"It joins a character that has {reach.WaitsFor} and {unit.Owner!.Name}");
        if (reach.Offers.Count > 0)
            parts.Add($"{(parts.Count == 0 ? "It is" : "which is")} offered by {Words.List(reach.Offers, 6)}");
        if (reach.BroughtBy.Count > 0)
            parts.Add($"{(parts.Count == 0 ? "It comes" : "and comes")} with {Words.List(reach.BroughtBy, 4)}");
        if (reach.Offers.Count == 0 && reach.BroughtBy.Count == 0)
            parts.Add(parts.Count == 0 ? "No choice offers it and nothing brings it: only a character file adds it" : "which no choice offers");

        return string.Join(", ", parts) + ".";
    }

    // "Pack Mule is not", "neither Pack Mule nor River Folk is", "none of the 4 changed layers is".
    private static string NoneOf(BookDiff book) => book.Units.Count switch
    {
        1 => $"{book.Units[0].Name} is not",
        2 => $"neither {book.Units[0].Name} nor {book.Units[1].Name} is",
        var count => $"none of the {count} changed layers is",
    };

    private static string Waiting(CharacterDiff diff, string subject = "it does") =>
        diff.Waiting.Count == 0
            ? ""
            : ": " + string.Join("; ", diff.Waiting.Select(pair =>
                $"the parts of {pair.Unit} wait for {Words.List(pair.WaitingFor, and: "or")}, which {subject} not have"));

    /// <summary>
    /// The party in a few lines: one per changed character, in the order of the files, then the characters that did
    /// not change, together when they did not change for one reason.
    /// </summary>
    public IReadOnlyList<(IReadOnlyList<CharacterDiff> Who, string Summary)> PartyLines() =>
        Party.Where(member => member.Diff.Changed)
            .Select(member => ((IReadOnlyList<CharacterDiff>)[member.Diff], Summary(member.Diff, Book)))
            .Concat(Party.Where(member => !member.Diff.Changed)
                .GroupBy(member => Summary(member.Diff, Book))
                .Select(same => ((IReadOnlyList<CharacterDiff>)same.Select(member => member.Diff).ToList(),
                    same.Count() == 1 ? same.Key : same.Key.Replace("it does not have", "they do not have").Replace("though it has", "though they have"))))
            .ToList();

    /// <summary>One line per character: what moved, or why nothing did.</summary>
    public static string Summary(CharacterDiff diff, BookDiff book)
    {
        if (diff.MistakeAfter != null && diff.MistakeBefore == null)
            return $"no longer loads: {diff.MistakeAfter}";
        if (diff.MistakeAfter != null)
            return diff.MistakeAfter == diff.MistakeBefore ? $"does not load, before or after: {diff.MistakeAfter}" : $"does not load: {diff.MistakeAfter}";

        if (!diff.Changed)
            return diff.Has.Count == 0
                ? $"no change: {NoneOf(book)} on the character"
                : $"no change, though it has {Words.List(diff.Has)}{Waiting(diff)}";

        var parts = new List<string>();
        var causes = diff.Causes.Where(cause => cause.Value.Changed).ToList();
        if (causes.Count > 0)
        {
            var shown = causes.Take(2).Select(cause => cause.Value.Line).ToList();
            if (causes.Count > 2)
                shown.Add($"{causes.Count - 2} more");
            var readers = causes.SelectMany(cause => cause.Readers).ToList();
            var texts = causes.Sum(cause => cause.Texts.Count);
            var it = causes.Count == 1 ? "it" : "them";

            // One or two values that follow, and no text, are named; more are counted, and the character's block names them.
            string follow;
            if (readers.Count is 1 or 2 && texts == 0)
                follow = $", and {Words.List(readers.Select(reader => reader.Line))}, which {(readers.Count == 1 ? "reads" : "read")} {it}";
            else
            {
                var counts = new[]
                {
                    readers.Count > 0 ? Words.Count(readers.Count, "value", "values") : null,
                    texts > 0 ? Words.Count(texts, "text", "texts") : null,
                }.OfType<string>().ToList();
                follow = counts.Count == 0 ? "" : $", and {string.Join(", ", counts)} that read {it}";
            }

            parts.Add(string.Join(", ", shown) + follow);
        }

        var lost = diff.Causes.Count(cause => !cause.Value.Changed);
        if (lost > 0)
            parts.Add($"{Words.Count(lost, "step changed", "steps changed")} and moved nothing");
        if (diff.Rewritten.Count > 0)
            parts.Add($"{Words.Count(diff.Rewritten.Count, "text", "texts")} rewritten");
        var added = diff.Features.Count(feature => feature.Added);
        var gone = diff.Features.Count - added;
        if (added > 0)
            parts.Add($"{Words.Count(added, "feature", "features")} added");
        if (gone > 0)
            parts.Add($"{Words.Count(gone, "feature", "features")} gone");
        if (diff.Held.Count > 0)
            parts.Add($"{Words.Count(diff.Held.Count, "value", "values")} did not follow");
        if (diff.ChecksNowFail.Count > 0)
            parts.Add($"{Words.Count(diff.ChecksNowFail.Count, "check", "checks")} now {(diff.ChecksNowFail.Count == 1 ? "fails" : "fail")}");
        if (diff.ChecksNowHold.Count > 0)
            parts.Add($"{Words.Count(diff.ChecksNowHold.Count, "check", "checks")} now {(diff.ChecksNowHold.Count == 1 ? "holds" : "hold")}");
        if (diff.Choices.Count > 0)
        {
            static IEnumerable<string> Options(ChoiceView? view) => view?.Ways.SelectMany(way => way.Options) ?? [];
            var offered = diff.Choices.SelectMany(move => Options(move.After).Except(Options(move.Before))).Distinct().ToList();
            var withdrawn = diff.Choices.SelectMany(move => Options(move.Before).Except(Options(move.After))).Distinct().ToList();
            var one = diff.Choices.Count == 1;
            var said = new List<string>();
            if (offered.Count > 0)
                said.Add($"now {(one ? "offers" : "offer")} {Words.List(offered, 3)} too");
            if (withdrawn.Count > 0)
                said.Add($"no longer {(one ? "offers" : "offer")} {Words.List(withdrawn, 3)}");
            parts.Add($"{Words.Count(diff.Choices.Count, "choice", "choices")} {(said.Count == 0 ? "changed" : string.Join(" and ", said))}");
        }

        return string.Join("; ", parts);
    }
}

/// <summary>Plain words for counts, lists and kinds.</summary>
internal static class Words
{
    public static string Count(int count, string one, string many) => count == 1 ? $"1 {one}" : $"{count} {many}";

    public static string List(IEnumerable<string> items, int most = int.MaxValue, string and = "and")
    {
        var all = items.ToList();
        if (all.Count > most)
            all = [.. all.Take(most), $"{all.Count - most} more"];

        return all.Count switch
        {
            0 => "",
            1 => all[0],
            _ => $"{string.Join(", ", all[..^1])} {and} {all[^1]}",
        };
    }

    public static string Kind(UnitKind kind) => kind switch
    {
        UnitKind.New => "new",
        UnitKind.Gone => "gone",
        _ => "changed",
    };

    // Cut at the last space that fits, so no word, and no formula, is cut in two.
    public static string Cut(string text, int most)
    {
        if (text.Length <= most)
            return text;

        var space = text.LastIndexOf(' ', most - 4);
        return text[..(space > most / 2 ? space : most - 4)].TrimEnd() + " ...";
    }

    /// <summary>A choice that moved, in one line: whether it is open, and each way's count and options, before and after.</summary>
    public static string Choice(ChoiceMove move)
    {
        if (move.Before == null)
            return $"{move.Key} is now open: {Ways(move.After!)}";
        if (move.After == null)
            return $"{move.Key} is no longer asked.";

        var state = move.Before.Open == move.After.Open
            ? (move.After.Open ? " (open)" : " (answered)")
            : (move.After.Open ? " is open again" : " is answered now");
        var ways = move.After.Ways.Select((way, index) =>
        {
            var was = index < move.Before.Ways.Count ? move.Before.Ways[index] : null;
            var added = was == null ? way.Options : way.Options.Except(was.Options).ToList();
            var gone = was == null ? [] : was.Options.Except(way.Options).ToList();
            var before = was == null || was.Asked == way.Asked && was.Options.Count == way.Options.Count
                ? ""
                : $", was {was.Asked} of {was.Options.Count}";
            var names = added.Select(name => $"+ {name}").Concat(gone.Select(name => $"- {name}")).ToList();
            return $"pick {way.Asked} of {way.Options.Count}{before}" + (names.Count > 0 ? $": {List(names, 4)}" : "");
        });

        return $"{move.Key}{state}: {string.Join(" or ", ways)}";
    }

    private static string Ways(ChoiceView choice) =>
        string.Join(" or ", choice.Ways.Select(way => $"pick {way.Asked} of {way.Options.Count}"));
}
