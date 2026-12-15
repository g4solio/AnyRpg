namespace MyRpg.Tests;

public class RangerTests
{
    // The Ranger table of the SRD: level, proficiency bonus, spells known,
    // and the spell slots of each spell level it has.
    [TestCase(1, 2, 0, new int[0])]
    [TestCase(2, 2, 2, new[] { 2 })]
    [TestCase(3, 2, 3, new[] { 3 })]
    [TestCase(4, 2, 3, new[] { 3 })]
    [TestCase(5, 3, 4, new[] { 4, 2 })]
    [TestCase(6, 3, 4, new[] { 4, 2 })]
    [TestCase(7, 3, 5, new[] { 4, 3 })]
    [TestCase(8, 3, 5, new[] { 4, 3 })]
    [TestCase(9, 4, 6, new[] { 4, 3, 2 })]
    [TestCase(10, 4, 6, new[] { 4, 3, 2 })]
    [TestCase(11, 4, 7, new[] { 4, 3, 3 })]
    [TestCase(12, 4, 7, new[] { 4, 3, 3 })]
    [TestCase(13, 5, 8, new[] { 4, 3, 3, 1 })]
    [TestCase(14, 5, 8, new[] { 4, 3, 3, 1 })]
    [TestCase(15, 5, 9, new[] { 4, 3, 3, 2 })]
    [TestCase(16, 5, 9, new[] { 4, 3, 3, 2 })]
    [TestCase(17, 6, 10, new[] { 4, 3, 3, 3, 1 })]
    [TestCase(18, 6, 10, new[] { 4, 3, 3, 3, 1 })]
    [TestCase(19, 6, 11, new[] { 4, 3, 3, 3, 2 })]
    [TestCase(20, 6, 11, new[] { 4, 3, 3, 3, 2 })]
    public void Table(int level, int proficiency, int spellsKnown, int[] spellSlots)
    {
        var sheet = Ranger(level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet.ValueOrZero("RangerSpellsKnown").Should().Be(spellsKnown);
        sheet.SpellSlots().Should().Equal(spellSlots);
    }

    // Favored enemies grow at levels 6 and 14, favored terrains at levels 6 and 10.
    [TestCase(1, 1, 1)]
    [TestCase(5, 1, 1)]
    [TestCase(6, 2, 2)]
    [TestCase(10, 2, 3)]
    [TestCase(14, 3, 3)]
    [TestCase(20, 3, 3)]
    public void FavoredEnemiesAndTerrains(int level, int enemies, int terrains)
    {
        var ranger = Ranger(level);

        ranger.Sheet["FavoredEnemies"].Should().Be(enemies);
        ranger.Sheet["FavoredTerrains"].Should().Be(terrains);
        ranger.DescriptionOf("Favored Enemy").Should().StartWith($"The number of your favored enemies is {enemies}.");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Ranger(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(12, "10 + 2 Constitution");

        var fifthLevel = Ranger(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(44, "10 + 4 levels * 6 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(1);
        ranger.Set("Dexterity", 16);
        ranger.Set("Strength", 12);
        ranger.Set("Wisdom", 14);
        var skills = ranger.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(8, "the Ranger picks from eight of the eighteen skills");

        ranger.Choose(skills,
            rules.Layer("Stealth Proficiency"), rules.Layer("Survival Proficiency"), rules.Layer("Perception Proficiency"));

        ranger.Sheet["DexteritySave"].Should().Be(5, "proficient: 3 + 2");
        ranger.Sheet["StrengthSave"].Should().Be(3, "proficient: 1 + 2");
        ranger.Sheet["WisdomSave"].Should().Be(2, "not proficient");
        ranger.Sheet["Stealth"].Should().Be(5, "3 Dexterity + 2 proficiency");
    }

    [Test]
    public void CastsNoSpellsAtLevel1()
    {
        var ranger = Ranger(1);

        ranger.Sheet.Values.Should().NotContain(["CasterLevel", "CasterClasses", "SpellSlots1", "RangerSpellSaveDC"]);
        ranger.FeatureNames().Should().NotContain("Spellcasting");
    }

    [Test]
    public void Spellcasting()
    {
        var ranger = Ranger(5);
        ranger.Set("Wisdom", 16);

        ranger.Sheet["RangerSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Wisdom");
        ranger.Sheet["RangerSpellAttack"].Should().Be(6, "3 proficiency + 3 Wisdom");
        ranger.Sheet["CasterLevel"].Should().Be(3, "half of 5 levels, rounded up for a ranger alone");
    }

    [Test]
    public void FightingStyleIsOneOfFour()
    {
        var rules = TestRulebook.Dnd5e();

        rules.Options(Ranger(2).ChoiceNamed("Fighting Style")).Select(style => style.Name).Should().BeEquivalentTo(
            "Archery Fighting Style", "Defense Fighting Style", "Dueling Fighting Style", "Two-Weapon Fighting Style");
    }

    [Test]
    public void ExtraAttack()
    {
        Ranger(4).Sheet["Attacks"].Should().Be(1);
        Ranger(5).Sheet["Attacks"].Should().Be(2);
    }

    [Test]
    public void FoeSlayerAddsWisdom()
    {
        var ranger = Ranger(20);
        ranger.Set("Wisdom", 18);

        ranger.DescriptionOf("Foe Slayer").Should().Contain("you add 4 to");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Ranger(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForDexterityAndWisdom()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(1);
        ranger.Set("Dexterity", 13);
        ranger.Set("Wisdom", 12);
        ranger.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        ranger.Add(rules.Layer("Fighter 1"));
        ranger.FailedChecks().Should().Equal("Ranger 1: Ranger with another class needs Dexterity 13 and Wisdom 13");

        ranger.Set("Wisdom", 13);
        ranger.FailedChecks().Should().BeEmpty();
    }

    // The Hunter asks for one option at each of its four levels.
    [TestCase(3, "Hunter's Prey", 3, "Colossus Slayer")]
    [TestCase(7, "Defensive Tactics", 3, "Steel Will")]
    [TestCase(11, "Multiattack", 2, "Volley")]
    [TestCase(15, "Superior Hunter's Defense", 3, "Uncanny Dodge")]
    public void HunterPicksOneOptionAtEachOfItsLevels(int level, string choice, int options, string picked)
    {
        var rules = TestRulebook.Dnd5e();
        var hunter = Hunter(level);
        var asked = hunter.ChoiceNamed(choice);
        rules.Options(asked).Should().HaveCount(options);

        hunter.Choose(asked, rules.Layer(picked));

        hunter.FeatureNames().Should().Contain(picked);
    }

    [Test]
    public void HunterOptionsComeWithTheRangerLevels()
    {
        Hunter(6).Choices.Select(choice => choice.Name).Should().Contain("Hunter's Prey").And.NotContain("Defensive Tactics");
        Hunter(14).Choices.Select(choice => choice.Name).Should().Contain("Multiattack").And.NotContain("Superior Hunter's Defense");
    }

    [Test]
    public void RangerWithoutArchetypeIsNotAskedForHuntersPrey()
    {
        Ranger(3).Choices.Should().NotContain(choice => choice.Name == "Hunter's Prey");
    }

    private static Character Ranger(int level)
    {
        var rules = TestRulebook.Dnd5e();
        return new Character(rules.Layer("Base")).WithFirstClass(rules, "Ranger").WithLevels(rules, "Ranger", level);
    }

    private static Character Hunter(int level)
    {
        var ranger = Ranger(level);
        ranger.Choose(ranger.ChoiceNamed("Ranger Archetype"), TestRulebook.Dnd5e().Layer("Hunter"));
        return ranger;
    }
}
