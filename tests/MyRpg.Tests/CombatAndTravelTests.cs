namespace MyRpg.Tests;

/// <summary>Cover in combat.yml and the travel pace in travel.yml: layers the player adds while they hold, like a condition.</summary>
public class CombatAndTravelTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // Half cover gives +2 to AC and Dexterity saving throws, three-quarters cover +5.
    // Total cover changes no number: nothing can target the character directly.
    [TestCase("Half Cover", 14, 4)]
    [TestCase("Three-Quarters Cover", 17, 7)]
    [TestCase("Total Cover", 12, 2)]
    public void CoverRaisesACAndTheDexteritySave(string cover, int ac, int dexteritySave)
    {
        var dwarf = Dwarf();
        dwarf.Sheet["AC"].Should().Be(12, "10 + 2 Dexterity, without armor");
        dwarf.Sheet["DexteritySave"].Should().Be(2, "a fighter is not proficient");

        dwarf.Add(_rules.Layer(cover));

        dwarf.Sheet["AC"].Should().Be(ac);
        dwarf.Sheet["DexteritySave"].Should().Be(dexteritySave);
        dwarf.FeatureNames().Should().Contain(cover);
        dwarf.FailedChecks().Should().BeEmpty();
    }

    // The SRD tells the degrees apart by how much of the target the obstacle blocks: at least half, about three quarters, or all of it.
    // A cover counts only against what comes from the other side.
    [TestCase("Half Cover", "at least half of your body")]
    [TestCase("Three-Quarters Cover", "about three quarters of your body")]
    [TestCase("Total Cover", "hides all of you")]
    public void CoverSaysHowMuchItHides(string cover, string text)
    {
        Dwarf().With(_rules, cover).DescriptionOf(cover).Should().Contain(text).And.Contain("the other side");
    }

    // Behind two covers only the best counts. They would add up on the sheet, so two at once fail a check.
    [Test]
    public void TwoCoversFailTheCheck()
    {
        var dwarf = Dwarf().With(_rules, "Half Cover").With(_rules, "Three-Quarters Cover");

        dwarf.FailedChecks().Should().Equal("Cover: Only the best cover counts");

        dwarf.Remove(_rules.Layer("Half Cover"));

        dwarf.FailedChecks().Should().BeEmpty();
        dwarf.Sheet["AC"].Should().Be(17, "three-quarters cover alone");
    }

    // A monster takes cover the same way: the goblin's 15 of leather armor and a shield, and 2 more.
    [Test]
    public void MonsterBehindCover()
    {
        var goblin = new Character(_rules.Layer("Monster"))
            .With(_rules, "Goblin").With(_rules, "Leather Armor").With(_rules, "Shield");

        goblin.Add(_rules.Layer("Half Cover"));

        goblin.Sheet["AC"].Should().Be(17);
        goblin.Sheet["DexteritySave"].Should().Be(4, "2 Dexterity and 2 of the cover");
    }

    // A fast pace takes 5 from passive Wisdom (Perception). A slow pace changes no number: the party can move stealthily.
    [TestCase("Fast Pace", 6)]
    [TestCase("Slow Pace", 11)]
    public void ThePaceAndPassivePerception(string pace, int passivePerception)
    {
        var dwarf = Dwarf();
        dwarf.Sheet["PassivePerception"].Should().Be(11, "10 + 1 Wisdom");

        dwarf.Add(_rules.Layer(pace));

        dwarf.Sheet["PassivePerception"].Should().Be(passivePerception);
        dwarf.FeatureNames().Should().Contain(pace);
        dwarf.FailedChecks().Should().BeEmpty();
    }

    // The Travel Pace table of the SRD: how far the party goes in a minute, an hour and a day.
    [Test]
    public void ThePaceSaysHowFarThePartyGoes()
    {
        Dwarf().With(_rules, "Fast Pace").DescriptionOf("Fast Pace")
            .Should().Contain("400 feet a minute, 4 miles an hour, 30 miles a day");
        Dwarf().With(_rules, "Slow Pace").DescriptionOf("Slow Pace")
            .Should().Contain("200 feet a minute, 2 miles an hour, 18 miles a day");
    }

    // The party travels at one pace at a time.
    [Test]
    public void TwoPacesFailTheCheck()
    {
        var dwarf = Dwarf().With(_rules, "Fast Pace").With(_rules, "Slow Pace");

        dwarf.FailedChecks().Should().Equal("Travel Pace: Only one pace at a time");

        dwarf.Remove(_rules.Layer("Fast Pace"));

        dwarf.FailedChecks().Should().BeEmpty();
        dwarf.Sheet["PassivePerception"].Should().Be(11);
    }

    // The fast pace is a penalty of 5 to passive Perception, and poison a disadvantage on checks, which takes 5 from every passive score:
    // the two add up. Poison and exhaustion are both a disadvantage, so together they take 5 once: see ConditionTests.
    [Test]
    public void TheFastPaceAndPoisonAddUp()
    {
        var dwarf = Dwarf().With(_rules, "Fast Pace").With(_rules, "Poisoned");

        dwarf.Sheet["PassivePerception"].Should().Be(1, "10 + 1 Wisdom, 5 for the pace and 5 for the poison");
        dwarf.Sheet["PassiveInsight"].Should().Be(6, "10 + 1 Wisdom, 5 for the poison: the pace takes nothing from it");
    }

    // A dwarf fighter of level 1, with Dexterity 14 and Wisdom 12, and no armor.
    private Character Dwarf()
    {
        var dwarf = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Fighter").WithLevels(_rules, "Fighter", 1);
        dwarf.Add(_rules.Layer("Dwarf"));
        dwarf.Set("Dexterity", 14);
        dwarf.Set("Wisdom", 12);
        return dwarf;
    }
}
