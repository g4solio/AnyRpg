using System.Text.RegularExpressions;
using MyRpg.Core;

namespace MyRpg.Rules;

/// <summary>
/// A text from a rule file that can hold formulas in braces, like "Regain 1d10 + {FighterLevel} hit points.".
/// Each formula is worked out on the sheet and written in its place: a number, or a word the formula chose.
/// </summary>
public class FormulaText
{
    // A formula with the braces around it.
    private static readonly Regex InBraces = new(@"\{([^{}]*)\}");

    private readonly string _text;
    private readonly Dictionary<string, Formula> _formulas;

    public FormulaText(string text, string file, long line)
    {
        _text = text;

        // ponytail: a brace always opens or closes a formula, so a text cannot show one.
        // Give a brace a way to be written as it is once a text needs it.
        if (InBraces.Replace(text, "").IndexOfAny(['{', '}']) >= 0)
            throw new RuleFileException(file, line, "'{' and '}' go in pairs around a formula.");

        _formulas = InBraces.Matches(text).Select(FormulaIn).Distinct()
            .ToDictionary(formula => formula, formula => new Formula(formula, file, line));
    }

    /// <summary>The formulas the text holds.</summary>
    internal IEnumerable<Formula> Formulas => _formulas.Values;

    /// <summary>The text with every formula worked out on the sheet.</summary>
    public string On(SheetReader sheet) =>
        InBraces.Replace(_text, braces => _formulas[FormulaIn(braces)].Text(sheet));

    private static string FormulaIn(Match braces) => braces.Groups[1].Value;
}
