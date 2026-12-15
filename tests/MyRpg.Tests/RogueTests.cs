namespace MyRpg.Tests;

public class RogueTests
{
    // The Rogue table of the SRD: level, proficiency bonus, d6 of Sneak Attack.
    [TestCase(1, 2, 1)]
    [TestCase(2, 2, 1)]
    [TestCase(3, 2, 2)]
    [TestCase(4, 2, 2)]
    [TestCase(5, 3, 3)]
    [TestCase(6, 3, 3)]
    [TestCase(7, 3, 4)]
    [TestCase(8, 3, 4)]
    [TestCase(9, 4, 5)]
    [TestCase(10, 4, 5)]
    [TestCase(11, 4, 6)]
    [TestCase(12, 4, 6)]
    [TestCase(13, 5, 7)]
    [TestCase(14, 5, 7)]
    [TestCase(15, 5, 8)]
    [TestCase(16, 5, 8)]
    [TestCase(17, 6, 9)]
    [TestCase(18, 6, 9)]
    [TestCase(19, 6, 10)]
    [TestCase(20, 6, 10)]
    public void Table(int level, int proficiency, int sneakAttackDice)
    {
        var rogue = Rogue(level);

        rogue.Sheet["Level"].Should().Be(level);
        rogue.Sheet["Proficiency"].Should().Be(proficiency);
        rogue.Sheet["SneakAttackDice"].Should().Be(sneakAttackDice);
        rogue.DescriptionOf("Sneak Attack").Should().StartWith($"Once per turn, deal {sneakAttackDice}d6 more damage");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Rogue(1);
        firstLevel.Set("Constitution", 12);

        firstLevel.Sheet["HP"].Should().Be(9, "8 + 1 Constitution");

        var fifthLevel = Rogue(5);
        fifthLevel.Set("Constitution", 12);

        fifthLevel.Sheet["HP"].Should().Be(33, "8 + 4 levels * 5 + 5 levels * 1 Constitution");
    }

    [Test]
    public void SavingThrows()
    {
        var rogue = Rogue(14);
        rogue.Set("Dexterity", 16);
        rogue.Set("Wisdom", 10);

        rogue.Sheet["DexteritySave"].Should().Be(8, "proficient: 3 + 5");
        rogue.Sheet["IntelligenceSaveProficiency"].Should().Be(1);
        rogue.Sheet["WisdomSave"].Should().Be(0, "not proficient");

        rogue.Add(TestRulebook.Dnd5e().Layer("Rogue 15"));
        rogue.Sheet["WisdomSave"].Should().Be(5, "Slippery Mind: 0 + 5");
    }

    [Test]
    public void FourSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = Rogue(1);
        var skills = rogue.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(11, "the Rogue picks from eleven of the eighteen skills");

        rogue.Invoking(r => r.Choose(skills, rules.Layer("Stealth Proficiency"), rules.Layer("Acrobatics Proficiency")))
            .Should().Throw<ArgumentException>().WithMessage("Rogue as first class asks for 4 Skills, not 2.");

        rogue.Choose(skills,
            rules.Layer("Stealth Proficiency"), rules.Layer("Acrobatics Proficiency"),
            rules.Layer("Perception Proficiency"), rules.Layer("Sleight of Hand Proficiency"));
        rogue.Sheet["SleightOfHandProficiency"].Should().Be(1);
    }

    [Test]
    public void ExpertiseDoublesTheProficiencyBonus()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = Rogue(1);
        rogue.Set("Dexterity", 16);
        rogue.Choose(rogue.ChoiceNamed("Skills"),
            rules.Layer("Stealth Proficiency"), rules.Layer("Acrobatics Proficiency"),
            rules.Layer("Perception Proficiency"), rules.Layer("Insight Proficiency"));
        var expertise = rogue.ChoiceNamed("Expertise");
        rules.Options(expertise).Should().HaveCount(19, "a skill of the eighteen, or thieves' tools");

        rogue.Choose(expertise, rules.Layer("Stealth Expertise"), rules.Layer("Thieves' Tools Expertise"));

        rogue.Sheet["StealthProficiency"].Should().Be(2);
        rogue.Sheet["Stealth"].Should().Be(7, "3 Dexterity + 2 * 2 proficiency");
        rogue.Sheet["Acrobatics"].Should().Be(5, "proficient only: 3 Dexterity + 2 proficiency");
        rogue.FeatureNames().Should().Contain("Thieves' Tools");
        rogue.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void ExpertiseIsForASkillTheRogueIsProficientIn()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = Rogue(1);

        rogue.Choose(rogue.ChoiceNamed("Expertise"), rules.Layer("Arcana Expertise"), rules.Layer("Stealth Expertise"));

        rogue.FailedChecks().Should().Equal(
            "Arcana Expertise: Requires Arcana Proficiency",
            "Stealth Expertise: Requires Stealth Proficiency");

        rogue.Choose(rogue.ChoiceNamed("Skills"),
            rules.Layer("Stealth Proficiency"), rules.Layer("Acrobatics Proficiency"),
            rules.Layer("Perception Proficiency"), rules.Layer("Insight Proficiency"));

        rogue.FailedChecks().Should().Equal(
            ["Arcana Expertise: Requires Arcana Proficiency"], "Stealth is picked now, Arcana is not a skill of the Rogue");
        rogue.Sheet["ArcanaProficiency"].Should().Be(2, "a requirement stops nothing: the sheet says what is wrong");
    }

    [Test]
    public void TwoMoreExpertisesAtLevel6()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = Rogue(6);
        rogue.Choices.Count(choice => choice.Name == "Expertise").Should().Be(2, "levels 1 and 6");
        rogue.Choose(rogue.Choices.First(choice => choice.Source == "Rogue 1" && choice.Name == "Expertise"),
            rules.Layer("Stealth Expertise"), rules.Layer("Thieves' Tools Expertise"));

        rogue.Invoking(r => r.Choose(
                r.Choices.First(choice => choice.Source == "Rogue 6" && choice.Name == "Expertise"),
                rules.Layer("Stealth Expertise"), rules.Layer("Perception Expertise")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Stealth Expertise' is already picked for Expertise of Rogue 1.");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Rogue(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(6, "levels 4, 8, 10, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForDexterity()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = Rogue(1);
        rogue.Set("Dexterity", 12);
        rogue.Set("Strength", 13);
        rogue.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        rogue.Add(rules.Layer("Fighter 1"));
        rogue.FailedChecks().Should().Equal("Rogue 1: Rogue with another class needs Dexterity 13");
    }

    [Test]
    public void ThiefFeaturesComeWithTheRogueLevels()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = Rogue(3);
        rules.Options(rogue.ChoiceNamed("Roguish Archetype")).Select(option => option.Name).Should().Equal("Thief");
        rogue.FeatureNames().Should().NotContain("Fast Hands", "no archetype is picked");

        Thief(3).FeatureNames().Should().Contain(["Fast Hands", "Second-Story Work"]).And.NotContain("Supreme Sneak");
        Thief(9).FeatureNames().Should().Contain("Supreme Sneak").And.NotContain("Use Magic Device");
        Thief(13).FeatureNames().Should().Contain("Use Magic Device").And.NotContain("Thief's Reflexes");
        Thief(17).FeatureNames().Should().Contain("Thief's Reflexes");
    }

    [Test]
    public void SecondStoryWorkSaysHowFarTheJumpGoes()
    {
        var thief = Thief(3);
        thief.Set("Dexterity", 16);

        thief.DescriptionOf("Second-Story Work").Should().EndWith("your running jump covers 3 more feet.");
    }

    private static Character Rogue(int level)
    {
        var rules = TestRulebook.Dnd5e();
        return new Character(rules.Layer("Base")).WithFirstClass(rules, "Rogue").WithLevels(rules, "Rogue", level);
    }

    private static Character Thief(int level)
    {
        var rogue = Rogue(level);
        rogue.Choose(rogue.ChoiceNamed("Roguish Archetype"), TestRulebook.Dnd5e().Layer("Thief"));
        return rogue;
    }
}
