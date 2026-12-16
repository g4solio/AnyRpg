namespace MyRpg.Tests;

public class MonkTests
{
    // The Monk table of the SRD: level, proficiency bonus, Martial Arts die, ki points, Unarmored Movement.
    [TestCase(1, 2, 4, 0, 0)]
    [TestCase(2, 2, 4, 2, 10)]
    [TestCase(3, 2, 4, 3, 10)]
    [TestCase(4, 2, 4, 4, 10)]
    [TestCase(5, 3, 6, 5, 10)]
    [TestCase(6, 3, 6, 6, 15)]
    [TestCase(7, 3, 6, 7, 15)]
    [TestCase(8, 3, 6, 8, 15)]
    [TestCase(9, 4, 6, 9, 15)]
    [TestCase(10, 4, 6, 10, 20)]
    [TestCase(11, 4, 8, 11, 20)]
    [TestCase(12, 4, 8, 12, 20)]
    [TestCase(13, 5, 8, 13, 20)]
    [TestCase(14, 5, 8, 14, 25)]
    [TestCase(15, 5, 8, 15, 25)]
    [TestCase(16, 5, 8, 16, 25)]
    [TestCase(17, 6, 10, 17, 25)]
    [TestCase(18, 6, 10, 18, 30)]
    [TestCase(19, 6, 10, 19, 30)]
    [TestCase(20, 6, 10, 20, 30)]
    public void Table(int level, int proficiency, int martialArtsDie, int kiPoints, int unarmoredMovement)
    {
        var sheet = Monk(level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["MartialArtsDie"].Should().Be(martialArtsDie);
        sheet.ValueOrZero("KiPoints").Should().Be(kiPoints);
        sheet.ValueOrZero("UnarmoredMovement").Should().Be(unarmoredMovement);
    }

    [Test]
    public void UnarmoredDefense()
    {
        var rules = TestRulebook.Dnd5e();
        var monk = Monk(1);
        monk.Set("Dexterity", 16);
        monk.Set("Wisdom", 14);

        monk.Sheet["AC"].Should().Be(15, "10 + 3 Dexterity + 2 Wisdom");

        monk.Add(rules.Layer("Leather Armor"));
        monk.Sheet["AC"].Should().Be(14, "in armor the Wisdom is lost: 11 + 3 Dexterity");

        monk.Remove(rules.Layer("Leather Armor"));
        monk.Add(rules.Layer("Shield"));
        monk.Sheet["AC"].Should().Be(15, "with a shield too: 10 + 3 Dexterity + 2 shield");
    }

    [Test]
    public void UnarmoredMovement()
    {
        var monk = Monk(6);

        monk.Sheet["Speed"].Should().Be(15, "no race, so 0 + 15");

        monk.Add(TestRulebook.Dnd5e().Layer("Shield"));
        monk.Sheet["Speed"].Should().Be(0, "a shield takes the bonus away");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Monk(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(10, "8 + 2 Constitution");

        var fifthLevel = Monk(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(38, "8 + 4 levels * 5 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrows()
    {
        var monk = Monk(13);
        monk.Set("Strength", 10);
        monk.Set("Wisdom", 10);

        monk.Sheet["StrengthSave"].Should().Be(5, "proficient: 0 + 5");
        monk.Sheet["WisdomSave"].Should().Be(0, "not proficient");

        monk.Add(TestRulebook.Dnd5e().Layer("Monk 14"));
        monk.Sheet["WisdomSave"].Should().Be(5, "Diamond Soul: 0 + 5");
    }

    [Test]
    public void Ki()
    {
        var monk = Monk(5);
        monk.Set("Wisdom", 16);

        monk.Sheet["KiSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Wisdom");
        monk.Sheet["SlowFallReduction"].Should().Be(25, "5 * 5 levels");
        Monk(1).Sheet.Defines("KiPoints").Should().BeFalse("ki comes at level 2");
    }

    [Test]
    public void ExtraAttack()
    {
        Monk(4).Sheet["Attacks"].Should().Be(1);
        Monk(5).Sheet["Attacks"].Should().Be(2);
    }

    [Test]
    public void Skills()
    {
        var rules = TestRulebook.Dnd5e();
        var monk = Monk(1);
        monk.Set("Dexterity", 16);

        var skills = monk.OpenChoices.Single();
        skills.Name.Should().Be("Skills");
        rules.Options(skills).Should().HaveCount(6, "the Monk picks from six of the eighteen skills");

        monk.Choose(skills, rules.Layer("Acrobatics Proficiency"), rules.Layer("Stealth Proficiency"));

        monk.Sheet["Acrobatics"].Should().Be(5, "3 Dexterity + 2 proficiency");
        monk.Sheet["Stealth"].Should().Be(5, "3 Dexterity + 2 proficiency");
        monk.Sheet["SleightOfHand"].Should().Be(3, "not picked: 3 Dexterity");
        monk.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void AbilityScoreImprovement()
    {
        var rules = TestRulebook.Dnd5e();
        var monk = Monk(4);
        monk.Set("Dexterity", 15);
        var improvement = monk.ChoiceNamed("Ability Score Improvement");

        monk.Choose(improvement, rules.Layer("Dexterity +1"), rules.Layer("Dexterity +1"));

        monk.Sheet["Dexterity"].Should().Be(17, "15 + 2");
        monk.Sheet["DexterityMod"].Should().Be(3, "17 => +3");
        monk.Sheet.Explain("Dexterity").Select(step => step.Source)
            .Should().Equal("Base", "Player", "Monk 4: Dexterity +1", "Monk 4: Dexterity +1");

        monk.Choose(improvement, rules.Layer("Dexterity +1"), rules.Layer("Wisdom +1"));

        monk.Sheet["Dexterity"].Should().Be(16, "15 + 1");
        monk.Sheet["Wisdom"].Should().Be(1, "0 + 1");

        Monk(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void MonasticTradition()
    {
        var rules = TestRulebook.Dnd5e();
        var monk = Monk(5);
        var tradition = monk.ChoiceNamed("Monastic Tradition");
        rules.Options(tradition).Select(option => option.Name).Should().Equal("Way of the Open Hand");

        monk.Choose(tradition, rules.Layer("Way of the Open Hand"));

        monk.FeatureNames().Should().Contain("Open Hand Technique", "it comes with Monk 3");
        monk.FeatureNames().Should().NotContain("Wholeness of Body", "it waits for Monk 6");
        monk.Sheet.Defines("WholenessOfBodyHealing").Should().BeFalse();

        monk.Add(rules.Layer("Monk 6"));

        monk.FeatureNames().Should().ContainInOrder("Ki-Empowered Strikes", "Wholeness of Body");
        monk.Sheet["WholenessOfBodyHealing"].Should().Be(18, "3 * 6 levels");
        monk.Sheet.Explain("WholenessOfBodyHealing").Single().Source.Should().Be("Way of the Open Hand with Monk 6");
        monk.DescriptionOf("Wholeness of Body").Should().StartWith("As an action, regain 18 hit points.");

        var master = Monk(17);
        master.Choose(tradition, rules.Layer("Way of the Open Hand"));

        master.FeatureNames().Should().ContainInOrder(
            "Open Hand Technique", "Wholeness of Body", "Tranquility", "Quivering Palm");
    }

    [Test]
    public void Features()
    {
        Monk(1).Sheet.Features.Select(feature => feature.Name)
            .Should().Equal("Hit Dice", "Proficiencies", "Unarmored Defense", "Martial Arts", "Unarmed Strike", "Monk Hit Dice");

        Monk(2).Sheet.Features
            .Should().Contain(feature => feature.Name == "Flurry of Blows" && feature.Source == "Monk 2");
    }

    [Test]
    public void FeaturesOfAMonkWithoutArmorLeaveTheSheetInArmor()
    {
        var rules = TestRulebook.Dnd5e();
        var monk = Monk(2);
        monk.FeatureNames().Should().Contain("Unarmored Defense").And.Contain("Unarmored Movement");

        monk.Add(rules.Layer("Chain Mail"));
        monk.FeatureNames().Should().NotContain("Unarmored Defense").And.NotContain("Unarmored Movement");
        monk.FeatureNames().Should().NotContain("Martial Arts", "a monk in armor attacks like anybody else");
        monk.FeatureNames().Should().Contain("Flurry of Blows", "armor takes nothing else away");

        monk.Remove(rules.Layer("Chain Mail"));
        monk.Add(rules.Layer("Shield"));
        monk.FeatureNames().Should().NotContain("Unarmored Defense", "a shield counts as armor does");
    }

    [Test]
    public void FeaturesSayTheirNumbers()
    {
        var monk = Monk(4);
        monk.Set("Dexterity", 16);

        monk.DescriptionOf("Slow Fall").Should().Be("Use your reaction to reduce falling damage by 20.");
        monk.DescriptionOf("Deflect Missiles").Should().StartWith(
            "Use your reaction to reduce the damage of a ranged weapon attack that hits you by 1d10 + 7.",
            "3 of Dexterity and 4 levels");
    }

    private static Character Monk(int level)
    {
        var rules = TestRulebook.Dnd5e();
        return new Character(rules.Layer("Base")).WithFirstClass(rules, "Monk").WithLevels(rules, "Monk", level);
    }
}
