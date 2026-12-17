namespace MyRpg.Tests;

/// <summary>
/// The hit dice, in hit-dice.yml: one for each class level, of the size the class gives, and what a long rest gives back.
/// Also the table rule for hit points rolled on them.
/// </summary>
public class HitDiceTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    [TestCase("Barbarian", "3d12, one for each barbarian level.")]
    [TestCase("Bard", "3d8, one for each bard level.")]
    [TestCase("Cleric", "3d8, one for each cleric level.")]
    [TestCase("Druid", "3d8, one for each druid level.")]
    [TestCase("Fighter", "3d10, one for each fighter level.")]
    [TestCase("Monk", "3d8, one for each monk level.")]
    [TestCase("Paladin", "3d10, one for each paladin level.")]
    [TestCase("Ranger", "3d10, one for each ranger level.")]
    [TestCase("Rogue", "3d8, one for each rogue level.")]
    [TestCase("Sorcerer", "3d6, one for each sorcerer level.")]
    [TestCase("Warlock", "3d8, one for each warlock level.")]
    [TestCase("Wizard", "3d6, one for each wizard level.")]
    public void EachClassHasDiceOfItsOwnSize(string className, string dice)
    {
        var character = new Character(_rules.Layer("Base")).WithFirstClass(_rules, className).WithLevels(_rules, className, 3);

        character.DescriptionOf($"{className} Hit Dice").Should().Be(dice);
        character.FailedChecks().Should().BeEmpty();
    }

    // Constitution 14: +2. A long rest gives back half the dice, rounded down, and all 44 hit points:
    // 10 for the first level and 6 for each of the four after it, with the 2 of Constitution for each of the five.
    // Light activity takes no more than 2 of its 8 hours.
    [Test]
    public void ShortRestAndLongRest()
    {
        var fighter = Character(("Fighter", 5));
        fighter.Set("Constitution", 14);

        fighter.DescriptionOf("Hit Dice").Should().Be(
            "You have 5, one for each level. On a short rest you can spend any you have left: roll each one and add +2, " +
            "and regain that many hit points. A long rest gives back spent ones, up to 2.");
        fighter.DescriptionOf("Long Rest").Should().Be(
            "A long rest is at least 8 hours of sleep, with light activity like reading, talking, eating or standing watch " +
            "for no more than 2 of them. An hour of walking, fighting, casting spells or the like during it means starting again. " +
            "Only one in 24 hours counts, and only if you begin it with at least 1 hit point. " +
            "At its end your hit points are back to 44, and you regain spent hit dice up to 2. " +
            "With food and drink, your exhaustion level drops by 1.");
    }

    [Test]
    public void LongRestGivesBackAtLeastOne()
    {
        var fighter = Character(("Fighter", 1));

        fighter.DescriptionOf("Hit Dice").Should().EndWith("A long rest gives back spent ones, up to 1.");
        fighter.DescriptionOf("Long Rest").Should().Contain("you regain spent hit dice up to 1.");
    }

    // A character of two classes has the dice of both, each counted by the levels of its class.
    [Test]
    public void TwoClassesHaveTheDiceOfBoth()
    {
        var character = Character(("Fighter", 3), ("Wizard", 2));

        character.DescriptionOf("Fighter Hit Dice").Should().StartWith("3d10");
        character.DescriptionOf("Wizard Hit Dice").Should().StartWith("2d6");
        character.DescriptionOf("Hit Dice").Should().StartWith("You have 5,");
    }

    [Test]
    public void CharacterWithoutALevelHasNoHitDice()
    {
        new Character(_rules.Layer("Base")).FeatureNames().Should().NotContain(["Hit Dice", "Long Rest"]);
    }

    // A table that rolls hit points: the first level gives the whole die, and each level after it what its die rolled.
    // With Constitution 10, which adds nothing, two levels that both rolled the highest give three whole dice,
    // and one point more is more than the two dice can roll.
    [TestCase("Barbarian", 12)]
    [TestCase("Bard", 8)]
    [TestCase("Cleric", 8)]
    [TestCase("Druid", 8)]
    [TestCase("Fighter", 10)]
    [TestCase("Monk", 8)]
    [TestCase("Paladin", 10)]
    [TestCase("Ranger", 10)]
    [TestCase("Rogue", 8)]
    [TestCase("Sorcerer", 6)]
    [TestCase("Warlock", 8)]
    [TestCase("Wizard", 6)]
    public void RolledHitPointsTakeThePlaceOfTheFixedValues(string className, int die)
    {
        var character = Character((className, 3)).With(_rules, "Rolled Hit Points");
        character.Set("Constitution", 10);

        character.Set("HitPointRolls", 2 * die);
        character.Sheet["HP"].Should().Be(3 * die);
        character.FailedChecks().Should().BeEmpty();

        character.Set("HitPointRolls", 2 * die + 1);
        character.FailedChecks().Should().Equal("Rolled Hit Points: No more than the dice can roll");

        character.Set("HitPointRolls", 2);
        character.Sheet["HP"].Should().Be(die + 2, "two rolls of 1");
        character.FailedChecks().Should().BeEmpty();
    }

    // Constitution 14: +2. The fixed values would give 10 + 4 * 6 + 5 * 2 = 44.
    [Test]
    public void RolledHitPointsOfOneClass()
    {
        var fighter = Character(("Fighter", 5)).With(_rules, "Rolled Hit Points");
        fighter.Set("Constitution", 14);

        fighter.Set("HitPointRolls", 3 + 7 + 10 + 1);
        fighter.Sheet["HP"].Should().Be(41, "10 at first level + 21 rolled + 5 levels * 2 Constitution");
        fighter.FailedChecks().Should().BeEmpty();

        fighter.Set("HitPointRolls", 3);
        fighter.FailedChecks().Should().Equal("Rolled Hit Points: At least 1 for each level after the first");

        fighter.Set("HitPointRolls", 41);
        fighter.FailedChecks().Should().Equal("Rolled Hit Points: No more than the dice can roll");

        fighter.Set("HitPointRolls", 40);
        fighter.FailedChecks().Should().BeEmpty("four d10 roll 40 at most");
    }

    // A fighter first: the whole d10 at first level, then three wizard levels rolled on a d6. Constitution 14: +2.
    [Test]
    public void RolledHitPointsOfTwoClasses()
    {
        var character = Character(("Fighter", 1), ("Wizard", 3)).With(_rules, "Rolled Hit Points");
        character.Set("Constitution", 14);
        // What the two classes ask of a character who has both.
        character.Set("Strength", 13);
        character.Set("Intelligence", 13);
        character.Set("HitPointRolls", 3 + 5 + 2);

        character.Sheet["FixedHitPoints"].Should().Be(12, "the three wizard levels at 4 each");
        character.Sheet["HighestRolls"].Should().Be(18, "three d6");
        character.Sheet["HP"].Should().Be(28, "10 at first level + 10 rolled + 4 levels * 2 Constitution");
        character.FailedChecks().Should().BeEmpty();

        character.Set("HitPointRolls", 2);
        character.FailedChecks().Should().Equal("Rolled Hit Points: At least 1 for each level after the first");

        character.Set("HitPointRolls", 19);
        character.FailedChecks().Should().Equal("Rolled Hit Points: No more than the dice can roll");
    }

    private Character Character(params (string Name, int Levels)[] classes)
    {
        var character = new Character(_rules.Layer("Base")).WithFirstClass(_rules, classes[0].Name);
        foreach (var (name, levels) in classes)
            character.WithLevels(_rules, name, levels);
        return character;
    }
}
