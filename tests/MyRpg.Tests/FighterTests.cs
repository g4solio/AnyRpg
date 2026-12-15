namespace MyRpg.Tests;

public class FighterTests
{
    // The Fighter table of the SRD: level, proficiency bonus, attacks, uses of Action Surge, uses of Indomitable.
    [TestCase(1, 2, 1, 0, 0)]
    [TestCase(2, 2, 1, 1, 0)]
    [TestCase(3, 2, 1, 1, 0)]
    [TestCase(4, 2, 1, 1, 0)]
    [TestCase(5, 3, 2, 1, 0)]
    [TestCase(6, 3, 2, 1, 0)]
    [TestCase(7, 3, 2, 1, 0)]
    [TestCase(8, 3, 2, 1, 0)]
    [TestCase(9, 4, 2, 1, 1)]
    [TestCase(10, 4, 2, 1, 1)]
    [TestCase(11, 4, 3, 1, 1)]
    [TestCase(12, 4, 3, 1, 1)]
    [TestCase(13, 5, 3, 1, 2)]
    [TestCase(14, 5, 3, 1, 2)]
    [TestCase(15, 5, 3, 1, 2)]
    [TestCase(16, 5, 3, 1, 2)]
    [TestCase(17, 6, 3, 2, 3)]
    [TestCase(18, 6, 3, 2, 3)]
    [TestCase(19, 6, 3, 2, 3)]
    [TestCase(20, 6, 4, 2, 3)]
    public void Table(int level, int proficiency, int attacks, int actionSurgeUses, int indomitableUses)
    {
        var sheet = Fighter(level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["Attacks"].Should().Be(attacks);
        sheet.ValueOrZero("ActionSurgeUses").Should().Be(actionSurgeUses);
        sheet.ValueOrZero("IndomitableUses").Should().Be(indomitableUses);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Fighter(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(12, "10 + 2 Constitution");

        var fifthLevel = Fighter(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(44, "10 + 4 levels * 6 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrows()
    {
        var fighter = Fighter(5);
        fighter.Set("Strength", 16);
        fighter.Set("Dexterity", 16);

        fighter.Sheet["StrengthSave"].Should().Be(6, "proficient: 3 + 3");
        fighter.Sheet["DexteritySave"].Should().Be(3, "not proficient");
    }

    [Test]
    public void Skills()
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Set("Strength", 16);
        var skills = fighter.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(8, "the Fighter picks from eight of the eighteen skills");

        fighter.Choose(skills, rules.Layer("Athletics Proficiency"), rules.Layer("Perception Proficiency"));

        fighter.Sheet["Athletics"].Should().Be(5, "3 Strength + 2 proficiency");
    }

    [Test]
    public void FightingStyle()
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Set("Dexterity", 14);
        var style = fighter.ChoiceNamed("Fighting Style");
        rules.Options(style).Should().HaveCount(6);

        fighter.Choose(style, rules.Layer("Defense Fighting Style"));

        fighter.FeatureNames().Should().NotContain("Defense", "it holds only in armor");
        fighter.Sheet["AC"].Should().Be(12, "10 + 2 Dexterity: Defense gives nothing without armor");

        fighter.Add(rules.Layer("Chain Mail"));
        fighter.FeatureNames().Should().Contain("Defense");
        fighter.Sheet["AC"].Should().Be(17, "16 chain mail + 1 Defense");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Fighter(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(7, "levels 4, 6, 8, 12, 14, 16 and 19");
    }

    [Test]
    public void ChampionCriticalHits()
    {
        Fighter(3).Sheet["CriticalOn"].Should().Be(20, "no archetype is picked");

        Champion(3).Sheet["CriticalOn"].Should().Be(19, "Improved Critical");
        Champion(14).Sheet["CriticalOn"].Should().Be(19);
        Champion(15).Sheet["CriticalOn"].Should().Be(18, "Superior Critical");
    }

    [Test]
    public void ChampionRemarkableAthlete()
    {
        var rules = TestRulebook.Dnd5e();
        var champion = Champion(7);
        champion.Set("Strength", 16);
        champion.Set("Dexterity", 14);
        champion.Choose(
            champion.ChoiceNamed("Skills"),
            rules.Layer("Athletics Proficiency"), rules.Layer("Perception Proficiency"));

        champion.Sheet["RemarkableAthlete"].Should().Be(2, "half of 3 proficiency, rounded up");
        champion.Sheet["Initiative"].Should().Be(4, "2 Dexterity + 2");
        champion.Sheet["Acrobatics"].Should().Be(4, "not proficient: 2 Dexterity + 2");
        champion.Sheet["Athletics"].Should().Be(6, "proficient, so nothing more: 3 Strength + 3 proficiency");

        Champion(6).Sheet.Defines("RemarkableAthlete").Should().BeFalse("it waits for Fighter 7");
    }

    // Without Jack of All Trades: half of each proficiency bonus from 3 to 6, rounded up.
    [TestCase(7, 2)]
    [TestCase(9, 2)]
    [TestCase(13, 3)]
    [TestCase(17, 3)]
    public void ChampionRemarkableAthleteAtEveryProficiencyBonus(int level, int half)
    {
        var champion = Champion(level);
        champion.Set("Strength", 14);
        champion.Set("Dexterity", 14);

        champion.Sheet["Initiative"].Should().Be(2 + half);
        champion.Sheet["Athletics"].Should().Be(2 + half);
        champion.Sheet["Acrobatics"].Should().Be(2 + half);
        champion.Sheet["SleightOfHand"].Should().Be(2 + half);
        champion.Sheet["Stealth"].Should().Be(2 + half);
    }

    [Test]
    public void ChampionAdditionalFightingStyle()
    {
        var rules = TestRulebook.Dnd5e();
        Champion(9).Choices.Should().NotContain(choice => choice.Name == "Additional Fighting Style");

        var champion = Champion(10);
        var second = champion.ChoiceNamed("Additional Fighting Style");
        second.Source.Should().Be("Champion with Fighter 10");

        champion.Choose(second, rules.Layer("Archery Fighting Style"));

        champion.FeatureNames().Should().Contain("Archery");
    }

    [Test]
    public void ChampionCannotTakeTheSameFightingStyleTwice()
    {
        var rules = TestRulebook.Dnd5e();
        var champion = Champion(10);
        champion.Choose(champion.ChoiceNamed("Fighting Style"), rules.Layer("Defense Fighting Style"));

        champion.Invoking(c => c.Choose(
                c.ChoiceNamed("Additional Fighting Style"), rules.Layer("Defense Fighting Style")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Defense Fighting Style' is already picked for Fighting Style of Fighter 1.");

        champion.Choose(champion.ChoiceNamed("Additional Fighting Style"), rules.Layer("Archery Fighting Style"));
        champion.Add(rules.Layer("Chain Mail"));
        champion.FeatureNames().Should().Contain("Defense", "in armor").And.Contain("Archery");
    }

    [Test]
    public void ChampionSurvivor()
    {
        var champion = Champion(18);
        champion.Set("Constitution", 16);

        champion.Sheet["SurvivorHealing"].Should().Be(8, "5 + 3 Constitution");
    }

    [Test]
    public void SecondWindSaysHowMuchItHeals()
    {
        Fighter(1).DescriptionOf("Second Wind").Should().StartWith("As a bonus action, regain 1d10 + 1 hit points.");
        Fighter(4).DescriptionOf("Second Wind").Should().StartWith("As a bonus action, regain 1d10 + 4 hit points.");
    }

    private static Character Fighter(int level)
    {
        var rules = TestRulebook.Dnd5e();
        return new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", level);
    }

    private static Character Champion(int level)
    {
        var fighter = Fighter(level);
        fighter.Choose(fighter.ChoiceNamed("Martial Archetype"), TestRulebook.Dnd5e().Layer("Champion"));
        return fighter;
    }
}
