namespace MyRpg.Tests;

public class WarlockTests
{
    // The Warlock table of the SRD: level, proficiency bonus, cantrips known, spells known,
    // spell slots, the spell level of the slots, and invocations known.
    [TestCase(1, 2, 2, 2, 1, 1, 0)]
    [TestCase(2, 2, 2, 3, 2, 1, 2)]
    [TestCase(3, 2, 2, 4, 2, 2, 2)]
    [TestCase(4, 2, 3, 5, 2, 2, 2)]
    [TestCase(5, 3, 3, 6, 2, 3, 3)]
    [TestCase(6, 3, 3, 7, 2, 3, 3)]
    [TestCase(7, 3, 3, 8, 2, 4, 4)]
    [TestCase(8, 3, 3, 9, 2, 4, 4)]
    [TestCase(9, 4, 3, 10, 2, 5, 5)]
    [TestCase(10, 4, 4, 10, 2, 5, 5)]
    [TestCase(11, 4, 4, 11, 3, 5, 5)]
    [TestCase(12, 4, 4, 11, 3, 5, 6)]
    [TestCase(13, 5, 4, 12, 3, 5, 6)]
    [TestCase(14, 5, 4, 12, 3, 5, 6)]
    [TestCase(15, 5, 4, 13, 3, 5, 7)]
    [TestCase(16, 5, 4, 13, 3, 5, 7)]
    [TestCase(17, 6, 4, 14, 4, 5, 7)]
    [TestCase(18, 6, 4, 14, 4, 5, 8)]
    [TestCase(19, 6, 4, 15, 4, 5, 8)]
    [TestCase(20, 6, 4, 15, 4, 5, 8)]
    public void Table(int level, int proficiency, int cantrips, int spellsKnown, int slots, int slotLevel, int invocations)
    {
        var sheet = Warlock(level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["WarlockCantrips"].Should().Be(cantrips);
        sheet["WarlockSpellsKnown"].Should().Be(spellsKnown);
        sheet["PactSlots"].Should().Be(slots);
        sheet["PactSlotLevel"].Should().Be(slotLevel);
        sheet.ValueOrZero("WarlockInvocations").Should().Be(invocations);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Warlock(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(10, "8 + 2 Constitution");

        var fifthLevel = Warlock(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(38, "8 + 4 levels * 5 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(1);
        warlock.Set("Charisma", 16);
        warlock.Set("Wisdom", 12);
        warlock.Set("Dexterity", 14);
        var skills = warlock.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(7, "the Warlock picks from seven of the eighteen skills");

        warlock.Choose(skills, rules.Layer("Deception Proficiency"), rules.Layer("Arcana Proficiency"));

        warlock.Sheet["CharismaSave"].Should().Be(5, "proficient: 3 + 2");
        warlock.Sheet["WisdomSave"].Should().Be(3, "proficient: 1 + 2");
        warlock.Sheet["DexteritySave"].Should().Be(2, "not proficient");
        warlock.Sheet["Deception"].Should().Be(5, "3 Charisma + 2 proficiency");
    }

    [Test]
    public void PactMagic()
    {
        var warlock = Warlock(5);
        warlock.Set("Charisma", 16);

        warlock.Sheet["WarlockSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Charisma");
        warlock.Sheet["WarlockSpellAttack"].Should().Be(6, "3 proficiency + 3 Charisma");
        warlock.DescriptionOf("Pact Magic").Should()
            .Contain("The number of your spell slots is 2. All of them are of spell level 3,");
    }

    [Test]
    public void PactSlotsAreNotThoseOfTheTable()
    {
        Warlock(20).Sheet.Values.Should().NotContain(["CasterLevel", "CasterClasses", "SpellSlots1"]);
    }

    [Test]
    public void PactBoonIsOneOfThree()
    {
        var rules = TestRulebook.Dnd5e();
        Warlock(2).Choices.Should().NotContain(choice => choice.Name == "Pact Boon", "it comes at level 3");
        var warlock = Warlock(3);
        var boon = warlock.ChoiceNamed("Pact Boon");
        rules.Options(boon).Select(option => option.Name)
            .Should().BeEquivalentTo("Pact of the Chain", "Pact of the Blade", "Pact of the Tome");

        warlock.Choose(boon, rules.Layer("Pact of the Tome"));

        warlock.FeatureNames().Should().Contain("Pact of the Tome");
    }

    [Test]
    public void MysticArcanumComesAtLevel11()
    {
        Warlock(10).FeatureNames().Should().NotContain("Mystic Arcanum");
        Warlock(11).FeatureNames().Should().Contain("Mystic Arcanum");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Warlock(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForCharisma()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(1);
        warlock.Set("Charisma", 12);
        warlock.Set("Strength", 13);
        warlock.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        warlock.Add(rules.Layer("Fighter 1"));
        warlock.FailedChecks().Should().Equal("Warlock 1: Warlock with another class needs Charisma 13");
    }

    [Test]
    public void FiendFeaturesComeWithTheWarlockLevels()
    {
        Warlock(1).FeatureNames().Should().NotContain("Dark One's Blessing", "no patron is picked");

        FiendWarlock(1).FeatureNames().Should().Contain("Dark One's Blessing").And.NotContain("Dark One's Own Luck");
        FiendWarlock(6).FeatureNames().Should().Contain("Dark One's Own Luck").And.NotContain("Fiendish Resilience");
        FiendWarlock(10).FeatureNames().Should().Contain("Fiendish Resilience").And.NotContain("Hurl Through Hell");
        FiendWarlock(14).FeatureNames().Should().Contain("Hurl Through Hell");
    }

    [Test]
    public void DarkOnesBlessingFollowsCharismaAndTheWarlockLevel()
    {
        var warlock = FiendWarlock(5);
        warlock.Set("Charisma", 16);
        warlock.DescriptionOf("Dark One's Blessing").Should().Contain("you gain 8 temporary hit points", "3 Charisma + 5 levels");

        var weak = FiendWarlock(1);
        weak.Set("Charisma", 6);
        weak.DescriptionOf("Dark One's Blessing").Should().Contain("you gain 1 temporary hit points", "at least 1");
    }

    private static Character Warlock(int level)
    {
        var rules = TestRulebook.Dnd5e();
        return new Character(rules.Layer("Base")).WithFirstClass(rules, "Warlock").WithLevels(rules, "Warlock", level);
    }

    private static Character FiendWarlock(int level)
    {
        var warlock = Warlock(level);
        warlock.Choose(warlock.ChoiceNamed("Otherworldly Patron"), TestRulebook.Dnd5e().Layer("The Fiend"));
        return warlock;
    }
}
