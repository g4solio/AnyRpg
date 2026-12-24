using System.Runtime.ExceptionServices;

namespace AnyRpg.Core;

/// <summary>
/// Builds a sheet by asking every rule again and again until the numbers stop changing.
/// Each pass reads the sheet of the pass before, so a layer sees what any other layer adds,
/// whatever their order. A rule is judged on the finished sheet only: what it does in an earlier pass is no mistake.
/// </summary>
public static class SheetEngine
{
    // A change moves one value along a chain of values in each pass, so a chain settles in as many passes as it has
    // values. The engine gives up on a sheet still changing in the pass after that, but never before pass 20:
    // a value that reads itself without adding to itself, like at_least 6 if Guard > 0, can need more passes.
    private const int FewestPasses = 20;

    // ponytail: and never after pass 1000, so a rule in C# that gives a new value in every pass still ends.
    // A chain of 1000 values or more does not settle: raise this if a rulebook ever has one.
    private const int MostPasses = 1000;

    public static Sheet Settle(IReadOnlyList<Layer> layers)
    {
        // Only the layers that have what they require give lines, features and checks.
        var giving = Giving(layers);
        var sheet = new Sheet();
        var passes = 0;
        var given = new HashSet<string>();
        IReadOnlyList<string> stillChanging;
        Mistakes mistakes;

        do
        {
            var previous = sheet;
            mistakes = new Mistakes();
            sheet = Pass(giving, previous, mistakes);
            stillChanging = sheet.DifferencesWith(previous).ToList();
            // Every value any pass gave: one that shows in a single pass is a link of a chain too.
            given.UnionWith(sheet.Values);

            // The place is of the first step that came to another amount than in the pass before: a rule of the loop.
            if (stillChanging.Count > 0 && ++passes >= Math.Clamp(given.Count + 1, FewestPasses, MostPasses))
                throw new SheetDidNotSettleException(stillChanging, passes)
                {
                    At = stillChanging.SelectMany(value => sheet.Explain(value).Zip(previous.Explain(value)))
                        .FirstOrDefault(step => !step.First.Amount.Equals(step.Second.Amount)).First?.At,
                };
        }
        // One unchanged pass is enough: a rule gives the same answer for the same sheet,
        // so every pass after it would be identical.
        while (stillChanging.Count > 0);

        // The mistakes left are those of the last pass, the one that read the sheet as it ends up.
        // A rule that failed comes first: it gave none of its values, so another rule may read one as undefined.
        if (mistakes.Failure != null)
            ExceptionDispatchInfo.Throw(mistakes.Failure);

        sheet.About = About(layers);
        sheet.FailedChecks = [.. FailedChecks(giving, sheet, mistakes.UndefinedReads), .. UnmetRequirements(layers)];
        sheet.Features = Features(giving, sheet, mistakes.UndefinedReads);

        // Undefined reads come before amounts that are no numbers: a value read as 0 can be what a rule divides by.
        if (mistakes.UndefinedReads.Count > 0)
            throw new UndefinedValueException([.. mistakes.UndefinedReads.Select(read => read.Problem)]) { At = mistakes.UndefinedReads[0].At };

        // A value whose steps are all numbers and that comes out as none: an endless amount met its opposite.
        // It comes before the amounts that are no number, as a rule that reads it gives one.
        var noNumbers = sheet.Values
            .Where(value => double.IsNaN(sheet[value]))
            .Where(value => sheet.Explain(value).All(step => !double.IsNaN(step.Amount) && !double.IsNaN(step.UpTo ?? 0)))
            .ToList();
        if (noNumbers.Count > 0)
            throw new MistakeException(string.Join(Environment.NewLine, noNumbers.Select(value =>
                $"'{value}' comes out as no number: its steps add an endless amount and take one away.")))
            {
                At = sheet.Explain(noNumbers[0]).FirstOrDefault(step => double.IsInfinity(step.Amount))?.At,
            };

        if (mistakes.NotNumbers.Count > 0)
            throw Mistake(mistakes.NotNumbers);

        var roundedApart = RoundedApart(sheet).ToList();
        if (roundedApart.Count > 0)
            throw Mistake(roundedApart);

        return sheet;
    }

    // The problems in one message, a line each, with the place of the first.
    private static MistakeException Mistake(IReadOnlyList<(string Problem, Place? At)> problems) =>
        new(string.Join(Environment.NewLine, problems.Select(problem => problem.Problem))) { At = problems[0].At };

    // What one pass finds wrong with the rules. Only the last pass tells: before it the sheet is still in the making,
    // and the first pass reads every value as 0, so a rule that is right can fail there, or divide by 0.
    private sealed class Mistakes
    {
        // The first rule that failed without reading a value nothing defines.
        public Exception? Failure { get; set; }

        // What the rules read that nothing defines, then what the checks read, each with the place of what read it.
        public List<(string Problem, Place? At)> UndefinedReads { get; } = [];

        // The amounts and the caps that are not a number, each with the place of its rule.
        public List<(string Problem, Place? At)> NotNumbers { get; } = [];
    }

    // Every rule reads the sheet of the pass before, and the next sheet is built from the changes they answer.
    private static Sheet Pass(IReadOnlyList<Layer> layers, Sheet previous, Mistakes mistakes)
    {
        var sheet = new Sheet();

        foreach (var layer in layers)
        foreach (var rule in layer.Rules)
        {
            var reader = new SheetReader(previous);
            IReadOnlyList<Change> changes = [];

            try
            {
                // All the changes of the rule or none: one that fails after giving some gives nothing.
                changes = rule.Apply(reader).ToList();
            }
            // A rule that fails changes nothing in this pass, and the work goes on.
            // When it read a value nothing defines, that read is the mistake to report, not what came of it.
            // ponytail: only the rule's own reads count. An undefined read that makes another rule fail,
            // through a value in between, is still reported as that failure. Follow the reads back if it matters.
            catch (Exception failure)
            {
                if (!reader.UndefinedReads(layer.Source, rule).Any())
                    mistakes.Failure ??= failure;
            }

            foreach (var change in changes)
            {
                var step = new Step(layer.Source, change.Operation, change.Amount, reader.Reads)
                {
                    UpTo = change.UpTo,
                    Round = change.Round,
                    At = rule.At,
                };
                sheet.Add(change.Value, step);

                // An amount can be endless, and so can a cap, which then caps nothing.
                if (double.IsNaN(change.Amount))
                    mistakes.NotNumbers.Add(($"{layer.Source} ({rule}) gives '{change.Value}' an amount that is not a number.", rule.At));

                if (change.UpTo is { } cap && double.IsNaN(cap))
                    mistakes.NotNumbers.Add(($"{layer.Source} ({rule}) gives '{change.Value}' a cap that is not a number.", rule.At));
            }

            mistakes.UndefinedReads.AddRange(reader.UndefinedReads(layer.Source, rule).Select(problem => (problem, rule.At)));
        }

        return sheet;
    }

    // A value is rounded once, so the steps that say how say the same. A message names the first two layers that do not:
    // "Lame Horse rounds 'Pace' down and Ferry rounds it up: a value is rounded one way."
    // The place is of the second, the step that rounds another way than the one before it.
    private static IEnumerable<(string Problem, Place? At)> RoundedApart(Sheet sheet)
    {
        foreach (var value in sheet.Values)
        {
            var rounding = sheet.Explain(value).Where(step => step.Round != null).ToList();
            var apart = rounding.FirstOrDefault(step => step.Round != rounding[0].Round);

            if (apart != null)
                yield return ($"{rounding[0].Source} rounds '{value}' {Words(rounding[0].Round)} " +
                              $"and {apart.Source} rounds it {Words(apart.Round)}: a value is rounded one way.", apart.At);
        }
    }

    private static string Words(Rounding? round) => round == Rounding.Down ? "down" : "up";

    // A layer that is on the character twice gives its facts once.
    private static OrderedDictionary<string, IReadOnlyDictionary<string, string>> About(IReadOnlyList<Layer> layers) =>
        new(layers.Where(layer => layer.About.Count > 0)
            .DistinctBy(layer => layer.Name)
            .Select(layer => KeyValuePair.Create(layer.Name, layer.About)));

    // Checks come last: they look at the settled numbers and change none of them.
    // What a check reads that nothing defines goes to undefinedReads too.
    private static IReadOnlyList<Check> FailedChecks(IReadOnlyList<Layer> layers, Sheet sheet, List<(string Problem, Place? At)> undefinedReads)
    {
        var failed = new List<Check>();

        // A layer that is on the character twice asks its checks once.
        foreach (var check in layers.SelectMany(layer => layer.Checks).Distinct())
        {
            var reader = new SheetReader(sheet);

            try
            {
                if (!check.Holds(reader))
                    failed.Add(check);
            }
            // As for a rule: a failure after reading a value nothing defines is reported as that read.
            catch (Exception) when (reader.UndefinedReads(check.Source, check.Name).Any())
            {
            }

            undefinedReads.AddRange(reader.UndefinedReads(check.Source, check.Name).Select(problem => (problem, check.At)));
        }

        return failed;
    }

    // A layer that lacks what it requires gives nothing: no line of the sheet, so none of its counts, and no feature.
    // Its checks are not asked: they would read what it does not give. Its parts are its own, and give nothing either.
    // What it brings and what was picked for it are layers of their own, and give. Its choices are still asked,
    // and what it adds to a group still offered: Character works those out from the layers.
    // It is still on the character: it counts for a layer that requires it, and a part that waits for it joins.
    private static List<Layer> Giving(IReadOnlyList<Layer> layers)
    {
        var names = layers.Select(layer => layer.Name).ToHashSet();
        var silent = layers.Where(layer => Missing(layer, names).Any())
            .SelectMany(layer => layer.Parts.Values.Select(part => part.Name).Prepend(layer.Name))
            .ToHashSet();

        return layers.Where(layer => !silent.Contains(layer.Name)).ToList();
    }

    // A layer without a layer it requires is listed after the checks, in the order of the stack: "Requires Squire".
    // Without any layer of a list it needs one of, the list is: "Requires Carters, Boatmen or Riders".
    // A required layer counts however it got on the character, and a layer on the character twice is listed once,
    // as for its checks.
    // ponytail: a requirement is given back as a Check that never holds, with its words written here in English.
    // That is enough while the only caller prints the list. Give the missing layers as a list of their own
    // if a caller has to tell them from a failed check, or word them itself.
    // ponytail: a name counts whichever layer of the stack bears it. A rule file cannot name a layer like
    // Character.Player or like a part ("Knight with Squire"), but a layer made in C# can be named so,
    // and is then taken as there when that one is. Refuse it in Character if a program ever does that.
    private static IEnumerable<Check> UnmetRequirements(IReadOnlyList<Layer> layers)
    {
        var names = layers.Select(layer => layer.Name).ToHashSet();

        return layers
            .SelectMany(layer => Missing(layer, names).Select(missing => (Source: layer.Name, Missing: missing)))
            .Distinct()
            .Select(unmet => new Check($"Requires {unmet.Missing}", _ => false, unmet.Source));
    }

    private static IEnumerable<string> Missing(Layer layer, HashSet<string> names)
    {
        var missing = layer.Requires.Where(required => !names.Contains(required));
        var oneOf = layer.RequiresOneOf;

        return oneOf.Count == 0 || oneOf.Any(names.Contains)
            ? missing
            : missing.Append(oneOf.Count == 1 ? oneOf[0] : $"{string.Join(", ", oneOf.SkipLast(1))} or {oneOf[^1]}");
    }

    // Features are worked out last too, like the checks: on the settled numbers, changing none of them.
    // One whose condition does not hold is left out, and its description is not worked out.
    // A layer that is on the character twice lists its features with each copy, but one that says once with the first copy only.
    // What a condition or a description reads that nothing defines goes to undefinedReads too.
    private static IReadOnlyList<Feature> Features(IReadOnlyList<Layer> layers, Sheet sheet, List<(string Problem, Place? At)> undefinedReads)
    {
        var features = new List<Feature>();
        var once = new HashSet<Feature>();

        foreach (var feature in layers.SelectMany(layer => layer.Features).Where(feature => !feature.Once || once.Add(feature)))
        {
            var reader = new SheetReader(sheet);

            try
            {
                if (feature.Condition == null || feature.Condition(reader))
                    features.Add(feature.Describe == null ? feature : feature with { Description = feature.Describe(reader) });
            }
            // As for a rule: a failure after reading a value nothing defines is reported as that read.
            catch (Exception) when (reader.UndefinedReads(feature.Source, feature.Name).Any())
            {
            }

            undefinedReads.AddRange(reader.UndefinedReads(feature.Source, feature.Name).Select(problem => (problem, feature.At)));
        }

        return features;
    }
}
