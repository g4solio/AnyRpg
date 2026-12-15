namespace MyRpg.Tests;

/// <summary>What the D&amp;D 5e rules ask of a character.</summary>
public class CheckTests
{
    private static readonly string[] Classes =
    [
        "Barbarian", "Bard", "Cleric", "Druid", "Fighter", "Monk",
        "Paladin", "Ranger", "Rogue", "Sorcerer", "Warlock", "Wizard",
    ];

    [Test]
    public void AbilityScoreGoesUpTo20()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Set("Constitution", 19);

        character.FailedChecks().Should().BeEmpty();

        character.Add(rules.Layer("Dwarf"));

        character.FailedChecks().Should().Equal("Base: Constitution is at most 20");
    }

    [Test]
    public void SecondClassAsksForItsAbilityScores()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Set("Dexterity", 13);
        character.Set("Wisdom", 12);

        character.Add(rules.Layer("Monk 1"));
        character.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        character.Add(rules.Layer("Fighter 1"));
        character.FailedChecks().Should().Equal(
            ["Monk 1: Monk with another class needs Dexterity 13 and Wisdom 13"],
            "Wisdom is 12; the Fighter is fine with Dexterity 13");

        character.Set("Wisdom", 13);
        character.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void NoMoreThanOneFirstClass()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base")).WithFirstClass(rules, "Monk");
        character.Set("Dexterity", 13);
        character.Set("Wisdom", 13);
        character.Add(rules.Layer("Monk 1"));
        character.Add(rules.Layer("Fighter 1"));

        character.FailedChecks().Should().BeEmpty("the choice of the base rules picks one first class");

        character.Add(rules.Layer("Fighter as first class"));

        character.FailedChecks().Should().Equal(
            ["Base: No more than one first class"],
            "a layer added without being picked gets past the choice, not past the check");
    }

    [Test]
    public void EveryLevelRequiresTheOneBefore([ValueSource(nameof(Classes))] string className)
    {
        var rules = TestRulebook.Dnd5e();

        rules.Layer($"{className} 1").Requires.Should().BeEmpty();
        for (var level = 2; level <= 20; level++)
            rules.Layer($"{className} {level}").Requires.Should().Equal($"{className} {level - 1}");
    }

    [Test]
    public void FirstClassRequiresItsFirstLevel([ValueSource(nameof(Classes))] string className)
    {
        var rules = TestRulebook.Dnd5e();

        rules.Layer($"{className} as first class").Requires.Should().Equal($"{className} 1");
    }

    [Test]
    public void LevelSkippedIsListed()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Fighter 1"));
        character.Add(rules.Layer("Fighter 3"));

        character.FailedChecks().Should().Equal("Fighter 3: Requires Fighter 2");
    }
}
