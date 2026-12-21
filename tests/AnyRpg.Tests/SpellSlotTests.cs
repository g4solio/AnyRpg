namespace AnyRpg.Tests;

/// <summary>The spell slots of a character with more than one class: the multiclassing rules of the SRD.</summary>
public class SpellSlotTests
{
    [Test]
    public void LevelsOfTwoClassesThatCastAddUp()
    {
        var sheet = TestCharacters.Dnd5e(("Cleric", 2), ("Wizard", 3)).Sheet;

        sheet["CasterClasses"].Should().Be(2);
        sheet["CasterLevel"].Should().Be(5);
        sheet.SpellSlots().Should().Equal([4, 3, 2], "the table at level 5, not the better of the tables at levels 2 and 3");
    }

    [Test]
    public void ClassThatCastsBringsTheTable([Values("Bard", "Cleric", "Druid", "Sorcerer", "Wizard")] string className)
    {
        var sheet = TestCharacters.Dnd5e((className, 1), ("Fighter", 4)).Sheet;

        sheet["CasterClasses"].Should().Be(1);
        sheet["CasterLevel"].Should().Be(1, "the Fighter casts no spells");
        sheet.SpellSlots().Should().Equal(2);
    }

    [Test]
    public void HalfTheLevelsAreRoundedDownNextToAnotherClassThatCasts(
        [Values("Paladin", "Ranger")] string className)
    {
        var sheet = TestCharacters.Dnd5e((className, 5), ("Wizard", 1)).Sheet;

        sheet["CasterClasses"].Should().Be(2);
        sheet["CasterLevel"].Should().Be(3, "1 of the Wizard, and half of 5 rounded down");
        sheet.SpellSlots().Should().Equal(4, 2);
    }

    [Test]
    public void HalfTheLevelsAreRoundedUpNextToAClassThatCastsNothing([Values("Paladin", "Ranger")] string className)
    {
        var sheet = TestCharacters.Dnd5e((className, 3), ("Fighter", 5)).Sheet;

        sheet["CasterClasses"].Should().Be(1);
        sheet["CasterLevel"].Should().Be(2, "half of 3 rounded up, as for a character of that class alone");
        sheet.SpellSlots().Should().Equal(3);
    }

    [Test]
    public void FirstLevelOfAHalfCasterCastsNothing()
    {
        var sheet = TestCharacters.Dnd5e(("Paladin", 1), ("Wizard", 1)).Sheet;

        sheet["CasterClasses"].Should().Be(1, "a paladin casts from level 2");
        sheet["CasterLevel"].Should().Be(1);
    }

    // The SRD adds half the paladin and ranger levels, rounded down. This rulebook adds the levels of the two classes,
    // then halves them: halved class by class, 5 and 3 would give 3, and 3 and 3 would give 2.
    [TestCase(5, 3, 4, new[] { 4, 3 })]
    [TestCase(3, 3, 3, new[] { 4, 2 })]
    [TestCase(2, 2, 2, new[] { 3 })]
    public void TwoClassesThatCountHalfTheirLevels(int paladinLevels, int rangerLevels, int casterLevel, int[] spellSlots)
    {
        var sheet = TestCharacters.Dnd5e(("Paladin", paladinLevels), ("Ranger", rangerLevels)).Sheet;

        sheet["CasterClasses"].Should().Be(2);
        sheet["HalfCasterLevels"].Should().Be(paladinLevels + rangerLevels);
        sheet["CasterLevel"].Should().Be(casterLevel, "half of the levels of the two classes together, rounded down");
        sheet.SpellSlots().Should().Equal(spellSlots);
    }

    // At level 1 the other class casts nothing yet, so the one that casts rounds its half up, as alone.
    [TestCase(4, 1, 2)]
    [TestCase(1, 2, 1)]
    public void OtherClassAtLevel1CastsNothingYet(int paladinLevels, int rangerLevels, int casterLevel)
    {
        var sheet = TestCharacters.Dnd5e(("Paladin", paladinLevels), ("Ranger", rangerLevels)).Sheet;

        sheet["CasterClasses"].Should().Be(1);
        sheet["CasterLevel"].Should().Be(casterLevel, "half of the levels of the class that casts, rounded up");
    }

    // Next to a wizard the paladin and ranger levels count together too, those of a class at level 1 among them.
    [TestCase(1, 3, 3)]
    [TestCase(3, 3, 4)]
    [TestCase(4, 1, 3)]
    public void PaladinAndRangerNextToAWizard(int paladinLevels, int rangerLevels, int casterLevel)
    {
        var sheet = TestCharacters.Dnd5e(("Paladin", paladinLevels), ("Ranger", rangerLevels), ("Wizard", 1)).Sheet;

        sheet["CasterLevel"].Should().Be(casterLevel, "1 of the Wizard, and half of the paladin and ranger levels together, rounded down");
    }

    [Test]
    public void PactMagicStaysApart()
    {
        var sheet = TestCharacters.Dnd5e(("Warlock", 5), ("Wizard", 1)).Sheet;

        sheet["CasterLevel"].Should().Be(1, "the Warlock counts nothing for the table");
        sheet.SpellSlots().Should().Equal(2);
        sheet["PactSlots"].Should().Be(2);
        sheet["PactSlotLevel"].Should().Be(3);
    }

    [Test]
    public void WarlockIsNoOtherClassThatCastsForAHalfCaster()
    {
        var sheet = TestCharacters.Dnd5e(("Paladin", 3), ("Warlock", 2)).Sheet;

        sheet["CasterLevel"].Should().Be(2, "half of 3 rounded up: Pact Magic is not Spellcasting");
    }
}
