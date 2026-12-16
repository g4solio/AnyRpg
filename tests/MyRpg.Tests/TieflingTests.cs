namespace MyRpg.Tests;

public class TieflingTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var tiefling = new Character(rules.Layer("Base"));
        tiefling.Set("Intelligence", 12);
        tiefling.Set("Charisma", 15);

        tiefling.Add(rules.Layer("Tiefling"));

        tiefling.Sheet["Intelligence"].Should().Be(13, "12 + 1");
        tiefling.Sheet["Charisma"].Should().Be(17, "15 + 2");
        tiefling.Sheet["Speed"].Should().Be(30);
        tiefling.Sheet["Darkvision"].Should().Be(60);
        tiefling.FeatureNames().Should().Contain("Hellish Resistance");
        tiefling.DescriptionOf("Infernal Legacy").Should().Be("You know the thaumaturgy cantrip, and cast it with Charisma.");
        tiefling.OpenChoices.Select(choice => choice.Name).Should().Equal(["First Class"], "a tiefling has no subrace to pick");
    }

    // Infernal Legacy grows with the character level, whatever the classes: hellish rebuke from level 3, darkness from 5.
    // The DC is 8 + the proficiency bonus + the Charisma modifier: Charisma 14 + 2 (+3), and a proficiency bonus of 2, then 3.
    [TestCase(1, 13, new string[0])]
    [TestCase(3, 13, new[] { "Tiefling Hellish Rebuke" })]
    [TestCase(5, 14, new[] { "Tiefling Hellish Rebuke", "Tiefling Darkness" })]
    public void InfernalLegacy(int level, int saveDC, string[] spells)
    {
        var rules = TestRulebook.Dnd5e();
        var tiefling = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", level);
        tiefling.Set("Charisma", 14);

        tiefling.Add(rules.Layer("Tiefling"));

        tiefling.Sheet["TieflingSpellSaveDC"].Should().Be(saveDC);
        tiefling.FeatureNames().Where(name => name.StartsWith("Tiefling ")).Should().Equal(spells);
    }

    // Hellish rebuke is cast as a 2nd-level spell: 3d10 fire damage, or half on a successful Dexterity saving throw,
    // against DC 8 + 2 proficiency + 3 Charisma (14 + 2).
    [Test]
    public void HellishRebukeSaysItsDamageAndDC()
    {
        var rules = TestRulebook.Dnd5e();
        var tiefling = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 3);
        tiefling.Set("Charisma", 14);

        tiefling.Add(rules.Layer("Tiefling"));

        tiefling.DescriptionOf("Tiefling Hellish Rebuke").Should().Be(
            "Once per long rest, as a reaction when a creature you can see within 60 feet damages you, you cast hellish rebuke "
            + "as a 2nd-level spell, with Charisma: the creature makes a Dexterity saving throw against DC 13, "
            + "and takes 3d10 fire damage on a failure or half as much on a success.");
    }

    // The tiefling's spells are features, named apart from those of the spells a class can give it too.
    [Test]
    public void SpellsOfTheLegacyAndOfAClassAreListedApart()
    {
        var rules = TestRulebook.Dnd5e();
        var tiefling = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 5);

        tiefling.Add(rules.Layer("Tiefling"));
        tiefling.Add(rules.Layer("Hellish Rebuke"));
        tiefling.Add(rules.Layer("Darkness"));

        tiefling.FeatureNames().Should().Contain(["Hellish Rebuke", "Tiefling Hellish Rebuke", "Darkness", "Tiefling Darkness"]);
    }
}
