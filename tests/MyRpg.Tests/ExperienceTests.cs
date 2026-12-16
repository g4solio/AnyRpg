namespace MyRpg.Tests;

/// <summary>The experience points, in experience.yml: what each level needs, from the Character Advancement table.</summary>
public class ExperienceTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    [TestCase(1, 0)]
    [TestCase(2, 300)]
    [TestCase(3, 900)]
    [TestCase(4, 2700)]
    [TestCase(5, 6500)]
    [TestCase(6, 14000)]
    [TestCase(7, 23000)]
    [TestCase(8, 34000)]
    [TestCase(9, 48000)]
    [TestCase(10, 64000)]
    [TestCase(11, 85000)]
    [TestCase(12, 100000)]
    [TestCase(13, 120000)]
    [TestCase(14, 140000)]
    [TestCase(15, 165000)]
    [TestCase(16, 195000)]
    [TestCase(17, 225000)]
    [TestCase(18, 265000)]
    [TestCase(19, 305000)]
    [TestCase(20, 355000)]
    public void EachLevelNeedsItsExperience(int level, int experience)
    {
        Fighter(level).Sheet["XPForLevel"].Should().Be(experience);
    }

    // The levels of two classes count together.
    [Test]
    public void TheLevelOfTheCharacterCounts()
    {
        var character = Fighter(3).WithLevels(_rules, "Wizard", 2);

        character.Sheet["XPForLevel"].Should().Be(6500, "level 5");
    }

    // A table that keeps no experience points asks nothing: the sample fighter of level 4 has none.
    [Test]
    public void ExperienceIsCheckedOnlyWhereTheTablePlaysByIt()
    {
        var fighter = Fighter(4);
        fighter.FailedChecks().Should().BeEmpty();

        fighter.Add(_rules.Layer("Levels by Experience"));
        fighter.FailedChecks().Should().Equal("Levels by Experience: Enough experience points for the level");

        fighter.Set("XP", 2700);
        fighter.FailedChecks().Should().BeEmpty();
    }

    // 20 is the highest level, with the levels of every class counted together.
    [Test]
    public void TwentyLevelsAtMost()
    {
        var character = Fighter(20);
        character.Set("Strength", 13);
        character.Set("Intelligence", 13);
        character.FailedChecks().Should().BeEmpty();

        character.Add(_rules.Layer("Wizard 1"));

        character.Sheet["Level"].Should().Be(21);
        character.FailedChecks().Should().Equal("Base: A character has at most 20 levels");
    }

    private Character Fighter(int level) =>
        new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Fighter").WithLevels(_rules, "Fighter", level);
}
