using MyRpg.Core;

namespace MyRpg.Rules;

/// <summary>The words a rule file uses, in one place. What each one means is in docs/rule-files.md.</summary>
internal static class Keywords
{
    public const string Name = "name";
    public const string Groups = "groups";
    public const string AddsTo = "adds_to";
    public const string Stacks = "stacks";
    public const string Requires = "requires";
    public const string Brings = "brings";
    public const string About = "about";
    public const string Sheet = "sheet";
    public const string Features = "features";
    public const string Text = "text";
    public const string Checks = "checks";
    public const string Choose = "choose";
    public const string Pick = "pick";
    public const string From = "from";
    public const string With = "with";
    public const string Levels = "levels";
    public const string Counts = "counts";
    public const string Follows = "follows";
    public const string Condition = "if";

    public static readonly IReadOnlyDictionary<string, Operation> Operations = new Dictionary<string, Operation>
    {
        ["add"] = Operation.Add,
        ["at_least"] = Operation.AtLeast,
        ["at_most"] = Operation.AtMost,
    };

    public static string Of(Operation operation) =>
        Operations.Single(keyword => keyword.Value == operation).Key;
}
