using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MyRpg.Core;
using MyRpg.Rules;
using NCalc;

namespace PartyDiff;

/// <summary>What the prototype reads in what the engine holds: the names a formula reads, a layer's rules, as lines.</summary>
internal static partial class Formulas
{
    public static string Number(double number) => number.ToString(CultureInfo.InvariantCulture);

    public static string Number(double? number) => number is { } n ? Number(n) : "none";

    public static string Operation(Operation operation) => operation switch
    {
        MyRpg.Core.Operation.Add => "add",
        MyRpg.Core.Operation.AtLeast => "at least",
        MyRpg.Core.Operation.AtMost => "at most",
        _ => operation.ToString(),
    };

    /// <summary>The names of values a formula reads, in any of its branches, as the engine checks them.</summary>
    public static IReadOnlyList<string> Names(string formula)
    {
        try
        {
            return new Expression(formula).GetParameterNames().Distinct().ToList();
        }
        catch (Exception)
        {
            return [];
        }
    }

    /// <summary>The names the formulas in braces of a description read.</summary>
    public static IReadOnlyList<string> NamesInText(string description) =>
        Braces().Matches(description)
            .Where(match => match.Groups[1].Success)
            .SelectMany(match => Names(match.Groups[1].Value))
            .Distinct()
            .ToList();

    /// <summary>The lines of a layer's sheet that name a value: its formula rules, and the 1 a level counts in.</summary>
    public static IReadOnlyList<IRule> RulesFor(Layer? layer, string value) =>
        layer?.Rules.Where(rule => rule is FormulaRule formula && formula.Value == value
                                   || rule is ConstantRule constant && constant.Value == value).ToList() ?? [];

    /// <summary>A layer's lines for a value, as one text to compare: null when the layer has none, or is not there.</summary>
    public static string? RuleText(Layer? layer, string value)
    {
        var rules = RulesFor(layer, value);
        return layer == null ? null : string.Join(" | ", rules.Select(Line));
    }

    /// <summary>The formula of a line, with its if: what it may read.</summary>
    public static string Formula(IRule rule) => rule switch
    {
        FormulaRule { Condition: null } formula => formula.Amount.ToString(),
        FormulaRule formula => $"{formula.Amount}, if {formula.Condition}",
        ConstantRule constant => Number(constant.Amount),
        _ => rule.ToString() ?? "",
    };

    /// <summary>The names a line may read, in any branch, its if included.</summary>
    public static IReadOnlyList<string> NamesIn(IRule rule) => rule switch
    {
        FormulaRule formula => Names(formula.Amount.ToString())
            .Concat(formula.Condition == null ? [] : Names(formula.Condition.ToString())).Distinct().ToList(),
        _ => [],
    };

    /// <summary>A condition or a count of picks is a formula's method, so the formula is its target.</summary>
    public static string? FormulaOf(Delegate? method) => method?.Target is Formula formula ? formula.ToString() : null;

    /// <summary>
    /// Everything a layer says, one line each, its parts left out (each part is a unit of its own),
    /// so two versions of it can be compared line by line.
    /// </summary>
    public static IEnumerable<string> LinesOf(Layer layer)
    {
        if (layer.Groups.Count > 0)
            yield return $"groups: {string.Join(", ", layer.Groups)}";

        foreach (var (group, names) in layer.AddsTo)
            yield return $"adds_to {group}: {string.Join(", ", names)}";

        if (layer.Stacks)
            yield return "stacks: true";

        if (layer.Requires.Count > 0)
            yield return $"requires: {string.Join(", ", layer.Requires)}";

        if (layer.Brings.Count > 0)
            yield return $"brings: {string.Join(", ", layer.Brings.Select(brought => brought.Name))}";

        foreach (var (fact, text) in layer.About)
            yield return $"about {fact}: {text}";

        foreach (var rule in layer.Rules)
            yield return $"sheet {Line(rule)}";

        foreach (var feature in layer.Features)
            yield return $"feature {feature.Name}: {feature.Description}" +
                         (FormulaOf(feature.Condition) is { } condition ? $" (if {condition})" : "");

        foreach (var check in layer.Checks)
            yield return $"check {check.Name}: {FormulaOf(check.Holds) ?? "(a condition)"}";

        foreach (var choice in layer.Choices)
        foreach (var way in choice.Ways)
            yield return $"choose {choice.Name}: pick {PickOf(way)} from {string.Join(", ", way.From)}";
    }

    /// <summary>The key of a line of <see cref="LinesOf"/>: what it is about, like "sheet Load" or "groups".</summary>
    public static string KeyOf(string line) => line[..Math.Max(0, line.IndexOf(':'))];

    private static string Line(IRule rule) => rule switch
    {
        ConstantRule constant => $"{constant.Value}: add {Number(constant.Amount)}",
        _ => rule.ToString() ?? "",
    };

    private static string PickOf(Way way)
    {
        if (FormulaOf(way.Pick) is { } formula)
            return formula;

        try
        {
            // A plain number: the method reads nothing.
            return Number(way.Pick(null!));
        }
        catch (Exception)
        {
            return "(a count)";
        }
    }

    [GeneratedRegex(@"\{\{|\}\}|\{([^{}]*)\}")]
    private static partial Regex Braces();
}

/// <summary>Some words of a text, before and after, and whether they changed.</summary>
internal sealed record TextPiece(string Before, string After, bool Changed);

/// <summary>Two texts compared word by word, and the short line a reader needs: each change with a word or two around it.</summary>
internal static class WordDiff
{
    // A token is a number with its sign, a word, a run of spaces, or one other sign: "+6", "to", " ", ",".
    private static readonly Regex Token = new(@"[+-]?\d+(?:\.\d+)?|\w+|\s+|[^\w\s]");

    public static IReadOnlyList<TextPiece> Compare(string before, string after)
    {
        var a = Tokens(before);
        var b = Tokens(after);
        var pieces = new List<TextPiece>();
        int i = 0, j = 0;

        foreach (var (x, y) in Common(a, b).Append((a.Count, b.Count)))
        {
            if (i < x || j < y)
                Add(pieces, new TextPiece(string.Concat(a.Take(x).Skip(i)), string.Concat(b.Take(y).Skip(j)), Changed: true));

            if (x < a.Count)
                Add(pieces, new TextPiece(a[x], b[y], Changed: false));

            i = x + 1;
            j = y + 1;
        }

        return pieces;
    }

    /// <summary>
    /// "Load 6 -> 7 parcels ..." for "Load 6 parcels, at pace 3." and "Load 7 parcels, ...": each change with a few words
    /// around it, and "..." where words are left out.
    /// </summary>
    public static string Short(IReadOnlyList<TextPiece> pieces, int around = 2) =>
        Short(pieces, around, words => words, (before, after) => $"{Or(before)} -> {Or(after)}");

    /// <summary>The same, written by the caller: <paramref name="plain"/> for words that stay, <paramref name="change"/> for a change.</summary>
    public static string Short(IReadOnlyList<TextPiece> pieces, int around, Func<string, string> plain, Func<string, string, string> change)
    {
        var text = new StringBuilder();

        for (var k = 0; k < pieces.Count; k++)
        {
            var piece = pieces[k];
            if (piece.Changed)
            {
                text.Append(change(piece.Before.Trim(), piece.After.Trim()));
                continue;
            }

            var tokens = Tokens(piece.After);
            var words = tokens.Count(IsWord);
            var kept = k == 0 ? (words > around ? "..." : "") + string.Concat(Last(tokens, around))
                : k == pieces.Count - 1 ? string.Concat(First(tokens, around)) + (words > around ? " ..." : "")
                : words <= 2 * around + 1 ? piece.After
                : string.Concat(First(tokens, around)).TrimEnd() + " ... " + string.Concat(Last(tokens, around)).TrimStart();
            text.Append(plain(Regex.Replace(kept, @"\s+", " ")));
        }

        return text.ToString().Trim();
    }

    private static List<string> Tokens(string text) => Token.Matches(text).Select(match => match.Value).ToList();

    private static bool IsWord(string token) => char.IsLetterOrDigit(token[^1]);

    // The tokens up to the nth word, and the signs right after it, as in "know." or "hit,".
    private static IEnumerable<string> First(List<string> tokens, int count)
    {
        var words = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            if (IsWord(tokens[i]) && ++words > count)
                yield break;
            if (words == count && char.IsWhiteSpace(tokens[i][0]))
                yield break;
            yield return tokens[i];
        }
    }

    // The tokens from the nth word before the end.
    private static IEnumerable<string> Last(List<string> tokens, int count)
    {
        var words = 0;
        var start = tokens.Count;
        while (start > 0 && (words < count || !IsWord(tokens[start - 1]) && !char.IsWhiteSpace(tokens[start - 1][0])))
        {
            start--;
            if (IsWord(tokens[start]))
                words++;
        }

        // A space that started the run is kept, so the words do not touch what comes before.
        return tokens.Skip(start > 0 && char.IsWhiteSpace(tokens[start - 1][0]) ? start - 1 : start);
    }

    // Neighbouring pieces of one kind are joined, to be written as one.
    private static void Add(List<TextPiece> pieces, TextPiece piece)
    {
        if (pieces.Count > 0 && pieces[^1].Changed == piece.Changed)
            pieces[^1] = new TextPiece(pieces[^1].Before + piece.Before, pieces[^1].After + piece.After, piece.Changed);
        else
            pieces.Add(piece);
    }

    private static string Or(string words) => words.Length == 0 ? "(nothing)" : words;

    /// <summary>The pairs of positions of the longest list of equal items both lists have in common, in order.</summary>
    public static List<(int, int)> Common<T>(IReadOnlyList<T> a, IReadOnlyList<T> b)
    {
        var comparer = EqualityComparer<T>.Default;
        var length = new int[a.Count + 1, b.Count + 1];
        for (var x = a.Count - 1; x >= 0; x--)
        for (var y = b.Count - 1; y >= 0; y--)
            length[x, y] = comparer.Equals(a[x], b[y]) ? length[x + 1, y + 1] + 1 : Math.Max(length[x + 1, y], length[x, y + 1]);

        var pairs = new List<(int, int)>();
        int i = 0, j = 0;
        while (i < a.Count && j < b.Count)
        {
            if (comparer.Equals(a[i], b[j]))
            {
                pairs.Add((i, j));
                i++;
                j++;
            }
            else if (length[i + 1, j] >= length[i, j + 1])
                i++;
            else
                j++;
        }

        return pairs;
    }
}
