using System.Text.RegularExpressions;

namespace MyRpg.Tests;

/// <summary>The weapons of the SRD 5.1, in equipment/weapons.yml, and who is proficient with them.</summary>
public class WeaponTests
{
    // The weapon table of the SRD 5.1: name, kind, damage, properties. "-" where it has none.
    public static readonly Weapon[] Table =
    [
        new("Club", "Simple Melee", "1d4 bludgeoning", "Light"),
        new("Dagger", "Simple Melee", "1d4 piercing", "Finesse, light, thrown (range 20/60)"),
        new("Greatclub", "Simple Melee", "1d8 bludgeoning", "Two-handed"),
        new("Handaxe", "Simple Melee", "1d6 slashing", "Light, thrown (range 20/60)"),
        new("Javelin", "Simple Melee", "1d6 piercing", "Thrown (range 30/120)"),
        new("Light Hammer", "Simple Melee", "1d4 bludgeoning", "Light, thrown (range 20/60)"),
        new("Mace", "Simple Melee", "1d6 bludgeoning", "-"),
        new("Quarterstaff", "Simple Melee", "1d6 bludgeoning", "Versatile (1d8)"),
        new("Sickle", "Simple Melee", "1d4 slashing", "Light"),
        new("Spear", "Simple Melee", "1d6 piercing", "Thrown (range 20/60), versatile (1d8)"),
        new("Light Crossbow", "Simple Ranged", "1d8 piercing", "Ammunition (range 80/320), loading, two-handed"),
        new("Dart", "Simple Ranged", "1d4 piercing", "Finesse, thrown (range 20/60)"),
        new("Shortbow", "Simple Ranged", "1d6 piercing", "Ammunition (range 80/320), two-handed"),
        new("Sling", "Simple Ranged", "1d4 bludgeoning", "Ammunition (range 30/120)"),
        new("Battleaxe", "Martial Melee", "1d8 slashing", "Versatile (1d10)"),
        new("Flail", "Martial Melee", "1d8 bludgeoning", "-"),
        new("Glaive", "Martial Melee", "1d10 slashing", "Heavy, reach, two-handed"),
        new("Greataxe", "Martial Melee", "1d12 slashing", "Heavy, two-handed"),
        new("Greatsword", "Martial Melee", "2d6 slashing", "Heavy, two-handed"),
        new("Halberd", "Martial Melee", "1d10 slashing", "Heavy, reach, two-handed"),
        new("Lance", "Martial Melee", "1d12 piercing", "Reach, special"),
        new("Longsword", "Martial Melee", "1d8 slashing", "Versatile (1d10)"),
        new("Maul", "Martial Melee", "2d6 bludgeoning", "Heavy, two-handed"),
        new("Morningstar", "Martial Melee", "1d8 piercing", "-"),
        new("Pike", "Martial Melee", "1d10 piercing", "Heavy, reach, two-handed"),
        new("Rapier", "Martial Melee", "1d8 piercing", "Finesse"),
        new("Scimitar", "Martial Melee", "1d6 slashing", "Finesse, light"),
        new("Shortsword", "Martial Melee", "1d6 piercing", "Finesse, light"),
        new("Trident", "Martial Melee", "1d6 piercing", "Thrown (range 20/60), versatile (1d8)"),
        new("War Pick", "Martial Melee", "1d8 piercing", "-"),
        new("Warhammer", "Martial Melee", "1d8 bludgeoning", "Versatile (1d10)"),
        new("Whip", "Martial Melee", "1d4 slashing", "Finesse, reach"),
        new("Blowgun", "Martial Ranged", "1 piercing", "Ammunition (range 25/100), loading"),
        new("Hand Crossbow", "Martial Ranged", "1d6 piercing", "Ammunition (range 30/120), light, loading"),
        new("Heavy Crossbow", "Martial Ranged", "1d10 piercing", "Ammunition (range 100/400), heavy, loading, two-handed"),
        new("Longbow", "Martial Ranged", "1d8 piercing", "Ammunition (range 150/600), heavy, two-handed"),
        new("Net", "Martial Ranged", "-", "Special, thrown (range 5/15)"),
    ];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    [Test]
    public void TheRulebookHasTheWeaponsOfTheTable()
    {
        var weapons = new Way(_ => 1, ["Simple Weapon", "Martial Weapon"]);

        _rules.Options(weapons).Select(layer => layer.Name).Should().BeEquivalentTo(Table.Select(weapon => weapon.Name));
    }

    [TestCaseSource(nameof(Table))]
    public void WeaponIsWrittenAsTheTableSays(Weapon weapon)
    {
        var layer = _rules.Layer(weapon.Name);

        layer.Groups.Should().Equal(weapon.Simple ? "Simple Weapon" : "Martial Weapon");
        layer.Stacks.Should().Be(!weapon.TwoHanded, "a weapon held in one hand can be held in each hand");

        if (weapon.Properties == "-")
            layer.About.Should().BeEmpty();
        else if (weapon.Has("special"))
            layer.About["Properties"].Should().StartWith(weapon.Properties + ".", "what is special follows in short");
        else
            layer.About["Properties"].Should().Be(weapon.Properties);
    }

    // A fighter stronger than nimble, with the Dueling style and that weapon only: Strength, but for a ranged weapon
    // without finesse, tells the kind the weapon reads, and Dueling counts for a melee weapon in one hand.
    [TestCaseSource(nameof(Table))]
    public void StrongFighterWithDueling(Weapon weapon)
    {
        var fighter = Fighter("Dueling", strength: 18, dexterity: 14).With(_rules, weapon.Name);
        var ability = weapon.Ranged && !weapon.Finesse ? 2 : 4;
        var dueling = !weapon.Ranged && !weapon.TwoHanded ? 2 : 0;

        fighter.Sheet["Weapons"].Should().Be(1);
        fighter.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + 2, weapon.Die, ability + dueling));
        if (weapon.VersatileDie != null)
            fighter.DescriptionOf($"{weapon.Name} in two hands").Should().Be(weapon.Line(ability + 2, weapon.VersatileDie, ability));
    }

    // A fighter with the Archery style, more nimble than strong: Archery counts for a ranged weapon only,
    // never for a thrown melee weapon.
    [TestCaseSource(nameof(Table))]
    public void NimbleFighterWithArchery(Weapon weapon)
    {
        var fighter = Fighter("Archery", strength: 14, dexterity: 18).With(_rules, weapon.Name);
        var ability = weapon.Ranged || weapon.Finesse ? 4 : 2;
        var archery = weapon.Ranged ? 2 : 0;

        fighter.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + 2 + archery, weapon.Die, ability));
    }

    // A cleric is proficient with the simple weapons only: the proficiency bonus counts for them, not the others.
    [TestCaseSource(nameof(Table))]
    public void ClericIsProficientWithSimpleWeapons(Weapon weapon)
    {
        var cleric = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Cleric").WithLevels(_rules, "Cleric", 1);
        cleric.Set("Strength", 18);
        cleric.Set("Dexterity", 14);
        cleric.With(_rules, weapon.Name);
        var ability = weapon.Ranged && !weapon.Finesse ? 2 : 4;

        cleric.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + (weapon.Simple ? 2 : 0), weapon.Die, ability));
    }

    // A monk of level 11, without armor: a monk weapon uses Dexterity, and rolls the d8 of Martial Arts where it is bigger.
    // The monk is proficient with the simple weapons and the shortsword.
    [TestCaseSource(nameof(Table))]
    public void MonkWithoutArmor(Weapon weapon)
    {
        var monk = new Character(_rules.Layer("Base")).WithLevels(_rules, "Monk", 11);
        monk.Set("Strength", 14);
        monk.Set("Dexterity", 18);
        monk.With(_rules, weapon.Name);
        var ability = weapon.MonkWeapon || weapon.Finesse || weapon.Ranged ? 4 : 2;
        var proficiency = weapon.Simple || weapon.Name == "Shortsword" ? 4 : 0;

        monk.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + proficiency, MonkDie(weapon, weapon.Die), ability));
        if (weapon.VersatileDie != null)
            monk.DescriptionOf($"{weapon.Name} in two hands")
                .Should().Be(weapon.Line(ability + proficiency, MonkDie(weapon, weapon.VersatileDie), ability));
    }

    // The weapon proficiencies of each class of the SRD 5.1: as the class a character starts with,
    // and as one it takes later (here with no first class at all), which gives what the table of multiclassing says.
    [TestCase("Barbarian", "simple, martial", "simple, martial")]
    [TestCase("Bard", "simple, Hand Crossbow, Longsword, Rapier, Shortsword", "")]
    [TestCase("Cleric", "simple", "")]
    [TestCase("Druid", "Club, Dagger, Dart, Javelin, Mace, Quarterstaff, Scimitar, Sickle, Sling, Spear", "")]
    [TestCase("Fighter", "simple, martial", "simple, martial")]
    [TestCase("Monk", "simple, Shortsword", "simple, Shortsword")]
    [TestCase("Paladin", "simple, martial", "simple, martial")]
    [TestCase("Ranger", "simple, martial", "simple, martial")]
    [TestCase("Rogue", "simple, Hand Crossbow, Longsword, Rapier, Shortsword", "")]
    [TestCase("Sorcerer", "Dagger, Dart, Sling, Quarterstaff, Light Crossbow", "")]
    [TestCase("Warlock", "simple", "simple")]
    [TestCase("Wizard", "Dagger, Dart, Sling, Quarterstaff, Light Crossbow", "")]
    public void ClassProficiency(string className, string asFirstClass, string asLaterClass)
    {
        var first = new Character(_rules.Layer("Base")).WithFirstClass(_rules, className).WithLevels(_rules, className, 1);
        var later = new Character(_rules.Layer("Base")).WithLevels(_rules, className, 1);

        ProficientWith(first).Should().BeEquivalentTo(Weapons(asFirstClass), "as the first class");
        ProficientWith(later).Should().BeEquivalentTo(Weapons(asLaterClass), "as a later class");
    }

    [TestCase("Dwarf", "Hill Dwarf", "Battleaxe, Handaxe, Light Hammer, Warhammer")]
    [TestCase("Elf", "High Elf", "Longsword, Shortsword, Shortbow, Longbow")]
    public void RaceProficiency(string race, string subrace, string weapons)
    {
        var character = new Character(_rules.Layer("Base"));
        character.Add(_rules.Layer(race));
        character.Choose(character.ChoiceNamed("Subrace"), _rules.Layer(subrace));

        ProficientWith(character).Should().BeEquivalentTo(Weapons(weapons));
    }

    // A warlock is proficient with the pact weapon, which takes the form of any melee weapon. A bow is none.
    [Test]
    public void PactWeaponIsProficientWithEveryMeleeWeapon()
    {
        var warlock = new Character(_rules.Layer("Base")).WithLevels(_rules, "Warlock", 3);
        warlock.Choose(warlock.ChoiceNamed("Pact Boon"), _rules.Layer("Pact of the Blade"));
        warlock.Add(_rules.Layer("Pact Weapon"));

        ProficientWith(warlock).Should().BeEquivalentTo(
            Table.Where(weapon => weapon.Simple || !weapon.Ranged).Select(weapon => weapon.Name));
    }

    // The characters checked by hand when the shape of this file was chosen.
    [TestCase("Dueling", "Longsword", "+7 to hit, 1d8+6 slashing damage.")]
    [TestCase("Dueling", "Longsword in two hands", "+7 to hit, 1d10+4 slashing damage.")]
    [TestCase("Dueling", "Unarmed Strike", "+7 to hit, 5 bludgeoning damage.")]
    [TestCase("Dueling with a shield", "Longsword", "+7 to hit, 1d8+6 slashing damage.")]
    [TestCase("Archery", "Longbow", "+7 to hit, 1d8+3 piercing damage.")]
    [TestCase("Rogue", "Rapier", "+5 to hit, 1d8+3 piercing damage.")]
    [TestCase("Rogue", "Dagger", "+5 to hit, 1d4+3 piercing damage.")]
    [TestCase("Weak wizard", "Quarterstaff", "+1 to hit, 1d6-1 bludgeoning damage.")]
    [TestCase("Weak wizard", "Quarterstaff in two hands", "+1 to hit, 1d8-1 bludgeoning damage.")]
    [TestCase("Weak wizard", "Unarmed Strike", "+1 to hit, 0 bludgeoning damage.")]
    [TestCase("Weak wizard with a greataxe", "Greataxe", "-1 to hit, 1d12-1 slashing damage.")]
    [TestCase("Monk", "Quarterstaff", "+5 to hit, 1d6+3 bludgeoning damage.")]
    [TestCase("Monk", "Quarterstaff in two hands", "+5 to hit, 1d8+3 bludgeoning damage.")]
    [TestCase("Monk", "Unarmed Strike", "+5 to hit, 1d4+3 bludgeoning damage.")]
    [TestCase("Monk 11", "Quarterstaff", "+7 to hit, 1d8+3 bludgeoning damage.")]
    [TestCase("Monk 11", "Quarterstaff in two hands", "+7 to hit, 1d8+3 bludgeoning damage.")]
    [TestCase("Monk 11", "Unarmed Strike", "+7 to hit, 1d8+3 bludgeoning damage.")]
    [TestCase("Elf wizard", "Longbow", "+5 to hit, 1d8+3 piercing damage.")]
    [TestCase("Dwarf wizard", "Handaxe", "+2 to hit, 1d6+0 slashing damage.")]
    public void CharacterCheckedByHand(string character, string feature, string line)
    {
        Read(character).DescriptionOf(feature).Should().Be(line);
    }

    [Test]
    public void VersatileWeaponTakesTwoHandsOnlyWhenTheyAreFree()
    {
        Read("Dueling").FeatureNames().Should().Contain("Longsword in two hands");
        Read("Dueling with a shield").FeatureNames().Should().NotContain("Longsword in two hands");

        var withADagger = Read("Dueling").With(_rules, "Dagger");
        withADagger.FeatureNames().Should().NotContain("Longsword in two hands");
        withADagger.DescriptionOf("Longsword").Should().Be("+7 to hit, 1d8+4 slashing damage.", "Dueling asks for no other weapon");
    }

    [Test]
    public void TwoDaggersEachSayTheirLine()
    {
        var fighter = Fighter("Dueling", strength: 16, dexterity: 14).With(_rules, "Dagger").With(_rules, "Dagger");

        fighter.Sheet["Weapons"].Should().Be(2);
        fighter.Sheet.Features.Where(feature => feature.Name == "Dagger").Select(feature => feature.Description)
            .Should().Equal(["+5 to hit, 1d4+3 piercing damage.", "+5 to hit, 1d4+3 piercing damage."],
                "Dueling counts for one weapon alone");
    }

    // Neither rolls a die, so a low score could take more away than there is.
    [TestCase("Unarmed Strike", "+0 to hit, 0 bludgeoning damage.")]
    [TestCase("Blowgun", "+0 to hit, 0 piercing damage.")]
    public void DamageIsNeverBelowZero(string feature, string line)
    {
        Fighter(null, strength: 6, dexterity: 6).With(_rules, "Blowgun").DescriptionOf(feature).Should().Be(line);
    }

    [TestCase(null, "+5 to hit, 1d8+3 piercing damage.", "+6 to hit, 1d8+4 slashing damage.")]
    [TestCase("Archery", "+7 to hit, 1d8+3 piercing damage.", "+6 to hit, 1d8+4 slashing damage.")]
    [TestCase("Dueling", "+5 to hit, 1d8+3 piercing damage.", "+6 to hit, 1d8+6 slashing damage.")]
    [TestCase("Defense", "+5 to hit, 1d8+3 piercing damage.", "+6 to hit, 1d8+4 slashing damage.")]
    public void FightingStyleAddsToItsWeaponsOnly(string? style, string longbow, string longsword)
    {
        var archer = Fighter(style, strength: 18, dexterity: 16).With(_rules, "Longbow");
        var swordsman = Fighter(style, strength: 18, dexterity: 16).With(_rules, "Longsword");

        archer.DescriptionOf("Longbow").Should().Be(longbow);
        swordsman.DescriptionOf("Longsword").Should().Be(longsword);
    }

    [TestCase("Leather Armor")]
    [TestCase("Shield")]
    public void MonkInArmorOrWithAShieldAttacksLikeAnybodyElse(string armor)
    {
        var monk = Read("Monk").With(_rules, armor);

        monk.DescriptionOf("Quarterstaff").Should().Be("+2 to hit, 1d6+0 bludgeoning damage.", "Strength 10, and its own d6");
        monk.DescriptionOf("Unarmed Strike").Should().Be("+2 to hit, 1 bludgeoning damage.");
        monk.Sheet.Features.Single(feature => feature.Name == "Unarmed Strike").Source.Should().Be("Weapon Attacks");
        monk.FeatureNames().Should().NotContain("Martial Arts");
        monk.Sheet["MartialArtsDie"].Should().Be(4, "the die stays what the table of the monk says");
    }

    // A weapon of each kind: those its proficiency counts for, simple and martial, and the weapons named.
    private static string[] Weapons(string kindsAndNames) =>
        kindsAndNames.Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(name => name switch
            {
                "simple" => Table.Where(weapon => weapon.Simple).Select(weapon => weapon.Name),
                "martial" => Table.Where(weapon => !weapon.Simple).Select(weapon => weapon.Name),
                _ => [name],
            })
            .Distinct()
            .ToArray();

    // The weapons whose proficiency the character has, read from the sheet of the character holding all of them.
    private string[] ProficientWith(Character character)
    {
        foreach (var weapon in Table)
            character.With(_rules, weapon.Name);

        return Table.Where(weapon => character.Sheet[$"{weapon.Name.Replace(" ", "")}Proficiency"] == 1)
            .Select(weapon => weapon.Name)
            .ToArray();
    }

    // Martial Arts rolls its d8 at level 11 in place of a smaller die of a monk weapon.
    private static string MonkDie(Weapon weapon, string die) =>
        weapon.MonkWeapon && int.Parse(die[2..]) < 8 ? "1d8" : die;

    // A human fighter of level 1 with this fighting style, or none.
    private Character Fighter(string? style, int strength, int dexterity)
    {
        var fighter = new Character(_rules.Layer("Base")).WithLevels(_rules, "Fighter", 1);
        fighter.Set("Strength", strength);
        fighter.Set("Dexterity", dexterity);

        if (style != null)
            fighter.Choose(fighter.ChoiceNamed("Fighting Style"), _rules.Layer($"{style} Fighting Style"));

        return fighter;
    }

    private Character Read(string character) => CharacterFile.Read(Characters[character], _rules);

    // Humans add 1 to every ability score, so the scores on the sheet are one more than those typed in.
    private static readonly Dictionary<string, string> Characters = new()
    {
        ["Dueling"] = Fighter5("Longsword"),
        ["Dueling with a shield"] = Fighter5("Longsword, Shield"),
        ["Archery"] = """
            base: Base
            values: { Strength: 13, Dexterity: 15 }
            layers: [Human, Fighter 1, Leather Armor, Longbow]
            picks:
              Fighter 1: { Fighting Style: Archery Fighting Style }
            """,
        ["Rogue"] = """
            base: Base
            values: { Strength: 9, Dexterity: 15 }
            layers: [Human, Rogue 1, Leather Armor, Rapier, Dagger]
            picks:
              Base: { First Class: Rogue as first class }
            """,
        ["Weak wizard"] = Wizard("Human", "Quarterstaff", strength: 7, dexterity: 13),
        ["Weak wizard with a greataxe"] = Wizard("Human", "Greataxe", strength: 7, dexterity: 13),
        ["Elf wizard"] = Wizard("Elf", "Longbow", strength: 8, dexterity: 14, subrace: "High Elf"),
        ["Dwarf wizard"] = Wizard("Dwarf", "Handaxe", strength: 10, dexterity: 12, subrace: "Hill Dwarf"),
        ["Monk"] = Monk(1),
        ["Monk 11"] = Monk(11),
    };

    // Strength 18 after an ability score improvement of 2, and Dueling.
    private static string Fighter5(string held) => $$"""
        base: Base
        values: { Strength: 15, Dexterity: 12 }
        layers: [Human, Fighter 1, Fighter 2, Fighter 3, Fighter 4, Fighter 5, Chain Mail, {{held}}]
        picks:
          Fighter 1: { Fighting Style: Dueling Fighting Style }
          Fighter 4: { Ability Score Improvement: [Strength +1, Strength +1] }
        """;

    private static string Wizard(string race, string weapon, int strength, int dexterity, string? subrace = null) => $$"""
        base: Base
        values: { Strength: {{strength}}, Dexterity: {{dexterity}} }
        layers: [{{race}}, Wizard 1, {{weapon}}]
        picks:
          Base: { First Class: Wizard as first class }
        {{(subrace == null ? "" : $"  {race}: {{ Subrace: {subrace} }}")}}
        """;

    private static string Monk(int level) => $$"""
        base: Base
        values: { Strength: 9, Dexterity: 15 }
        layers: [Human, {{string.Join(", ", Enumerable.Range(1, level).Select(at => $"Monk {at}"))}}, Quarterstaff]
        """;

    /// <summary>A row of the weapon table, and what follows from it.</summary>
    public record Weapon(string Name, string Kind, string Damage, string Properties)
    {
        public bool Simple => Kind.StartsWith("Simple");

        public bool Ranged => Kind.EndsWith("Ranged");

        public bool Finesse => Has("finesse");

        public bool TwoHanded => Has("two-handed");

        // The shortsword, and every simple melee weapon that is neither two-handed nor heavy.
        public bool MonkWeapon => Name == "Shortsword" || (Simple && !Ranged && !TwoHanded && !Has("heavy"));

        // "1d8", "2d6", "1" for the blowgun, "-" for the net.
        public string Die => Damage.Split(' ')[0];

        public string? VersatileDie => Regex.Match(Properties, @"versatile \((\w+)\)", RegexOptions.IgnoreCase) is
            { Success: true } versatile ? versatile.Groups[1].Value : null;

        public bool Has(string property) => Properties.Contains(property, StringComparison.OrdinalIgnoreCase);

        /// <summary>The line of the weapon on the sheet. A damage without a die adds to it; the net deals none.</summary>
        public string Line(int attack, string die, int damage) => die switch
        {
            "-" => $"{Signed(attack)} to hit.",
            "1" => $"{Signed(attack)} to hit, {1 + damage} {Damage.Split(' ')[1]} damage.",
            _ => $"{Signed(attack)} to hit, {die}{Signed(damage)} {Damage.Split(' ')[1]} damage.",
        };

        public override string ToString() => Name;

        private static string Signed(int number) => number < 0 ? $"{number}" : $"+{number}";
    }
}

internal static class Wielding
{
    /// <summary>Adds a weapon, or anything else held, to the character.</summary>
    public static Character With(this Character character, Rulebook rules, string layer)
    {
        character.Add(rules.Layer(layer));
        return character;
    }
}
