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
        var rogue = TestCharacters.Dnd5e("Rogue", level);

        rogue.Sheet["Level"].Should().Be(level);
        rogue.Sheet["Proficiency"].Should().Be(proficiency);
        rogue.Sheet["SneakAttackDice"].Should().Be(sneakAttackDice);
        rogue.DescriptionOf("Sneak Attack").Should().StartWith($"Once per turn, deal {sneakAttackDice}d6 more damage");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = TestCharacters.Dnd5e("Rogue", 1);
        firstLevel.Set("Constitution", 12);

        firstLevel.Sheet["HP"].Should().Be(9, "8 + 1 Constitution");

        var fifthLevel = TestCharacters.Dnd5e("Rogue", 5);
        fifthLevel.Set("Constitution", 12);

        fifthLevel.Sheet["HP"].Should().Be(33, "8 + 4 levels * 5 + 5 levels * 1 Constitution");
    }

    [Test]
    public void SavingThrows()
    {
        var rogue = TestCharacters.Dnd5e("Rogue", 14);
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
        var rogue = TestCharacters.Dnd5e("Rogue", 1);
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
        var rogue = TestCharacters.Dnd5e("Rogue", 1);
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
        rogue.Sheet["ThievesToolsProficiency"].Should().Be(2);
        rogue.With(rules, "Thieves' Tools").DescriptionOf("Thieves' Tools").Should().Be("+7 to pick a lock or disarm a trap.", "3 Dexterity + 2 * 2 proficiency");
        rogue.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void ThievesToolsAddTheProficiencyBonusToDexterity()
    {
        var rogue = TestCharacters.Dnd5e("Rogue", 1);
        rogue.Set("Dexterity", 16);

        rogue.Sheet["ThievesToolsProficiency"].Should().Be(1, "every rogue is proficient with thieves' tools");
        rogue.With(TestRulebook.Dnd5e(), "Thieves' Tools").DescriptionOf("Thieves' Tools")
            .Should().Be("+5 to pick a lock or disarm a trap.", "3 Dexterity + 2 proficiency");
    }

    [Test]
    public void ThievesToolsExpertiseIsForACharacterProficientWithThem()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));

        character.Add(rules.Layer("Thieves' Tools Expertise"));

        character.FailedChecks().Should().Equal("Thieves' Tools Expertise: Requires Thieves' Tools Proficiency");
    }

    [Test]
    public void ExpertiseIsForASkillTheRogueIsProficientIn()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = TestCharacters.Dnd5e("Rogue", 1);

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
        var rogue = TestCharacters.Dnd5e("Rogue", 6);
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
        TestCharacters.Dnd5e("Rogue", 20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(6, "levels 4, 8, 10, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForDexterity()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = TestCharacters.Dnd5e("Rogue", 1);
        rogue.Set("Dexterity", 12);
        rogue.Set("Strength", 13);
        rogue.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        rogue.Add(rules.Layer("Fighter 1"));
        rogue.FailedChecks().Should().Equal("Rogue 1: Rogue with another class needs Dexterity 13");
    }

    [Test]
    public void AsTheFirstClassTheRogueAsksForNoSkillAtLevel1()
    {
        var rogue = TestCharacters.Dnd5e("Rogue", 1);

        rogue.PicksAsked(rogue.ChoiceNamed("Skill")).Should().Be(0, "Rogue as first class asks for four skills instead");
        rogue.OpenChoices.Should().NotContain(choice => choice.Name == "Skill");
        rogue.FeatureNames().Count(name => name == "Proficiencies").Should().Be(1, "only those of the first class");
    }

    // The table of multiclassing: light armor, one skill of the class and thieves' tools.
    [Test]
    public void AsALaterClassTheRogueGivesOneSkillAndThievesTools()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"))
            .WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 1).WithLevels(rules, "Rogue", 1);
        character.Set("Dexterity", 14);
        var skill = character.ChoiceNamed("Skill");
        rules.Options(skill).Should().HaveCount(11, "one of the eleven skills of the Rogue");

        character.Choose(skill, rules.Layer("Stealth Proficiency"));

        character.Sheet["StealthProficiency"].Should().Be(1);
        character.Sheet["ThievesToolsProficiency"].Should().Be(1);
        character.With(rules, "Thieves' Tools").DescriptionOf("Thieves' Tools").Should().Be("+4 to pick a lock or disarm a trap.", "2 Dexterity + 2 proficiency");
        character.Sheet["DexteritySaveProficiency"].Should().Be(0, "the saving throws come only with the first class");
        character.Sheet.Features.Where(feature => feature.Name == "Proficiencies").Select(feature => feature.Source)
            .Should().Equal("Fighter 1", "Rogue 1");
        character.Sheet.Features.Single(feature => feature.Source == "Rogue 1" && feature.Name == "Proficiencies").Description
            .Should().Be("Light armor. Thieves' tools. One of the Rogue's skills.", "no weapons");
    }

    [Test]
    public void UncannyDodgeAndEvasionAreTheLayersTheHunterOffersToo()
    {
        var rules = TestRulebook.Dnd5e();
        TestCharacters.Dnd5e("Rogue", 4).FeatureNames().Should().NotContain("Uncanny Dodge");
        TestCharacters.Dnd5e("Rogue", 6).FeatureNames().Should().Contain("Uncanny Dodge").And.NotContain("Evasion");

        var rogue = TestCharacters.Dnd5e("Rogue", 7).WithLevels(rules, "Ranger", 15);
        rogue.Choose(rogue.ChoiceNamed("Ranger Archetype"), rules.Layer("Hunter"));

        rogue.FeatureNames().Should().ContainSingle(name => name == "Evasion");
        rogue.Invoking(r => r.Choose(r.ChoiceNamed("Superior Hunter's Defense"), rules.Layer("Evasion")))
            .Should().Throw<ArgumentException>().WithMessage("'Evasion' already comes with Rogue 7.");
    }

    [Test]
    public void ThiefFeaturesComeWithTheRogueLevels()
    {
        var rules = TestRulebook.Dnd5e();
        var rogue = TestCharacters.Dnd5e("Rogue", 3);
        rules.Options(rogue.ChoiceNamed("Roguish Archetype")).Select(option => option.Name).Should().Equal("Thief");
        rogue.FeatureNames().Should().NotContain("Fast Hands", "no archetype is picked");

        Thief(3).FeatureNames().Should().Contain(["Fast Hands", "Second-Story Work"]).And.NotContain("Supreme Sneak");
        Thief(9).FeatureNames().Should().Contain("Supreme Sneak").And.NotContain("Use Magic Device");
        Thief(13).FeatureNames().Should().Contain("Use Magic Device").And.NotContain("Thief's Reflexes");
        Thief(17).FeatureNames().Should().Contain("Thief's Reflexes");
    }

    // Second-Story Work: the thief climbs at its full speed, and its running jumps, long and high, go as many feet farther
    // as its Dexterity modifier. A human of speed 30, Strength 12 (+1) and Dexterity 16 (+3) on the sheet.
    [Test]
    public void SecondStoryWorkClimbsAtFullSpeedAndJumpsFarther()
    {
        var rogue = TestCharacters.Dnd5e("Rogue", 3).With(TestRulebook.Dnd5e(), "Human");
        rogue.Set("Strength", 11);
        rogue.Set("Dexterity", 15);
        rogue.Sheet["ClimbSpeed"].Should().Be(15, "half the speed, as anybody climbs");

        var thief = Thief(3).With(TestRulebook.Dnd5e(), "Human");
        thief.Set("Strength", 11);
        thief.Set("Dexterity", 15);

        thief.Sheet["ClimbSpeed"].Should().Be(30);
        thief.Sheet["LongJump"].Should().Be(15, "12 Strength + 3 Dexterity");
        thief.Sheet["HighJump"].Should().Be(7, "3 + 1 Strength + 3 Dexterity");
        thief.DescriptionOf("Second-Story Work").Should().Be(
            "Climbing costs you no extra movement: you climb at 30 feet. Your running long jump covers 15 feet, your running high jump 7.");
    }

    private static Character Thief(int level)
    {
        var rogue = TestCharacters.Dnd5e("Rogue", level);
        rogue.Choose(rogue.ChoiceNamed("Roguish Archetype"), TestRulebook.Dnd5e().Layer("Thief"));
        return rogue;
    }
}
