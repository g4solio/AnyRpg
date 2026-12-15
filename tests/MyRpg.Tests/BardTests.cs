namespace MyRpg.Tests;

public class BardTests
{
    // The Bard table of the SRD: level, proficiency bonus, cantrips known, spells known,
    // and the sides of the dice of Bardic Inspiration and Song of Rest.
    [TestCase(1, 2, 2, 4, 6, 0)]
    [TestCase(2, 2, 2, 5, 6, 6)]
    [TestCase(3, 2, 2, 6, 6, 6)]
    [TestCase(4, 2, 3, 7, 6, 6)]
    [TestCase(5, 3, 3, 8, 8, 6)]
    [TestCase(6, 3, 3, 9, 8, 6)]
    [TestCase(7, 3, 3, 10, 8, 6)]
    [TestCase(8, 3, 3, 11, 8, 6)]
    [TestCase(9, 4, 3, 12, 8, 8)]
    [TestCase(10, 4, 4, 14, 10, 8)]
    [TestCase(11, 4, 4, 15, 10, 8)]
    [TestCase(12, 4, 4, 15, 10, 8)]
    [TestCase(13, 5, 4, 16, 10, 10)]
    [TestCase(14, 5, 4, 18, 10, 10)]
    [TestCase(15, 5, 4, 19, 12, 10)]
    [TestCase(16, 5, 4, 19, 12, 10)]
    [TestCase(17, 6, 4, 20, 12, 12)]
    [TestCase(18, 6, 4, 22, 12, 12)]
    [TestCase(19, 6, 4, 22, 12, 12)]
    [TestCase(20, 6, 4, 22, 12, 12)]
    public void Table(int level, int proficiency, int cantrips, int spellsKnown, int inspirationDie, int songOfRestDie)
    {
        var sheet = Bard(level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["BardCantrips"].Should().Be(cantrips);
        sheet["BardSpellsKnown"].Should().Be(spellsKnown);
        sheet["BardicInspirationDie"].Should().Be(inspirationDie);
        sheet.ValueOrZero("SongOfRestDie").Should().Be(songOfRestDie);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Bard(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(10, "8 + 2 Constitution");

        var fifthLevel = Bard(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(38, "8 + 4 levels * 5 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(1);
        bard.Set("Charisma", 16);
        bard.Set("Dexterity", 14);
        bard.Set("Wisdom", 12);
        var skills = bard.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(18, "the Bard picks from all the skills");

        bard.Choose(skills,
            rules.Layer("Performance Proficiency"), rules.Layer("Persuasion Proficiency"), rules.Layer("Stealth Proficiency"));

        bard.Sheet["CharismaSave"].Should().Be(5, "proficient: 3 + 2");
        bard.Sheet["DexteritySave"].Should().Be(4, "proficient: 2 + 2");
        bard.Sheet["WisdomSave"].Should().Be(1, "not proficient");
        bard.Sheet["Performance"].Should().Be(5, "3 Charisma + 2 proficiency");
    }

    [Test]
    public void Spellcasting()
    {
        var bard = Bard(5);
        bard.Set("Charisma", 16);

        bard.Sheet["BardSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Charisma");
        bard.Sheet["BardSpellAttack"].Should().Be(6, "3 proficiency + 3 Charisma");
        bard.Sheet["CasterLevel"].Should().Be(5, "every level of a bard casts");
        bard.Sheet.SpellSlots().Should().Equal(4, 3, 2);
    }

    [Test]
    public void BardicInspirationFollowsCharisma()
    {
        var bard = Bard(1);
        bard.Set("Charisma", 16);
        bard.Sheet["BardicInspirationUses"].Should().Be(3);

        bard.Set("Charisma", 8);
        bard.Sheet["BardicInspirationUses"].Should().Be(1, "at least one, whatever the Charisma");
    }

    [Test]
    public void BardicInspirationComesBackAfterAShortRestFromLevel5()
    {
        Bard(4).DescriptionOf("Bardic Inspiration").Should().Contain("a d6 to").And.Contain("between long rests is");
        Bard(5).DescriptionOf("Bardic Inspiration").Should().Contain("a d8 to").And.Contain("between short or long rests is");
    }

    [Test]
    public void JackOfAllTradesAddsHalfTheProficiencyBonusWithoutProficiency()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(2);
        bard.Set("Dexterity", 14);
        bard.Choose(bard.ChoiceNamed("Skills"),
            rules.Layer("Acrobatics Proficiency"), rules.Layer("Persuasion Proficiency"), rules.Layer("Arcana Proficiency"));

        bard.Sheet["Stealth"].Should().Be(3, "2 Dexterity + half of 2");
        bard.Sheet["Acrobatics"].Should().Be(4, "2 Dexterity + 2 proficiency, and no half on top");
        bard.Sheet["Initiative"].Should().Be(3, "it is a Dexterity check");

        var ninthLevel = Bard(9);
        ninthLevel.Set("Dexterity", 14);
        ninthLevel.Sheet["Stealth"].Should().Be(4, "2 Dexterity + half of 4");
    }

    // Without Remarkable Athlete: half of each proficiency bonus from 2 to 6, rounded down.
    [TestCase(2, 1)]
    [TestCase(5, 1)]
    [TestCase(9, 2)]
    [TestCase(13, 2)]
    [TestCase(17, 3)]
    public void JackOfAllTradesAtEveryProficiencyBonus(int level, int half)
    {
        var bard = Bard(level);
        bard.Set("Strength", 14);
        bard.Set("Dexterity", 14);

        bard.Sheet["Initiative"].Should().Be(2 + half);
        bard.Sheet["Athletics"].Should().Be(2 + half);
        bard.Sheet["Acrobatics"].Should().Be(2 + half);
        bard.Sheet["SleightOfHand"].Should().Be(2 + half);
        bard.Sheet["Stealth"].Should().Be(2 + half);
    }

    [Test]
    public void JackOfAllTradesStartsAtLevel2()
    {
        var bard = Bard(1);
        bard.Set("Dexterity", 14);

        bard.Sheet["Stealth"].Should().Be(2);
    }

    [Test]
    public void ExpertiseAtLevels3And10()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(10);
        bard.Set("Charisma", 16);
        bard.Choices.Where(choice => choice.Name == "Expertise").Select(choice => choice.Source)
            .Should().Equal("Bard 3", "Bard 10");
        bard.Choose(bard.ChoiceNamed("Skills"),
            rules.Layer("Performance Proficiency"), rules.Layer("Persuasion Proficiency"), rules.Layer("Stealth Proficiency"));

        bard.Choose(bard.Choices.First(choice => choice.Source == "Bard 3" && choice.Name == "Expertise"),
            rules.Layer("Performance Expertise"), rules.Layer("Persuasion Expertise"));

        bard.Sheet["Performance"].Should().Be(11, "3 Charisma + 2 * 4 proficiency");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Bard(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForCharisma()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(1);
        bard.Set("Charisma", 12);
        bard.Set("Strength", 13);
        bard.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        bard.Add(rules.Layer("Fighter 1"));
        bard.FailedChecks().Should().Equal("Bard 1: Bard with another class needs Charisma 13");
    }

    [Test]
    public void CollegeOfLoreFeaturesComeWithTheBardLevels()
    {
        Bard(3).FeatureNames().Should().NotContain("Cutting Words", "no college is picked");

        LoreBard(3).FeatureNames().Should().Contain(["Bonus Proficiencies", "Cutting Words"])
            .And.NotContain("Additional Magical Secrets");
        LoreBard(6).FeatureNames().Should().Contain("Additional Magical Secrets").And.NotContain("Peerless Skill");
        LoreBard(14).FeatureNames().Should().Contain("Peerless Skill");
    }

    [Test]
    public void CollegeOfLoreGivesThreeMoreSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = LoreBard(3);
        bard.Set("Intelligence", 14);
        var bonus = bard.ChoiceNamed("Bonus Proficiencies");
        rules.Options(bonus).Should().HaveCount(18);

        bard.Choose(bonus,
            rules.Layer("Arcana Proficiency"), rules.Layer("History Proficiency"), rules.Layer("Nature Proficiency"));

        bard.Sheet["Arcana"].Should().Be(4, "2 Intelligence + 2 proficiency");
    }

    [Test]
    public void CuttingWordsUsesTheDieOfBardicInspiration()
    {
        LoreBard(3).DescriptionOf("Cutting Words").Should().Contain("subtract a d6 from");
        LoreBard(10).DescriptionOf("Cutting Words").Should().Contain("subtract a d10 from");
    }

    private static Character Bard(int level)
    {
        var rules = TestRulebook.Dnd5e();
        return new Character(rules.Layer("Base")).WithFirstClass(rules, "Bard").WithLevels(rules, "Bard", level);
    }

    private static Character LoreBard(int level)
    {
        var bard = Bard(level);
        bard.Choose(bard.ChoiceNamed("Bard College"), TestRulebook.Dnd5e().Layer("College of Lore"));
        return bard;
    }
}
