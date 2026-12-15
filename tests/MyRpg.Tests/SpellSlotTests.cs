namespace MyRpg.Tests;

/// <summary>The spell slots of a character with more than one class: the multiclassing rules of the SRD.</summary>
public class SpellSlotTests
{
    [Test]
    public void LevelsOfTwoClassesThatCastAddUp()
    {
        var sheet = Character(("Cleric", 2), ("Wizard", 3)).Sheet;

        sheet["CasterClasses"].Should().Be(2);
        sheet["CasterLevel"].Should().Be(5);
        sheet.SpellSlots().Should().Equal([4, 3, 2], "the table at level 5, not the better of the tables at levels 2 and 3");
    }

    [Test]
    public void ClassThatCastsBringsTheTable([Values("Bard", "Cleric", "Druid", "Sorcerer", "Wizard")] string className)
    {
        var sheet = Character((className, 1), ("Fighter", 4)).Sheet;

        sheet["CasterClasses"].Should().Be(1);
        sheet["CasterLevel"].Should().Be(1, "the Fighter casts no spells");
        sheet.SpellSlots().Should().Equal(2);
    }

    [Test]
    public void HalfTheLevelsAreRoundedDownNextToAnotherClassThatCasts(
        [Values("Paladin", "Ranger")] string className)
    {
        var sheet = Character((className, 3), ("Wizard", 1)).Sheet;

        sheet["CasterClasses"].Should().Be(2);
        sheet["CasterLevel"].Should().Be(2, "1 of the Wizard, and half of 3 rounded down");
        sheet.SpellSlots().Should().Equal(3);
    }

    [Test]
    public void HalfTheLevelsAreRoundedUpNextToAClassThatCastsNothing([Values("Paladin", "Ranger")] string className)
    {
        var sheet = Character((className, 3), ("Fighter", 5)).Sheet;

        sheet["CasterClasses"].Should().Be(1);
        sheet["CasterLevel"].Should().Be(2, "half of 3 rounded up, as for a character of that class alone");
        sheet.SpellSlots().Should().Equal(3);
    }

    [Test]
    public void FirstLevelOfAHalfCasterCountsNothing()
    {
        var sheet = Character(("Paladin", 1), ("Wizard", 1)).Sheet;

        sheet["CasterClasses"].Should().Be(1, "a paladin casts from level 2");
        sheet["CasterLevel"].Should().Be(1);
    }

    [Test]
    public void TwoClassesThatCountHalfTheirLevels()
    {
        var sheet = Character(("Paladin", 5), ("Ranger", 3)).Sheet;

        sheet["CasterLevel"].Should().Be(3, "half of 5 and half of 3, each rounded down");
        sheet.SpellSlots().Should().Equal(4, 2);
    }

    [Test]
    public void PactMagicStaysApart()
    {
        var sheet = Character(("Warlock", 5), ("Wizard", 1)).Sheet;

        sheet["CasterLevel"].Should().Be(1, "the Warlock counts nothing for the table");
        sheet.SpellSlots().Should().Equal(2);
        sheet["PactSlots"].Should().Be(2);
        sheet["PactSlotLevel"].Should().Be(3);
    }

    [Test]
    public void WarlockIsNoOtherClassThatCastsForAHalfCaster()
    {
        var sheet = Character(("Paladin", 3), ("Warlock", 2)).Sheet;

        sheet["CasterLevel"].Should().Be(2, "half of 3 rounded up: Pact Magic is not Spellcasting");
    }

    private static Character Character(params (string ClassName, int Levels)[] classes)
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));

        foreach (var (className, levels) in classes)
            character.WithLevels(rules, className, levels);

        return character;
    }
}
