using MyRpg.Core;

namespace PartyDiff;

/// <summary>A value of the sheet, before and after: null where a sheet does not have it.</summary>
internal sealed record Move(string Value, double? Before, double? After)
{
    public bool Changed => !Nullable.Equals(Before, After);

    public string Line => $"{Value} {Formulas.Number(Before)} -> {Formulas.Number(After)}";
}

internal enum StepKind
{
    New,
    Gone,
    Changed,
}

/// <summary>A step of a value that changed in itself: its layer came or went, or its rule says something else now.</summary>
internal sealed record StepMove(StepKind Kind, string Source, Operation Operation, double? Before, double? After, string? Place)
{
    public string Line => Kind switch
    {
        StepKind.New => $"new step: {Source}, {Formulas.Operation(Operation)} {Formulas.Number(After)}",
        StepKind.Gone => $"step gone: {Source}, {Formulas.Operation(Operation)} {Formulas.Number(Before)}",
        _ => $"step changed: {Source}, {Formulas.Operation(Operation)} {Formulas.Number(Before)} -> {Formulas.Number(After)}",
    };
}

/// <summary>A text of the sheet that changed: the feature, the layer that gives it, and both texts.</summary>
internal sealed record TextMove(string Feature, string Source, string Before, string After)
{
    public IReadOnlyList<TextPiece> Pieces => WordDiff.Compare(Before, After);

    public string Short => WordDiff.Short(Pieces);
}

/// <summary>A feature the sheet lists now and did not, or no longer lists, and why.</summary>
internal sealed record FeatureMove(bool Added, string Feature, string Source, string Text, string Why);

/// <summary>
/// One cause on one character: a value with a step that changed in itself, then the values that moved only because
/// they read it, and the texts that moved with them.
/// </summary>
internal sealed class Cause
{
    public required Move Value { get; init; }

    public List<StepMove> Steps { get; } = [];

    /// <summary>All the steps of the value now, when a new step joined others: the whole sum, to judge it.</summary>
    public IReadOnlyList<Step> StepsNow { get; set; } = [];

    public List<Move> Readers { get; } = [];

    public List<TextMove> Texts { get; } = [];
}

/// <summary>
/// A value that stayed though its rule names a value that moved, because the rule did not read that value this time:
/// it took another branch of an <c>if</c>. The texts that read the value, and stayed too, are where it shows.
/// </summary>
internal sealed record Held(
    string Value,
    double Number,
    string Source,
    string Formula,
    IReadOnlyList<Move> Named,
    IReadOnlyList<(string Name, double Number)> Read)
{
    public List<string> Texts { get; } = [];
}

/// <summary>A choice of a character that opened, closed, or offers or asks something else now.</summary>
internal sealed record ChoiceMove(string Key, ChoiceView? Before, ChoiceView? After);

/// <summary>What changed on one character between two versions of the rules, grouped by cause.</summary>
internal sealed class CharacterDiff
{
    public required string Title { get; init; }

    public required string File { get; init; }

    public string? MistakeBefore { get; init; }

    public string? MistakeAfter { get; init; }

    /// <summary>The changed layers and parts the character has, before or after.</summary>
    public List<string> Has { get; } = [];

    /// <summary>For each changed layer the character has, the parts it holds that wait for a layer the character lacks.</summary>
    public List<(string Unit, IReadOnlyList<string> WaitingFor)> Waiting { get; } = [];

    public List<string> LayersJoined { get; } = [];

    public List<string> LayersLeft { get; } = [];

    public List<Cause> Causes { get; } = [];

    /// <summary>Values that moved with no changed step to explain them. It should stay empty.</summary>
    public List<Move> Unexplained { get; } = [];

    /// <summary>Texts whose words changed in the rules.</summary>
    public List<TextMove> Rewritten { get; } = [];

    /// <summary>Texts that moved with no value to explain them. It should stay empty.</summary>
    public List<TextMove> TextsUnexplained { get; } = [];

    public List<FeatureMove> Features { get; } = [];

    public List<Held> Held { get; } = [];

    public List<string> ChecksNowFail { get; } = [];

    public List<string> ChecksNowHold { get; } = [];

    public List<ChoiceMove> Choices { get; } = [];

    public bool LoadChanged => MistakeBefore != MistakeAfter;

    public int ValuesMoved =>
        Causes.Count(cause => cause.Value.Changed) + Causes.Sum(cause => cause.Readers.Count) + Unexplained.Count;

    public int TextsMoved => Causes.Sum(cause => cause.Texts.Count) + Rewritten.Count + TextsUnexplained.Count;

    /// <summary>Whether anything a player would see moved: a number, a text, a feature, a check, a choice, or the file itself.</summary>
    public bool Changed =>
        LoadChanged || Causes.Count > 0 || Unexplained.Count > 0 || TextsMoved > 0 || Features.Count > 0
        || Held.Count > 0 || ChecksNowFail.Count > 0 || ChecksNowHold.Count > 0 || Choices.Count > 0;

    private Dictionary<string, Move> _moves = new();
    private Dictionary<string, Cause> _causes = new();

    public static CharacterDiff Compare(Member before, Member after, BookDiff book)
    {
        var diff = new CharacterDiff
        {
            // A file that no longer loads keeps the name the other side found.
            Title = after.Mistake == null || before.Mistake != null ? after.Title : before.Title,
            File = after.File,
            MistakeBefore = before.Mistake,
            MistakeAfter = after.Mistake,
        };

        diff.Has.AddRange(book.Changed.Where(name => before.Names.Contains(name) || after.Names.Contains(name)));
        diff.FindWaiting(after.Sheet == null ? before : after, book);

        if (before.Sheet == null || after.Sheet == null)
            return diff;

        diff.LayersJoined.AddRange(after.Stack.Select(layer => layer.Source).Distinct().Where(source => !before.BySource.ContainsKey(source)));
        diff.LayersLeft.AddRange(before.Stack.Select(layer => layer.Source).Distinct().Where(source => !after.BySource.ContainsKey(source)));

        diff.FindCauses(before, after, book);
        diff.FindTexts(before, after);
        diff.FindHeld(before, after);
        diff.FindChecks(before.Sheet, after.Sheet);
        diff.FindChoices(before, after);
        return diff;
    }

    // A changed layer on the character whose parts all wait for layers it lacks gives it nothing of what changed.
    private void FindWaiting(Member member, BookDiff book)
    {
        foreach (var name in Has)
        {
            var unit = book.After.Units.GetValueOrDefault(name) ?? book.Before.Units.GetValueOrDefault(name);
            if (unit == null || unit.Layer.Parts.Count == 0)
                continue;

            var waiting = unit.Layer.Parts.Where(part => !member.Names.Contains(part.Value.Name)).Select(part => part.Key).ToList();
            if (waiting.Count > 0)
                Waiting.Add((name, waiting));
        }
    }

    private void FindCauses(Member before, Member after, BookDiff book)
    {
        var b = before.Sheet!;
        var a = after.Sheet!;
        var values = a.Values.Concat(b.Values.Where(value => !a.Defines(value))).ToList();
        _moves = values.ToDictionary(value => value, value => new Move(value, Get(b, value), Get(a, value)));

        foreach (var value in values)
        {
            var steps = ChangedSteps(value, before, after, book).ToList();
            if (steps.Count == 0)
                continue;

            var cause = _causes[value] = new Cause { Value = _moves[value] };
            cause.Steps.AddRange(steps);

            // A new step among others: the whole sum is shown, since a step can count twice what another one gives.
            if (steps.Any(step => step.Kind == StepKind.New) && a.Explain(value).Count > 1)
                cause.StepsNow = a.Explain(value);
        }

        // A value that moved with no changed step of its own moved because of what it reads: the nearest cause wins.
        foreach (var value in values.Where(value => _moves[value].Changed && !_causes.ContainsKey(value)))
        {
            if (Nearest(value, b, a) is { } cause)
                _causes[cause].Readers.Add(_moves[value]);
            else
                Unexplained.Add(_moves[value]);
        }

        Causes.AddRange(_causes.Values);
    }

    private static double? Get(Sheet sheet, string value) => sheet.Defines(value) ? sheet[value] : null;

    // The steps of a value whose layer came or went, or whose rule says something else now.
    // A step that comes, goes or moves because its rule read a value that moved is no cause: its rule is the same.
    private static IEnumerable<StepMove> ChangedSteps(string value, Member before, Member after, BookDiff book)
    {
        var stepsBefore = Keyed(before.Sheet!.Explain(value));
        var stepsAfter = Keyed(after.Sheet!.Explain(value));

        foreach (var key in stepsAfter.Keys.Concat(stepsBefore.Keys.Where(key => !stepsAfter.ContainsKey(key))))
        {
            stepsBefore.TryGetValue(key, out var was);
            stepsAfter.TryGetValue(key, out var now);
            if (was != null && now != null && was.Amount.Equals(now.Amount))
                continue;

            var layerBefore = before.BySource.GetValueOrDefault(key.Source);
            var layerAfter = after.BySource.GetValueOrDefault(key.Source);
            var cameOrWent = layerBefore == null || layerAfter == null;
            if (!cameOrWent && Formulas.RuleText(layerBefore, value) == Formulas.RuleText(layerAfter, value))
                continue;

            var kind = was == null ? StepKind.New : now == null ? StepKind.Gone : StepKind.Changed;
            var (side, layer) = layerAfter != null ? (book.After, layerAfter) : (book.Before, layerBefore!);
            var place = side.Units.TryGetValue(layer.Name, out var unit) ? side.Text.Where(unit, value) : null;

            yield return new StepMove(kind, key.Source, key.Operation, was?.Amount, now?.Amount, place);
        }
    }

    // A layer on the character twice gives two steps with one name: the second is told apart by its count.
    private static Dictionary<(string Source, Operation Operation, int Count), Step> Keyed(IReadOnlyList<Step> steps)
    {
        var keyed = new Dictionary<(string, Operation, int), Step>();
        foreach (var step in steps)
        {
            var count = 0;
            while (keyed.ContainsKey((step.Source, step.Operation, count)))
                count++;
            keyed[(step.Source, step.Operation, count)] = step;
        }

        return keyed;
    }

    // Walks back what a value read, before and after, through values that moved, to the nearest cause.
    private string? Nearest(string value, Sheet b, Sheet a)
    {
        var seen = new HashSet<string> { value };
        var waiting = new Queue<string>(Reads(value, b, a));

        while (waiting.TryDequeue(out var next))
        {
            if (!seen.Add(next))
                continue;

            if (_causes.ContainsKey(next))
                return next;

            if (_moves.TryGetValue(next, out var through) && through.Changed)
                foreach (var read in Reads(next, b, a))
                    waiting.Enqueue(read);
        }

        return null;
    }

    private static IEnumerable<string> Reads(string value, Sheet b, Sheet a) =>
        a.Explain(value).Concat(b.Explain(value)).SelectMany(step => step.Reads).Distinct();

    // The cause a value belongs to: its own, or the one it moved with.
    private Cause? CauseOf(string value) =>
        _causes.GetValueOrDefault(value) ?? _causes.Values.FirstOrDefault(cause => cause.Readers.Any(reader => reader.Value == value));

    private void FindTexts(Member before, Member after)
    {
        var featuresBefore = Keyed(before.Sheet!.Features);
        var featuresAfter = Keyed(after.Sheet!.Features);

        foreach (var (key, now) in featuresAfter)
        {
            if (!featuresBefore.TryGetValue(key, out var was))
            {
                Features.Add(new FeatureMove(true, now.Name, now.Source, now.Description, Why(key, before, after, added: true)));
                continue;
            }

            if (was.Description == now.Description)
                continue;

            var text = new TextMove(now.Name, now.Source, was.Description, now.Description);
            var wordsBefore = Words(before, key);
            var wordsAfter = Words(after, key);

            if (wordsBefore?.Description != wordsAfter?.Description)
            {
                Rewritten.Add(text);
                continue;
            }

            // The text moved with a value it reads: it goes with that value's cause.
            var reads = Formulas.NamesInText(wordsAfter?.Description ?? "")
                .Concat(Formulas.Names(Formulas.FormulaOf(wordsAfter?.Condition) ?? ""));
            var cause = reads.Where(read => _moves.GetValueOrDefault(read)?.Changed == true).Select(CauseOf).FirstOrDefault(found => found != null);

            if (cause != null)
                cause.Texts.Add(text);
            else
                TextsUnexplained.Add(text);
        }

        foreach (var (key, was) in featuresBefore.Where(pair => !featuresAfter.ContainsKey(pair.Key)))
            Features.Add(new FeatureMove(false, was.Name, was.Source, was.Description, Why(key, before, after, added: false)));
    }

    private static string Why((string Source, string Name, int Count) key, Member before, Member after, bool added)
    {
        var layerBefore = before.ByName.GetValueOrDefault(key.Source);
        var layerAfter = after.ByName.GetValueOrDefault(key.Source);

        if (added && layerBefore == null)
            return "with its layer";
        if (!added && layerAfter == null)
            return "with its layer";
        if (Words(added ? before : after, key) == null)
            return added ? "new in the rules" : "gone from the rules";

        var condition = Formulas.FormulaOf(Words(after, key)?.Condition);
        var now = added ? "now holds" : "no longer holds";
        return condition == null ? $"its if {now}" : $"its if {now}: {condition}";
    }

    private static Dictionary<(string Source, string Name, int Count), Feature> Keyed(IReadOnlyList<Feature> features)
    {
        var keyed = new Dictionary<(string, string, int), Feature>();
        foreach (var feature in features)
        {
            var count = 0;
            while (keyed.ContainsKey((feature.Source, feature.Name, count)))
                count++;
            keyed[(feature.Source, feature.Name, count)] = feature;
        }

        return keyed;
    }

    // The feature as the rules write it, braces and all.
    private static Feature? Words(Member member, (string Source, string Name, int Count) key) =>
        member.ByName.GetValueOrDefault(key.Source)?.Features.FirstOrDefault(feature => feature.Name == key.Name);

    // A value that stayed, though a rule of it names a value that moved and did not read it on this sheet:
    // the rule took the branch that leaves it out. The texts that read the value, and stayed too, show where.
    private void FindHeld(Member before, Member after)
    {
        var a = after.Sheet!;
        var moved = _moves.Values.Where(move => move.Changed).ToDictionary(move => move.Value);
        if (moved.Count == 0)
            return;

        foreach (var value in a.Values.Where(value => !moved.ContainsKey(value)))
        foreach (var step in a.Explain(value))
        {
            var rule = Formulas.RulesFor(after.BySource.GetValueOrDefault(step.Source), value).FirstOrDefault();
            if (rule == null)
                continue;

            var named = Formulas.NamesIn(rule).Where(moved.ContainsKey).Where(name => !step.Reads.Contains(name)).ToList();
            if (named.Count == 0)
                continue;

            var held = new Held(value, a[value], step.Source, Formulas.Formula(rule), named.Select(name => moved[name]).ToList(),
                step.Reads.Select(read => (read, a.Defines(read) ? a[read] : 0)).ToList());

            foreach (var feature in a.Features)
            {
                var words = after.ByName.GetValueOrDefault(feature.Source)?.Features.FirstOrDefault(f => f.Name == feature.Name);
                var was = before.Sheet!.Features.FirstOrDefault(f => f.Source == feature.Source && f.Name == feature.Name);
                if (words != null && Formulas.NamesInText(words.Description).Contains(value) && was?.Description == feature.Description)
                    held.Texts.Add($"{feature.Name}: {feature.Description}");
            }

            Held.Add(held);
            break;
        }
    }

    private void FindChecks(Sheet b, Sheet a)
    {
        static HashSet<string> Failed(Sheet sheet) => sheet.FailedChecks.Select(check => $"{check.Name} ({check.Source})").ToHashSet();

        var was = Failed(b);
        var now = Failed(a);
        ChecksNowFail.AddRange(now.Except(was));
        ChecksNowHold.AddRange(was.Except(now));
    }

    // A choice counts when it opened or closed, or when it asks for or offers something else now.
    // A choice that comes or goes with its layer, answered, is the layer's business, not the choice's.
    private void FindChoices(Member before, Member after)
    {
        var was = before.Choices.ToDictionary(choice => choice.Key);
        var now = after.Choices.ToDictionary(choice => choice.Key);

        foreach (var key in now.Keys.Concat(was.Keys.Where(key => !now.ContainsKey(key))))
        {
            was.TryGetValue(key, out var b);
            now.TryGetValue(key, out var a);

            if (b == null && a is { Open: false } || a == null && b is { Open: false })
                continue;

            if (b != null && a != null && b.Open == a.Open && SameWays(b, a))
                continue;

            Choices.Add(new ChoiceMove(key, b, a));
        }
    }

    private static bool SameWays(ChoiceView b, ChoiceView a) =>
        b.Ways.Count == a.Ways.Count
        && b.Ways.Zip(a.Ways).All(pair => pair.First.Asked == pair.Second.Asked && pair.First.Options.SequenceEqual(pair.Second.Options));
}
