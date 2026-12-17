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

    // Each score has a maximum of its own, 20 for every character until something raises it.
    [Test]
    public void EveryAbilityScoreHasAMaximum([ValueSource(typeof(TestCharacters), nameof(TestCharacters.Abilities))] string ability)
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Set(ability, 21);

        character.Sheet[$"{ability}Maximum"].Should().Be(20);
        character.FailedChecks().Should().Equal($"Base: {ability} is at most 20");
    }

    // A class next to another asks for 13 in each ability the SRD's multiclassing table names for it.
    // Every score is 13 but one of those, which is 12. The second class is the Fighter, which Strength 13 or Dexterity 13 is enough for.
    [TestCase("Barbarian", "Strength")]
    [TestCase("Bard", "Charisma")]
    [TestCase("Cleric", "Wisdom")]
    [TestCase("Druid", "Wisdom")]
    [TestCase("Monk", "Dexterity", "Wisdom")]
    [TestCase("Paladin", "Strength", "Charisma")]
    [TestCase("Ranger", "Dexterity", "Wisdom")]
    [TestCase("Rogue", "Dexterity")]
    [TestCase("Sorcerer", "Charisma")]
    [TestCase("Warlock", "Charisma")]
    [TestCase("Wizard", "Intelligence")]
    public void SecondClassAsksFor13InItsAbilities(string className, params string[] abilities)
    {
        var rules = TestRulebook.Dnd5e();
        var check = $"{className} 1: {className} with another class needs {string.Join(" and ", abilities.Select(ability => $"{ability} 13"))}";

        foreach (var lowered in abilities)
        {
            var character = TestCharacters.Dnd5e(className, 1);
            foreach (var ability in TestCharacters.Abilities)
                character.Set(ability, 13);
            character.Set(lowered, 12);

            character.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

            character.With(rules, "Fighter 1");
            character.FailedChecks().Should().Equal([check], $"{lowered} is 12");

            character.Set(lowered, 13);
            character.FailedChecks().Should().BeEmpty();
        }
    }

    // The Fighter asks for Strength 13 or Dexterity 13: either is enough. The second class is the Wizard, which asks for Intelligence 13.
    [TestCase(12, 12, false)]
    [TestCase(13, 12, true)]
    [TestCase(12, 13, true)]
    public void SecondClassAsksTheFighterForStrengthOrDexterity(int strength, int dexterity, bool passes)
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        foreach (var ability in TestCharacters.Abilities)
            fighter.Set(ability, 13);
        fighter.Set("Strength", strength);
        fighter.Set("Dexterity", dexterity);

        fighter.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        fighter.With(TestRulebook.Dnd5e(), "Wizard 1");
        fighter.FailedChecks().Should().Equal(passes ? [] : ["Fighter 1: Fighter with another class needs Strength 13 or Dexterity 13"]);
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
