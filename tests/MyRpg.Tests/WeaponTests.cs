using System.Text.RegularExpressions;

namespace MyRpg.Tests;

/// <summary>The weapons of the SRD 5.1, in equipment/weapons.yml, and who is proficient with them.</summary>
public class WeaponTests
{
    // The weapon table of the SRD 5.1: name, kind, cost, weight, damage, properties. "-" where it has none.
    public static readonly Weapon[] Table =
    [
        new("Club", "Simple Melee", "1 sp", "2 lb", "1d4 bludgeoning", "Light"),
        new("Dagger", "Simple Melee", "2 gp", "1 lb", "1d4 piercing", "Finesse, light, thrown (range 20/60)"),
        new("Greatclub", "Simple Melee", "2 sp", "10 lb", "1d8 bludgeoning", "Two-handed"),
        new("Handaxe", "Simple Melee", "5 gp", "2 lb", "1d6 slashing", "Light, thrown (range 20/60)"),
        new("Javelin", "Simple Melee", "5 sp", "2 lb", "1d6 piercing", "Thrown (range 30/120)"),
        new("Light Hammer", "Simple Melee", "2 gp", "2 lb", "1d4 bludgeoning", "Light, thrown (range 20/60)"),
        new("Mace", "Simple Melee", "5 gp", "4 lb", "1d6 bludgeoning", "-"),
        new("Quarterstaff", "Simple Melee", "2 sp", "4 lb", "1d6 bludgeoning", "Versatile (1d8)"),
        new("Sickle", "Simple Melee", "1 gp", "2 lb", "1d4 slashing", "Light"),
        new("Spear", "Simple Melee", "1 gp", "3 lb", "1d6 piercing", "Thrown (range 20/60), versatile (1d8)"),
        new("Light Crossbow", "Simple Ranged", "25 gp", "5 lb", "1d8 piercing", "Ammunition (range 80/320), loading, two-handed"),
        new("Dart", "Simple Ranged", "5 cp", "1/4 lb", "1d4 piercing", "Finesse, thrown (range 20/60)"),
        new("Shortbow", "Simple Ranged", "25 gp", "2 lb", "1d6 piercing", "Ammunition (range 80/320), two-handed"),
        new("Sling", "Simple Ranged", "1 sp", "-", "1d4 bludgeoning", "Ammunition (range 30/120)"),
        new("Battleaxe", "Martial Melee", "10 gp", "4 lb", "1d8 slashing", "Versatile (1d10)"),
        new("Flail", "Martial Melee", "10 gp", "2 lb", "1d8 bludgeoning", "-"),
        new("Glaive", "Martial Melee", "20 gp", "6 lb", "1d10 slashing", "Heavy, reach, two-handed"),
        new("Greataxe", "Martial Melee", "30 gp", "7 lb", "1d12 slashing", "Heavy, two-handed"),
        new("Greatsword", "Martial Melee", "50 gp", "6 lb", "2d6 slashing", "Heavy, two-handed"),
        new("Halberd", "Martial Melee", "20 gp", "6 lb", "1d10 slashing", "Heavy, reach, two-handed"),
        new("Lance", "Martial Melee", "10 gp", "6 lb", "1d12 piercing", "Reach, special"),
        new("Longsword", "Martial Melee", "15 gp", "3 lb", "1d8 slashing", "Versatile (1d10)"),
        new("Maul", "Martial Melee", "10 gp", "10 lb", "2d6 bludgeoning", "Heavy, two-handed"),
        new("Morningstar", "Martial Melee", "15 gp", "4 lb", "1d8 piercing", "-"),
        new("Pike", "Martial Melee", "5 gp", "18 lb", "1d10 piercing", "Heavy, reach, two-handed"),
        new("Rapier", "Martial Melee", "25 gp", "2 lb", "1d8 piercing", "Finesse"),
        new("Scimitar", "Martial Melee", "25 gp", "3 lb", "1d6 slashing", "Finesse, light"),
        new("Shortsword", "Martial Melee", "10 gp", "2 lb", "1d6 piercing", "Finesse, light"),
        new("Trident", "Martial Melee", "5 gp", "4 lb", "1d6 piercing", "Thrown (range 20/60), versatile (1d8)"),
        new("War Pick", "Martial Melee", "5 gp", "2 lb", "1d8 piercing", "-"),
        new("Warhammer", "Martial Melee", "15 gp", "2 lb", "1d8 bludgeoning", "Versatile (1d10)"),
        new("Whip", "Martial Melee", "2 gp", "3 lb", "1d4 slashing", "Finesse, reach"),
        new("Blowgun", "Martial Ranged", "10 gp", "1 lb", "1 piercing", "Ammunition (range 25/100), loading"),
        new("Hand Crossbow", "Martial Ranged", "75 gp", "3 lb", "1d6 piercing", "Ammunition (range 30/120), light, loading"),
        new("Heavy Crossbow", "Martial Ranged", "50 gp", "18 lb", "1d10 piercing", "Ammunition (range 100/400), heavy, loading, two-handed"),
        new("Longbow", "Martial Ranged", "50 gp", "2 lb", "1d8 piercing", "Ammunition (range 150/600), heavy, two-handed"),
        new("Net", "Martial Ranged", "1 gp", "3 lb", "-", "Special, thrown (range 5/15)"),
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

        layer.Groups.Should().Equal(weapon.Simple ? "Simple Weapon" : "Martial Weapon", $"{weapon.Kind} Weapon");
        layer.Stacks.Should().Be(!weapon.TwoHanded, "a weapon held in one hand can be held in each hand");
        layer.About["Cost"].Should().Be(weapon.Cost);

        if (weapon.Weight == "-")
            layer.About.Should().NotContainKey("Weight");
        else
            layer.About["Weight"].Should().Be(weapon.Weight);

        if (weapon.Properties == "-")
            layer.About.Should().NotContainKey("Properties");
        else if (weapon.Has("special"))
            layer.About["Properties"].Should().StartWith(weapon.Properties + ".", "what is special follows in short");
        else
            layer.About["Properties"].Should().Be(weapon.Properties);
    }

    // A fighter stronger than nimble, with the Dueling style and that weapon only: Strength, but for a ranged weapon
    // without finesse, tells the kind the weapon reads, and Dueling counts for a melee weapon in one hand.
    // Thrown, a melee weapon keeps its ability, and Dueling: it is still a melee weapon in one hand.
    [TestCaseSource(nameof(Table))]
    public void StrongFighterWithDueling(Weapon weapon)
    {
        var fighter = Fighter("Dueling", strength: 18, dexterity: 14).With(_rules, weapon.Name);
        var ability = weapon.Ranged && !weapon.Finesse ? 2 : 4;
        var dueling = !weapon.Ranged && weapon.InOneHand ? 2 : 0;

        fighter.Sheet["Weapons"].Should().Be(1);
        fighter.Sheet["Hands"].Should().Be(weapon.Hands);
        fighter.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + 2, weapon.Die, ability + dueling));
        if (weapon.VersatileDie != null)
            fighter.DescriptionOf($"{weapon.Name} in two hands").Should().Be(weapon.Line(ability + 2, weapon.VersatileDie, ability));

        fighter.FeatureNames().Contains($"{weapon.Name} thrown").Should().Be(weapon.Thrown);
        if (weapon.Thrown)
            fighter.DescriptionOf($"{weapon.Name} thrown").Should().Be(weapon.Line(4 + 2, weapon.Die, 4 + dueling));
    }

    // A fighter with the Archery style, more nimble than strong: Archery counts for a ranged weapon only,
    // never for a thrown melee weapon, which keeps the ability it uses in melee.
    [TestCaseSource(nameof(Table))]
    public void NimbleFighterWithArchery(Weapon weapon)
    {
        var fighter = Fighter("Archery", strength: 14, dexterity: 18).With(_rules, weapon.Name);
        var ability = weapon.Ranged || weapon.Finesse ? 4 : 2;
        var archery = weapon.Ranged ? 2 : 0;

        fighter.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + 2 + archery, weapon.Die, ability));
        if (weapon.Thrown)
            fighter.DescriptionOf($"{weapon.Name} thrown").Should().Be(weapon.Line(ability + 2, weapon.Die, ability));
    }

    // A cleric is proficient with the simple weapons only: the proficiency bonus counts for them, not the others.
    [TestCaseSource(nameof(Table))]
    public void ClericIsProficientWithSimpleWeapons(Weapon weapon)
    {
        var cleric = TestCharacters.Dnd5e("Cleric", 1);
        cleric.Set("Strength", 18);
        cleric.Set("Dexterity", 14);
        cleric.With(_rules, weapon.Name);
        var ability = weapon.Ranged && !weapon.Finesse ? 2 : 4;

        cleric.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + (weapon.Simple ? 2 : 0), weapon.Die, ability));
    }

    // A monk of level 11, without armor: a monk weapon uses Dexterity, and rolls the d8 of Martial Arts where it is bigger,
    // thrown too. Any other weapon takes Martial Arts away. The monk is proficient with the simple weapons and the shortsword.
    [TestCaseSource(nameof(Table))]
    public void MonkWithoutArmor(Weapon weapon)
    {
        var monk = new Character(_rules.Layer("Base")).WithLevels(_rules, "Monk", 11);
        monk.Set("Strength", 14);
        monk.Set("Dexterity", 18);
        monk.With(_rules, weapon.Name);
        var ability = weapon.MonkWeapon || weapon.Finesse || weapon.Ranged ? 4 : 2;
        var proficiency = weapon.Simple || weapon.Name == "Shortsword" ? 4 : 0;

        monk.FeatureNames().Contains("Martial Arts").Should().Be(weapon.MonkWeapon);
        monk.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + proficiency, MonkDie(weapon, weapon.Die), ability));
        if (weapon.VersatileDie != null)
            monk.DescriptionOf($"{weapon.Name} in two hands")
                .Should().Be(weapon.Line(ability + proficiency, MonkDie(weapon, weapon.VersatileDie), ability));
        if (weapon.Thrown)
            monk.DescriptionOf($"{weapon.Name} thrown").Should().Be(weapon.Line(ability + proficiency, MonkDie(weapon, weapon.Die), ability));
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

    // A versatile weapon held alone, without a shield, is in two hands, and takes both. Beside a shield or a second weapon
    // it is in one hand: its line in two hands goes, it takes one hand, and no check fails.
    [Test]
    public void VersatileWeaponTakesTwoHandsOnlyWhenTheyAreFree()
    {
        var alone = Read("Dueling");
        alone.FeatureNames().Should().Contain("Longsword in two hands");
        alone.Sheet["Hands"].Should().Be(2);

        var withAShield = Read("Dueling with a shield");
        withAShield.FeatureNames().Should().NotContain("Longsword in two hands");
        withAShield.Sheet["Hands"].Should().Be(2, "one for the longsword, one for the shield");
        withAShield.FailedChecks().Should().BeEmpty();

        var withADagger = Read("Dueling").With(_rules, "Dagger");
        withADagger.FeatureNames().Should().NotContain("Longsword in two hands");
        withADagger.DescriptionOf("Longsword").Should().Be("+7 to hit, 1d8+4 slashing damage.", "Dueling asks for no other weapon");
        withADagger.Sheet["Hands"].Should().Be(2, "one for each weapon");
        withADagger.FailedChecks().Should().BeEmpty();
    }

    // Each dagger says its line, but the bonus attack is one, made with the dagger in the other hand: its lines show once,
    // as the dagger's own.
    [Test]
    public void TwoDaggersEachSayTheirLine()
    {
        var fighter = Fighter("Dueling", strength: 16, dexterity: 14).With(_rules, "Dagger").With(_rules, "Dagger");

        fighter.Sheet["Weapons"].Should().Be(2);
        fighter.Sheet.Features.Where(feature => feature.Name == "Dagger").Select(feature => feature.Description)
            .Should().Equal(["+5 to hit, 1d4+3 piercing damage.", "+5 to hit, 1d4+3 piercing damage."],
                "Dueling counts for one weapon alone");
        fighter.Sheet.Features.Where(feature => feature.Name.EndsWith(" as a bonus attack"))
            .Select(feature => $"{feature.Name} ({feature.Source})")
            .Should().Equal("Dagger as a bonus attack (Dagger)", "Dagger thrown as a bonus attack (Dagger)");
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

    // A light melee weapon in each hand: each says its bonus attack, which adds no positive ability modifier to the damage,
    // unless with the Two-Weapon Fighting style, which is then listed.
    // Strength 16 (+3), Dexterity 14 (+2): the shortsword is a finesse weapon, and uses the better one.
    [TestCase(null, "+5 to hit, 1d6+0 piercing damage.", "+5 to hit, 1d6+0 slashing damage.")]
    [TestCase("Two-Weapon", "+5 to hit, 1d6+3 piercing damage.", "+5 to hit, 1d6+3 slashing damage.")]
    public void BonusAttackWithASecondLightWeapon(string? style, string shortsword, string handaxe)
    {
        var fighter = Fighter(style, strength: 16, dexterity: 14).With(_rules, "Shortsword").With(_rules, "Handaxe");

        fighter.DescriptionOf("Shortsword").Should().Be("+5 to hit, 1d6+3 piercing damage.");
        fighter.DescriptionOf("Shortsword as a bonus attack").Should().Be(shortsword);
        fighter.DescriptionOf("Handaxe as a bonus attack").Should().Be(handaxe);
        fighter.FeatureNames().Contains("Two-Weapon Fighting").Should().Be(style != null);
    }

    // A negative modifier counts all the same.
    [Test]
    public void BonusAttackKeepsANegativeModifier()
    {
        var fighter = Fighter(null, strength: 8, dexterity: 8).With(_rules, "Handaxe").With(_rules, "Light Hammer");

        fighter.DescriptionOf("Handaxe as a bonus attack").Should().Be("+1 to hit, 1d6-1 slashing damage.");
    }

    // A light weapon that can be thrown can be thrown for the bonus attack too: the dagger, the handaxe and the light hammer.
    // It reads the ability of its thrown line, and adds no positive modifier to the damage, unless with Two-Weapon Fighting.
    // Strength 16 (+3), Dexterity 14 (+2).
    [TestCase(null, "Dagger", "+5 to hit, 1d4+0 piercing damage.")]
    [TestCase(null, "Handaxe", "+5 to hit, 1d6+0 slashing damage.")]
    [TestCase(null, "Light Hammer", "+5 to hit, 1d4+0 bludgeoning damage.")]
    [TestCase("Two-Weapon", "Dagger", "+5 to hit, 1d4+3 piercing damage.")]
    [TestCase("Two-Weapon", "Handaxe", "+5 to hit, 1d6+3 slashing damage.")]
    [TestCase("Two-Weapon", "Light Hammer", "+5 to hit, 1d4+3 bludgeoning damage.")]
    public void BonusAttackWithASecondLightWeaponThrown(string? style, string weapon, string line)
    {
        var fighter = Fighter(style, strength: 16, dexterity: 14).With(_rules, "Sickle").With(_rules, weapon);

        fighter.DescriptionOf($"{weapon} thrown as a bonus attack").Should().Be(line);
        fighter.FeatureNames().Should().NotContain("Sickle thrown as a bonus attack", "a sickle cannot be thrown");
    }

    // With Dexterity the better ability, the dagger thrown for the bonus attack uses it, as its thrown line does,
    // and so does the handaxe of a monk with Martial Arts. Strength 10, Dexterity 16 (+3), one in each hand.
    [TestCase("Fighter", "Dagger", "+5 to hit, 1d4+3 piercing damage.", "+5 to hit, 1d4+0 piercing damage.")]
    [TestCase("Monk", "Handaxe", "+5 to hit, 1d6+3 slashing damage.", "+5 to hit, 1d6+0 slashing damage.")]
    public void BonusAttackThrownWithDexterity(string className, string weapon, string thrown, string bonusAttack)
    {
        var character = TestCharacters.Dnd5e(className, 1);
        character.Set("Strength", 10);
        character.Set("Dexterity", 16);
        character.With(_rules, weapon).With(_rules, weapon);

        character.Sheet.Features.Where(feature => feature.Name == $"{weapon} thrown").Select(feature => feature.Description)
            .Should().Equal(thrown, thrown);
        character.DescriptionOf($"{weapon} thrown as a bonus attack").Should().Be(bonusAttack);
    }

    // Two copies of a light melee weapon: one bonus attack, so each of its bonus-attack lines shows once.
    [TestCaseSource(nameof(Table))]
    public void TwoCopiesShowTheBonusAttackOnce(Weapon weapon)
    {
        var fighter = Fighter(null, strength: 16, dexterity: 14).With(_rules, weapon.Name);
        if (weapon.InOneHand)
            fighter.With(_rules, weapon.Name);

        var bonusAttacks = fighter.FeatureNames().Where(name => name.EndsWith(" as a bonus attack")).ToList();

        bonusAttacks.Should().OnlyHaveUniqueItems();
        bonusAttacks.Contains($"{weapon.Name} as a bonus attack").Should().Be(weapon.Has("light") && !weapon.Ranged);
    }

    // Improved Divine Smite: from Paladin 11 a hit with a melee weapon deals 1d8 radiant damage more, thrown too.
    // A bow is no melee weapon, and an unarmed strike no weapon. An improvised weapon is a melee weapon when it attacks
    // within 5 feet, and a ranged one when it is thrown. Strength 16 (+3), Dexterity 14 (+2), proficiency 4.
    [TestCase("Longsword", "Longsword", "+7 to hit, 1d8+3 slashing damage plus 1d8 radiant damage.")]
    [TestCase("Longsword", "Longsword in two hands", "+7 to hit, 1d10+3 slashing damage plus 1d8 radiant damage.")]
    [TestCase("Handaxe", "Handaxe", "+7 to hit, 1d6+3 slashing damage plus 1d8 radiant damage.")]
    [TestCase("Handaxe", "Handaxe thrown", "+7 to hit, 1d6+3 slashing damage plus 1d8 radiant damage.")]
    [TestCase("Longbow", "Longbow", "+6 to hit, 1d8+2 piercing damage.")]
    [TestCase("Longbow", "Unarmed Strike", "+7 to hit, 4 bludgeoning damage.")]
    [TestCase("Improvised Weapon", "Improvised Weapon", "+3 to hit, 1d4+3 damage plus 1d8 radiant damage.")]
    [TestCase("Improvised Weapon", "Improvised Weapon thrown", "+2 to hit, 1d4+2 damage.")]
    public void ImprovedDivineSmite(string weapon, string feature, string line)
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 10, strength: 16, dexterity: 14).With(_rules, weapon);
        paladin.DescriptionOf(feature).Should().Be(line.Replace(" plus 1d8 radiant damage", ""), "it waits for Paladin 11");

        paladin.Add(_rules.Layer("Paladin 11"));

        paladin.DescriptionOf(feature).Should().Be(line);
    }

    // Every line of a melee weapon says the radiant damage, and no line of a ranged weapon.
    [TestCaseSource(nameof(Table))]
    public void ImprovedDivineSmiteOnEveryMeleeWeapon(Weapon weapon)
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 11, strength: 16, dexterity: 14).With(_rules, weapon.Name);

        paladin.Sheet.Features.Where(feature => feature.Source == weapon.Name && feature.Name.StartsWith(weapon.Name))
            .Should().NotBeEmpty()
            .And.OnlyContain(feature => feature.Description.EndsWith(" plus 1d8 radiant damage.") == !weapon.Ranged);
    }

    // The bonus attack of a paladin with a light weapon in each hand, and the one thrown, are melee weapons too.
    [Test]
    public void ImprovedDivineSmiteOnTheBonusAttack()
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 11, strength: 16, dexterity: 14).With(_rules, "Dagger").With(_rules, "Handaxe");

        paladin.DescriptionOf("Handaxe as a bonus attack").Should().Be("+7 to hit, 1d6+0 slashing damage plus 1d8 radiant damage.");
        paladin.DescriptionOf("Handaxe thrown as a bonus attack").Should().Be("+7 to hit, 1d6+0 slashing damage plus 1d8 radiant damage.");
    }

    // A raging barbarian more nimble than strong: a finesse weapon uses Dexterity, which leaves the rage out of its damage.
    // A second line says what the weapon does with Strength instead: a lower attack, more damage.
    // Far more nimble, Strength and the rage deal less than Dexterity alone, and no line offers that.
    // Barbarian 1: proficiency 2, rage damage 2.
    [TestCase(14, 16, true, "+5 to hit, 1d8+3 piercing damage.", "+4 to hit, 1d8+4 piercing damage.")]
    [TestCase(14, 16, false, "+5 to hit, 1d8+3 piercing damage.", null)]
    [TestCase(10, 16, true, "+5 to hit, 1d8+3 piercing damage.", null)]
    [TestCase(16, 16, true, "+5 to hit, 1d8+5 piercing damage.", null)]
    [TestCase(18, 14, true, "+6 to hit, 1d8+6 piercing damage.", null)]
    public void RagingWithAFinesseWeaponSaysWhatStrengthDoes(int strength, int dexterity, bool raging, string rapier, string? withStrength)
    {
        var barbarian = TestCharacters.Dnd5e("Barbarian", 1, strength, dexterity).With(_rules, "Rapier");
        if (raging)
            barbarian.With(_rules, "Raging");

        barbarian.DescriptionOf("Rapier").Should().Be(rapier);
        if (withStrength == null)
            barbarian.FeatureNames().Should().NotContain("Rapier with Strength");
        else
            barbarian.DescriptionOf("Rapier with Strength").Should().Be(withStrength);
    }

    // A raging barbarian who is a monk too, without armor, Strength 14 (+2) and Dexterity 16 (+3): a finesse weapon,
    // and a monk weapon with Martial Arts, use Dexterity, so each has a line with Strength and the rage. No other weapon has one.
    [TestCaseSource(nameof(Table))]
    public void RagingMonkSaysWhatEachWeaponDoesWithStrength(Weapon weapon)
    {
        var monk = TestCharacters.Dnd5e("Barbarian", 1, strength: 14, dexterity: 16)
            .With(_rules, "Monk 1").With(_rules, weapon.Name).With(_rules, "Raging");
        monk.Set("Wisdom", 13);
        var withStrength = !weapon.Ranged && (weapon.Finesse || weapon.MonkWeapon);

        monk.FailedChecks().Should().BeEmpty();
        monk.FeatureNames().Contains($"{weapon.Name} with Strength").Should().Be(withStrength);
        if (withStrength)
            monk.DescriptionOf($"{weapon.Name} with Strength").Should().Be(weapon.Line(2 + 2, weapon.Die, 2 + 2));
    }

    // A monk in armor attacks like anybody else: its monk weapon uses Strength already, and says the rage on its own line.
    [Test]
    public void RagingMonkInArmorNeedsNoLineWithStrength()
    {
        var monk = TestCharacters.Dnd5e("Barbarian", 1, strength: 14, dexterity: 16)
            .With(_rules, "Monk 1").With(_rules, "Quarterstaff").With(_rules, "Raging");
        monk.Set("Wisdom", 13);

        monk.With(_rules, "Hide Armor");

        monk.DescriptionOf("Quarterstaff").Should().Be("+4 to hit, 1d6+4 bludgeoning damage.");
        monk.FeatureNames().Should().NotContain("Quarterstaff with Strength");
    }

    // A raging monk far more nimble than strong deals more with Dexterity than with Strength and the rage,
    // so no line offers Strength. Strength 13 (+1) and rage damage 2, against Dexterity 18 (+4).
    [Test]
    public void RagingMonkFarMoreNimbleNeedsNoLineWithStrength()
    {
        var monk = TestCharacters.Dnd5e("Barbarian", 1, strength: 13, dexterity: 18)
            .With(_rules, "Monk 1").With(_rules, "Quarterstaff").With(_rules, "Raging");
        monk.Set("Wisdom", 13);

        monk.DescriptionOf("Quarterstaff").Should().Be("+6 to hit, 1d6+4 bludgeoning damage.");
        monk.FeatureNames().Should().NotContain("Quarterstaff with Strength");
    }

    // A Large monster whose stat block rolls twice the dice of its weapons: the ogre, Strength 19 (+4), Dexterity 8 (-1),
    // proficiency 2 and proficient with every weapon. Each line of each weapon of the table rolls twice its dice.
    [TestCaseSource(nameof(Table))]
    public void LargeMonsterRollsTwiceTheDice(Weapon weapon)
    {
        var ogre = new Character(_rules.Layer("Monster")).With(_rules, "Ogre").With(_rules, weapon.Name);
        var ability = weapon.Ranged && !weapon.Finesse ? -1 : 4;

        ogre.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + 2, Twice(weapon.Die), ability));
        if (weapon.VersatileDie != null)
            ogre.DescriptionOf($"{weapon.Name} in two hands").Should().Be(weapon.Line(ability + 2, Twice(weapon.VersatileDie), ability));
        if (weapon.Thrown)
            ogre.DescriptionOf($"{weapon.Name} thrown").Should().Be(weapon.Line(ability + 2, Twice(weapon.Die), ability));
    }

    // The bonus attack asks for two light melee weapons: a light weapon and a longsword, or a hand crossbow, are not.
    // Without it, the Two-Weapon Fighting style is not listed either.
    [TestCase("Dagger", "Longsword")]
    [TestCase("Dagger", "Hand Crossbow")]
    [TestCase("Dagger", null)]
    public void NoBonusAttackWithoutTwoLightMeleeWeapons(string first, string? second)
    {
        var fighter = Fighter("Two-Weapon", strength: 16, dexterity: 14).With(_rules, first);
        if (second != null)
            fighter.With(_rules, second);

        fighter.FeatureNames().Should().NotContain(name => name.EndsWith(" as a bonus attack"));
        fighter.FeatureNames().Should().NotContain("Two-Weapon Fighting");
    }

    // A lance takes two hands unless its wielder is mounted, and Dueling counts for it only in one hand.
    [Test]
    public void LanceTakesOneHandOnAMount()
    {
        var fighter = Fighter("Dueling", strength: 18, dexterity: 14).With(_rules, "Lance").With(_rules, "Shield");

        fighter.FailedChecks().Should().Equal("Equipment: No more than two hands in use");
        fighter.DescriptionOf("Lance").Should().Be("+6 to hit, 1d12+4 piercing damage.");

        fighter.With(_rules, "Warhorse");

        fighter.Sheet["Hands"].Should().Be(2);
        fighter.FailedChecks().Should().BeEmpty();
        fighter.DescriptionOf("Lance").Should().Be("+6 to hit, 1d12+6 piercing damage.");
    }

    [TestCase("Greataxe", "Shield")]
    [TestCase("Longbow", "Dagger")]
    [TestCase("Longsword", "Dagger", "Dagger")]
    public void NoMoreThanTwoHands(params string[] held)
    {
        var fighter = Fighter(null, strength: 16, dexterity: 14);
        foreach (var item in held)
            fighter.With(_rules, item);

        fighter.FailedChecks().Should().Equal("Equipment: No more than two hands in use");
    }

    // A Small creature has disadvantage with a heavy weapon: the halfling says so, the human does not.
    [TestCaseSource(nameof(Table))]
    public void HeavyWeaponIsTooHeavyForASmallCreature(Weapon weapon)
    {
        var halfling = Fighter(null, strength: 16, dexterity: 14).With(_rules, "Halfling").With(_rules, weapon.Name);
        var human = Fighter(null, strength: 16, dexterity: 14).With(_rules, "Human").With(_rules, weapon.Name);

        halfling.FeatureNames().Contains("Too Heavy").Should().Be(weapon.Has("heavy"));
        human.FeatureNames().Should().NotContain("Too Heavy");
    }

    // An improvised weapon is used without proficiency: Strength in melee, Dexterity thrown. Dueling counts in melee.
    [Test]
    public void ImprovisedWeapon()
    {
        var fighter = Fighter("Dueling", strength: 18, dexterity: 14).With(_rules, "Improvised Weapon");

        fighter.DescriptionOf("Improvised Weapon").Should().Be("+4 to hit, 1d4+6 damage.");
        fighter.DescriptionOf("Improvised Weapon thrown").Should().Be("+2 to hit, 1d4+2 damage.");
    }

    // Silvering a weapon costs 100 gp. It is noted next to the weapon, and is no second weapon:
    // the longsword is still the only one, for Dueling and for its second hand, which it takes.
    [Test]
    public void SilveredWeaponIsNoSecondWeapon()
    {
        var fighter = Fighter("Dueling", strength: 18, dexterity: 14).With(_rules, "Longsword").With(_rules, "Silvered Weapon");

        _rules.Layer("Silvered Weapon").About["Cost"].Should().Be("100 gp");
        fighter.FeatureNames().Should().Contain(["Silvered", "Longsword in two hands"]);
        fighter.DescriptionOf("Longsword").Should().Be("+6 to hit, 1d8+6 slashing damage.");
        fighter.Sheet["Hands"].Should().Be(2);
    }

    // Martial Arts asks for no armor, no shield, and monk weapons only: a dart is a simple ranged weapon, so no monk weapon.
    [TestCase("Leather Armor")]
    [TestCase("Shield")]
    [TestCase("Dart")]
    public void MonkWithoutMartialArtsAttacksLikeAnybodyElse(string armorOrWeapon)
    {
        var monk = Read("Monk").With(_rules, armorOrWeapon);

        monk.DescriptionOf("Quarterstaff").Should().Be("+2 to hit, 1d6+0 bludgeoning damage.", "Strength 10, and its own d6");
        monk.DescriptionOf("Unarmed Strike").Should().Be("+2 to hit, 1 bludgeoning damage.");
        monk.Sheet.Features.Single(feature => feature.Name == "Unarmed Strike").Source.Should().Be("Unarmed Strike");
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

    // A Large monster rolls twice the dice of the table: "2d8" for "1d8", "4d6" for "2d6". The blowgun and the net roll none.
    private static string Twice(string die) =>
        die.Split('d') is [var count, var sides] ? $"{2 * int.Parse(count)}d{sides}" : die;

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
    public record Weapon(string Name, string Kind, string Cost, string Weight, string Damage, string Properties)
    {
        public bool Simple => Kind.StartsWith("Simple");

        public bool Ranged => Kind.EndsWith("Ranged");

        public bool Finesse => Has("finesse");

        public bool TwoHanded => Has("two-handed");

        // A melee weapon that can be thrown, so it has a line for that. The dart and the net are ranged weapons already.
        public bool Thrown => !Ranged && Has("thrown");

        // Can be held in one hand, as Dueling asks of a melee weapon: neither two-handed nor the lance of a rider without a mount.
        public bool InOneHand => !TwoHanded && Name != "Lance";

        // The hands the weapon takes when it is the only one: two for a two-handed weapon, for a versatile one,
        // held in two hands while the other hand is free, and for the lance of a rider without a mount.
        public int Hands => InOneHand && VersatileDie == null ? 1 : 2;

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
