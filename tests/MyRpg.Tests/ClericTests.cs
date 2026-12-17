namespace MyRpg.Tests;

public class ClericTests
{
    // The Cleric table of the SRD: level, proficiency bonus, cantrips known, uses of Channel Divinity,
    // and the challenge rating up to which Destroy Undead destroys.
    [TestCase(1, 2, 3, 0, 0)]
    [TestCase(2, 2, 3, 1, 0)]
    [TestCase(3, 2, 3, 1, 0)]
    [TestCase(4, 2, 4, 1, 0)]
    [TestCase(5, 3, 4, 1, 0.5)]
    [TestCase(6, 3, 4, 2, 0.5)]
    [TestCase(7, 3, 4, 2, 0.5)]
    [TestCase(8, 3, 4, 2, 1)]
    [TestCase(9, 4, 4, 2, 1)]
    [TestCase(10, 4, 5, 2, 1)]
    [TestCase(11, 4, 5, 2, 2)]
    [TestCase(12, 4, 5, 2, 2)]
    [TestCase(13, 5, 5, 2, 2)]
    [TestCase(14, 5, 5, 2, 3)]
    [TestCase(15, 5, 5, 2, 3)]
    [TestCase(16, 5, 5, 2, 3)]
    [TestCase(17, 6, 5, 2, 4)]
    [TestCase(18, 6, 5, 3, 4)]
    [TestCase(19, 6, 5, 3, 4)]
    [TestCase(20, 6, 5, 3, 4)]
    public void Table(int level, int proficiency, int cantrips, int channelDivinity, double destroyUndead)
    {
        var sheet = TestCharacters.Dnd5e("Cleric", level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["ClericCantrips"].Should().Be(cantrips);
        sheet.ValueOrZero("ChannelDivinityUses").Should().Be(channelDivinity);
        sheet.ValueOrZero("DestroyUndeadCR").Should().Be(destroyUndead);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = TestCharacters.Dnd5e("Cleric", 1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(10, "8 + 2 Constitution");

        var fifthLevel = TestCharacters.Dnd5e("Cleric", 5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(38, "8 + 4 levels * 5 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var cleric = TestCharacters.Dnd5e("Cleric", 1);
        cleric.Set("Wisdom", 16);
        cleric.Set("Strength", 14);
        var skills = cleric.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(5, "the Cleric picks from five of the eighteen skills");

        cleric.Choose(skills, rules.Layer("Medicine Proficiency"), rules.Layer("Religion Proficiency"));

        cleric.Sheet["WisdomSave"].Should().Be(5, "proficient: 3 + 2");
        cleric.Sheet["StrengthSave"].Should().Be(2, "not proficient");
        cleric.Sheet["Medicine"].Should().Be(5, "3 Wisdom + 2 proficiency");
    }

    [Test]
    public void Spellcasting()
    {
        var cleric = TestCharacters.Dnd5e("Cleric", 5);
        cleric.Set("Wisdom", 16);

        cleric.Sheet["ClericSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Wisdom");
        cleric.Sheet["ClericSpellAttack"].Should().Be(6, "3 proficiency + 3 Wisdom");
        cleric.Sheet["ClericSpellsPrepared"].Should().Be(8, "3 Wisdom + 5 levels");
        cleric.Sheet["CasterLevel"].Should().Be(5, "every level of a cleric casts");
        cleric.Sheet.SpellSlots().Should().Equal(4, 3, 2);
    }

    // The spells of the rulebook say in their school that they are rituals, as the Spellcasting text reads it.
    [Test]
    public void SpellcastingSaysRitualsAndTheFocus()
    {
        var spellcasting = TestCharacters.Dnd5e("Cleric", 1).DescriptionOf("Spellcasting");

        spellcasting.Should().Contain("A prepared spell marked ritual can also be cast as a ritual.");
        spellcasting.Should().Contain("A holy symbol can be your spellcasting focus.");
        TestRulebook.Dnd5e().Layer("Detect Magic").About["School"].Should().Be("Divination (ritual)");
    }

    // Channel Divinity is one layer, which the Paladin brings too: its text is written once for both classes.
    [Test]
    public void ChannelDivinitySaysItsUses()
    {
        TestCharacters.Dnd5e("Cleric", 1).FeatureNames().Should().NotContain("Channel Divinity", "it comes at level 2");
        TestCharacters.Dnd5e("Cleric", 2).Sheet.Features.Single(feature => feature.Name == "Channel Divinity").Source.Should().Be("Channel Divinity");
        TestCharacters.Dnd5e("Cleric", 2).DescriptionOf("Channel Divinity").Should().EndWith("The number of uses between short or long rests is 1.");
        TestCharacters.Dnd5e("Cleric", 18).DescriptionOf("Channel Divinity").Should().EndWith("The number of uses between short or long rests is 3.");
    }

    [Test]
    public void TurnedUndeadKeepsAwayAndTakesNoReactions()
    {
        var cleric = TestCharacters.Dnd5e("Cleric", 2);
        cleric.Set("Wisdom", 16);

        cleric.DescriptionOf("Turn Undead").Should().Contain("against DC 13.")
            .And.Contain("never comes within 30 feet of you of its own will, and takes no reactions")
            .And.Contain("only Dash or try to get free of what holds it, or Dodge if it has nowhere to move.");
    }

    [Test]
    public void DestroyUndeadSaysTheChallengeRating()
    {
        TestCharacters.Dnd5e("Cleric", 5).DescriptionOf("Destroy Undead").Should().EndWith("its challenge rating is 1/2 or lower.");
        TestCharacters.Dnd5e("Cleric", 11).DescriptionOf("Destroy Undead").Should().EndWith("its challenge rating is 2 or lower.");
    }

    [Test]
    public void DivineInterventionNeedsNoRollAtLevel20()
    {
        TestCharacters.Dnd5e("Cleric", 10).DescriptionOf("Divine Intervention").Should().Contain("if you roll 10 or lower");
        TestCharacters.Dnd5e("Cleric", 20).DescriptionOf("Divine Intervention").Should().Contain("without a roll");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        TestCharacters.Dnd5e("Cleric", 20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForWisdom()
    {
        var rules = TestRulebook.Dnd5e();
        var cleric = TestCharacters.Dnd5e("Cleric", 1);
        cleric.Set("Wisdom", 12);
        cleric.Set("Strength", 13);
        cleric.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        cleric.Add(rules.Layer("Fighter 1"));
        cleric.FailedChecks().Should().Equal("Cleric 1: Cleric with another class needs Wisdom 13");
    }

    // A cleric taken later gives the armor of the multiclassing table, and none of the weapons of the first class.
    [Test]
    public void SecondClassGivesItsArmor()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base")).WithFirstClass(rules, "Druid")
            .WithLevels(rules, "Druid", 1).WithLevels(rules, "Cleric", 1);

        character.Sheet.Features.Where(feature => feature.Name == "Proficiencies")
            .Select(feature => $"{feature.Source}: {feature.Description}")
            .Should().Equal(
                "Druid 1: Light and medium armor, and shields, none of them made of metal.",
                "Cleric 1: Light and medium armor, and shields.");
        character.FeatureNames().Should().Contain("Weapons and Herbalism Kit").And.NotContain("Simple Weapons");
        character.Sheet["SimpleWeaponProficiency"].Should().Be(0, "only a cleric as first class has the simple weapons");
    }

    [Test]
    public void LifeDomainFeaturesComeWithTheClericLevels()
    {
        TestCharacters.Dnd5e("Cleric", 1).FeatureNames().Should().NotContain("Disciple of Life", "no domain is picked");

        LifeCleric(1).FeatureNames().Should().Contain(["Domain Spells", "Bonus Proficiency", "Disciple of Life"]).And.NotContain("Preserve Life");
        LifeCleric(2).FeatureNames().Should().Contain("Preserve Life").And.NotContain("Blessed Healer");
        LifeCleric(6).FeatureNames().Should().Contain("Blessed Healer").And.NotContain("Divine Strike");
        LifeCleric(8).FeatureNames().Should().Contain("Divine Strike").And.NotContain("Supreme Healing");
        LifeCleric(17).FeatureNames().Should().Contain("Supreme Healing");
    }

    // The domain spells themselves, and when each comes, are tested with the spells of their level.
    [Test]
    public void DomainSpellsAreAlwaysPrepared()
    {
        var cleric = LifeCleric(1);
        cleric.Set("Wisdom", 16);

        cleric.DescriptionOf("Domain Spells").Should().Contain("At cleric levels 1, 3, 5, 7 and 9 your domain gives you two spells.")
            .And.Contain("They are always prepared, and do not count against the spells you prepare.");
        cleric.FeatureNames().Should().Contain(["Bless", "Cure Wounds"]);
        cleric.PicksAsked(cleric.ChoiceNamed("Spells")).Should().Be(4, "3 Wisdom and 1 level, without the two of the domain");
    }

    [Test]
    public void LifeDomainNumbersFollowTheClericLevel()
    {
        LifeCleric(1).Sheet.Defines("PreserveLifeHealing").Should().BeFalse("Preserve Life comes at level 2");
        LifeCleric(2).Sheet["PreserveLifeHealing"].Should().Be(10, "five times the cleric level");
        LifeCleric(2).DescriptionOf("Preserve Life").Should().Contain("restore 10 hit points")
            .And.Contain("half its hit point maximum");
        LifeCleric(20).Sheet["PreserveLifeHealing"].Should().Be(100);
        LifeCleric(8).DescriptionOf("Divine Strike").Should().Contain("deals 1d8 more");
        LifeCleric(14).DescriptionOf("Divine Strike").Should().Contain("deals 2d8 more");
    }

    private static Character LifeCleric(int level)
    {
        var cleric = TestCharacters.Dnd5e("Cleric", level);
        cleric.Choose(cleric.ChoiceNamed("Divine Domain"), TestRulebook.Dnd5e().Layer("Life Domain"));
        return cleric;
    }
}
