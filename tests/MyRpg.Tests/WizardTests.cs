namespace MyRpg.Tests;

public class WizardTests
{
    // The Wizard table of the SRD: level, proficiency bonus, cantrips known, spell slots of level 1 to 9.
    [TestCase(1, 2, 3, new[] { 2, 0, 0, 0, 0, 0, 0, 0, 0 })]
    [TestCase(2, 2, 3, new[] { 3, 0, 0, 0, 0, 0, 0, 0, 0 })]
    [TestCase(3, 2, 3, new[] { 4, 2, 0, 0, 0, 0, 0, 0, 0 })]
    [TestCase(4, 2, 4, new[] { 4, 3, 0, 0, 0, 0, 0, 0, 0 })]
    [TestCase(5, 3, 4, new[] { 4, 3, 2, 0, 0, 0, 0, 0, 0 })]
    [TestCase(6, 3, 4, new[] { 4, 3, 3, 0, 0, 0, 0, 0, 0 })]
    [TestCase(7, 3, 4, new[] { 4, 3, 3, 1, 0, 0, 0, 0, 0 })]
    [TestCase(8, 3, 4, new[] { 4, 3, 3, 2, 0, 0, 0, 0, 0 })]
    [TestCase(9, 4, 4, new[] { 4, 3, 3, 3, 1, 0, 0, 0, 0 })]
    [TestCase(10, 4, 5, new[] { 4, 3, 3, 3, 2, 0, 0, 0, 0 })]
    [TestCase(11, 4, 5, new[] { 4, 3, 3, 3, 2, 1, 0, 0, 0 })]
    [TestCase(12, 4, 5, new[] { 4, 3, 3, 3, 2, 1, 0, 0, 0 })]
    [TestCase(13, 5, 5, new[] { 4, 3, 3, 3, 2, 1, 1, 0, 0 })]
    [TestCase(14, 5, 5, new[] { 4, 3, 3, 3, 2, 1, 1, 0, 0 })]
    [TestCase(15, 5, 5, new[] { 4, 3, 3, 3, 2, 1, 1, 1, 0 })]
    [TestCase(16, 5, 5, new[] { 4, 3, 3, 3, 2, 1, 1, 1, 0 })]
    [TestCase(17, 6, 5, new[] { 4, 3, 3, 3, 2, 1, 1, 1, 1 })]
    [TestCase(18, 6, 5, new[] { 4, 3, 3, 3, 3, 1, 1, 1, 1 })]
    [TestCase(19, 6, 5, new[] { 4, 3, 3, 3, 3, 2, 1, 1, 1 })]
    [TestCase(20, 6, 5, new[] { 4, 3, 3, 3, 3, 2, 2, 1, 1 })]
    public void Table(int level, int proficiency, int cantrips, int[] spellSlots)
    {
        var sheet = TestCharacters.Dnd5e("Wizard", level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["WizardCantrips"].Should().Be(cantrips);
        Enumerable.Range(1, 9).Select(slot => (int)sheet.ValueOrZero($"SpellSlots{slot}")).Should().Equal(spellSlots);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = TestCharacters.Dnd5e("Wizard", 1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(8, "6 + 2 Constitution");

        var fifthLevel = TestCharacters.Dnd5e("Wizard", 5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(32, "6 + 4 levels * 4 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrows()
    {
        var wizard = TestCharacters.Dnd5e("Wizard", 5);
        wizard.Set("Intelligence", 16);
        wizard.Set("Wisdom", 14);
        wizard.Set("Strength", 16);

        wizard.Sheet["IntelligenceSave"].Should().Be(6, "proficient: 3 + 3");
        wizard.Sheet["WisdomSave"].Should().Be(5, "proficient: 2 + 3");
        wizard.Sheet["StrengthSave"].Should().Be(3, "not proficient");
    }

    [Test]
    public void Skills()
    {
        var rules = TestRulebook.Dnd5e();
        var wizard = TestCharacters.Dnd5e("Wizard", 1);
        wizard.Set("Intelligence", 16);
        var skills = wizard.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(6, "the Wizard picks from six of the eighteen skills");

        wizard.Choose(skills, rules.Layer("Arcana Proficiency"), rules.Layer("Investigation Proficiency"));

        wizard.Sheet["Arcana"].Should().Be(5, "3 Intelligence + 2 proficiency");
    }

    [Test]
    public void Spellcasting()
    {
        var wizard = TestCharacters.Dnd5e("Wizard", 5);
        wizard.Set("Intelligence", 16);

        wizard.Sheet["WizardSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Intelligence");
        wizard.Sheet["WizardSpellAttack"].Should().Be(6, "3 proficiency + 3 Intelligence");
        wizard.Sheet["WizardSpellsPrepared"].Should().Be(8, "3 Intelligence + 5 levels");
        wizard.DescriptionOf("Spellcasting").Should().Contain("holds 14 wizard spells", "6 + 2 for each level after the first")
            .And.Contain("for 2 hours and 50 gp for each level of the spell")
            .And.Contain("You can use an arcane focus for your wizard spells.");
        wizard.FeatureNames().Should().Contain("Ritual Casting");
    }

    [Test]
    public void AtLeastOneSpellIsPrepared()
    {
        var wizard = TestCharacters.Dnd5e("Wizard", 1);
        wizard.Set("Intelligence", 8);

        wizard.Sheet["WizardSpellsPrepared"].Should().Be(1, "-1 Intelligence + 1 level would be 0");
    }

    [Test]
    public void SpellSlotsFollowTheLevelsThatCast()
    {
        var rules = TestRulebook.Dnd5e();
        var wizard = TestCharacters.Dnd5e("Wizard", 3);
        wizard.Set("Intelligence", 13);
        wizard.Set("Strength", 13);
        wizard.Add(rules.Layer("Fighter 1"));
        wizard.Add(rules.Layer("Fighter 2"));

        wizard.Sheet["Level"].Should().Be(5);
        wizard.Sheet["CasterLevel"].Should().Be(3, "the Fighter casts no spells");
        wizard.Sheet["SpellSlots2"].Should().Be(2);
        wizard.Sheet.Defines("SpellSlots3").Should().BeFalse("they come at the fifth level that casts");
        wizard.Sheet.Explain("SpellSlots2").Single().Source.Should().Be("Wizard 1: Spell Slots: Spell Slots 3");
    }

    [Test]
    public void WhoCastsNoSpellsHasNoSpellSlots()
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 5);

        fighter.Sheet.Values.Should().NotContain(["CasterLevel", "SpellSlots1"]);
    }

    // The combined level of the slots Arcane Recovery gets back: half the wizard level, rounded up.
    [TestCase(1, 1)]
    [TestCase(2, 1)]
    [TestCase(5, 3)]
    [TestCase(20, 10)]
    public void ArcaneRecoveryLevels(int level, int recovered)
    {
        var wizard = TestCharacters.Dnd5e("Wizard", level);

        wizard.Sheet["ArcaneRecoveryLevels"].Should().Be(recovered);
        wizard.DescriptionOf("Arcane Recovery").Should().Contain($"up to {recovered},");
    }

    [Test]
    public void SignatureSpellsAreTwo3rdLevelSpellsThatAreNotCounted()
    {
        var rules = TestRulebook.Dnd5e();
        TestCharacters.Dnd5e("Wizard", 19).Choices.Should().NotContain(choice => choice.Name == "Signature Spells");
        var wizard = TestCharacters.Dnd5e("Wizard", 20);
        wizard.Set("Intelligence", 16);
        var signature = wizard.ChoiceNamed("Signature Spells");
        rules.Options(signature).Should().HaveCount(28, "the 3rd-level spells of the wizard list")
            .And.OnlyContain(spell => spell.About["Level"] == "3");

        wizard.Choose(signature, rules.Layer("Fireball"), rules.Layer("Counterspell"));

        wizard.FeatureNames().Should().Contain(["Fireball", "Counterspell"]);
        wizard.PicksAsked(wizard.ChoiceNamed("Spells")).Should().Be(23, "3 Intelligence + 20 levels, without the signature spells");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        TestCharacters.Dnd5e("Wizard", 20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForIntelligence()
    {
        var rules = TestRulebook.Dnd5e();
        var wizard = TestCharacters.Dnd5e("Wizard", 1);
        wizard.Set("Intelligence", 12);
        wizard.Set("Strength", 13);
        wizard.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        wizard.Add(rules.Layer("Fighter 1"));
        wizard.FailedChecks().Should().Equal("Wizard 1: Wizard with another class needs Intelligence 13");
    }

    [Test]
    public void EvocationFeaturesComeWithTheWizardLevels()
    {
        TestCharacters.Dnd5e("Wizard", 2).FeatureNames().Should().NotContain("Sculpt Spells", "no tradition is picked");

        Evoker(2).FeatureNames().Should().Contain(["Evocation Savant", "Sculpt Spells"]).And.NotContain("Potent Cantrip");
        Evoker(6).FeatureNames().Should().Contain("Potent Cantrip").And.NotContain("Empowered Evocation");
        Evoker(10).FeatureNames().Should().Contain("Empowered Evocation").And.NotContain("Overchannel");
        Evoker(14).FeatureNames().Should().Contain("Overchannel");
    }

    [Test]
    public void EvocationSavantHalvesTheCostOfCopying()
    {
        Evoker(2).DescriptionOf("Evocation Savant").Should().Contain("25 gp and 1 hour for each level of the spell");
    }

    [Test]
    public void OverchannelHurtsMoreEachTime()
    {
        Evoker(14).DescriptionOf("Overchannel").Should()
            .Contain("The first time costs nothing.")
            .And.Contain("2d12 for each level of the spell the second time, 3d12 the third")
            .And.Contain("Resistance and immunity do not reduce it.");
    }

    [Test]
    public void EmpoweredEvocationSaysHowMuchItAdds()
    {
        var evoker = Evoker(10);
        evoker.Set("Intelligence", 18);

        evoker.DescriptionOf("Empowered Evocation").Should().Contain("add 4 to");
    }

    private static Character Evoker(int level)
    {
        var wizard = TestCharacters.Dnd5e("Wizard", level);
        wizard.Choose(wizard.ChoiceNamed("Arcane Tradition"), TestRulebook.Dnd5e().Layer("School of Evocation"));
        return wizard;
    }
}
