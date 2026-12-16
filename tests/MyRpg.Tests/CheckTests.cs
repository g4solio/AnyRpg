namespace MyRpg.Tests;

/// <summary>What the D&amp;D 5e rules ask of a character.</summary>
public class CheckTests
{
    private static readonly string[] Abilities = ["Strength", "Dexterity", "Constitution", "Intelligence", "Wisdom", "Charisma"];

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

    // Each score has a maximum of its own, 20 for every character until something raises it.
    [Test]
    public void EveryAbilityScoreHasAMaximum([ValueSource(nameof(Abilities))] string ability)
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Set(ability, 21);

        character.Sheet[$"{ability}Maximum"].Should().Be(20);
        character.FailedChecks().Should().Equal($"Base: {ability} is at most 20");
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
    public void NoMoreThanOneRace()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Dwarf"));
        character.Choose(character.ChoiceNamed("Subrace"), rules.Layer("Hill Dwarf"));

        character.FailedChecks().Should().BeEmpty("a subrace is part of its race");

        character.Add(rules.Layer("Elf"));

        character.FailedChecks().Should().Equal("Base: No more than one race");
    }

    [Test]
    public void EveryRaceCountsOnce()
    {
        var rules = TestRulebook.Dnd5e();
        // Each file of the races folder starts with its race. The rest of the file is its subrace, or what it picks from.
        var files = Directory.GetFiles(Path.Combine(TestContext.CurrentContext.TestDirectory, "rules", "dnd5e", "races"))
            .Select(file => File.ReadLines(file).Where(line => line.StartsWith("name: ")).Select(line => line["name: ".Length..]).ToList())
            .ToList();
        files.Select(layers => layers[0]).Should().Contain(
            ["Dwarf", "Elf", "Halfling", "Human", "Dragonborn", "Gnome", "Half-Elf", "Half-Orc", "Tiefling"]);

        foreach (var layers in files)
        {
            var character = new Character(rules.Layer("Base"));
            foreach (var layer in layers)
                character.Add(rules.Layer(layer));

            character.Sheet["Races"].Should().Be(1, $"{layers[0]} and the rest of its file are one race");
        }
    }

    [Test]
    public void NoMoreThanOneBackground()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Acolyte"));

        character.FailedChecks().Should().BeEmpty();

        // The SRD has one background. Another one counts like it: this one is made up.
        character.Add(new Layer("Sage", [new ConstantRule("Backgrounds", 1)]));

        character.FailedChecks().Should().Equal("Base: No more than one background");
    }

    [Test]
    public void NoRaceAndNoBackgroundAreFine()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));

        character.FailedChecks().Should().BeEmpty();
        character.OpenChoices.Select(choice => choice.Name).Should().Equal(["First Class"], "neither is asked for");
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
