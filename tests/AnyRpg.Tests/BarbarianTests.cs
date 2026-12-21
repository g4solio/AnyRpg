namespace AnyRpg.Tests;

public class BarbarianTests
{
    // The Barbarian table of the SRD: level, proficiency bonus, rages, rage damage, and the dice of Brutal Critical.
    [TestCase(1, 2, "2", 2, 0)]
    [TestCase(2, 2, "2", 2, 0)]
    [TestCase(3, 2, "3", 2, 0)]
    [TestCase(4, 2, "3", 2, 0)]
    [TestCase(5, 3, "3", 2, 0)]
    [TestCase(6, 3, "4", 2, 0)]
    [TestCase(7, 3, "4", 2, 0)]
    [TestCase(8, 3, "4", 2, 0)]
    [TestCase(9, 4, "4", 3, 1)]
    [TestCase(10, 4, "4", 3, 1)]
    [TestCase(11, 4, "4", 3, 1)]
    [TestCase(12, 4, "5", 3, 1)]
    [TestCase(13, 5, "5", 3, 2)]
    [TestCase(14, 5, "5", 3, 2)]
    [TestCase(15, 5, "5", 3, 2)]
    [TestCase(16, 5, "5", 4, 2)]
    [TestCase(17, 6, "6", 4, 3)]
    [TestCase(18, 6, "6", 4, 3)]
    [TestCase(19, 6, "6", 4, 3)]
    [TestCase(20, 6, "unlimited", 4, 3)]
    public void Table(int level, int proficiency, string rages, int rageDamage, int brutalCriticalDice)
    {
        var barbarian = Barbarian(level);
        var sheet = barbarian.Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        barbarian.DescriptionOf("Rage").Should().EndWith($"Between long rests you have {rages} rages.");
        sheet["RageDamage"].Should().Be(rageDamage);
        sheet.ValueOrZero("BrutalCriticalDice").Should().Be(brutalCriticalDice);
    }

    // At level 20 the number of rages is unlimited on the sheet too.
    [Test]
    public void RagesAreUnlimitedAtLevel20()
    {
        Barbarian(19).Sheet["RageUses"].Should().Be(6);
        Barbarian(20).Sheet["RageUses"].Should().Be(double.PositiveInfinity);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Barbarian(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(14, "12 + 2 Constitution");

        var fifthLevel = Barbarian(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(50, "12 + 4 levels * 7 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var barbarian = Barbarian(1);
        barbarian.Set("Strength", 16);
        barbarian.Set("Dexterity", 14);
        var skills = barbarian.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(6, "the Barbarian picks from six of the eighteen skills");

        barbarian.Choose(skills, rules.Layer("Athletics Proficiency"), rules.Layer("Survival Proficiency"));

        barbarian.Sheet["StrengthSave"].Should().Be(5, "proficient: 3 + 2");
        barbarian.Sheet["DexteritySave"].Should().Be(2, "not proficient");
        barbarian.Sheet["Athletics"].Should().Be(5, "3 Strength + 2 proficiency");
    }

    [Test]
    public void UnarmoredDefenseHoldsWithAShield()
    {
        var rules = TestRulebook.Dnd5e();
        var barbarian = Barbarian(1);
        barbarian.Set("Dexterity", 14);
        barbarian.Set("Constitution", 16);

        barbarian.Sheet["AC"].Should().Be(15, "10 + 2 Dexterity + 3 Constitution");

        barbarian.Add(rules.Layer("Shield"));
        barbarian.Sheet["AC"].Should().Be(17, "unlike the Monk's, it keeps with a shield, which adds 2");
        barbarian.FeatureNames().Should().Contain("Unarmored Defense");

        barbarian.Add(rules.Layer("Hide Armor"));
        barbarian.Sheet["AC"].Should().Be(16, "in armor the Constitution is lost: 12 + 2 Dexterity + 2 shield");
        barbarian.FeatureNames().Should().NotContain("Unarmored Defense");
    }

    [Test]
    public void FastMovementIsLostInHeavyArmor()
    {
        var rules = TestRulebook.Dnd5e();
        var barbarian = Barbarian(5);
        barbarian.Set("Strength", 15);
        barbarian.Add(rules.Layer("Human"));

        barbarian.Sheet["Speed"].Should().Be(40, "30 Human + 10 Fast Movement");

        barbarian.Add(rules.Layer("Half Plate Armor"));
        barbarian.Sheet["Speed"].Should().Be(40, "medium armor keeps it");

        barbarian.Remove(rules.Layer("Half Plate Armor"));
        barbarian.Add(rules.Layer("Chain Mail"));
        barbarian.Sheet["Speed"].Should().Be(30, "heavy armor takes it away");
        barbarian.FeatureNames().Should().NotContain("Fast Movement");
        Barbarian(4).Sheet["Speed"].Should().Be(0, "it comes at level 5");
    }

    [Test]
    public void ExtraAttack()
    {
        Barbarian(4).Sheet["Attacks"].Should().Be(1);
        Barbarian(5).Sheet["Attacks"].Should().Be(2);
    }

    [Test]
    public void PrimalChampionRaisesStrengthAndConstitutionAbove20()
    {
        var barbarian = Barbarian(19);
        barbarian.Set("Strength", 20);
        barbarian.Set("Constitution", 20);
        barbarian.Set("Dexterity", 20);

        barbarian.FailedChecks().Should().BeEmpty();

        barbarian.Add(TestRulebook.Dnd5e().Layer("Barbarian 20"));

        barbarian.Sheet["Strength"].Should().Be(24, "20 + 4");
        barbarian.Sheet["Constitution"].Should().Be(24, "20 + 4");
        barbarian.FailedChecks().Should().BeEmpty("the maximum of both is 24 now");

        barbarian.Set("Strength", 25);
        barbarian.Set("Dexterity", 21);
        barbarian.FailedChecks().Should().Equal(
            ["Base: Strength is at most its maximum", "Base: Dexterity is at most its maximum"],
            "25 Strength is above 24, and the maximum of Dexterity stays 20");
    }

    // Primal Champion adds 4 to the highest Strength and Constitution, so a manual read after level 20 still adds its 2.
    [TestCase("Manual of Gainful Exercise", "Strength")]
    [TestCase("Manual of Bodily Health", "Constitution")]
    public void PrimalChampionAndAManualReadAfterIt(string manual, string score)
    {
        var barbarian = Barbarian(20);
        barbarian.Set(score, 20);

        barbarian.With(TestRulebook.Dnd5e(), manual);

        barbarian.Sheet[score].Should().Be(26, "20, 4 from Primal Champion and 2 from the manual");
        barbarian.Sheet[$"{score}Maximum"].Should().Be(26);
        barbarian.FailedChecks().Should().BeEmpty();
        barbarian.DescriptionOf("Primal Champion").Should().NotContain("24", "the maximum is 26 now: the text says it adds 4");
    }

    // Primal Champion adds its 4 up to the maximum, after the improvements of the levels before it, which stop at 20.
    // 16 and four points more, at Barbarian 4 and 8, make 20, and level 20 makes 24. A manual read after it adds 2.
    [TestCase("Manual of Gainful Exercise", "Strength")]
    [TestCase("Manual of Bodily Health", "Constitution")]
    public void PrimalChampionAfterTheImprovements(string manual, string score)
    {
        var rules = TestRulebook.Dnd5e();
        var increase = rules.Layer($"{score} +1");
        var barbarian = Barbarian(20);
        barbarian.Set(score, 16);

        barbarian.Choose(barbarian.ChoiceNamed("Ability Score Improvement", "Barbarian 4"), increase, increase);
        barbarian.Choose(barbarian.ChoiceNamed("Ability Score Improvement", "Barbarian 8"), increase, increase);

        barbarian.Sheet[score].Should().Be(24);

        barbarian.With(rules, manual);
        barbarian.Sheet[score].Should().Be(26);
        barbarian.FailedChecks().Should().BeEmpty();
    }

    // Primal Champion raises the highest an improvement takes Strength and Constitution to by 4, as their maximum.
    // From 18, level 20 makes 22, two improvements after it make 24, and a third adds nothing.
    [TestCase("Strength")]
    [TestCase("Constitution")]
    public void ImprovementAfterPrimalChampion(string score)
    {
        var rules = TestRulebook.Dnd5e();
        var barbarian = Barbarian(20);
        barbarian.Set(score, 18);

        barbarian.With(rules, $"{score} +1").With(rules, $"{score} +1");
        barbarian.Sheet[score].Should().Be(24);
        barbarian.Sheet[$"{score}ImprovementMaximum"].Should().Be(24);

        barbarian.With(rules, $"{score} +1");
        barbarian.Sheet[score].Should().Be(24);
        barbarian.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Barbarian(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    // A barbarian taken after another class gives shields and its weapons, without the armor of the first class.
    [Test]
    public void LaterClassGivesShieldsAndWeapons()
    {
        var wizard = TestCharacters.Dnd5e(("Wizard", 1), ("Barbarian", 1));

        wizard.Sheet.Features.Single(feature => feature.Name == "Proficiencies" && feature.Source == "Barbarian 1")
            .Description.Should().Be("Shields. Simple and martial weapons.");
        wizard.Sheet["MartialWeaponProficiency"].Should().Be(1, "Barbarian 1 brings it");
        wizard.Sheet["MediumArmorProficiency"].Should().Be(0);
        wizard.FeatureNames().Should().NotContain("Light and Medium Armor");
    }

    // As the Fighter does: Barbarian 1 says what every barbarian is proficient with, and the first class adds the armor.
    [Test]
    public void FirstClassAddsLightAndMediumArmor()
    {
        var barbarian = Barbarian(1);

        barbarian.Sheet.Features.Where(feature => feature.Name == "Proficiencies").Select(feature => feature.Source)
            .Should().Equal("Barbarian 1");
        barbarian.DescriptionOf("Light and Medium Armor").Should().Be("You are proficient with light and medium armor.");
        barbarian.Sheet["MediumArmorProficiency"].Should().Be(1);
        barbarian.Sheet.Values.Should().NotContain("BarbarianIsFirstClass", "no rule reads it");
    }

    // Mindless Rage holds only in a rage, so the barbarian rages here: see RagingTests.
    [Test]
    public void BerserkerFeaturesComeWithTheBarbarianLevels()
    {
        var rules = TestRulebook.Dnd5e();
        var barbarian = Barbarian(3);
        rules.Offered(barbarian.ChoiceNamed("Primal Path")).Should().Equal("Path of the Berserker");
        barbarian.FeatureNames().Should().NotContain("Frenzy", "no path is picked");

        Berserker(3).With(rules, "Raging").FeatureNames().Should().Contain("Frenzy").And.NotContain("Mindless Rage");
        Berserker(6).With(rules, "Raging").FeatureNames().Should().Contain("Mindless Rage").And.NotContain("Intimidating Presence");
        Berserker(10).FeatureNames().Should().Contain("Intimidating Presence").And.NotContain("Retaliation");
        Berserker(14).FeatureNames().Should().Contain("Retaliation");
    }

    // Going into a frenzy is a choice made as the rage starts: the player adds Frenzied with Raging.
    [Test]
    public void FrenzyIsALayerTheBerserkerAddsWithTheRage()
    {
        var rules = TestRulebook.Dnd5e();
        var berserker = Berserker(3).With(rules, "Raging");
        berserker.FeatureNames().Should().NotContain("Frenzy Attack", "the berserker rages without a frenzy");

        berserker.Add(rules.Layer("Frenzied"));

        berserker.Sheet.Features.Where(feature => feature.Source == "Frenzied").Select(feature => feature.Name)
            .Should().Equal("Frenzy Attack", "Exhaustion");
        berserker.FailedChecks().Should().BeEmpty();

        berserker.Remove(rules.Layer("Raging"));
        berserker.FailedChecks().Should().Equal(["Frenzied: Requires Raging"], "the frenzy ends with the rage");
    }

    [Test]
    public void OnlyABerserkerGoesIntoAFrenzy()
    {
        var rules = TestRulebook.Dnd5e();

        Barbarian(3).With(rules, "Raging").With(rules, "Frenzied").FailedChecks()
            .Should().Equal("Frenzied: Requires Path of the Berserker");
    }

    [Test]
    public void IntimidatingPresenceSaysItsDC()
    {
        var berserker = Berserker(10);
        berserker.Set("Charisma", 14);

        berserker.Sheet["IntimidatingPresenceDC"].Should().Be(14, "8 + 4 proficiency + 2 Charisma");
        berserker.Sheet.Explain("IntimidatingPresenceDC").Single().Source.Should().Be("Path of the Berserker with Barbarian 10");
        berserker.DescriptionOf("Intimidating Presence").Should().Contain("against DC 14");
        Berserker(9).Sheet.Defines("IntimidatingPresenceDC").Should().BeFalse("it waits for Barbarian 10");
    }

    private static Character Berserker(int level)
    {
        var barbarian = Barbarian(level);
        barbarian.Choose(barbarian.ChoiceNamed("Primal Path"), TestRulebook.Dnd5e().Layer("Path of the Berserker"));
        return barbarian;
    }

    private static Character Barbarian(int level) => TestCharacters.Dnd5e("Barbarian", level);
}
