using System.Globalization;
using MyRpg.Core;
using NCalc;
using NCalc.Exceptions;
using NCalc.Helpers;

namespace MyRpg.Rules;

/// <summary>
/// A formula from a rule file, like "10 + DexterityMod" or "Level >= 2".
/// It gives a number, a yes or a no, or what a text says in its place.
/// Names are values of the sheet; floor, ceiling, min, max and the like are available.
/// It keeps the file and the line it is written at, to name them when something is wrong with it.
/// </summary>
public class Formula
{
    // floor, ceiling, min, max and the like, in whatever case they are written.
    private static readonly HashSet<string> Functions =
        new(BuiltInFunctionHelper.GetBuiltInFunctionNames(), StringComparer.OrdinalIgnoreCase);

    private readonly string _text;
    private readonly string _file;
    private readonly long _line;

    public Formula(string text, string file, long line)
    {
        _text = text;
        _file = file;
        _line = line;

        var formula = Parse(text);
        if (formula.HasErrors())
            throw new RuleFileException(file, line, $"'{text}' is not a valid formula.");

        // Every branch is looked at, also one the formula never takes.
        var unknown = formula.GetFunctionNames().FirstOrDefault(name => !Functions.Contains(name));
        if (unknown != null)
            throw new RuleFileException(file, line, $"'{text}' calls '{unknown}', which is no function.");

        foreach (var call in formula.LogicalExpression!.Accept(new FunctionCalls()))
            RefuseWrongCount(call);
    }

    public double Number(SheetReader sheet) => WorkOut(sheet, Convert.ToDouble);

    public bool IsTrue(SheetReader sheet) => WorkOut(sheet, Convert.ToBoolean);

    /// <summary>What the formula gives, as a text shows it: a number, or a word the formula chose.</summary>
    public string Text(SheetReader sheet) => WorkOut(sheet, (result, culture) => Convert.ToString(result, culture) ?? "");

    public override string ToString() => _text;

    /// <summary>
    /// A formula that is true when this one and the other both are, written where this one is.
    /// The other is worked out only once this one is true.
    /// </summary>
    public Formula And(Formula other) => new($"({_text}) and ({other._text})", _file, _line);

    /// <summary>
    /// Refuses the formula if it reads a value outside those given: most likely a typo in a name.
    /// Every branch is looked at, also one the formula never takes.
    /// </summary>
    internal void RefuseReadsOutside(IReadOnlySet<string> values)
    {
        var unknown = Parse(_text).GetParameterNames().FirstOrDefault(name => !values.Contains(name));
        if (unknown != null)
            throw new RuleFileException(_file, _line, $"'{_text}' reads '{unknown}', which no layer defines.");
    }

    // Only the formula library knows how many numbers a function takes, so it is asked:
    // it works the call out with 1 in every place, where nothing but the count can be wrong.
    private void RefuseWrongCount(Function call)
    {
        var ones = string.Join(", ", Enumerable.Repeat(1, call.Parameters.Count));

        try
        {
            Parse($"{call.Identifier.Name}({ones})").Evaluate();
        }
        catch (NCalcEvaluationException refusal)
        {
            throw new RuleFileException(_file, _line, $"'{_text}' cannot be worked out: {refusal.Message}", refusal);
        }
    }

    // A formula can be read and still fail once it has a sheet: a text where a number belongs.
    // Only the formula library runs in here, so whatever it throws is a mistake in the formula.
    private T WorkOut<T>(SheetReader sheet, Func<object?, IFormatProvider, T> read)
    {
        var expression = Parse(_text);
        expression.EvaluateParameter += (name, args) => args.Result = sheet[name];

        try
        {
            return read(expression.Evaluate(), CultureInfo.InvariantCulture);
        }
        catch (Exception problem)
        {
            throw new RuleFileException(_file, _line, $"'{_text}' cannot be worked out: {problem.Message}", problem);
        }
    }

    // Invariant culture, so a rule file means the same on every machine.
    private static Expression Parse(string text) =>
        new(text, ExpressionOptions.IgnoreCaseAtBuiltInFunctions) { CultureInfo = CultureInfo.InvariantCulture };
}
