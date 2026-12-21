using AnyRpg.Core;

namespace AnyRpg.Rules;

/// <summary>The words a rule file uses, in one place. What each one means is in docs/rule-files.md.</summary>
internal static class Keywords
{
    public const string Name = "name";
    public const string Groups = "groups";
    public const string AddsTo = "adds_to";
    public const string Stacks = "stacks";
    public const string Requires = "requires";
    public const string OneOf = "one_of";
    public const string Brings = "brings";
    public const string About = "about";
    public const string Sheet = "sheet";
    public const string Features = "features";
    public const string Text = "text";
    public const string Once = "once";
    public const string Checks = "checks";
    public const string Choose = "choose";
    public const string Pick = "pick";
    public const string From = "from";
    public const string With = "with";
    public const string Levels = "levels";
    public const string Counts = "counts";
    public const string Follows = "follows";
    public const string Condition = "if";
    public const string Add = "add";
    public const string UpTo = "up_to";
    public const string AtLeast = "at_least";
    public const string AtMost = "at_most";
    public const string Times = "times";
    public const string Round = "round";

    // The word a formula says an endless amount with, as no number can.
    public const string Unlimited = "unlimited";

    public static readonly IReadOnlyDictionary<string, Operation> Operations = new Dictionary<string, Operation>
    {
        [Add] = Operation.Add,
        [AtLeast] = Operation.AtLeast,
        [AtMost] = Operation.AtMost,
        [Times] = Operation.Times,
    };

    // What a line of sheet can hold in { } or in its long form, in the order a message lists it: an option after its operation.
    public static readonly string[] Line = [Add, UpTo, AtLeast, AtMost, Times, Round, Condition];

    // How round says it.
    public static readonly IReadOnlyDictionary<string, Rounding> Roundings = new Dictionary<string, Rounding>
    {
        ["up"] = Rounding.Up,
        ["down"] = Rounding.Down,
    };

    public static string Of(Operation operation) =>
        Operations.Single(keyword => keyword.Value == operation).Key;

    public static string Of(Rounding rounding) =>
        Roundings.Single(keyword => keyword.Value == rounding).Key;
}
