using System.Globalization;
using AnyRpg.Core;
using NCalc;
using NCalc.Exceptions;
using NCalc.Handlers;
using NCalc.Helpers;

namespace AnyRpg.Rules;

/// <summary>
/// A formula from a rule file, like "10 + DexterityMod" or "Level >= 2".
/// It gives a number, a yes or a no, or what a text says in its place.
/// Names are values of the sheet, and has(Name) asks whether the sheet has one;
/// floor, ceiling, min, max and the like are available, and in a description signed.
/// The word unlimited is an endless amount, larger than any number: the one way a formula gives one.
/// It keeps the file and the line it is written at, to name them when something is wrong with it.
/// </summary>
public class Formula
{
    // A number with its sign written, as a text: signed(3) is "+3", signed(-1) is "-1", signed(0) is "+0".
    private const string Signed = "signed";

    // Whether the sheet has a value: has(FlySpeed) is true when some layer gives FlySpeed.
    private const string Has = "has";

    // floor, ceiling, min, max and the like, signed and has, in whatever case they are written.
    private static readonly HashSet<string> Functions =
        new(BuiltInFunctionHelper.GetBuiltInFunctionNames().Append(Signed).Append(Has), StringComparer.OrdinalIgnoreCase);

    private readonly string _text;
    private readonly string _file;
    private readonly long _line;

    /// <param name="inText">Whether the formula is written in a description, the one place signed is allowed.</param>
    public Formula(string text, string file, long line, bool inText = false)
    {
        _text = text;
        _file = file;
        _line = line;

        var formula = Parse(text);
        if (formula.HasErrors())
            throw new RuleFileException(file, line, $"'{text}' is not a valid formula.");

        // Every branch is looked at, also one the formula never takes.
        var calls = formula.LogicalExpression!.Accept(new FunctionCalls()).ToList();
        var names = calls.Select(call => call.Identifier.Name).ToList();

        var unknown = names.FirstOrDefault(name => !Functions.Contains(name));
        if (unknown != null)
            throw new RuleFileException(file, line, $"'{text}' calls '{unknown}', which is no function.");

        var signed = names.FirstOrDefault(name => name.Equals(Signed, StringComparison.OrdinalIgnoreCase));
        if (signed != null && !inText)
            throw new RuleFileException(file, line, $"'{text}' calls '{signed}', which writes a text: it goes only in a description.");

        // has looks for a name on the sheet and never works it out, so it takes one name: has(Speed + 1) is a mistake.
        var has = calls.FirstOrDefault(call => IsHas(call) && call.Parameters is not [Identifier]);
        if (has != null)
            throw new RuleFileException(file, line,
                $"'{text}' calls '{has.Identifier.Name}', which takes the name of one value and nothing else.");

        // Last, since only a function that exists has a count to check. The library does not know has, checked above.
        foreach (var call in calls.Where(call => !IsHas(call)))
            RefuseWrongCount(call);
    }

    public double Number(SheetReader sheet) => WorkOut(sheet, Convert.ToDouble);

    public bool IsTrue(SheetReader sheet) => WorkOut(sheet, Convert.ToBoolean);

    /// <summary>
    /// What the formula gives, as a text shows it: a number, or a word the formula chose.
    /// -0 is written 0, and an endless amount unlimited.
    /// </summary>
    public string Text(SheetReader sheet) =>
        WorkOut(sheet, (result, culture) => result switch
        {
            double number when number == 0 => "0",
            double.PositiveInfinity => Keywords.Unlimited,
            double.NegativeInfinity => $"-{Keywords.Unlimited}",
            _ => Convert.ToString(result, culture) ?? "",
        });

    public override string ToString() => _text;

    /// <summary>
    /// The values the formula names, each once, whichever branch names it: also one the formula never takes.
    /// What it reads of a sheet can be fewer: it reads one branch of an if(), and stops at the side of an "or" that holds.
    /// </summary>
    public IReadOnlyCollection<string> Names =>
        [.. Parse(_text).GetParameterNames().Where(name => name != Keywords.Unlimited).Distinct()];

    /// <summary>
    /// Refuses the formula if it reads a value outside those given: most likely a typo in a name.
    /// Every branch is looked at, also one the formula never takes.
    /// </summary>
    internal void RefuseReadsOutside(IReadOnlySet<string> values)
    {
        var unknown = Parse(_text).GetParameterNames()
            .FirstOrDefault(name => name != Keywords.Unlimited && !values.Contains(name));
        if (unknown != null)
            throw new RuleFileException(_file, _line, $"'{_text}' reads '{unknown}', which no layer defines.");
    }

    /// <summary>Refuses the formula if it reads the value its line changes. Every branch is looked at.</summary>
    internal void RefuseReads(string value)
    {
        if (Parse(_text).GetParameterNames().Contains(value))
            throw new RuleFileException(_file, _line, $"'{_text}' reads '{value}', the value its line changes.");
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

    // A formula can be read and still fail once it has a sheet: a text, or a yes or no, where a number belongs.
    // Only the formula library runs in here, so whatever it throws is a mistake in the formula.
    // An endless amount comes only from unlimited, or from a value that is unlimited: 100 / Level at level 0 is a mistake,
    // and so is signed(100 / Level).
    private T WorkOut<T>(SheetReader sheet, Func<object?, IFormatProvider, T> read)
    {
        var expression = Parse(_text);
        var endless = false;
        var infinite = false;
        expression.EvaluateParameter += (name, args) =>
        {
            var number = name == Keywords.Unlimited ? double.PositiveInfinity : sheet[name];
            endless |= double.IsInfinity(number);
            args.Result = number;
        };
        // This runs after signed has written its number, and signed writes an endless one unlimited.
        expression.EvaluateFunction += (_, call) =>
            infinite |= call.Result is string written && written.EndsWith(Keywords.Unlimited);
        // has asks the sheet about the name it is given, and never reads a value that is not there.
        expression.EvaluateFunction += (name, call) =>
        {
            if (name.Equals(Has, StringComparison.OrdinalIgnoreCase))
                call.Result = sheet.Has(((Identifier)call.Parameters[0]).Name);
        };

        try
        {
            var result = expression.Evaluate();
            infinite |= result is double amount && double.IsInfinity(amount);

            if (infinite && !endless)
                throw new RuleFileException(_file, _line,
                    $"'{_text}' gives an infinite amount: an endless one is written {Keywords.Unlimited}.");

            return read(result, CultureInfo.InvariantCulture);
        }
        // When the library refuses a yes or no where a number belongs, it names the kinds of .NET it was given:
        // "True + 1: Boolean, Int64". For a text, its words name the text, so they stay.
        // ponytail: it refuses a list where a number belongs the same way, so (1, 2) + 1 gets these words too.
        // Tell the two apart by the library's words if a rulebook ever writes a list.
        catch (InvalidOperationException problem)
        {
            throw new RuleFileException(_file, _line,
                $"'{_text}' cannot be worked out: a yes or no stands where a number belongs.", problem);
        }
        catch (Exception problem) when (problem is not RuleFileException)
        {
            throw new RuleFileException(_file, _line, $"'{_text}' cannot be worked out: {problem.Message}", problem);
        }
    }

    // Invariant culture, so a rule file means the same on every machine.
    // Whole numbers as long integers, so 50000 * 50000 does not wrap around past two billion.
    private static Expression Parse(string text)
    {
        var expression = new Expression(text, ExpressionOptions.IgnoreCaseAtBuiltInFunctions | ExpressionOptions.LongAsDefault)
        {
            CultureInfo = CultureInfo.InvariantCulture,
        };
        expression.EvaluateFunction += WriteSigned;

        return expression;
    }

    private static bool IsHas(Function call) => call.Identifier.Name.Equals(Has, StringComparison.OrdinalIgnoreCase);

    // Only a number below 0 takes a minus: -0 is written +0. An endless amount is written +unlimited, as the sheet writes it.
    private static void WriteSigned(string name, FunctionEventArgs call)
    {
        if (!name.Equals(Signed, StringComparison.OrdinalIgnoreCase))
            return;

        if (call.Parameters.Count != 1)
            throw new NCalcEvaluationException($"{Signed}() takes exactly 1 argument");

        var number = Convert.ToDouble(call.Parameters.Evaluate(0), CultureInfo.InvariantCulture);
        var size = double.IsInfinity(number) ? Keywords.Unlimited : Math.Abs(number).ToString(CultureInfo.InvariantCulture);
        call.Result = (number < 0 ? "-" : "+") + size;
    }
}
