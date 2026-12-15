namespace MyRpg.Tests;

public class DruidTests
{
    // The Druid table of the SRD: level, proficiency bonus, cantrips known,
    // and the highest challenge rating of a Wild Shape, which starts at level 2.
    [TestCase(1, 2, 2, "")]
    [TestCase(2, 2, 2, "1/4")]
    [TestCase(3, 2, 2, "1/4")]
    [TestCase(4, 2, 3, "1/2")]
    [TestCase(5, 3, 3, "1/2")]
    [TestCase(6, 3, 3, "1/2")]
    [TestCase(7, 3, 3, "1/2")]
    [TestCase(8, 3, 3, "1")]
    [TestCase(9, 4, 3, "1")]
    [TestCase(10, 4, 4, "1")]
    [TestCase(11, 4, 4, "1")]
    [TestCase(12, 4, 4, "1")]
    [TestCase(13, 5, 4, "1")]
    [TestCase(14, 5, 4, "1")]
    [TestCase(15, 5, 4, "1")]
    [TestCase(16, 5, 4, "1")]
    [TestCase(17, 6, 4, "1")]
    [TestCase(18, 6, 4, "1")]
    [TestCase(19, 6, 4, "1")]
    [TestCase(20, 6, 4, "1")]
    public void Table(int level, int proficiency, int cantrips, string beastShapes)
    {
        var druid = Druid(level);
        var sheet = druid.Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["DruidCantrips"].Should().Be(cantrips);

        if (beastShapes == "")
            druid.FeatureNames().Should().NotContain("Beast Shapes");
        else
            druid.DescriptionOf("Beast Shapes").Should().Contain($"challenge rating {beastShapes} or lower");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Druid(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(10, "8 + 2 Constitution");

        var fifthLevel = Druid(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(38, "8 + 4 levels * 5 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var druid = Druid(1);
        druid.Set("Wisdom", 16);
        druid.Set("Intelligence", 12);
        druid.Set("Charisma", 14);
        var skills = druid.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(8, "the Druid picks from eight of the eighteen skills");

        druid.Choose(skills, rules.Layer("Nature Proficiency"), rules.Layer("Survival Proficiency"));

        druid.Sheet["WisdomSave"].Should().Be(5, "proficient: 3 + 2");
        druid.Sheet["IntelligenceSave"].Should().Be(3, "proficient: 1 + 2");
        druid.Sheet["CharismaSave"].Should().Be(2, "not proficient");
        druid.Sheet["Survival"].Should().Be(5, "3 Wisdom + 2 proficiency");
    }

    [Test]
    public void Spellcasting()
    {
        var druid = Druid(5);
        druid.Set("Wisdom", 16);

        druid.Sheet["DruidSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Wisdom");
        druid.Sheet["DruidSpellAttack"].Should().Be(6, "3 proficiency + 3 Wisdom");
        druid.Sheet["DruidSpellsPrepared"].Should().Be(8, "3 Wisdom + 5 levels");
        druid.Sheet["CasterLevel"].Should().Be(5, "every level of a druid casts");
        druid.Sheet.SpellSlots().Should().Equal(4, 3, 2);
    }

    [Test]
    public void WildShapeSaysHowLongAndHowOften()
    {
        Druid(2).DescriptionOf("Wild Shape").Should().Contain("rounded down (1).").And.Contain("do it twice between");
        Druid(9).DescriptionOf("Wild Shape").Should().Contain("rounded down (4).");
        Druid(20).DescriptionOf("Wild Shape").Should().Contain("do it any number of times between");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Druid(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForWisdom()
    {
        var rules = TestRulebook.Dnd5e();
        var druid = Druid(1);
        druid.Set("Wisdom", 12);
        druid.Set("Strength", 13);
        druid.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        druid.Add(rules.Layer("Fighter 1"));
        druid.FailedChecks().Should().Equal("Druid 1: Druid with another class needs Wisdom 13");
    }

    [Test]
    public void CircleOfTheLandFeaturesComeWithTheDruidLevels()
    {
        Druid(2).FeatureNames().Should().NotContain("Natural Recovery", "no circle is picked");

        LandDruid(2).FeatureNames().Should().Contain(["Bonus Cantrip", "Natural Recovery"]).And.NotContain("Circle Spells");
        LandDruid(3).FeatureNames().Should().Contain("Circle Spells").And.NotContain("Land's Stride");
        LandDruid(6).FeatureNames().Should().Contain("Land's Stride").And.NotContain("Nature's Ward");
        LandDruid(10).FeatureNames().Should().Contain("Nature's Ward").And.NotContain("Nature's Sanctuary");
        LandDruid(14).FeatureNames().Should().Contain("Nature's Sanctuary");
    }

    [Test]
    public void CircleOfTheLandAddsACantrip()
    {
        LandDruid(2).Sheet["DruidCantrips"].Should().Be(3, "2 of the Druid and 1 of the circle");
        LandDruid(10).Sheet["DruidCantrips"].Should().Be(5, "4 of the Druid and 1 of the circle");
    }

    [Test]
    public void NaturalRecoverySaysHowMuchItRecovers()
    {
        LandDruid(2).DescriptionOf("Natural Recovery").Should().Contain("up to 1,");
        LandDruid(5).DescriptionOf("Natural Recovery").Should().Contain("up to 3,", "half the level, rounded up");
    }

    private static Character Druid(int level)
    {
        var rules = TestRulebook.Dnd5e();
        return new Character(rules.Layer("Base")).WithFirstClass(rules, "Druid").WithLevels(rules, "Druid", level);
    }

    private static Character LandDruid(int level)
    {
        var druid = Druid(level);
        druid.Choose(druid.ChoiceNamed("Druid Circle"), TestRulebook.Dnd5e().Layer("Circle of the Land"));
        return druid;
    }
}
