namespace AnyRpg.Tests;

public class SorcererTests
{
    // The Sorcerer table of the SRD: level, proficiency bonus, cantrips known, spells known and sorcery points.
    [TestCase(1, 2, 4, 2, 0)]
    [TestCase(2, 2, 4, 3, 2)]
    [TestCase(3, 2, 4, 4, 3)]
    [TestCase(4, 2, 5, 5, 4)]
    [TestCase(5, 3, 5, 6, 5)]
    [TestCase(6, 3, 5, 7, 6)]
    [TestCase(7, 3, 5, 8, 7)]
    [TestCase(8, 3, 5, 9, 8)]
    [TestCase(9, 4, 5, 10, 9)]
    [TestCase(10, 4, 6, 11, 10)]
    [TestCase(11, 4, 6, 12, 11)]
    [TestCase(12, 4, 6, 12, 12)]
    [TestCase(13, 5, 6, 13, 13)]
    [TestCase(14, 5, 6, 13, 14)]
    [TestCase(15, 5, 6, 14, 15)]
    [TestCase(16, 5, 6, 14, 16)]
    [TestCase(17, 6, 6, 15, 17)]
    [TestCase(18, 6, 6, 15, 18)]
    [TestCase(19, 6, 6, 15, 19)]
    [TestCase(20, 6, 6, 15, 20)]
    public void Table(int level, int proficiency, int cantrips, int spellsKnown, int sorceryPoints)
    {
        var sorcerer = Sorcerer(level);
        var sheet = sorcerer.Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["SorcererCantrips"].Should().Be(cantrips);
        sheet["SorcererSpellsKnown"].Should().Be(spellsKnown);
        sheet.ValueOrZero("SorceryPoints").Should().Be(sorceryPoints);
        sorcerer.SpellsAsked().Should().Be(spellsKnown);
    }

    // Each level that gives spells known asks for them with a choice of its own: two at level 1, then one.
    // A swap, when the sorcerer gains a level, is answering the choice of one level again.
    [Test]
    public void EachLevelAsksForTheSpellsItGives()
    {
        var sorcerer = Sorcerer(20);

        sorcerer.Choices.Where(choice => choice.Name == "Spells").Select(choice => $"{choice.Source}: {sorcerer.PicksAsked(choice)}")
            .Should().Equal("Sorcerer 1: 2", "Sorcerer 2: 1", "Sorcerer 3: 1", "Sorcerer 4: 1", "Sorcerer 5: 1", "Sorcerer 6: 1",
                "Sorcerer 7: 1", "Sorcerer 8: 1", "Sorcerer 9: 1", "Sorcerer 10: 1", "Sorcerer 11: 1", "Sorcerer 13: 1",
                "Sorcerer 15: 1", "Sorcerer 17: 1");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Sorcerer(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(8, "6 + 2 Constitution");

        var fifthLevel = Sorcerer(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(32, "6 + 4 levels * 4 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var sorcerer = Sorcerer(1);
        sorcerer.Set("Charisma", 16);
        sorcerer.Set("Constitution", 14);
        sorcerer.Set("Wisdom", 12);
        var skills = sorcerer.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(6, "the Sorcerer picks from six of the eighteen skills");

        sorcerer.Choose(skills, rules.Layer("Arcana Proficiency"), rules.Layer("Deception Proficiency"));

        sorcerer.Sheet["CharismaSave"].Should().Be(5, "proficient: 3 + 2");
        sorcerer.Sheet["ConstitutionSave"].Should().Be(4, "proficient: 2 + 2");
        sorcerer.Sheet["WisdomSave"].Should().Be(1, "not proficient");
        sorcerer.Sheet["Deception"].Should().Be(5, "3 Charisma + 2 proficiency");
    }

    [Test]
    public void Spellcasting()
    {
        var sorcerer = Sorcerer(5);
        sorcerer.Set("Charisma", 16);

        sorcerer.Sheet["SorcererSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Charisma");
        sorcerer.Sheet["SorcererSpellAttack"].Should().Be(6, "3 proficiency + 3 Charisma");
        sorcerer.Sheet["CasterLevel"].Should().Be(5, "every level of a sorcerer casts");
        sorcerer.Sheet.SpellSlots().Should().Equal(4, 3, 2);
        sorcerer.DescriptionOf("Spellcasting").Should().Contain("can use an arcane focus")
            .And.Contain("another of the sorcerer list, of a level the Sorcerer table gives you slots for");
    }

    [Test]
    public void MetamagicOffersEightOptionsAndTakesFourInAll()
    {
        var rules = TestRulebook.Dnd5e();
        var sorcerer = Sorcerer(20);
        var metamagic = sorcerer.Choices.Where(choice => choice.Name == "Metamagic").ToList();

        metamagic.Select(choice => choice.Source).Should().Equal("Sorcerer 3", "Sorcerer 10", "Sorcerer 17");
        rules.Options(metamagic[0]).Should().HaveCount(8);

        sorcerer.Choose(metamagic[0], rules.Layer("Quickened Spell"), rules.Layer("Twinned Spell"));
        sorcerer.Choose(metamagic[1], rules.Layer("Subtle Spell"));
        sorcerer.Choose(metamagic[2], rules.Layer("Careful Spell"));

        sorcerer.FeatureNames().Should().Contain(["Quickened Spell", "Twinned Spell", "Subtle Spell", "Careful Spell"]);
    }

    [Test]
    public void CarefulSpellFollowsCharisma()
    {
        var rules = TestRulebook.Dnd5e();
        var sorcerer = Sorcerer(3);
        sorcerer.Set("Charisma", 18);
        sorcerer.Choose(sorcerer.ChoiceNamed("Metamagic"), rules.Layer("Careful Spell"), rules.Layer("Distant Spell"));

        sorcerer.DescriptionOf("Careful Spell").Should().Contain("pick up to 4 of them");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Sorcerer(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    // The table of multiclassing gives the Sorcerer nothing: no saving throw, no skill, no weapon.
    [Test]
    public void AsALaterClassTheSorcererGivesNoProficiency()
    {
        var character = TestCharacters.Dnd5e(("Rogue", 1), ("Sorcerer", 1));

        character.Sheet["ConstitutionSaveProficiency"].Should().Be(0);
        character.Sheet["CharismaSaveProficiency"].Should().Be(0);
        character.Choices.Where(choice => choice.Name == "Skills").Select(choice => choice.Source)
            .Should().Equal("Rogue as first class");
        character.Sheet.Features.Where(feature => feature.Name == "Proficiencies").Select(feature => feature.Source)
            .Should().Equal("Rogue 1");
        character.Sheet.Features.Where(feature => feature.Name == "Weapons").Select(feature => feature.Source)
            .Should().Equal("Rogue as first class");
    }

    // As the Fighter does: a sorcerer taken later is proficient with nothing, so Sorcerer 1 lists no proficiencies,
    // and the first class names what it adds.
    [TestCase("Sorcerer")]
    [TestCase("Wizard")]
    public void AsTheFirstClassTheWeaponsHaveTheirOwnName(string className)
    {
        var caster = TestCharacters.Dnd5e(className, 1);

        caster.FeatureNames().Should().NotContain("Proficiencies");
        caster.DescriptionOf("Weapons").Should().Be("You are proficient with daggers, darts, slings, quarterstaffs and light crossbows.");
    }

    [Test]
    public void DraconicBloodlineFeaturesComeWithTheSorcererLevels()
    {
        Sorcerer(1).FeatureNames().Should().NotContain("Draconic Resilience", "no origin is picked");

        DraconicSorcerer(1).FeatureNames().Should().Contain(["Dragon Ancestor", "Draconic Resilience"])
            .And.NotContain("Elemental Affinity");
        DraconicSorcerer(6).FeatureNames().Should().Contain("Elemental Affinity").And.NotContain("Dragon Wings");
        DraconicSorcerer(14).FeatureNames().Should().Contain("Dragon Wings").And.NotContain("Draconic Presence");
        DraconicSorcerer(18).FeatureNames().Should().Contain("Draconic Presence");
    }

    [Test]
    public void DraconicResilienceAddsAHitPointForEachSorcererLevel()
    {
        var sorcerer = DraconicSorcerer(5);
        sorcerer.Set("Constitution", 14);

        sorcerer.Sheet["HP"].Should().Be(37, "32 of a sorcerer of level 5 with 14 Constitution, and 5 more");
    }

    [Test]
    public void DraconicResilienceIsAnArmorClassWithoutArmor()
    {
        var rules = TestRulebook.Dnd5e();
        var sorcerer = DraconicSorcerer(1);
        sorcerer.Set("Dexterity", 14);

        sorcerer.Sheet["AC"].Should().Be(15, "13 + 2 Dexterity");

        sorcerer.Add(rules.Layer("Leather Armor"));
        sorcerer.Sheet["AC"].Should().Be(13, "the armor counts in its place: 11 + 2 Dexterity");
    }

    [Test]
    public void DragonAncestorIsOneOfTen()
    {
        var rules = TestRulebook.Dnd5e();
        var sorcerer = DraconicSorcerer(6);
        sorcerer.Set("Charisma", 16);
        var ancestor = sorcerer.ChoiceNamed("Dragon Ancestor");
        rules.Options(ancestor).Should().HaveCount(10);

        sorcerer.Choose(ancestor, rules.Layer("Red Dragon Ancestor"));

        sorcerer.DescriptionOf("Red Dragon Ancestor").Should().Contain("fire");
        sorcerer.DescriptionOf("Elemental Affinity").Should().Contain("you can add 3 to one damage roll");
    }

    [Test]
    public void DragonAncestorGivesDraconic()
    {
        DraconicSorcerer(1).DescriptionOf("Draconic").Should().Be("You speak, read and write Draconic.");
    }

    [Test]
    public void DragonWingsFlyAsFastAsTheSorcererWalks()
    {
        var sorcerer = DraconicSorcerer(14);
        sorcerer.Add(TestRulebook.Dnd5e().Layer("Human"));

        sorcerer.DescriptionOf("Dragon Wings").Should().Contain("a flying speed equal to your speed, 30 feet,");
    }

    // The SRD asks for a Wisdom saving throw against the aura, and names no DC. The owner's ruling: the spell save DC.
    [Test]
    public void DraconicPresenceUsesTheSpellSaveDC()
    {
        var sorcerer = DraconicSorcerer(18);
        sorcerer.Set("Charisma", 18);

        sorcerer.DescriptionOf("Draconic Presence").Should().Contain("makes a DC 18 Wisdom saving throw, or is charmed",
            "8 + 6 proficiency + 4 Charisma");
    }

    private static Character DraconicSorcerer(int level)
    {
        var sorcerer = Sorcerer(level);
        sorcerer.Choose(sorcerer.ChoiceNamed("Sorcerous Origin"), TestRulebook.Dnd5e().Layer("Draconic Bloodline"));
        return sorcerer;
    }

    private static Character Sorcerer(int level) => TestCharacters.Dnd5e("Sorcerer", level);
}
