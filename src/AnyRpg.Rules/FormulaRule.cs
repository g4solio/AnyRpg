using AnyRpg.Core;

namespace AnyRpg.Rules;

/// <summary>One line of a rule file: apply a formula to a value, if a condition holds.</summary>
public record FormulaRule(string Value, Operation Operation, Formula Amount, Formula? Condition = null) : IRule
{
    /// <summary>
    /// What the line waits for before its condition is asked, like the value a level follows reaching that level.
    /// The file writes it nowhere on the line, so the line is shown without it.
    /// </summary>
    public Func<SheetReader, bool>? Reached { get; init; }

    /// <summary>The cap of an add, as the line writes it after <c>up_to</c>: see <see cref="Change.UpTo"/>.</summary>
    public Formula? UpTo { get; init; }

    /// <summary>How the value is rounded, as the line writes it after <c>round</c>: see <see cref="Change.Round"/>.</summary>
    public Rounding? Round { get; init; }

    /// <summary>The file and the line the name of the value is written at.</summary>
    public Place? At { get; init; }

    /// <summary>
    /// The values the line names: in its formula, after <c>up_to</c> and after <c>if</c>. See <see cref="Formula.Names"/>.
    /// Those a <see cref="Step"/> of the line did not read are of a branch the line did not take.
    /// </summary>
    public IReadOnlyCollection<string> Names =>
        [.. new[] { Amount, UpTo, Condition }.OfType<Formula>().SelectMany(formula => formula.Names).Distinct()];

    public IEnumerable<Change> Apply(SheetReader sheet)
    {
        if (Reached != null && !Reached(sheet))
            return [];

        if (Condition != null && !Condition.IsTrue(sheet))
            return [];

        return [new Change(Value, Operation, Amount.Number(sheet)) { UpTo = UpTo?.Number(sheet), Round = Round }];
    }

    public override string ToString()
    {
        var rule = $"{Value}: {Keywords.Of(Operation)} {Amount}";

        if (UpTo != null)
            rule += $" {Keywords.UpTo} {UpTo}";

        if (Round is { } round)
            rule += $" {Keywords.Round} {Keywords.Of(round)}";

        return Condition == null ? rule : $"{rule} {Keywords.Condition} {Condition}";
    }
}
