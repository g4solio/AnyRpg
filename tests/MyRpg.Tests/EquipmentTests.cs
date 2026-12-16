namespace MyRpg.Tests;

/// <summary>The equipment of the SRD 5.1 that is neither an armor nor a weapon: equipment/ besides armor.yml and weapons.yml.</summary>
public class EquipmentTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // How many layers each group has: the gear with the spellcasting focuses, the tools, and the rest.
    [TestCase("Adventuring Gear", 94)]
    [TestCase("Arcane Focus", 5)]
    [TestCase("Druidic Focus", 4)]
    [TestCase("Holy Symbol", 3)]
    [TestCase("Tool", 35)]
    [TestCase("Artisan's Tools", 17)]
    [TestCase("Gaming Set", 2)]
    [TestCase("Musical Instrument", 10)]
    [TestCase("Tool Proficiency", 37)]
    [TestCase("Mount", 9)]
    [TestCase("Tack", 7)]
    [TestCase("Land Vehicle", 5)]
    [TestCase("Water Vehicle", 6)]
    [TestCase("Lifestyle", 7)]
    public void GroupHasItsLayers(string group, int count)
    {
        _rules.Options(new Way(_ => 1, [group])).Should().HaveCount(count);
    }

    // What an item costs and weighs is about it, as the table says. An item without weight has none.
    [TestCase("Backpack", "2 gp", "5 lb")]
    [TestCase("Caltrops", "1 gp a bag of 20", "2 lb")]
    [TestCase("Iron Spikes", "1 gp for 10", "5 lb")]
    [TestCase("Candle", "1 cp", null)]
    [TestCase("Spellbook", "50 gp", "3 lb")]
    [TestCase("Thieves' Tools", "25 gp", "1 lb")]
    [TestCase("Dice Set", "1 sp", null)]
    [TestCase("Warhorse", "400 gp", null)]
    [TestCase("Galley", "30,000 gp", null)]
    [TestCase("Modest Lifestyle", "1 gp a day", null)]
    public void ItemSaysWhatItCostsAndWeighs(string item, string cost, string? weight)
    {
        var about = _rules.Layer(item).About;

        about["Cost"].Should().Be(cost);
        about.GetValueOrDefault("Weight").Should().Be(weight);
    }

    // Gear that attacks reads the sheet: Dexterity 16 (+3) and Strength 14.
    [TestCase("Acid", "+3 to hit, 2d6 acid damage.")]
    [TestCase("Holy Water", "+3 to hit, 2d6 radiant damage to a fiend or an undead.")]
    [TestCase("Block and Tackle", "With its pulleys you hoist up to 1680 pounds, four times what you can lift.")]
    public void GearReadsTheSheet(string item, string start)
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, item);
        character.Set("Strength", 14);
        character.Set("Dexterity", 16);

        character.DescriptionOf(item).Should().StartWith(start);
    }

    // Gear stacks, and neither gear nor a focus takes a hand that a weapon needs.
    [Test]
    public void GearStacksAndTakesNoHand()
    {
        var character = new Character(_rules.Layer("Base"))
            .With(_rules, "Torch").With(_rules, "Torch").With(_rules, "Wand").With(_rules, "Greatsword");

        character.Sheet.Features.Count(feature => feature.Source == "Wand").Should().Be(1);
        character.Sheet["Hands"].Should().Be(2);
        character.FailedChecks().Should().BeEmpty();
    }

    // A rogue is proficient with thieves' tools, also as a later class, and can take expertise with them:
    // Dexterity 16 (+3) and a proficiency bonus of 2. Who has no proficiency has no line.
    [Test]
    public void RogueWithThievesTools()
    {
        var rogue = new Character(_rules.Layer("Base")).WithLevels(_rules, "Rogue", 1).With(_rules, "Thieves' Tools");
        rogue.Set("Dexterity", 16);
        var wizard = new Character(_rules.Layer("Base")).WithLevels(_rules, "Wizard", 1).With(_rules, "Thieves' Tools");

        rogue.DescriptionOf("Thieves' Tools").Should().Be("+5 to pick a lock or disarm a trap.");
        wizard.FeatureNames().Should().NotContain("Thieves' Tools");

        rogue.Add(_rules.Layer("Thieves' Tools Expertise"));

        rogue.DescriptionOf("Thieves' Tools").Should().Be("+7 to pick a lock or disarm a trap.");
    }

    // The druid is proficient with the herbalism kit as the class a character starts with only.
    [Test]
    public void DruidWithAHerbalismKit()
    {
        var first = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Druid").WithLevels(_rules, "Druid", 1);
        var later = new Character(_rules.Layer("Base")).WithLevels(_rules, "Druid", 1);

        first.With(_rules, "Herbalism Kit").DescriptionOf("Herbalism Kit").Should().StartWith("You add 2 to ability checks");
        later.With(_rules, "Herbalism Kit").FeatureNames().Should().NotContain("Herbalism Kit");
    }

    // A mount brings what riding asks, and the sheet reads the Dexterity saving throw of the rider.
    [Test]
    public void FighterOnAWarhorse()
    {
        var fighter = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Fighter").WithLevels(_rules, "Fighter", 1);
        fighter.Set("Dexterity", 14);

        fighter.With(_rules, "Warhorse");

        fighter.Sheet["Mounts"].Should().Be(1);
        fighter.DescriptionOf("Staying On").Should().EndWith("DC 10 Dexterity saving throw: +2.");

        fighter.With(_rules, "Riding Horse");

        fighter.FailedChecks().Should().Equal("Equipment: No more than one mount");
    }

    // A pony is of Medium size, so it carries a Small rider only.
    [TestCase("Halfling", new string[0])]
    [TestCase("Human", new[] { "Pony: Carries only a Small rider" })]
    public void PonyCarriesASmallRider(string race, string[] failedChecks)
    {
        var rider = new Character(_rules.Layer("Base")).With(_rules, race).With(_rules, "Pony");

        rider.FailedChecks().Should().Equal(failedChecks);
    }

    // Proficiency with a kind of vehicle adds the proficiency bonus to control it.
    [Test]
    public void VehicleProficiency()
    {
        var driver = new Character(_rules.Layer("Base")).WithLevels(_rules, "Fighter", 1).With(_rules, "Cart").With(_rules, "Rowboat");

        driver.FeatureNames().Should().NotContain(["Cart", "Rowboat"]);

        driver.With(_rules, "Land Vehicles Proficiency");

        driver.DescriptionOf("Cart").Should().StartWith("You add 2 to checks");
        driver.FeatureNames().Should().NotContain("Rowboat");
    }

    [Test]
    public void OneLifestyleAtATime()
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, "Modest Lifestyle");

        character.FailedChecks().Should().BeEmpty();

        character.With(_rules, "Wealthy Lifestyle");

        character.FailedChecks().Should().Equal("Equipment: No more than one lifestyle");
    }

    // The coins are typed in by the player, as the ability scores are.
    [Test]
    public void CoinsAreTypedIn()
    {
        var character = CharacterFile.Read("""
            base: Base
            values: { GP: 15, SP: 4 }
            layers: [Backpack, Modest Lifestyle]
            """, _rules);

        character.Sheet["GP"].Should().Be(15);
        character.Sheet["SP"].Should().Be(4);
        character.Sheet["CP"].Should().Be(0);
    }
}
