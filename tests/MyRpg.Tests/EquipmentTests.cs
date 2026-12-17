namespace MyRpg.Tests;

/// <summary>The equipment of the SRD 5.1 that is neither an armor nor a weapon: equipment/ besides armor.yml and weapons.yml.</summary>
public class EquipmentTests
{
    // The adventuring gear table of the SRD 5.1, in its order: name, cost and weight, "-" where it has none.
    // Left out: the ammunition and the potion of healing. Where the API differs from the SRD text, the SRD wins:
    // caltrops are 1 gp for a bag of 20, and iron spikes 1 gp for 10.
    public static readonly Item[] Gear =
    [
        new("Abacus", "2 gp", "2 lb"),
        new("Acid", "25 gp", "1 lb"),
        new("Alchemist's Fire", "50 gp", "1 lb"),
        new("Antitoxin", "50 gp", "-"),
        new("Crystal", "10 gp", "1 lb"),
        new("Orb", "20 gp", "3 lb"),
        new("Rod", "10 gp", "2 lb"),
        new("Staff", "5 gp", "4 lb"),
        new("Wand", "10 gp", "1 lb"),
        new("Backpack", "2 gp", "5 lb"),
        new("Ball Bearings", "1 gp", "2 lb"),
        new("Barrel", "2 gp", "70 lb"),
        new("Basket", "4 sp", "2 lb"),
        new("Bedroll", "1 gp", "7 lb"),
        new("Bell", "1 gp", "-"),
        new("Blanket", "5 sp", "3 lb"),
        new("Block and Tackle", "1 gp", "5 lb"),
        new("Book", "25 gp", "5 lb"),
        new("Glass Bottle", "2 gp", "2 lb"),
        new("Bucket", "5 cp", "2 lb"),
        new("Caltrops", "1 gp", "2 lb"),
        new("Candle", "1 cp", "-"),
        new("Crossbow Bolt Case", "1 gp", "1 lb"),
        new("Map or Scroll Case", "1 gp", "1 lb"),
        new("Chain", "5 gp", "10 lb"),
        new("Chalk", "1 cp", "-"),
        new("Chest", "5 gp", "25 lb"),
        new("Climber's Kit", "25 gp", "12 lb"),
        new("Common Clothes", "5 sp", "3 lb"),
        new("Costume", "5 gp", "4 lb"),
        new("Fine Clothes", "15 gp", "6 lb"),
        new("Traveler's Clothes", "2 gp", "4 lb"),
        new("Component Pouch", "25 gp", "2 lb"),
        new("Crowbar", "2 gp", "5 lb"),
        new("Sprig of Mistletoe", "1 gp", "-"),
        new("Totem", "1 gp", "-"),
        new("Wooden Staff", "5 gp", "4 lb"),
        new("Yew Wand", "10 gp", "1 lb"),
        new("Fishing Tackle", "1 gp", "4 lb"),
        new("Flask or Tankard", "2 cp", "1 lb"),
        new("Grappling Hook", "2 gp", "4 lb"),
        new("Hammer", "1 gp", "3 lb"),
        new("Sledgehammer", "2 gp", "10 lb"),
        new("Healer's Kit", "5 gp", "3 lb"),
        new("Amulet", "5 gp", "1 lb"),
        new("Emblem", "5 gp", "-"),
        new("Reliquary", "5 gp", "2 lb"),
        new("Holy Water", "25 gp", "1 lb"),
        new("Hourglass", "25 gp", "1 lb"),
        new("Hunting Trap", "5 gp", "25 lb"),
        new("Ink", "10 gp", "-"),
        new("Ink Pen", "2 cp", "-"),
        new("Jug or Pitcher", "2 cp", "4 lb"),
        new("10-Foot Ladder", "1 sp", "25 lb"),
        new("Lamp", "5 sp", "1 lb"),
        new("Bullseye Lantern", "10 gp", "2 lb"),
        new("Hooded Lantern", "5 gp", "2 lb"),
        new("Lock", "10 gp", "1 lb"),
        new("Magnifying Glass", "100 gp", "-"),
        new("Manacles", "2 gp", "6 lb"),
        new("Mess Kit", "2 sp", "1 lb"),
        new("Steel Mirror", "5 gp", "1/2 lb"),
        new("Oil", "1 sp", "1 lb"),
        new("Paper", "2 sp", "-"),
        new("Parchment", "1 sp", "-"),
        new("Perfume", "5 gp", "-"),
        new("Miner's Pick", "2 gp", "10 lb"),
        new("Piton", "5 cp", "1/4 lb"),
        new("Basic Poison", "100 gp", "-"),
        new("10-Foot Pole", "5 cp", "7 lb"),
        new("Iron Pot", "2 gp", "10 lb"),
        new("Pouch", "5 sp", "1 lb"),
        new("Quiver", "1 gp", "1 lb"),
        new("Portable Ram", "4 gp", "35 lb"),
        new("Rations", "5 sp", "2 lb"),
        new("Robes", "1 gp", "4 lb"),
        new("Hempen Rope", "1 gp", "10 lb"),
        new("Silk Rope", "10 gp", "5 lb"),
        new("Sack", "1 cp", "1/2 lb"),
        new("Merchant's Scale", "5 gp", "3 lb"),
        new("Sealing Wax", "5 sp", "-"),
        new("Shovel", "2 gp", "5 lb"),
        new("Signal Whistle", "5 cp", "-"),
        new("Signet Ring", "5 gp", "-"),
        new("Soap", "2 cp", "-"),
        new("Spellbook", "50 gp", "3 lb"),
        new("Iron Spikes", "1 gp", "5 lb"),
        new("Spyglass", "1,000 gp", "1 lb"),
        new("Two-Person Tent", "2 gp", "20 lb"),
        new("Tinderbox", "5 sp", "1 lb"),
        new("Torch", "1 cp", "1 lb"),
        new("Vial", "1 gp", "-"),
        new("Waterskin", "2 sp", "5 lb"),
        new("Whetstone", "1 cp", "1 lb"),
    ];

    // The tools table of the SRD 5.1, in its order. The costs of the artisan's tools are those of the API,
    // which another copy of the SRD 5.1 (open5e) confirms.
    public static readonly Item[] Tools =
    [
        new("Alchemist's Supplies", "50 gp", "8 lb"),
        new("Brewer's Supplies", "20 gp", "9 lb"),
        new("Calligrapher's Supplies", "10 gp", "5 lb"),
        new("Carpenter's Tools", "8 gp", "6 lb"),
        new("Cartographer's Tools", "15 gp", "6 lb"),
        new("Cobbler's Tools", "5 gp", "5 lb"),
        new("Cook's Utensils", "1 gp", "8 lb"),
        new("Glassblower's Tools", "30 gp", "5 lb"),
        new("Jeweler's Tools", "25 gp", "2 lb"),
        new("Leatherworker's Tools", "5 gp", "5 lb"),
        new("Mason's Tools", "10 gp", "8 lb"),
        new("Painter's Supplies", "10 gp", "5 lb"),
        new("Potter's Tools", "10 gp", "3 lb"),
        new("Smith's Tools", "20 gp", "8 lb"),
        new("Tinker's Tools", "50 gp", "10 lb"),
        new("Weaver's Tools", "1 gp", "5 lb"),
        new("Woodcarver's Tools", "1 gp", "5 lb"),
        new("Disguise Kit", "25 gp", "3 lb"),
        new("Forgery Kit", "15 gp", "5 lb"),
        new("Dice Set", "1 sp", "-"),
        new("Playing Card Set", "5 sp", "-"),
        new("Herbalism Kit", "5 gp", "3 lb"),
        new("Bagpipes", "30 gp", "6 lb"),
        new("Drum", "6 gp", "3 lb"),
        new("Dulcimer", "25 gp", "10 lb"),
        new("Flute", "2 gp", "1 lb"),
        new("Lute", "35 gp", "2 lb"),
        new("Lyre", "30 gp", "2 lb"),
        new("Horn", "3 gp", "2 lb"),
        new("Pan Flute", "12 gp", "2 lb"),
        new("Shawm", "2 gp", "1 lb"),
        new("Viol", "30 gp", "1 lb"),
        new("Navigator's Tools", "25 gp", "2 lb"),
        new("Poisoner's Kit", "50 gp", "2 lb"),
        new("Thieves' Tools", "25 gp", "1 lb"),
    ];

    // The table of tack, harness and drawn vehicles of the SRD 5.1, in its two groups. The exotic saddle weighs 40 lb there,
    // 50 lb in the API. Barding and stabling have no layer.
    public static readonly Item[] Tack =
    [
        new("Bit and Bridle", "2 gp", "1 lb"),
        new("Animal Feed", "5 cp", "10 lb"),
        new("Exotic Saddle", "60 gp", "40 lb"),
        new("Military Saddle", "20 gp", "30 lb"),
        new("Pack Saddle", "5 gp", "15 lb"),
        new("Riding Saddle", "10 gp", "25 lb"),
        new("Saddlebags", "4 gp", "8 lb"),
    ];

    public static readonly Item[] LandVehicles =
    [
        new("Carriage", "100 gp", "600 lb"),
        new("Cart", "15 gp", "200 lb"),
        new("Chariot", "250 gp", "100 lb"),
        new("Sled", "20 gp", "300 lb"),
        new("Wagon", "35 gp", "400 lb"),
    ];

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
    [TestCase("Artisan's Tools Proficiency", 17)]
    [TestCase("Gaming Set Proficiency", 2)]
    [TestCase("Musical Instrument Proficiency", 10)]
    [TestCase("Vehicle Proficiency", 2)]
    [TestCase("Mount", 9)]
    [TestCase("Tack", 7)]
    [TestCase("Land Vehicle", 5)]
    [TestCase("Water Vehicle", 6)]
    [TestCase("Lifestyle", 7)]
    public void GroupHasItsLayers(string group, int count)
    {
        _rules.Options(new Way(_ => 1, [group])).Should().HaveCount(count);
    }

    // What an item costs and weighs is about it, as its table says, and it is in the group of its table.
    // An item the table gives no weight has none.
    [TestCaseSource(nameof(Gear))]
    public void GearIsWrittenAsTheTableSays(Item item) => WrittenAsTheTableSays(item, "Adventuring Gear");

    [TestCaseSource(nameof(Tools))]
    public void ToolIsWrittenAsTheTableSays(Item tool) => WrittenAsTheTableSays(tool, "Tool");

    [TestCaseSource(nameof(Tack))]
    public void TackIsWrittenAsTheTableSays(Item tack) => WrittenAsTheTableSays(tack, "Tack");

    [TestCaseSource(nameof(LandVehicles))]
    public void LandVehicleIsWrittenAsTheTableSays(Item vehicle) => WrittenAsTheTableSays(vehicle, "Land Vehicle");

    // Where the table sells more than one, or by the day, the cost says so.
    [TestCase("Ball Bearings", "1 gp a bag of 1,000")]
    [TestCase("Caltrops", "1 gp a bag of 20")]
    [TestCase("Iron Spikes", "1 gp for 10")]
    [TestCase("Hempen Rope", "1 gp for 50 feet")]
    [TestCase("Rations", "5 sp a day")]
    [TestCase("Animal Feed", "5 cp a day")]
    public void CostSaysWhatItBuys(string item, string cost)
    {
        _rules.Layer(item).About["Cost"].Should().Be(cost);
    }

    // The mounts table of the SRD 5.1: what each costs, its speed and its carrying capacity. Each counts as one mount.
    [TestCase("Camel", "50 gp", "50 feet", "480 lb")]
    [TestCase("Donkey", "8 gp", "40 feet", "420 lb")]
    [TestCase("Mule", "8 gp", "40 feet", "420 lb")]
    [TestCase("Elephant", "200 gp", "40 feet", "1,320 lb")]
    [TestCase("Draft Horse", "50 gp", "40 feet", "540 lb")]
    [TestCase("Riding Horse", "75 gp", "60 feet", "480 lb")]
    [TestCase("Mastiff", "25 gp", "40 feet", "195 lb")]
    [TestCase("Pony", "30 gp", "40 feet", "225 lb")]
    [TestCase("Warhorse", "400 gp", "60 feet", "540 lb")]
    public void MountIsWrittenAsTheTableSays(string mount, string cost, string speed, string carryingCapacity)
    {
        _rules.Layer(mount).About.Should().Equal(new Dictionary<string, string>
        {
            ["Cost"] = cost, ["Speed"] = speed, ["Carrying Capacity"] = carryingCapacity,
        });
        _rules.CharacterWith(mount).Sheet["Mounts"].Should().Be(1);
    }

    // The waterborne vehicles table of the SRD 5.1: what each costs, and its speed.
    [TestCase("Galley", "30,000 gp", "4 miles an hour")]
    [TestCase("Keelboat", "3,000 gp", "1 mile an hour")]
    [TestCase("Longship", "10,000 gp", "3 miles an hour")]
    [TestCase("Rowboat", "50 gp", "1 1/2 miles an hour")]
    [TestCase("Sailing Ship", "10,000 gp", "2 miles an hour")]
    [TestCase("Warship", "25,000 gp", "2 1/2 miles an hour")]
    public void WaterVehicleIsWrittenAsTheTableSays(string vehicle, string cost, string speed)
    {
        var about = _rules.Layer(vehicle).About;

        about["Cost"].Should().Be(cost);
        about["Speed"].Should().Be(speed);
    }

    // The lifestyle expenses table of the SRD 5.1: the price of a day. Each counts as one lifestyle.
    [TestCase("Wretched Lifestyle", "nothing")]
    [TestCase("Squalid Lifestyle", "1 sp a day")]
    [TestCase("Poor Lifestyle", "2 sp a day")]
    [TestCase("Modest Lifestyle", "1 gp a day")]
    [TestCase("Comfortable Lifestyle", "2 gp a day")]
    [TestCase("Wealthy Lifestyle", "4 gp a day")]
    [TestCase("Aristocratic Lifestyle", "10 gp a day at least")]
    public void LifestyleCostsWhatTheTableSays(string lifestyle, string cost)
    {
        _rules.Layer(lifestyle).About["Cost"].Should().Be(cost);
        _rules.CharacterWith(lifestyle).Sheet["Lifestyles"].Should().Be(1);
    }

    // Gear that attacks, lifts or breaks a door reads the sheet: Dexterity 16 (+3) and Strength 14 (+2).
    [TestCase("Acid", "+3 to hit, 2d6 acid damage.")]
    [TestCase("Holy Water", "+3 to hit, 2d6 radiant damage to a fiend or an undead.")]
    [TestCase("Block and Tackle", "With its pulleys you hoist up to 1680 pounds, four times what you can lift.")]
    [TestCase("Portable Ram", "You have +6 on the Strength check to break down a door with it, and advantage too while another creature helps you.")]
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

    // Each tool has a proficiency of its own, named after it: with it the tool's line adds the proficiency bonus,
    // 2 for a fighter of level 1, and without it the tool has no line. Thieves' tools add Dexterity too, here 10 (+0).
    [TestCaseSource(nameof(Tools))]
    public void ToolProficiencyAddsTheBonus(Item tool)
    {
        var fighter = new Character(_rules.Layer("Base")).WithLevels(_rules, "Fighter", 1).With(_rules, tool.Name);
        fighter.Set("Dexterity", 10);

        fighter.FeatureNames().Should().NotContain(tool.Name);

        fighter.With(_rules, $"{tool.Name} Proficiency");

        fighter.DescriptionOf(tool.Name).Should().Contain(tool.Name == "Thieves' Tools" ? "+2 to pick a lock" : "add 2 to ability checks");
    }

    // A check with a tool is an ability check, so the stone of good luck adds its 1 to the line of every tool.
    [TestCaseSource(nameof(Tools))]
    public void ToolLineAddsTheStoneOfGoodLuck(Item tool)
    {
        var fighter = new Character(_rules.Layer("Base")).WithLevels(_rules, "Fighter", 1)
            .With(_rules, tool.Name).With(_rules, $"{tool.Name} Proficiency").With(_rules, "Stone of Good Luck");
        fighter.Set("Dexterity", 10);

        fighter.DescriptionOf(tool.Name).Should().Contain(tool.Name == "Thieves' Tools" ? "+3 to pick a lock" : "add 3 to ability checks");
    }

    // A bard can cast through a musical instrument as through a spellcasting focus, proficient with it or not.
    [TestCase("Bagpipes")]
    [TestCase("Drum")]
    [TestCase("Dulcimer")]
    [TestCase("Flute")]
    [TestCase("Lute")]
    [TestCase("Lyre")]
    [TestCase("Horn")]
    [TestCase("Pan Flute")]
    [TestCase("Shawm")]
    [TestCase("Viol")]
    public void MusicalInstrumentIsABardsFocus(string instrument)
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, instrument);

        character.DescriptionOf("Spellcasting Focus").Should().StartWith("A bard can cast through it");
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

    // A pony is of Medium size, so it carries a Small rider only: a halfling or a gnome.
    [TestCase("Halfling", new string[0])]
    [TestCase("Gnome", new string[0])]
    [TestCase("Human", new[] { "Pony: Carries only a Small rider" })]
    public void PonyCarriesASmallRider(string race, string[] failedChecks)
    {
        var rider = new Character(_rules.Layer("Base")).With(_rules, race).With(_rules, "Pony");

        rider.FailedChecks().Should().Equal(failedChecks);
    }

    // Proficiency with a kind of vehicle adds the proficiency bonus to control each vehicle of that kind.
    // Such a check is an ability check, so the stone of good luck adds its 1 too.
    [TestCase("Carriage", "Land", "Water")]
    [TestCase("Cart", "Land", "Water")]
    [TestCase("Chariot", "Land", "Water")]
    [TestCase("Sled", "Land", "Water")]
    [TestCase("Wagon", "Land", "Water")]
    [TestCase("Galley", "Water", "Land")]
    [TestCase("Keelboat", "Water", "Land")]
    [TestCase("Longship", "Water", "Land")]
    [TestCase("Rowboat", "Water", "Land")]
    [TestCase("Sailing Ship", "Water", "Land")]
    [TestCase("Warship", "Water", "Land")]
    public void VehicleProficiency(string vehicle, string kind, string otherKind)
    {
        var driver = new Character(_rules.Layer("Base")).WithLevels(_rules, "Fighter", 1).With(_rules, vehicle);

        driver.FeatureNames().Should().NotContain(vehicle);

        driver.With(_rules, $"{otherKind} Vehicles Proficiency");
        driver.FeatureNames().Should().NotContain(vehicle);

        driver.With(_rules, $"{kind} Vehicles Proficiency");
        driver.DescriptionOf(vehicle).Should().StartWith("You add 2 to checks");

        driver.With(_rules, "Stone of Good Luck");
        driver.DescriptionOf(vehicle).Should().StartWith("You add 3 to checks");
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

    // A cost can go on to say what it buys, like "1 gp a bag of 20", and a weight how it is weighed, like "5 lb when full".
    private void WrittenAsTheTableSays(Item item, string group)
    {
        var layer = _rules.Layer(item.Name);

        layer.Groups.Should().Contain(group);
        layer.About["Cost"].Should().StartWith(item.Cost);
        if (item.Weight == "-")
            layer.About.Should().NotContainKey("Weight");
        else
            layer.About["Weight"].Should().StartWith(item.Weight);
    }

    /// <summary>A row of an equipment table of the SRD: "-" where it gives no weight.</summary>
    public record Item(string Name, string Cost, string Weight)
    {
        public override string ToString() => Name;
    }
}
