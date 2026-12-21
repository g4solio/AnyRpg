using System.Globalization;
using AnyRpg.Cli;

namespace AnyRpg.Tests;

/// <summary>
/// The monsters of the SRD 5.1, in rules/dnd5e/monsters. Each one is read from its file in characters/dnd5e/monsters,
/// and its sheet is held against its stat block.
/// </summary>
public class MonsterTests
{
    // The stat blocks of the SRD 5.1, as it writes them: the file of the monster, its challenge rating, experience points,
    // proficiency bonus, armor class, hit points and six scores, then its speeds, saving throws, skills and senses.
    // A saving throw or a skill the stat block does not list has no proficiency.
    public static readonly StatBlock[] StatBlocks =
    [
        new("goblin", "1/4", 50, 2, 15, 7, [8, 14, 10, 10, 8, 8], "30 ft.", "", "Stealth +6",
            "darkvision 60 ft., passive Perception 9"),
        new("kobold", "1/8", 25, 2, 12, 5, [7, 15, 9, 8, 7, 8], "30 ft.", "", "",
            "darkvision 60 ft., passive Perception 8"),
        new("orc", "1/2", 100, 2, 13, 15, [16, 12, 16, 7, 11, 10], "30 ft.", "", "Intimidation +2",
            "darkvision 60 ft., passive Perception 10"),
        new("skeleton", "1/4", 50, 2, 13, 13, [10, 14, 15, 6, 8, 5], "30 ft.", "", "",
            "darkvision 60 ft., passive Perception 9"),
        new("zombie", "1/4", 50, 2, 8, 22, [13, 6, 16, 3, 6, 5], "20 ft.", "Wis +0", "",
            "darkvision 60 ft., passive Perception 8"),
        new("shadow", "1/2", 100, 2, 12, 16, [6, 14, 13, 6, 10, 8], "40 ft.", "", "Stealth +4",
            "darkvision 60 ft., passive Perception 10"),
        new("swarm-of-rats", "1/4", 50, 2, 10, 24, [9, 11, 9, 2, 10, 3], "30 ft.", "", "",
            "darkvision 30 ft., passive Perception 10"),
        new("ogre", "2", 450, 2, 11, 59, [19, 8, 16, 5, 7, 7], "40 ft.", "", "",
            "darkvision 60 ft., passive Perception 8"),
        new("owlbear", "3", 700, 2, 13, 59, [20, 12, 17, 3, 12, 7], "40 ft.", "", "Perception +3",
            "darkvision 60 ft., passive Perception 13"),
        new("gelatinous-cube", "2", 450, 2, 6, 84, [14, 3, 20, 1, 6, 1], "15 ft.", "", "",
            "blindsight 60 ft., passive Perception 8"),
        new("mimic", "2", 450, 2, 12, 58, [17, 12, 15, 5, 13, 8], "15 ft.", "", "Stealth +5",
            "darkvision 60 ft., passive Perception 11"),
        new("werewolf", "3", 700, 2, 11, 58, [15, 13, 14, 10, 11, 10], "30 ft.", "", "Perception +4, Stealth +3",
            "passive Perception 14"),
        new("troll", "5", 1800, 3, 15, 84, [18, 13, 20, 7, 9, 7], "30 ft.", "", "Perception +2",
            "darkvision 60 ft., passive Perception 12"),
        new("medusa", "6", 2300, 3, 15, 127, [10, 15, 16, 12, 13, 15], "30 ft.", "",
            "Deception +5, Insight +4, Perception +4, Stealth +5", "darkvision 60 ft., passive Perception 14"),
        new("hydra", "8", 3900, 3, 15, 172, [20, 12, 20, 2, 10, 7], "30 ft., swim 30 ft.", "", "Perception +6",
            "darkvision 60 ft., passive Perception 16"),
        new("vampire", "13", 10000, 5, 16, 144, [18, 18, 18, 17, 15, 18], "30 ft.", "Dex +9, Wis +7, Cha +9",
            "Perception +7, Stealth +9", "darkvision 120 ft., passive Perception 17"),
        new("adult-red-dragon", "17", 18000, 6, 19, 256, [27, 10, 25, 16, 13, 21], "40 ft., climb 40 ft., fly 80 ft.",
            "Dex +6, Con +13, Wis +7, Cha +11", "Perception +13, Stealth +6",
            "blindsight 60 ft., darkvision 120 ft., passive Perception 23"),
        new("ancient-red-dragon", "24", 62000, 7, 22, 546, [30, 10, 29, 18, 15, 23], "40 ft., climb 40 ft., fly 80 ft.",
            "Dex +7, Con +16, Wis +9, Cha +13", "Perception +16, Stealth +7",
            "blindsight 60 ft., darkvision 120 ft., passive Perception 26"),
        new("pit-fiend", "20", 25000, 6, 19, 300, [26, 14, 24, 22, 18, 24], "30 ft., fly 60 ft.",
            "Dex +8, Con +13, Wis +10", "", "truesight 120 ft., passive Perception 14"),
        new("lich", "21", 33000, 7, 17, 135, [11, 16, 16, 20, 14, 16], "30 ft.", "Con +10, Int +12, Wis +9",
            "Arcana +18, History +12, Insight +9, Perception +9", "truesight 120 ft., passive Perception 19"),
        new("kraken", "23", 50000, 7, 18, 472, [30, 11, 25, 22, 18, 20], "20 ft., swim 60 ft.",
            "Str +17, Dex +7, Con +14, Int +13, Wis +11", "", "truesight 120 ft., passive Perception 14"),
        new("tarrasque", "30", 155000, 9, 25, 676, [30, 11, 30, 3, 11, 11], "40 ft.", "Int +5, Wis +9, Cha +9", "",
            "blindsight 120 ft., passive Perception 10"),
        new("homunculus", "0", 10, 2, 13, 5, [4, 15, 11, 10, 10, 7], "20 ft., fly 40 ft.", "", "",
            "darkvision 60 ft., passive Perception 10"),
        new("flying-sword", "1/4", 50, 2, 17, 17, [12, 15, 11, 1, 5, 1], "0 ft., fly 50 ft.", "Dex +4", "",
            "blindsight 60 ft., passive Perception 7"),
        // The AC of 15 the stat block gives with mage armor: the mage's character file adds Under Mage Armor.
        new("mage", "6", 2300, 3, 15, 40, [9, 14, 11, 17, 12, 11], "30 ft.", "Int +6, Wis +4", "Arcana +6, History +6",
            "passive Perception 11"),
        new("knight", "3", 700, 2, 18, 52, [16, 11, 14, 11, 11, 15], "30 ft.", "Con +4, Wis +2", "",
            "passive Perception 10"),
        new("hill-giant", "5", 1800, 3, 13, 105, [21, 8, 19, 5, 9, 6], "40 ft.", "", "Perception +2",
            "passive Perception 12"),
        new("mummy-lord", "15", 13000, 5, 17, 97, [18, 10, 17, 11, 18, 16], "20 ft.", "Con +8, Int +5, Wis +9, Cha +8",
            "History +5, Religion +5", "darkvision 60 ft., passive Perception 14"),
    ];

    // The speeds a stat block can list after the walking one, and the ways to see it can list before the passive Perception.
    private static readonly string[] OtherSpeeds = ["climb", "fly", "swim"];
    private static readonly string[] Sights = ["blindsight", "darkvision", "truesight"];

    // The sizes a stat block names, in the order SizeCategory counts them: 0 Tiny to 5 Gargantuan.
    private static readonly string[] Sizes = ["Tiny", "Small", "Medium", "Large", "Huge", "Gargantuan"];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    [TestCaseSource(nameof(StatBlocks))]
    public void Challenge(StatBlock block)
    {
        var sheet = Load(block.File).Sheet;

        sheet["CR"].Should().Be(block.ChallengeRating);
        sheet["ChallengeXP"].Should().Be(block.XP);
        sheet["Proficiency"].Should().Be(block.Proficiency);
        sheet.Defines("XP").Should().BeFalse("XP is the experience a character has earned");
    }

    [TestCaseSource(nameof(StatBlocks))]
    public void ArmorClassHitPointsAndScores(StatBlock block)
    {
        var sheet = Load(block.File).Sheet;

        sheet["AC"].Should().Be(block.AC);
        sheet["HP"].Should().Be(block.HP);
        TestCharacters.Abilities.Select(ability => (int)sheet[ability]).Should().Equal(block.Scores);
    }

    // The walking speed, and only the other speeds the stat block lists.
    [TestCaseSource(nameof(StatBlocks))]
    public void Speeds(StatBlock block)
    {
        var sheet = Load(block.File).Sheet;
        var speeds = Listed(block.Speed);

        sheet["Speed"].Should().Be(speeds[""]);
        foreach (var speed in OtherSpeeds)
            sheet.ValueOrZero(Capitalized(speed) + "Speed").Should().Be(speeds.GetValueOrDefault(speed));
    }

    [TestCaseSource(nameof(StatBlocks))]
    public void SavingThrows(StatBlock block)
    {
        var sheet = Load(block.File).Sheet;
        var saves = Listed(block.Saves);

        foreach (var ability in TestCharacters.Abilities)
        {
            var listed = saves.TryGetValue(ability[..3], out var bonus);

            sheet[$"{ability}SaveProficiency"].Should().Be(listed ? 1 : 0, ability);
            sheet[$"{ability}Save"].Should().Be(listed ? bonus : sheet[$"{ability}Mod"], ability);
        }
    }

    [TestCaseSource(nameof(StatBlocks))]
    public void Skills(StatBlock block)
    {
        var sheet = Load(block.File).Sheet;
        var skills = Listed(block.Skills);

        foreach (var skill in TestCharacters.Skills)
        {
            if (skills.TryGetValue(skill, out var bonus))
                sheet[skill].Should().Be(bonus, skill);
            else
                sheet[$"{skill}Proficiency"].Should().Be(0, skill);
        }
    }

    // The senses the stat block lists, and no other.
    [TestCaseSource(nameof(StatBlocks))]
    public void SensesAndPassivePerception(StatBlock block)
    {
        var sheet = Load(block.File).Sheet;
        var senses = Listed(block.Senses);

        sheet["PassivePerception"].Should().Be(senses["passivePerception"]);
        foreach (var sight in Sights)
            sheet.ValueOrZero(Capitalized(sight)).Should().Be(senses.GetValueOrDefault(sight), sight);
    }

    // The size its type names, like Small for a "Small humanoid (goblinoid)". A Small or a Tiny monster is Small to a heavy weapon.
    [TestCaseSource(nameof(StatBlocks))]
    public void Size(StatBlock block)
    {
        var monster = Load(block.File);
        var size = Array.IndexOf(Sizes, monster.Layers[0].About["Type"].Split(' ')[0]);

        monster.Sheet["SizeCategory"].Should().Be(size);
        monster.Sheet["Small"].Should().Be(size <= 1 ? 1 : 0);
    }

    // A monster asks nothing of the player, and the console program prints it.
    [TestCaseSource(nameof(StatBlocks))]
    public void SheetIsWhole(StatBlock block)
    {
        var monster = Load(block.File);
        var output = new StringWriter();
        var errors = new StringWriter();

        monster.FailedChecks().Should().BeEmpty();
        monster.OpenChoices.Should().BeEmpty();
        Program.Run([RulesFolder, FileOf(block.File), "HP", "AC"], output, errors).Should().Be(0);
        errors.ToString().Should().BeEmpty();
        output.ToString().Should().Contain($"HP {block.HP}").And.Contain($"AC {block.AC}");
    }

    // What the attacks and the saving throws of a stat block say, with the numbers the sheet works them out to.
    // An attack reads the modifier of the ability it uses and the proficiency bonus; a DC reads 8, the proficiency bonus
    // and the modifier of the ability it comes from. A number no formula gives, like the DC to escape a grapple, is written.
    // The weapons of the ogre and the pit fiend's mace are in LargeMonsterRollsTwiceTheDiceOfItsWeapon,
    // and the hill giant's greatclub in HillGiantRollsThreeTimesTheDiceOfItsGreatclub.
    [TestCase("goblin", "Scimitar", "+4 to hit, 1d6+2 slashing damage.")]
    [TestCase("goblin", "Shortbow", "+4 to hit, 1d6+2 piercing damage.")]
    [TestCase("kobold", "Dagger", "+4 to hit, 1d4+2 piercing damage.")]
    [TestCase("kobold", "Sling", "+4 to hit, 1d4+2 bludgeoning damage.")]
    [TestCase("orc", "Greataxe", "+5 to hit, 1d12+3 slashing damage.")]
    [TestCase("orc", "Javelin", "+5 to hit, 1d6+3 piercing damage.")]
    [TestCase("skeleton", "Shortsword", "+4 to hit, 1d6+2 piercing damage.")]
    [TestCase("skeleton", "Shortbow", "+4 to hit, 1d6+2 piercing damage.")]
    [TestCase("zombie", "Slam", "+3 to hit, 1d6+1 bludgeoning damage.")]
    [TestCase("shadow", "Strength Drain", "+4 to hit, 2d6+2 necrotic damage")]
    [TestCase("shadow", "Shadow Stealth", "its Stealth is +6")]
    [TestCase("swarm-of-rats", "Bite", "+2 to hit, reach 0 feet")]
    [TestCase("swarm-of-rats", "Bite", "2d6 piercing damage, or 1d6 once it is down to 12 hit points or fewer.")]
    [TestCase("owlbear", "Beak", "+7 to hit, 1d10+5 piercing damage.")]
    [TestCase("owlbear", "Claws", "+7 to hit, 2d8+5 slashing damage.")]
    [TestCase("gelatinous-cube", "Pseudopod", "+4 to hit, 3d6 acid damage.")]
    [TestCase("gelatinous-cube", "Engulf", "DC 12 Dexterity saving throw")]
    [TestCase("mimic", "Pseudopod", "+5 to hit, 1d8+3 bludgeoning damage.")]
    [TestCase("mimic", "Bite", "+5 to hit, 1d8+3 piercing damage plus 1d8 acid damage.")]
    [TestCase("werewolf", "Spear", "+4 to hit, 1d6+2 piercing damage.")]
    [TestCase("werewolf", "Spear in two hands", "+4 to hit, 1d8+2 piercing damage.")]
    [TestCase("troll", "Bite", "+7 to hit, 1d6+4 piercing damage.")]
    [TestCase("troll", "Claw", "+7 to hit, 2d6+4 slashing damage.")]
    [TestCase("medusa", "Petrifying Gaze", "DC 14 Constitution saving throw")]
    [TestCase("medusa", "Snake Hair", "+5 to hit, 1d4+2 piercing damage plus 4d6 poison damage.")]
    [TestCase("medusa", "Shortsword", "+5 to hit, 1d6+2 piercing damage.")]
    [TestCase("medusa", "Longbow", "+5 to hit, range 150/600 feet, 1d8+2 piercing damage plus 2d6 poison damage.")]
    [TestCase("hydra", "Bite", "+8 to hit, reach 10 feet, 1d10+5 piercing damage.")]
    [TestCase("vampire", "Unarmed Strike", "+9 to hit, 1d8+4 bludgeoning damage, or it grapples the target instead (escape DC 18).")]
    [TestCase("vampire", "Bite", "1d6+4 piercing damage plus 3d6 necrotic damage")]
    [TestCase("vampire", "Charm", "DC 17 Wisdom saving throw")]
    [TestCase("adult-red-dragon", "Bite", "+14 to hit, reach 10 feet, 2d10+8 piercing damage plus 2d6 fire damage.")]
    [TestCase("adult-red-dragon", "Claw", "+14 to hit, 2d6+8 slashing damage.")]
    [TestCase("adult-red-dragon", "Tail", "+14 to hit, reach 15 feet, 2d8+8 bludgeoning damage.")]
    [TestCase("adult-red-dragon", "Frightful Presence", "DC 19 Wisdom saving throw")]
    [TestCase("adult-red-dragon", "Fire Breath", "DC 21 Dexterity saving throw, and takes 18d6 fire damage")]
    [TestCase("adult-red-dragon", "Legendary Actions", "DC 22 Dexterity saving throw or takes 2d6+8 bludgeoning damage")]
    [TestCase("ancient-red-dragon", "Bite", "+17 to hit, reach 15 feet, 2d10+10 piercing damage plus 4d6 fire damage.")]
    [TestCase("ancient-red-dragon", "Claw", "+17 to hit, reach 10 feet, 2d6+10 slashing damage.")]
    [TestCase("ancient-red-dragon", "Tail", "+17 to hit, reach 20 feet, 2d8+10 bludgeoning damage.")]
    [TestCase("ancient-red-dragon", "Frightful Presence", "DC 21 Wisdom saving throw")]
    [TestCase("ancient-red-dragon", "Fire Breath", "DC 24 Dexterity saving throw, and takes 26d6 fire damage")]
    [TestCase("ancient-red-dragon", "Legendary Actions", "DC 25 Dexterity saving throw or takes 2d6+10 bludgeoning damage")]
    [TestCase("pit-fiend", "Fear Aura", "DC 21 Wisdom saving throw")]
    [TestCase("pit-fiend", "Innate Spellcasting", "spell save DC 21")]
    [TestCase("pit-fiend", "Bite", "+14 to hit, 4d6+8 piercing damage. The target makes a DC 21 Constitution saving throw")]
    [TestCase("pit-fiend", "Claw", "+14 to hit, reach 10 feet, 2d8+8 slashing damage.")]
    [TestCase("pit-fiend", "Pit Fiend's Mace", "a reach of 10 feet, and a hit with it deals 6d6 fire damage more.")]
    [TestCase("pit-fiend", "Tail", "+14 to hit, reach 10 feet, 3d10+8 bludgeoning damage.")]
    [TestCase("lich", "Spellcasting", "spell save DC 20, +12 to hit with spell attacks")]
    [TestCase("lich", "Paralyzing Touch", "+12 to hit with a melee spell attack, 3d6 cold damage. The target makes a DC 18 Constitution")]
    [TestCase("lich", "Legendary Actions", "DC 18 Wisdom saving throw")]
    [TestCase("lich", "Legendary Actions", "DC 18 Constitution saving throw")]
    [TestCase("kraken", "Bite", "+17 to hit, 3d8+10 piercing damage.")]
    [TestCase("kraken", "Tentacle", "+17 to hit, reach 30 feet, 3d6+10 bludgeoning damage, and the target is grappled (escape DC 18)")]
    [TestCase("kraken", "Fling", "DC 18 Dexterity saving throw")]
    [TestCase("kraken", "Lightning Storm", "DC 23 Dexterity saving throw")]
    [TestCase("kraken", "Legendary Actions", "DC 23 Constitution saving throw")]
    [TestCase("tarrasque", "Bite", "+19 to hit, reach 10 feet, 4d12+10 piercing damage. A creature it hits is grappled (escape DC 20)")]
    [TestCase("tarrasque", "Claw", "+19 to hit, reach 15 feet, 4d8+10 slashing damage.")]
    [TestCase("tarrasque", "Horns", "+19 to hit, reach 10 feet, 4d10+10 piercing damage.")]
    [TestCase("tarrasque", "Tail", "+19 to hit, reach 20 feet, 4d6+10 bludgeoning damage. A creature it hits makes a DC 20 Strength")]
    [TestCase("tarrasque", "Frightful Presence", "DC 17 Wisdom saving throw")]
    [TestCase("homunculus", "Bite", "+4 to hit, 1 piercing damage. The target makes a DC 10 Constitution saving throw")]
    [TestCase("flying-sword", "Longsword", "+3 to hit, 1d8+1 slashing damage.")]
    [TestCase("mage", "Spellcasting", "spell save DC 14, +6 to hit with spell attacks")]
    [TestCase("mage", "Dagger", "+5 to hit, 1d4+2 piercing damage.")]
    [TestCase("knight", "Greatsword", "+5 to hit, 2d6+3 slashing damage.")]
    [TestCase("knight", "Heavy Crossbow", "+2 to hit, 1d10+0 piercing damage.")]
    [TestCase("hill-giant", "Hill Giant's Greatclub", "a reach of 10 feet")]
    [TestCase("hill-giant", "Rock", "+8 to hit, range 60/240 feet, 3d10+5 bludgeoning damage.")]
    [TestCase("mummy-lord", "Spellcasting", "spell save DC 17, +9 to hit with spell attacks")]
    [TestCase("mummy-lord", "Rotting Fist", "+9 to hit, 3d6+4 bludgeoning damage plus 6d6 necrotic damage. A creature it hits makes a DC 16 Constitution")]
    [TestCase("mummy-lord", "Dreadful Glare", "DC 16 Wisdom saving throw")]
    [TestCase("mummy-lord", "Legendary Actions", "DC 16 Constitution saving throw or is blinded")]
    [TestCase("mummy-lord", "Legendary Actions", "DC 16 Constitution saving throw or is stunned")]
    public void FeatureSays(string file, string feature, string text)
    {
        OwnFeatures(Load(file)).Should().ContainKey(feature).WhoseValue.Should().Contain(text);
    }

    // The proficiency bonus and the experience points of each challenge rating of the SRD 5.1.
    [TestCase("0", 2, 0)]
    [TestCase("1/8", 2, 25)]
    [TestCase("1/4", 2, 50)]
    [TestCase("1/2", 2, 100)]
    [TestCase("1", 2, 200)]
    [TestCase("2", 2, 450)]
    [TestCase("3", 2, 700)]
    [TestCase("4", 2, 1100)]
    [TestCase("5", 3, 1800)]
    [TestCase("6", 3, 2300)]
    [TestCase("7", 3, 2900)]
    [TestCase("8", 3, 3900)]
    [TestCase("9", 4, 5000)]
    [TestCase("10", 4, 5900)]
    [TestCase("11", 4, 7200)]
    [TestCase("12", 4, 8400)]
    [TestCase("13", 5, 10000)]
    [TestCase("14", 5, 11500)]
    [TestCase("15", 5, 13000)]
    [TestCase("16", 5, 15000)]
    [TestCase("17", 6, 18000)]
    [TestCase("18", 6, 20000)]
    [TestCase("19", 6, 22000)]
    [TestCase("20", 6, 25000)]
    [TestCase("21", 7, 33000)]
    [TestCase("22", 7, 41000)]
    [TestCase("23", 7, 50000)]
    [TestCase("24", 7, 62000)]
    [TestCase("25", 8, 75000)]
    [TestCase("26", 8, 90000)]
    [TestCase("27", 8, 105000)]
    [TestCase("28", 8, 120000)]
    [TestCase("29", 9, 135000)]
    [TestCase("30", 9, 155000)]
    public void ChallengeRatingGivesProficiencyAndExperience(string challenge, int proficiency, int xp)
    {
        var monster = new Character(_rules.Layer("Monster"));
        monster.Set("CR", ChallengeRating(challenge));

        monster.Sheet["Proficiency"].Should().Be(proficiency);
        monster.Sheet["ChallengeXP"].Should().Be(xp);
    }

    // Ten hit dice of each size, with Constitution 10: the average of a die, rounded down once for the ten.
    [TestCase("Tiny", 4, 25)]
    [TestCase("Small", 6, 35)]
    [TestCase("Medium", 8, 45)]
    [TestCase("Large", 10, 55)]
    [TestCase("Huge", 12, 65)]
    [TestCase("Gargantuan", 20, 105)]
    public void HitDieFollowsTheSize(string size, int die, int hitPoints)
    {
        var monster = new Character(_rules.Layer("Monster")).With(_rules, size);
        monster.Set("HitDice", 10);
        monster.Set("Constitution", 10);

        monster.Sheet["HitDie"].Should().Be(die);
        monster.Sheet["HP"].Should().Be(hitPoints);
    }

    // The homunculus is Tiny, with a d4 for each hit die. Challenge 0 gives no experience points,
    // or 10 to a monster with an attack that does harm: the homunculus says so itself, for its bite.
    [Test]
    public void HomunculusIsTinyAndWorthTenExperiencePoints()
    {
        var homunculus = Load("homunculus").Sheet;

        homunculus["HitDie"].Should().Be(4);
        homunculus["CR"].Should().Be(0);
        homunculus["ChallengeXP"].Should().Be(10);
        homunculus.Explain("ChallengeXP").Select(step => step.Source).Should().Equal("Monster", "Homunculus");
    }

    // A monster wears and wields the layers a character does: without its shield the goblin has the AC of its leather armor.
    [Test]
    public void GoblinPutsItsShieldDown()
    {
        var goblin = Load("goblin");

        goblin.Remove(_rules.Layer("Shield"));

        goblin.Sheet["AC"].Should().Be(13);
    }

    // A monster is proficient with the armor and the shield its stat block gives it, and its size Small counts as a Small creature's.
    [Test]
    public void GoblinIsProficientWithItsArmorAndSmall()
    {
        var goblin = Load("goblin");

        goblin.Sheet["Small"].Should().Be(1);
        goblin.Sheet["LightArmorProficiency"].Should().Be(1);
        goblin.Sheet["ShieldProficiency"].Should().Be(1);
        goblin.FeatureNames().Should().NotContain("Without Proficiency");
        Load("orc").Sheet["Small"].Should().Be(0, "an orc is Medium");
    }

    // The knight wears plate armor, a heavy armor no other monster wears: AC 18, whatever its Dexterity.
    // Its Strength of 16 is enough for it. At Strength 14 the plate slows it by 10 feet, as it slows a character.
    [Test]
    public void KnightWearsPlateArmor()
    {
        var knight = Load("knight");

        knight.Sheet["AC"].Should().Be(18);
        knight.Sheet["WearingHeavyArmor"].Should().Be(1);
        knight.Sheet["Speed"].Should().Be(30);

        knight.Set("Strength", -2);

        knight.Sheet["Speed"].Should().Be(20);
    }

    // The layer of a monster adds its scores, so two monsters on one sheet add up, and the sheet says so.
    [Test]
    public void OneMonsterOnASheet()
    {
        var both = Load("goblin").With(_rules, "Kobold");

        both.FailedChecks().Should().Equal("Monster: No more than one monster");
        both.Sheet["Strength"].Should().Be(15);
    }

    // A monster has only the attacks of its stat block: the unarmed strike of a character is not one of them.
    // Of the 28, only the vampire strikes unarmed, with its own.
    [TestCaseSource(nameof(StatBlocks))]
    public void NoUnarmedStrikeButItsOwn(StatBlock block)
    {
        Load(block.File).Sheet.Features.Where(feature => feature.Name == "Unarmed Strike").Select(feature => feature.Source)
            .Should().Equal(block.File == "vampire" ? ["Vampire"] : []);
    }

    // A monster and a character work out what every creature has the same way: Monster and Base both bring Creature.
    // What differs, like the hit points and the proficiency bonus, each says itself.
    [TestCase("Strength")]
    [TestCase("DexterityMod")]
    [TestCase("WearingArmor")]
    [TestCase("WearingHeavyArmor")]
    [TestCase("SlowedByHeavyArmor")]
    [TestCase("Initiative")]
    [TestCase("AC")]
    [TestCase("WisdomSave")]
    [TestCase("StealthProficiency")]
    [TestCase("Stealth")]
    [TestCase("StrengthCheck")]
    [TestCase("PassivePerception")]
    [TestCase("PassiveInvestigation")]
    [TestCase("PassiveInsight")]
    public void MonsterAndCharacterShareWhatEveryCreatureHas(string value)
    {
        var goblin = Load("goblin");
        var character = new Character(_rules.Layer("Base"));

        goblin.Sheet.Explain(value).First().Source.Should().Be("Monster: Creature");
        character.Sheet.Explain(value).First().Source.Should().Be("Base: Creature");
    }

    [TestCase("HP")]
    [TestCase("Proficiency")]
    [TestCase("Speed")]
    public void MonsterAndCharacterEachSayWhatDiffers(string value)
    {
        Load("goblin").Sheet.Explain(value).First().Source.Should().Be("Monster");
        new Character(_rules.Layer("Base")).Sheet.Explain(value).First().Source.Should().Be("Base");
    }

    // A monster has the passive scores of a character, though a stat block lists only the passive Perception.
    // The medusa: Intelligence 12, Wisdom 13 and Insight +4.
    [Test]
    public void MonsterHasEveryPassiveScore()
    {
        var medusa = Load("medusa").Sheet;

        medusa["PassivePerception"].Should().Be(14);
        medusa["PassiveInvestigation"].Should().Be(11, "10 + 1 Intelligence");
        medusa["PassiveInsight"].Should().Be(14, "10 + 4 Insight");
    }

    // A monster makes the checks that use no skill as a character does, with the modifier alone.
    // The ogre: Strength 19 (+4). A portable ram adds 4 to break down a door, and a stone of good luck 1 to every check.
    [Test]
    public void OgreBreaksDownADoor()
    {
        var ogre = Load("ogre").With(_rules, "Portable Ram");
        ogre.Sheet["StrengthCheck"].Should().Be(4);
        ogre.DescriptionOf("Portable Ram").Should().StartWith("You have +8 on the Strength check");

        ogre.Add(_rules.Layer("Stone of Good Luck"));

        ogre.Sheet["StrengthCheck"].Should().Be(5);
        ogre.DescriptionOf("Portable Ram").Should().StartWith("You have +9 on the Strength check");
    }

    // The ogre and the pit fiend are Large, and their stat blocks roll twice the dice of the weapon table:
    // they wield the weapons of the table, whose lines read WeaponDice, as the stat blocks give them.
    // The ogre's javelin is its line in melee and its line thrown.
    [TestCase("ogre", "Greatclub", "Greatclub", "+6 to hit, 2d8+4 bludgeoning damage.")]
    [TestCase("ogre", "Javelin", "Javelin", "+6 to hit, 2d6+4 piercing damage.")]
    [TestCase("ogre", "Javelin", "Javelin thrown", "+6 to hit, 2d6+4 piercing damage.")]
    [TestCase("pit-fiend", "Mace", "Mace", "+14 to hit, 2d6+8 bludgeoning damage.")]
    public void LargeMonsterRollsTwiceTheDiceOfItsWeapon(string file, string weapon, string feature, string line)
    {
        var monster = Load(file);

        monster.Sheet["WeaponDice"].Should().Be(2);
        monster.Sheet.Features.Single(given => given.Name == feature).Source.Should().Be(weapon);
        monster.DescriptionOf(feature).Should().Be(line);
    }

    // The hill giant is Huge, and its stat block rolls three times the dice of the weapon table: 3d8 for its greatclub.
    [Test]
    public void HillGiantRollsThreeTimesTheDiceOfItsGreatclub()
    {
        var giant = Load("hill-giant");

        giant.Sheet["WeaponDice"].Should().Be(3);
        giant.Sheet.Features.Single(given => given.Name == "Greatclub").Source.Should().Be("Greatclub");
        giant.DescriptionOf("Greatclub").Should().Be("+8 to hit, 3d8+5 bludgeoning damage.");
    }

    // The werewolf in each of its forms: only its armor class changes, and its speed as a wolf.
    // It puts its spear down when it leaves its true form.
    [TestCase(null, 11, 30, new[] { "Multiattack", "Spear", "Spear in two hands" })]
    [TestCase("Werewolf in Hybrid Form", 12, 30, new[] { "Multiattack", "Bite", "Claws" })]
    [TestCase("Werewolf in Wolf Form", 12, 40, new[] { "Bite" })]
    public void WerewolfInEachForm(string? form, int armorClass, int speed, string[] attacks)
    {
        var werewolf = Load("werewolf");
        var hitPoints = werewolf.Sheet["HP"];
        if (form != null)
        {
            werewolf.Remove(_rules.Layer("Spear"));
            werewolf.Add(_rules.Layer(form));
        }

        werewolf.Sheet["AC"].Should().Be(armorClass);
        werewolf.Sheet["Speed"].Should().Be(speed);
        werewolf.Sheet["HP"].Should().Be(hitPoints);
        werewolf.FeatureNames().Intersect(["Multiattack", "Bite", "Claws", "Spear", "Spear in two hands"])
            .Should().BeEquivalentTo(attacks);
        werewolf.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void WerewolfBitesAndClawsInItsOtherForms()
    {
        var werewolf = Load("werewolf");
        werewolf.Remove(_rules.Layer("Spear"));
        werewolf.Add(_rules.Layer("Werewolf in Hybrid Form"));

        werewolf.DescriptionOf("Bite").Should().Be("+4 to hit, 1d8+2 piercing damage. "
            + "A humanoid it hits makes a DC 12 Constitution saving throw or is cursed with werewolf lycanthropy.");
        werewolf.DescriptionOf("Claws").Should().Be("+4 to hit, 2d4+2 slashing damage.");
    }

    // The vampire in each of its forms: the bat walks 5 feet and flies, the mist only flies, and takes no actions,
    // legendary ones neither.
    [TestCase(null, 30, 0, new[] { "Multiattack", "Unarmed Strike", "Bite", "Charm", "Children of the Night", "Legendary Actions" })]
    [TestCase("Vampire in Bat Form", 5, 30, new[] { "Bite", "Charm", "Children of the Night", "Legendary Actions" })]
    [TestCase("Vampire in Mist Form", 0, 20, new[] { "Mist" })]
    public void VampireInEachForm(string? form, int speed, int flySpeed, string[] actions)
    {
        var vampire = Load("vampire");
        if (form != null)
            vampire.Add(_rules.Layer(form));

        vampire.Sheet["Speed"].Should().Be(speed);
        vampire.Sheet.ValueOrZero("FlySpeed").Should().Be(flySpeed);
        OwnFeatures(vampire).Keys
            .Intersect(["Multiattack", "Unarmed Strike", "Bite", "Charm", "Children of the Night", "Legendary Actions", "Mist"])
            .Should().BeEquivalentTo(actions);
        vampire.FailedChecks().Should().BeEmpty();
    }

    // The unarmed strike is of the vampire form only, so the bat's legendary actions leave it out; the bite they keep.
    [Test]
    public void VampireAsABatHasNoLegendaryUnarmedStrike()
    {
        var vampire = Load("vampire");
        vampire.DescriptionOf("Legendary Actions").Should().EndWith("opportunity attacks; an unarmed strike; or a bite, which costs 2.");

        vampire.Add(_rules.Layer("Vampire in Bat Form"));
        vampire.DescriptionOf("Legendary Actions").Should().EndWith("opportunity attacks; or a bite, which costs 2.");
    }

    // The flying sword does not walk: a walking speed of 0, beside a flying speed of 50.
    // Its longsword is its own, with no line in two hands: no hand holds it.
    [Test]
    public void FlyingSwordOnlyFlies()
    {
        var sword = Load("flying-sword");

        sword.Sheet["Speed"].Should().Be(0);
        sword.Sheet["FlySpeed"].Should().Be(50);
        sword.Sheet.Features.Where(feature => feature.Name.StartsWith("Longsword")).Select(feature => feature.Source)
            .Should().Equal("Flying Sword");
    }

    // What stops a monster or changes its speed does the same to the speeds it climbs, flies and swims at, and gives it none it lacks.
    // The adult red dragon walks 40 feet, climbs 40 and flies 80; the kraken walks 20 and swims 60;
    // the flying sword flies 50 and does not walk; the goblin only walks, 30 feet.
    [TestCase("Adult Red Dragon", "Paralyzed", "Speed 0", "ClimbSpeed 0", "FlySpeed 0")]
    [TestCase("Adult Red Dragon", "Hasted", "Speed 80", "ClimbSpeed 80", "FlySpeed 160")]
    [TestCase("Adult Red Dragon", "Slowed", "Speed 20", "ClimbSpeed 20", "FlySpeed 40")]
    [TestCase("Kraken", "Restrained", "Speed 0", "SwimSpeed 0")]
    [TestCase("Flying Sword", "Grappled", "Speed 0", "FlySpeed 0")]
    [TestCase("Flying Sword", "Hasted", "Speed 0", "FlySpeed 100")]
    [TestCase("Flying Sword", "Slowed", "Speed 0", "FlySpeed 25")]
    [TestCase("Goblin", "Hasted", "Speed 60")]
    public void OtherSpeedsChangeAsTheSpeedDoes(string monster, string layer, params string[] speeds)
    {
        var creature = new Character(_rules.Layer("Monster")).With(_rules, monster);

        creature.Add(_rules.Layer(layer));

        SpeedsOf(creature).Should().Equal(speeds);
    }

    // Exhaustion halves the dragon's other speeds at level 2, as it halves its speed, and stops them at level 5.
    [TestCase(2, "Speed 20", "ClimbSpeed 20", "FlySpeed 40")]
    [TestCase(5, "Speed 0", "ClimbSpeed 0", "FlySpeed 0")]
    public void OtherSpeedsFollowExhaustion(int level, params string[] speeds)
    {
        var dragon = new Character(_rules.Layer("Monster")).With(_rules, "Adult Red Dragon");

        dragon.Set("ExhaustionLevel", level);

        SpeedsOf(dragon).Should().Equal(speeds);
    }

    // Spider climb raises the climbing speed to the speed that haste or slow has changed already, and they leave it there:
    // the monster climbs as fast as it walks.
    [TestCase("Goblin", "Hasted", "Speed 60", "ClimbSpeed 60")]
    [TestCase("Goblin", "Slowed", "Speed 15", "ClimbSpeed 15")]
    [TestCase("Adult Red Dragon", "Hasted", "Speed 80", "ClimbSpeed 80", "FlySpeed 160")]
    public void UnderSpiderClimbAMonsterClimbsAsFastAsItWalks(string monster, string layer, params string[] speeds)
    {
        var creature = new Character(_rules.Layer("Monster")).With(_rules, monster).With(_rules, "Under Spider Climb");

        creature.Add(_rules.Layer(layer));

        SpeedsOf(creature).Should().Equal(speeds);
    }

    // Exhausted to level 2, the goblin walks 15 feet, and climbs as much under spider climb.
    [Test]
    public void ExhaustedGoblinUnderSpiderClimbClimbs15Feet()
    {
        var goblin = new Character(_rules.Layer("Monster")).With(_rules, "Goblin").With(_rules, "Under Spider Climb");

        goblin.Set("ExhaustionLevel", 2);

        SpeedsOf(goblin).Should().Equal("Speed 15", "ClimbSpeed 15");
    }

    // Slow leaves the dragon's own climbing speed alone too, where the rules halve it before spider climb raises it:
    // the dragon climbs 40 feet, where the rules give 20. The D&D README lists it with what is not modelled yet.
    [Test]
    public void SlowedDragonUnderSpiderClimbClimbs40Feet()
    {
        var dragon = new Character(_rules.Layer("Monster")).With(_rules, "Adult Red Dragon").With(_rules, "Under Spider Climb");

        dragon.Add(_rules.Layer("Slowed"));

        SpeedsOf(dragon).Should().Equal("Speed 20", "ClimbSpeed 40", "FlySpeed 40");
    }

    // Only a monster under spider climb has SpiderClimbing, which the parts of Monster read.
    [Test]
    public void OnlySpiderClimbGivesSpiderClimbing()
    {
        var goblin = new Character(_rules.Layer("Monster")).With(_rules, "Goblin");
        goblin.Sheet.Defines("SpiderClimbing").Should().BeFalse();

        goblin.Add(_rules.Layer("Under Spider Climb"));

        goblin.Sheet["SpiderClimbing"].Should().Be(1);
    }

    // A monster that changes form has one form at a time, and a form needs its monster.
    [TestCase("werewolf", "Werewolf in Hybrid Form", "Werewolf in Wolf Form", new[] { "Werewolf: One form at a time" })]
    [TestCase("vampire", "Vampire in Bat Form", "Vampire in Mist Form", new[] { "Vampire: One form at a time" })]
    [TestCase("goblin", "Werewolf in Wolf Form", "Vampire in Mist Form",
        new[] { "Werewolf in Wolf Form: Requires Werewolf", "Vampire in Mist Form: Requires Vampire" })]
    public void OneFormAtATime(string file, string form, string otherForm, string[] failedChecks)
    {
        Load(file).With(_rules, form).With(_rules, otherForm).FailedChecks().Should().Equal(failedChecks);
    }

    // The mimic looks like an object with the same numbers, and only then sticks to what touches it.
    [Test]
    public void MimicLooksLikeAnObject()
    {
        var mimic = Load("mimic");
        var trueForm = mimic.Sheet.Numbers();
        mimic.FeatureNames().Should().NotContain(["Adhesive", "False Appearance"]);

        mimic.Add(_rules.Layer("Mimic in Object Form"));

        mimic.Sheet.Numbers().Should().Equal(trueForm);
        mimic.FeatureNames().Should().Contain(["Adhesive", "False Appearance"]);
        mimic.DescriptionOf("Adhesive").Should().Contain("escape DC 13");
    }

    // The heads the hydra grew, less those it lost, are typed in: one lost and two grown back is 1.
    [TestCase(0, 5)]
    [TestCase(1, 6)]
    [TestCase(-4, 1)]
    public void HydraBitesWithEachHead(int grown, int heads)
    {
        var hydra = Load("hydra");

        hydra.Set("HeadsGrown", grown);

        hydra.DescriptionOf("Multiattack").Should().Be($"It makes as many bite attacks as it has heads: {heads}.");
        hydra.DescriptionOf("Reactive Heads").Should().EndWith($"{heads - 1} in all.");
        hydra.DescriptionOf("Multiple Heads").Should().StartWith($"It starts with five heads, and has {heads} now.");
        hydra.FailedChecks().Should().BeEmpty();
    }

    // The hydra dies with its last head: five lost and none grown back.
    [Test]
    public void HydraDiesWithItsLastHead()
    {
        var hydra = Load("hydra");

        hydra.Set("HeadsGrown", -5);

        hydra.FailedChecks().Should().Equal("Hydra: The hydra dies with its last head");
    }

    // The skeleton wears its scraps of armor: AC 13, whatever its Dexterity. Without them, Dexterity 18 would give 14.
    [Test]
    public void SkeletonWearsItsArmorScraps()
    {
        var skeleton = Load("skeleton");

        skeleton.Set("Dexterity", 4);

        skeleton.Sheet["Dexterity"].Should().Be(18);
        skeleton.Sheet["AC"].Should().Be(13);
    }

    // The pit fiend brings its innate spells, with their own texts.
    [Test]
    public void PitFiendBringsItsInnateSpells()
    {
        Load("pit-fiend").FeatureNames().Should().Contain(["Detect Magic", "Fireball", "Hold Monster", "Wall of Fire"]);
    }

    // The lich casts as an 18th-level spellcaster: the slots of the table, and cantrips of that level.
    [Test]
    public void LichCastsAsAnEighteenthLevelSpellcaster()
    {
        var lich = Load("lich");

        lich.Sheet.SpellSlots().Should().Equal(4, 3, 3, 3, 3, 1, 1, 1, 1);
        lich.Sheet["SpellSaveDC"].Should().Be(20);
        lich.Sheet["SpellAttack"].Should().Be(12);
        lich.DescriptionOf("Ray of Frost").Should().Contain("4d8 cold damage");
    }

    // The lich brings the spells it has prepared, with their own texts: its cantrips and its spells of levels 1 to 9.
    [Test]
    public void LichBringsItsPreparedSpells()
    {
        Load("lich").FeatureNames().Should().Contain(
        [
            "Mage Hand", "Prestidigitation", "Ray of Frost",
            "Detect Magic", "Magic Missile", "Shield", "Thunderwave",
            "Acid Arrow", "Detect Thoughts", "Invisibility", "Mirror Image",
            "Animate Dead", "Counterspell", "Dispel Magic", "Fireball",
            "Blight", "Dimension Door",
            "Cloudkill", "Scrying",
            "Disintegrate", "Globe of Invulnerability",
            "Finger of Death", "Plane Shift",
            "Dominate Monster", "Power Word Stun",
            "Power Word Kill",
        ]);
    }

    // The DCs of 18 of the lich's touch, gaze and disrupt life are those of its stat block, which names no ability for them:
    // with every score 10 higher, they stay 18, while the DC of its spells follows its Intelligence, now 30.
    [Test]
    public void LichDCsAreThoseOfItsStatBlock()
    {
        var lich = Load("lich");
        foreach (var ability in TestCharacters.Abilities)
            lich.Set(ability, 10);

        lich.Sheet["SpellSaveDC"].Should().Be(25);
        lich.DescriptionOf("Paralyzing Touch").Should().Contain("DC 18 Constitution saving throw");
        lich.DescriptionOf("Legendary Actions").Should().Contain("DC 18 Wisdom saving throw").And.Contain("DC 18 Constitution saving throw");
    }

    // The mage casts as a 9th-level spellcaster, with Intelligence: the slots of the table, and cantrips of that level.
    [Test]
    public void MageCastsAsANinthLevelSpellcaster()
    {
        var mage = Load("mage");

        mage.Sheet.SpellSlots().Should().Equal(4, 3, 3, 3, 1);
        mage.Sheet["SpellSaveDC"].Should().Be(14);
        mage.Sheet["SpellAttack"].Should().Be(6);
        mage.DescriptionOf("Fire Bolt").Should().Contain("2d10 fire damage");
    }

    // The mage's AC is 15 under the mage armor its character file adds: 13 and its Dexterity.
    // When the spell ends it is 12, 10 and its Dexterity, as its stat block gives it without mage armor.
    [Test]
    public void MageArmorGivesTheMageItsArmorClass()
    {
        var mage = Load("mage");
        mage.Sheet["AC"].Should().Be(15);

        mage.Remove(_rules.Layer("Under Mage Armor"));

        mage.Sheet["AC"].Should().Be(12);
        mage.FailedChecks().Should().BeEmpty();
    }

    // The mummy lord casts its cleric spells as a 10th-level spellcaster, with Wisdom: its spell save DC and its spell attack
    // follow its Wisdom, and its Intelligence changes neither. Its slots are those of the table, and the slot of 6th level its stat block gives.
    [Test]
    public void MummyLordCastsWithWisdom()
    {
        var mummyLord = Load("mummy-lord");
        mummyLord.Sheet.SpellSlots().Should().Equal(4, 3, 3, 3, 2, 1);
        mummyLord.Sheet["SpellSaveDC"].Should().Be(17);
        mummyLord.Sheet["SpellAttack"].Should().Be(9);
        mummyLord.DescriptionOf("Sacred Flame").Should().Contain("2d8 radiant damage");

        mummyLord.Set("Intelligence", 10);
        mummyLord.Set("Wisdom", 2);

        mummyLord.Sheet["SpellSaveDC"].Should().Be(18);
        mummyLord.Sheet["SpellAttack"].Should().Be(10);
    }

    // A shadow drains the Strength of a fighter, one layer for each point. With none left, the fighter dies.
    [Test]
    public void ShadowDrainsStrength()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.Set("Strength", 16);
        fighter.With(_rules, "Longsword");

        Drain(fighter, 3);

        fighter.Sheet["Strength"].Should().Be(13);
        fighter.DescriptionOf("Longsword").Should().Be("+3 to hit, 1d8+1 slashing damage.");
        fighter.FailedChecks().Should().BeEmpty();

        Drain(fighter, 12);

        fighter.Sheet["Strength"].Should().Be(1);
        fighter.FailedChecks().Should().BeEmpty("a creature at Strength 1 lives");

        Drain(fighter, 1);

        fighter.FailedChecks().Should().Equal("Strength Drained: A creature at Strength 0 dies");
    }

    private void Drain(Character character, int points)
    {
        for (var point = 0; point < points; point++)
            character.Add(_rules.Layer("Strength Drained"));
    }

    private static string RulesFolder => Path.Combine(TestContext.CurrentContext.TestDirectory, "rules", "dnd5e");

    private static string FileOf(string monster) =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "characters", "dnd5e", "monsters", $"{monster}.yml");

    private Character Load(string monster) => CharacterFile.Load(FileOf(monster), _rules);

    // "Speed 40", and the other speeds the sheet has, as anyrpg lists them: "ClimbSpeed 40", "FlySpeed 80".
    private static IEnumerable<string> SpeedsOf(Character monster) =>
        monster.Sheet.Numbers().Where(number => number.Split(' ')[0].EndsWith("Speed"));

    // The features of the monster itself, its forms and what it wields, by name.
    private static Dictionary<string, string> OwnFeatures(Character monster) =>
        monster.Sheet.Features.ToDictionary(feature => feature.Name, feature => feature.Description);

    // "Dex +9, Wis +7" by name, "30 ft., fly 60 ft." by kind, the walking speed under "",
    // and "darkvision 60 ft., passive Perception 9" by sense, the passive Perception as one word.
    private static Dictionary<string, int> Listed(string text) =>
        text.Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .Select(item => item.Replace(" ft.", "").Replace("passive Perception", "passivePerception"))
            .Select(item => item.Split(' '))
            .ToDictionary(
                words => words.Length == 1 ? "" : string.Concat(words[..^1]),
                words => int.Parse(words[^1], CultureInfo.InvariantCulture));

    private static string Capitalized(string word) => char.ToUpperInvariant(word[0]) + word[1..];

    // "1/4" is 0.25.
    private static double ChallengeRating(string challenge) =>
        challenge.Split('/') is [var numerator, var denominator]
            ? double.Parse(numerator, CultureInfo.InvariantCulture) / double.Parse(denominator, CultureInfo.InvariantCulture)
            : double.Parse(challenge, CultureInfo.InvariantCulture);

    /// <summary>A stat block of the SRD 5.1, as the tests read it.</summary>
    public record StatBlock(string File, string Challenge, int XP, int Proficiency, int AC, int HP, int[] Scores,
        string Speed, string Saves, string Skills, string Senses)
    {
        public double ChallengeRating => MonsterTests.ChallengeRating(Challenge);

        public override string ToString() => File;
    }
}
