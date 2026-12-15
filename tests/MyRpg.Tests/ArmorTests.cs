namespace MyRpg.Tests;

public class ArmorTests
{
    // The armor table of the SRD: the armor class with a Dexterity of 18 (+4), and with one of 8 (-1).
    [TestCase("Padded Armor", 15, 10)]
    [TestCase("Leather Armor", 15, 10)]
    [TestCase("Studded Leather Armor", 16, 11)]
    [TestCase("Hide Armor", 14, 11)]
    [TestCase("Chain Shirt", 15, 12)]
    [TestCase("Scale Mail", 16, 13)]
    [TestCase("Breastplate", 16, 13)]
    [TestCase("Half Plate Armor", 17, 14)]
    [TestCase("Ring Mail", 14, 14)]
    [TestCase("Chain Mail", 16, 16)]
    [TestCase("Splint Armor", 17, 17)]
    [TestCase("Plate Armor", 18, 18)]
    public void Table(string armor, int withDexterity18, int withDexterity8)
    {
        Wearing(armor, dexterity: 18).Sheet["AC"].Should().Be(withDexterity18);
        Wearing(armor, dexterity: 8).Sheet["AC"].Should().Be(withDexterity8);
    }

    [Test]
    public void ArmorReplacesTheFormulaWithoutArmor()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Set("Dexterity", 20);

        character.Sheet["AC"].Should().Be(15, "10 + 5 Dexterity");

        character.Add(rules.Layer("Ring Mail"));

        character.Sheet["AC"].Should().Be(14, "ring mail is 14, even when no armor would be better");
        character.Sheet.Explain("ArmorBase").Select(step => step.Source).Should().Equal("Ring Mail");

        character.Remove(rules.Layer("Ring Mail"));

        character.Sheet["AC"].Should().Be(15, "the armor is off: 10 + 5 Dexterity again");
    }

    [Test]
    public void TwoArmorsCountAsTheBetterOne()
    {
        var character = Wearing("Leather Armor", dexterity: 14);

        character.Add(TestRulebook.Dnd5e().Layer("Plate Armor"));

        character.Sheet["AC"].Should().Be(18, "plate 18 is better than leather 11 + 2, and they do not add up");
    }

    [Test]
    public void ShieldStacksOnTop()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Set("Dexterity", 14);

        character.Add(rules.Layer("Shield"));
        character.Sheet["AC"].Should().Be(14, "10 + 2 Dexterity + 2 shield");

        character.Add(rules.Layer("Chain Mail"));
        character.Sheet["AC"].Should().Be(18, "16 chain mail + 2 shield");
    }

    [Test]
    public void SecondShieldIsRefused()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Shield"));

        character.Invoking(c => c.Add(rules.Layer("Shield")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Shield' is already on the character, and it does not stack.");
    }

    [Test]
    public void HeavyArmorSlowsWhoIsNotStrongEnough()
    {
        var weak = Wearing("Chain Mail", dexterity: 10);
        weak.Set("Strength", 12);

        weak.Sheet["Speed"].Should().Be(-10, "no race, so 0 - 10: chain mail asks for a Strength of 13");

        weak.Set("Strength", 13);
        weak.Sheet["Speed"].Should().Be(0);
    }

    [Test]
    public void DwarfIsNotSlowedByHeavyArmor()
    {
        var dwarf = Wearing("Plate Armor", dexterity: 10);
        dwarf.Set("Strength", 8);
        dwarf.Add(TestRulebook.Dnd5e().Layer("Dwarf"));

        dwarf.Sheet["Speed"].Should().Be(25);
    }

    [Test]
    public void SomeArmorsHinderStealth()
    {
        Wearing("Chain Mail", dexterity: 10).FeatureNames().Should().Contain("Stealth Disadvantage");
        Wearing("Leather Armor", dexterity: 10).FeatureNames().Should().NotContain("Stealth Disadvantage");
    }

    private static Character Wearing(string armor, int dexterity)
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Set("Dexterity", dexterity);
        character.Add(rules.Layer(armor));
        return character;
    }
}
