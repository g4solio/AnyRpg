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

    // The armor table of the SRD: kind, cost and weight. How long it takes to put on and take off goes by the kind.
    [TestCase("Padded Armor", "Light", "5 gp", "8 lb")]
    [TestCase("Leather Armor", "Light", "10 gp", "10 lb")]
    [TestCase("Studded Leather Armor", "Light", "45 gp", "13 lb")]
    [TestCase("Hide Armor", "Medium", "10 gp", "12 lb")]
    [TestCase("Chain Shirt", "Medium", "50 gp", "20 lb")]
    [TestCase("Scale Mail", "Medium", "50 gp", "45 lb")]
    [TestCase("Breastplate", "Medium", "400 gp", "20 lb")]
    [TestCase("Half Plate Armor", "Medium", "750 gp", "40 lb")]
    [TestCase("Ring Mail", "Heavy", "30 gp", "40 lb")]
    [TestCase("Chain Mail", "Heavy", "75 gp", "55 lb")]
    [TestCase("Splint Armor", "Heavy", "200 gp", "60 lb")]
    [TestCase("Plate Armor", "Heavy", "1,500 gp", "65 lb")]
    public void ArmorIsWrittenAsTheTableSays(string armor, string kind, string cost, string weight)
    {
        var layer = TestRulebook.Dnd5e().Layer(armor);
        var (don, doff) = kind switch
        {
            "Light" => ("1 minute", "1 minute"),
            "Medium" => ("5 minutes", "1 minute"),
            _ => ("10 minutes", "5 minutes"),
        };

        layer.Groups.Should().Equal("Armor", $"{kind} Armor");
        layer.About.Should().Equal(new Dictionary<string, string>
        {
            ["Cost"] = cost, ["Weight"] = weight, ["Don"] = don, ["Doff"] = doff,
        });
    }

    // The shield is in no group of armor, and goes on and off with an action.
    [Test]
    public void ShieldIsWrittenAsTheTableSays()
    {
        var shield = TestRulebook.Dnd5e().Layer("Shield");

        shield.Groups.Should().BeEmpty();
        shield.About.Should().Equal(new Dictionary<string, string>
        {
            ["Cost"] = "10 gp", ["Weight"] = "6 lb", ["Don"] = "1 action", ["Doff"] = "1 action",
        });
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
        character.FailedChecks().Should().Equal("Equipment: No more than one suit of armor");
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

    // The armors made of metal. The three light ones are of cloth and leather, and hide of furs and pelts.
    [TestCase("Padded Armor", 0)]
    [TestCase("Leather Armor", 0)]
    [TestCase("Studded Leather Armor", 0)]
    [TestCase("Hide Armor", 0)]
    [TestCase("Chain Shirt", 1)]
    [TestCase("Scale Mail", 1)]
    [TestCase("Breastplate", 1)]
    [TestCase("Half Plate Armor", 1)]
    [TestCase("Ring Mail", 1)]
    [TestCase("Chain Mail", 1)]
    [TestCase("Splint Armor", 1)]
    [TestCase("Plate Armor", 1)]
    [TestCase("Shield", 0)]
    public void WearingMetal(string armor, int metal)
    {
        Wearing(armor, dexterity: 10).Sheet["WearingMetal"].Should().Be(metal);
    }

    // Druids will not wear armor made of metal. The check stops nothing: the sheet lists it, and the armor still counts.
    // Whether a shield is made of metal, the sheet cannot tell: that stays in words.
    [TestCase("Chain Mail", true)]
    [TestCase("Scale Mail", true)]
    [TestCase("Hide Armor", false)]
    [TestCase("Leather Armor", false)]
    [TestCase("Shield", false)]
    public void DruidWearsNoMetal(string armor, bool fails)
    {
        var rules = TestRulebook.Dnd5e();
        var druid = new Character(rules.Layer("Base")).WithFirstClass(rules, "Druid").WithLevels(rules, "Druid", 1);

        druid.With(rules, armor);

        druid.FailedChecks().Should().Equal(fails ? ["Druid 1: A druid wears no metal"] : []);
    }

    // Mithral is a metal too, light as it is.
    [Test]
    public void DruidWearsNoMithral()
    {
        var rules = TestRulebook.Dnd5e();
        var druid = new Character(rules.Layer("Base")).WithFirstClass(rules, "Druid").WithLevels(rules, "Druid", 1);

        druid.With(rules, "Mithral Armor");
        druid.Choose(druid.ChoiceNamed("Armor"), rules.Layer("Chain Shirt"));

        druid.FailedChecks().Should().Equal("Druid 1: A druid wears no metal");
    }

    // Mithral armor has no Strength requirement and gives no disadvantage on Stealth. The plain armor keeps both:
    // a human of Strength 8 walks 30 feet, and 20 in a heavy armor that asks for 13 or 15.
    // These are the six armors that hinder Stealth and can be mithral: padded armor is light, so it cannot.
    [TestCase("Scale Mail", 14, 30)]
    [TestCase("Half Plate Armor", 15, 30)]
    [TestCase("Ring Mail", 14, 30)]
    [TestCase("Chain Mail", 16, 20)]
    [TestCase("Splint Armor", 17, 20)]
    [TestCase("Plate Armor", 18, 20)]
    public void MithralHindersNeitherStealthNorSpeed(string armor, int ac, int plainSpeed)
    {
        var rules = TestRulebook.Dnd5e();
        var plain = WeakHuman(rules).With(rules, armor);
        var mithral = WeakHuman(rules).With(rules, "Mithral Armor");

        mithral.Choose(mithral.ChoiceNamed("Armor"), rules.Layer(armor));

        mithral.Sheet["WearingMithral"].Should().Be(1);
        mithral.Sheet["AC"].Should().Be(ac);
        mithral.Sheet["Speed"].Should().Be(30, "mithral asks for no Strength");
        mithral.FeatureNames().Should().Contain("Mithral").And.NotContain("Stealth Disadvantage");
        plain.Sheet["Speed"].Should().Be(plainSpeed);
        plain.FeatureNames().Should().Contain("Stealth Disadvantage");
    }

    // A monster wears armor too, and has no equipment: the armor works without it.
    [TestCase("Plate Armor", 18)]
    [TestCase("Scale Mail", 16)]
    public void MonsterInArmor(string armor, int ac)
    {
        var rules = TestRulebook.Dnd5e();
        var monster = new Character(rules.Layer("Monster")).With(rules, armor);
        monster.Set("Strength", 18);
        monster.Set("Dexterity", 14);

        monster.Sheet["AC"].Should().Be(ac);
        monster.Sheet["WearingMetal"].Should().Be(1);
        monster.FeatureNames().Should().Contain("Stealth Disadvantage");
    }

    // The armor proficiencies of each class of the SRD 5.1: as the class a character starts with,
    // and as one it takes later (here with no first class at all), which gives what the table of multiclassing says.
    [TestCase("Barbarian", "Light, Medium, Shield", "Shield")]
    [TestCase("Bard", "Light", "Light")]
    [TestCase("Cleric", "Light, Medium, Shield", "Light, Medium, Shield")]
    [TestCase("Druid", "Light, Medium, Shield", "Light, Medium, Shield")]
    [TestCase("Fighter", "Light, Medium, Heavy, Shield", "Light, Medium, Shield")]
    [TestCase("Monk", "", "")]
    [TestCase("Paladin", "Light, Medium, Heavy, Shield", "Light, Medium, Shield")]
    [TestCase("Ranger", "Light, Medium, Shield", "Light, Medium, Shield")]
    [TestCase("Rogue", "Light", "Light")]
    [TestCase("Sorcerer", "", "")]
    [TestCase("Warlock", "Light", "Light")]
    [TestCase("Wizard", "", "")]
    public void ClassProficiency(string className, string asFirstClass, string asLaterClass)
    {
        var rules = TestRulebook.Dnd5e();
        var first = new Character(rules.Layer("Base")).WithFirstClass(rules, className).WithLevels(rules, className, 1);
        var later = new Character(rules.Layer("Base")).WithLevels(rules, className, 1);

        ProficientWith(first).Should().Equal(Kinds(asFirstClass), "as the first class");
        ProficientWith(later).Should().Equal(Kinds(asLaterClass), "as a later class");
    }

    [Test]
    public void LifeDomainGivesHeavyArmor()
    {
        var rules = TestRulebook.Dnd5e();
        var cleric = new Character(rules.Layer("Base")).WithLevels(rules, "Cleric", 1);
        cleric.Choose(cleric.ChoiceNamed("Divine Domain"), rules.Layer("Life Domain"));

        ProficientWith(cleric).Should().Equal("Light", "Medium", "Heavy", "Shield");
    }

    // An armor, or a shield, worn without proficiency says what that costs. A wizard is proficient with neither.
    [TestCase("Leather Armor")]
    [TestCase("Half Plate Armor")]
    [TestCase("Plate Armor")]
    [TestCase("Shield")]
    public void WithoutProficiency(string armor)
    {
        var rules = TestRulebook.Dnd5e();
        var wizard = new Character(rules.Layer("Base")).WithFirstClass(rules, "Wizard").WithLevels(rules, "Wizard", 1);
        var fighter = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 1);

        wizard.With(rules, armor).FeatureNames().Should().Contain("Without Proficiency");
        fighter.With(rules, armor).FeatureNames().Should().NotContain("Without Proficiency");
    }

    [Test]
    public void ShieldTakesAHand()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base")).With(rules, "Shield").With(rules, "Longsword");

        character.Sheet["Hands"].Should().Be(2);
        character.FeatureNames().Should().NotContain("Longsword in two hands");
    }

    // The kinds of armor the character is proficient with, with the shield, in the order of the table.
    private static string[] ProficientWith(Character character) =>
        ArmorKinds.Where(kind => character.Sheet[kind == "Shield" ? "ShieldProficiency" : $"{kind}ArmorProficiency"] == 1).ToArray();

    private static readonly string[] ArmorKinds = ["Light", "Medium", "Heavy", "Shield"];

    private static string[] Kinds(string kinds) => kinds.Split(", ", StringSplitOptions.RemoveEmptyEntries);

    private static Character Wearing(string armor, int dexterity)
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base"));
        character.Set("Dexterity", dexterity);
        character.Add(rules.Layer(armor));
        return character;
    }

    // A human too weak for heavy armor, Strength 8, with Dexterity 10 (+0).
    private static Character WeakHuman(Rulebook rules)
    {
        var human = new Character(rules.Layer("Base")).With(rules, "Human");
        human.Set("Strength", 8);
        human.Set("Dexterity", 10);
        return human;
    }
}
