namespace MyRpg.Tests;

/// <summary>The hit dice, in hit-dice.yml: one for each class level, of the size the class gives.</summary>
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

    // Constitution 14: +2. A long rest gives back half the dice, rounded down.
    [Test]
    public void ShortRestAndLongRest()
    {
        var fighter = Character(("Fighter", 5));
        fighter.Set("Constitution", 14);

        fighter.DescriptionOf("Hit Dice").Should().Be(
            "You have 5, one for each level. On a short rest you can spend any you have left: roll each one and add +2, " +
            "and regain that many hit points. A long rest gives back spent ones, up to 2.");
    }

    [Test]
    public void LongRestGivesBackAtLeastOne()
    {
        Character(("Fighter", 1)).DescriptionOf("Hit Dice").Should().EndWith("A long rest gives back spent ones, up to 1.");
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
        new Character(_rules.Layer("Base")).FeatureNames().Should().NotContain("Hit Dice");
    }

    private Character Character(params (string Name, int Levels)[] classes)
    {
        var character = new Character(_rules.Layer("Base")).WithFirstClass(_rules, classes[0].Name);
        foreach (var (name, levels) in classes)
            character.WithLevels(_rules, name, levels);
        return character;
    }
}
