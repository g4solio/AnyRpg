using System.Globalization;
using MyRpg.Core;
using NCalc;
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

        var formula = Parse();
        if (formula.HasErrors())
            throw new RuleFileException(file, line, $"'{text}' is not a valid formula.");

        // Every branch is looked at, also one the formula never takes.
        var unknown = formula.GetFunctionNames().FirstOrDefault(name => !Functions.Contains(name));
        if (unknown != null)
            throw new RuleFileException(file, line, $"'{text}' calls '{unknown}', which is no function.");
    }

    public double Number(SheetReader sheet) => WorkOut(sheet, Convert.ToDouble);

    public bool IsTrue(SheetReader sheet) => WorkOut(sheet, Convert.ToBoolean);

    /// <summary>What the formula gives, as a text shows it: a number, or a word the formula chose.</summary>
    public string Text(SheetReader sheet) => WorkOut(sheet, (result, culture) => Convert.ToString(result, culture) ?? "");

    public override string ToString() => _text;

    /// <summary>
    /// Refuses the formula if it reads a value outside those given: most likely a typo in a name.
    /// Every branch is looked at, also one the formula never takes.
    /// </summary>
    internal void RefuseReadsOutside(IReadOnlySet<string> values)
    {
        var unknown = Parse().GetParameterNames().FirstOrDefault(name => !values.Contains(name));
        if (unknown != null)
            throw new RuleFileException(_file, _line, $"'{_text}' reads '{unknown}', which no layer defines.");
    }

    // A formula can be read and still fail once it has a sheet:
    // a function given too few numbers, a text where a number belongs.
    // Only the formula library runs in here, so whatever it throws is a mistake in the formula.
    private T WorkOut<T>(SheetReader sheet, Func<object?, IFormatProvider, T> read)
    {
        var expression = Parse();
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
    private Expression Parse() =>
        new(_text, ExpressionOptions.IgnoreCaseAtBuiltInFunctions) { CultureInfo = CultureInfo.InvariantCulture };
}
