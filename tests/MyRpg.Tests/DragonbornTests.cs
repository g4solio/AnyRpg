namespace MyRpg.Tests;

public class DragonbornTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var dragonborn = new Character(rules.Layer("Base"));
        dragonborn.Set("Strength", 15);
        dragonborn.Set("Charisma", 12);

        dragonborn.Add(rules.Layer("Dragonborn"));

        dragonborn.Sheet["Strength"].Should().Be(17, "15 + 2");
        dragonborn.Sheet["Charisma"].Should().Be(13, "12 + 1");
        dragonborn.Sheet["Speed"].Should().Be(30);
        dragonborn.Sheet["Darkvision"].Should().Be(0, "a dragonborn does not see in the dark");
        dragonborn.FeatureNames().Should().Contain(["Draconic Ancestry", "Breath Weapon", "Damage Resistance"]);
    }

    [Test]
    public void DraconicAncestryIsAChoiceOfTen()
    {
        var rules = TestRulebook.Dnd5e();
        var dragonborn = new Character(rules.Layer("Base"));
        dragonborn.Add(rules.Layer("Dragonborn"));
        var ancestry = dragonborn.ChoiceNamed("Draconic Ancestry");
        rules.Options(ancestry).Select(option => option.Name).Should().Equal(
            "Black Dragon Ancestry", "Blue Dragon Ancestry", "Brass Dragon Ancestry", "Bronze Dragon Ancestry",
            "Copper Dragon Ancestry", "Gold Dragon Ancestry", "Green Dragon Ancestry", "Red Dragon Ancestry",
            "Silver Dragon Ancestry", "White Dragon Ancestry");

        dragonborn.Choose(ancestry, rules.Layer("Green Dragon Ancestry"));

        dragonborn.DescriptionOf("Green Dragon").Should().Be(
            "Your breath weapon deals poison damage in a 15-foot cone, against a Constitution saving throw. You have resistance to poison damage.");
        dragonborn.OpenChoices.Select(choice => choice.Name).Should().Equal("First Class");
    }

    // The damage of the breath weapon: character level, d6 rolled.
    [TestCase(1, 2)]
    [TestCase(5, 2)]
    [TestCase(6, 3)]
    [TestCase(10, 3)]
    [TestCase(11, 4)]
    [TestCase(15, 4)]
    [TestCase(16, 5)]
    [TestCase(20, 5)]
    public void BreathWeaponGrowsWithTheCharacterLevel(int level, int dice)
    {
        var rules = TestRulebook.Dnd5e();
        var dragonborn = new Character(rules.Layer("Base")).WithLevels(rules, "Fighter", level);

        dragonborn.Add(rules.Layer("Dragonborn"));

        dragonborn.Sheet["BreathWeaponDice"].Should().Be(dice);
    }

    [Test]
    public void BreathWeaponSaysItsNumbers()
    {
        var rules = TestRulebook.Dnd5e();
        var dragonborn = new Character(rules.Layer("Base")).WithLevels(rules, "Fighter", 6);
        dragonborn.Set("Constitution", 14);

        dragonborn.Add(rules.Layer("Dragonborn"));

        dragonborn.Sheet["BreathWeaponDC"].Should().Be(13, "8 + 2 Constitution + 3 proficiency");
        dragonborn.DescriptionOf("Breath Weapon").Should().Contain("against DC 13, taking 3d6 damage");
    }
}
