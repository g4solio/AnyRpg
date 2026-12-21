namespace MyRpg.Tests;

/// <summary>
/// The magic weapons and armors of equipment/magic-items.yml. One of a kind the player picks asks which one it is,
/// and the weapon or the armor picked comes with it.
/// </summary>
public class MagicWeaponTests
{
    private static readonly string[] Swords = ["Greatsword", "Longsword", "Rapier", "Scimitar", "Shortsword"];

    private static readonly string[] Armors =
    [
        "Padded Armor", "Leather Armor", "Studded Leather Armor", "Hide Armor", "Chain Shirt", "Scale Mail",
        "Breastplate", "Half Plate Armor", "Ring Mail", "Chain Mail", "Splint Armor", "Plate Armor",
    ];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // What each item asks for, and what it offers: the kinds its text names.
    [TestCase("Holy Avenger", "Sword")]
    [TestCase("Defender", "Sword")]
    [TestCase("Flame Tongue", "Sword")]
    public void AnySword(string item, string choice)
    {
        Offered(item, choice).Should().BeEquivalentTo(Swords);
    }

    [Test]
    public void VorpalSwordIsASwordThatSlashes()
    {
        Offered("Vorpal Sword", "Sword").Should().BeEquivalentTo("Greatsword", "Longsword", "Scimitar");
    }

    [Test]
    public void BerserkerAxeIsAnyAxe()
    {
        Offered("Berserker Axe", "Axe").Should().BeEquivalentTo("Battleaxe", "Greataxe", "Handaxe");
    }

    [TestCase("Weapon +1")]
    [TestCase("Weapon +2")]
    [TestCase("Weapon +3")]
    public void MagicWeaponIsAnyWeapon(string item)
    {
        Offered(item, "Weapon").Should().BeEquivalentTo(WeaponTests.Table.Select(weapon => weapon.Name));
    }

    [TestCase("Armor +1")]
    [TestCase("Armor +2")]
    [TestCase("Armor +3")]
    public void MagicArmorIsAnyArmor(string item)
    {
        Offered(item, "Armor").Should().BeEquivalentTo(Armors);
    }

    [Test]
    public void MithralArmorIsMediumOrHeavyButNotHide()
    {
        Offered("Mithral Armor", "Armor").Should().BeEquivalentTo(
            "Chain Shirt", "Scale Mail", "Breastplate", "Half Plate Armor", "Ring Mail", "Chain Mail", "Splint Armor", "Plate Armor");
    }

    // The weapon picked comes with the item: its line, and its count in Weapons. The bonus is only in words.
    [Test]
    public void PickedWeaponComesWithTheItem()
    {
        var character = Fighter(strength: 16).With(_rules, "Weapon +2");
        character.FeatureNames().Should().NotContain("Rapier");

        character.Choose(character.ChoiceNamed("Weapon"), _rules.Layer("Rapier"));

        character.DescriptionOf("Rapier").Should().Be("+5 to hit, 1d8+3 piercing damage.");
        character.DescriptionOf("Weapon +2").Should().Be("+2 to attack and damage rolls with this weapon.");
        character.Sheet.Explain("Weapons").Select(step => step.Source).Should().Equal("Base: Weapon Attacks", "Weapon +2: Rapier");
    }

    // The bonus each magic weapon gives to attack and damage rolls. It is in words: the line of the weapon does not add it.
    // A thief of Rogue 13 can attune to every one of them, with Use Magic Device.
    [TestCase("Weapon +1", "+1 to attack and damage rolls with this weapon.")]
    [TestCase("Weapon +2", "+2 to attack and damage rolls with this weapon.")]
    [TestCase("Weapon +3", "+3 to attack and damage rolls with this weapon.")]
    [TestCase("Berserker Axe", "+1 to attack and damage rolls with this axe.")]
    [TestCase("Holy Avenger", "+3 to attack and damage rolls with this sword.")]
    [TestCase("Vorpal Sword", "+3 to attack and damage rolls with this sword,")]
    [TestCase("Staff of Power", "+2 to attack and damage rolls with the staff")]
    public void BonusOfAMagicWeapon(string item, string bonus)
    {
        var thief = TestCharacters.Thief(13).With(_rules, item);

        thief.DescriptionOf(item).Should().StartWith(bonus);
    }

    // A weapon held in one hand stacks: a plain longsword in one hand, a magic one in the other.
    [Test]
    public void PlainAndMagicLongsword()
    {
        var character = Fighter(strength: 16).With(_rules, "Longsword").With(_rules, "Weapon +1");

        character.Choose(character.ChoiceNamed("Weapon"), _rules.Layer("Longsword"));

        character.Sheet["Weapons"].Should().Be(2);
        character.FeatureNames().Where(name => name == "Longsword").Should().HaveCount(2);
    }

    // A two-handed weapon does not stack: the magic greatsword is the one the character holds.
    [Test]
    public void GreatswordHeldAlreadyIsRefused()
    {
        var character = Fighter(strength: 16).With(_rules, "Greatsword").With(_rules, "Holy Avenger");

        character.Invoking(c => c.Choose(c.ChoiceNamed("Sword"), _rules.Layer("Greatsword")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Greatsword' is already on the character, and it does not stack.");
    }

    // The aura reaches 10 feet, and 30 from paladin level 17.
    [TestCase(1, 10)]
    [TestCase(16, 10)]
    [TestCase(17, 30)]
    public void HolyAvengerAura(int level, int feet)
    {
        var paladin = TestCharacters.Dnd5e("Paladin", level);
        paladin.With(_rules, "Holy Avenger");
        paladin.Choose(paladin.ChoiceNamed("Sword"), _rules.Layer("Longsword"));

        paladin.FailedChecks().Should().BeEmpty();
        paladin.DescriptionOf("Holy Aura").Should().Contain($"within {feet} feet");
        paladin.FeatureNames().Should().Contain(["Holy Avenger", "Longsword"]);
    }

    // Who is no paladin, nor a thief with Use Magic Device, cannot attune to it: the sheet lists what is missing,
    // and the item gives nothing of its own. The sword picked and the attunement it brings stay.
    [Test]
    public void HolyAvengerOnAFighter()
    {
        var fighter = Fighter(strength: 16).With(_rules, "Holy Avenger");
        fighter.Choose(fighter.ChoiceNamed("Sword"), _rules.Layer("Longsword"));

        fighter.FailedChecks().Should().Equal("Holy Avenger: Requires Paladin 1 or Use Magic Device");
        fighter.Sheet.Defines("HolyAuraRange").Should().BeFalse();
        fighter.FeatureNames().Should().NotContain(["Holy Avenger", "Holy Aura"]);
        fighter.DescriptionOf("Longsword").Should().Be("+5 to hit, 1d8+3 slashing damage.");
        fighter.Sheet["Attunements"].Should().Be(1);
    }

    // A thief who attunes to it with Use Magic Device has the aura of 10 feet: only a paladin's grows.
    [Test]
    public void HolyAvengerOnAThief()
    {
        var thief = TestCharacters.Thief(17).With(_rules, "Holy Avenger");

        thief.FailedChecks().Should().BeEmpty();
        thief.DescriptionOf("Holy Aura").Should().Contain("within 10 feet");
    }

    // The player types in how much of the +3 goes to AC this turn.
    [TestCase(0, 16, "+3", "+0")]
    [TestCase(2, 18, "+1", "+2")]
    [TestCase(3, 19, "+0", "+3")]
    public void DefenderMovesItsBonusToAC(int toAC, int ac, string toHit, string toArmor)
    {
        var fighter = Fighter(strength: 16).With(_rules, "Chain Mail").With(_rules, "Defender");
        fighter.Set("DefenderToAC", toAC);

        fighter.Sheet["AC"].Should().Be(ac, "16 chain mail and what moves");
        fighter.DescriptionOf("Defender").Should().StartWith($"{toHit} to attack and damage rolls with this sword, and {toArmor} to AC.");
        fighter.FailedChecks().Should().BeEmpty();
    }

    [TestCase(4)]
    [TestCase(-1)]
    public void DefenderMovesNoMoreThanItHas(int toAC)
    {
        var fighter = Fighter(strength: 16).With(_rules, "Defender");
        fighter.Set("DefenderToAC", toAC);

        fighter.FailedChecks().Should().Equal("Defender: Defender moves 0 to 3 to AC");
    }

    // Like Raging: the player adds it while the sword burns, and it needs the sword.
    [Test]
    public void FlameTongueAblaze()
    {
        var fighter = Fighter(strength: 16).With(_rules, "Flame Tongue").With(_rules, "Flame Tongue Ablaze");

        fighter.FailedChecks().Should().BeEmpty();
        fighter.DescriptionOf("Ablaze").Should().StartWith("Your sword deals 2d6 fire damage more on a hit");

        fighter.Remove(_rules.Layer("Flame Tongue"));

        fighter.FailedChecks().Should().Equal("Flame Tongue Ablaze: Requires Flame Tongue");
    }

    [Test]
    public void VorpalSword()
    {
        var fighter = Fighter(strength: 16).With(_rules, "Vorpal Sword");

        fighter.FeatureNames().Should().Contain(["Vorpal Sword", "Beheading"]);
        fighter.Sheet["Attunements"].Should().Be(1);
    }

    // 1 hit point more for each level.
    [Test]
    public void BerserkerAxe()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 5);
        fighter.Set("Constitution", 10);
        var hitPoints = fighter.Sheet["HP"];

        fighter.With(_rules, "Berserker Axe");
        fighter.Choose(fighter.ChoiceNamed("Axe"), _rules.Layer("Greataxe"));

        fighter.Sheet["HP"].Should().Be(hitPoints + 5);
        fighter.FeatureNames().Should().Contain(["Berserker Axe", "Curse", "Berserk", "Greataxe"]);
    }

    // The bonus adds to the armor picked. Until it is picked no armor is worn, and there is nothing to add to.
    [TestCase("Armor +1", 17)]
    [TestCase("Armor +2", 18)]
    [TestCase("Armor +3", 19)]
    public void MagicArmor(string item, int ac)
    {
        var character = Fighter(strength: 16).With(_rules, item);
        character.Set("Dexterity", 10);
        character.Sheet["AC"].Should().Be(10, "no armor yet");

        character.Choose(character.ChoiceNamed("Armor"), _rules.Layer("Chain Mail"));

        character.Sheet["AC"].Should().Be(ac, "16 chain mail and the bonus");
        character.FeatureNames().Should().Contain("Stealth Disadvantage");
    }

    // The shield comes with the magic one, and the bonus adds to the shield's 2. A shield held already is the same one.
    [TestCase("Shield +1", 13)]
    [TestCase("Shield +2", 14)]
    [TestCase("Shield +3", 15)]
    public void MagicShield(string item, int ac)
    {
        var character = Fighter(strength: 16).With(_rules, item);
        character.Set("Dexterity", 10);

        character.Sheet["AC"].Should().Be(ac);
        character.Sheet["WieldingShield"].Should().Be(1);

        character.Add(_rules.Layer("Shield"));
        character.Sheet["AC"].Should().Be(ac);
    }

    // No Strength requirement, and no disadvantage on Stealth: the armor reads WearingMithral.
    [Test]
    public void MithralArmor()
    {
        var human = new Character(_rules.Layer("Base")).With(_rules, "Human").With(_rules, "Mithral Armor");
        human.Set("Strength", 8);
        human.Choose(human.ChoiceNamed("Armor"), _rules.Layer("Plate Armor"));

        human.Sheet["AC"].Should().Be(18);
        human.Sheet["Speed"].Should().Be(30, "plate armor asks for Strength 15, and mithral asks for none");
        human.FeatureNames().Should().Contain("Mithral").And.NotContain("Stealth Disadvantage");
    }

    [Test]
    public void ArmorOfVulnerability()
    {
        var fighter = Fighter(strength: 16).With(_rules, "Armor of Vulnerability");

        fighter.Sheet["AC"].Should().Be(18, "it is a plate armor");
        fighter.Sheet["Attunements"].Should().Be(1);
        Offered("Armor of Vulnerability", "Resisted Damage").Should().BeEquivalentTo(
            "Armor of Vulnerability against Bludgeoning", "Armor of Vulnerability against Piercing",
            "Armor of Vulnerability against Slashing");

        fighter.Choose(fighter.ChoiceNamed("Resisted Damage"), _rules.Layer("Armor of Vulnerability against Slashing"));

        fighter.DescriptionOf("Resistance").Should().Be(
            "You have resistance to slashing damage. While cursed, you have vulnerability to bludgeoning and piercing damage.");
    }

    // What the player picked for an item, and what it typed in for the Defender, are read back the same.
    [Test]
    public void MagicWeaponsAreReadBackTheSame()
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 2);
        paladin.Set("Strength", 16);
        paladin.Set("DefenderToAC", 1);
        paladin.With(_rules, "Holy Avenger").With(_rules, "Defender");
        paladin.Choose(paladin.ChoiceNamed("Sword", "Holy Avenger"), _rules.Layer("Longsword"));
        paladin.Choose(paladin.ChoiceNamed("Sword", "Defender"), _rules.Layer("Shortsword"));

        var text = CharacterFile.Write(paladin);
        var copy = CharacterFile.Read(text, _rules);

        text.Should().Contain("DefenderToAC: 1");
        copy.Sheet["AC"].Should().Be(paladin.Sheet["AC"]);
        copy.Sheet.Features.Select(feature => $"{feature.Name}: {feature.Description}")
            .Should().Equal(paladin.Sheet.Features.Select(feature => $"{feature.Name}: {feature.Description}"));
    }

    // What the choice of the item offers.
    private IEnumerable<string> Offered(string item, string choice) =>
        _rules.Options(_rules.Layer(item).Choices.Single(asked => asked.Name == choice)).Select(layer => layer.Name);

    private Character Fighter(int strength)
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.Set("Strength", strength);
        return fighter;
    }
}
