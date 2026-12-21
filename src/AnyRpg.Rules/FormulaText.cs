using System.Text.RegularExpressions;
using AnyRpg.Core;

namespace AnyRpg.Rules;

/// <summary>
/// A text from a rule file that can hold formulas in braces, like "Regain 1d10 + {FighterLevel} hit points.".
/// Each formula is worked out on the sheet and written in its place: a number, or a word the formula chose.
/// A brace written twice, "{{" or "}}", is shown once, as string.Format does.
/// </summary>
public class FormulaText
{
    // A brace written twice, or a formula with the braces around it.
    private static readonly Regex Braces = new(@"\{\{|\}\}|\{([^{}]*)\}");

    private readonly string _text;
    private readonly Dictionary<string, Formula> _formulas;

    public FormulaText(string text, string file, long line)
    {
        _text = text;

        if (Braces.Replace(text, "").IndexOfAny(['{', '}']) >= 0)
            throw new RuleFileException(file, line, "'{' and '}' go in pairs around a formula.");

        _formulas = Braces.Matches(text).Where(IsFormula).Select(FormulaIn).Distinct()
            .ToDictionary(formula => formula, formula => new Formula(formula, file, line, inText: true));
    }

    /// <summary>The formulas the text holds.</summary>
    internal IEnumerable<Formula> Formulas => _formulas.Values;

    /// <summary>The text with every formula worked out on the sheet.</summary>
    public string On(SheetReader sheet) =>
        Braces.Replace(_text, braces => IsFormula(braces) ? _formulas[FormulaIn(braces)].Text(sheet) : braces.Value[..1]);

    private static bool IsFormula(Match braces) => braces.Groups[1].Success;

    private static string FormulaIn(Match braces) => braces.Groups[1].Value;
}
