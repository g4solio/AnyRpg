namespace AnyRpg.Tests;

public static class TestRulebook
{
    // Read once for every test: a rulebook does not change once it is read, and the D&D one has many files.
    private static readonly Lazy<Rulebook> Dnd5eRules = new(() =>
        Rulebook.Load(Path.Combine(TestContext.CurrentContext.TestDirectory, "rules", "dnd5e")));

    /// <summary>The made-up rules of the tests folder.</summary>
    public static Rulebook Load() =>
        Rulebook.Load(Path.Combine(TestContext.CurrentContext.TestDirectory, "Rulebook"));

    /// <summary>The real D&amp;D 5e rules of the repository.</summary>
    public static Rulebook Dnd5e() => Dnd5eRules.Value;

    /// <summary>The courier game of the repository: a second game, with nothing of D&amp;D in it.</summary>
    public static Rulebook Couriers() => Rulebook.Load(CouriersFolder);

    /// <summary>Where the rule files of the courier game are.</summary>
    public static string CouriersFolder =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "rules", "couriers");

    /// <summary>The layers of these names, to pick several at once.</summary>
    public static Layer[] Layers(this Rulebook rules, params string[] names) => names.Select(rules.Layer).ToArray();

    /// <summary>The names of the layers a choice offers, in the order it offers them.</summary>
    public static IEnumerable<string> Offered(this Rulebook rules, Choice choice) => rules.Options(choice).Select(option => option.Name);

    /// <summary>The names of the layers one way of a choice offers, in the order it offers them.</summary>
    public static IEnumerable<string> Offered(this Rulebook rules, Way way) => rules.Options(way).Select(option => option.Name);
}
