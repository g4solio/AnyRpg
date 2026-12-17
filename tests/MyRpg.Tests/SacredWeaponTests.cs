namespace MyRpg.Tests;

/// <summary>Sacred Weapon, in classes/oath-of-devotion.yml: the layer a paladin of devotion has while its weapon is sacred.</summary>
public class SacredWeaponTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // A paladin of devotion of level 3 with Charisma 16 (+3) and Dexterity 16 (+3), with each weapon of the table
    // and Strength above, equal to and below Dexterity. The attack adds 3, whatever ability it uses. The damage does not.
    [Test]
    public void EachWeapon(
        [ValueSource(typeof(WeaponTests), nameof(WeaponTests.Table))] WeaponTests.Weapon weapon,
        [Values(18, 16, 14)] int strength)
    {
        var paladin = Paladin(3, strength, dexterity: 16).With(_rules, weapon.Name).With(_rules, "Sacred Weapon");
        var strengthMod = (strength - 10) / 2;
        var ability = weapon.Finesse ? Math.Max(strengthMod, 3) : weapon.Ranged ? 3 : strengthMod;

        paladin.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + 2 + 3, weapon.Die, ability));
        if (weapon.VersatileDie != null)
            paladin.DescriptionOf($"{weapon.Name} in two hands").Should().Be(weapon.Line(ability + 2 + 3, weapon.VersatileDie, ability));
    }

    // Archery adds to the attack of a ranged weapon too: both count.
    [Test]
    public void ArcheryAddsToo()
    {
        var paladin = Paladin(3, strength: 10, dexterity: 16).With(_rules, "Fighter 1");
        var fighterStyle = paladin.Choices.Single(choice => choice.Name == "Fighting Style" && choice.Source == "Fighter 1");
        paladin.Choose(fighterStyle, _rules.Layer("Archery Fighting Style"));
        paladin.With(_rules, "Longbow").With(_rules, "Sacred Weapon");

        paladin.DescriptionOf("Longbow").Should().Be("+10 to hit, 1d8+3 piercing damage.", "3 Dexterity, 2 Archery, 2 proficiency, 3 Charisma");
        paladin.Sheet.Explain("RangedAttack").Select(step => step.Source)
            .Should().Equal("Base: Weapon Attacks", "Fighter 1: Archery Fighting Style", "Sacred Weapon");
    }

    // A sacred weapon thrown is still the sacred weapon: its line adds the bonus too, with the ability it uses.
    [Test]
    public void ThrownLineAddsToo()
    {
        var strong = Paladin(3, strength: 16, dexterity: 10).With(_rules, "Handaxe").With(_rules, "Sacred Weapon");
        strong.DescriptionOf("Handaxe thrown").Should().Be("+8 to hit, 1d6+3 slashing damage.", "3 Strength, 2 proficiency, 3 Charisma");

        var nimble = Paladin(3, strength: 10, dexterity: 16).With(_rules, "Dagger").With(_rules, "Sacred Weapon");
        nimble.DescriptionOf("Dagger thrown").Should().Be("+8 to hit, 1d4+3 piercing damage.", "3 Dexterity, 2 proficiency, 3 Charisma");
    }

    // An unarmed strike holds no weapon, so it adds nothing.
    [Test]
    public void UnarmedStrikeIsNoSacredWeapon()
    {
        var paladin = Paladin(3, strength: 16, dexterity: 10).With(_rules, "Longsword").With(_rules, "Sacred Weapon");

        paladin.DescriptionOf("Longsword").Should().Be("+8 to hit, 1d8+3 slashing damage.");
        paladin.DescriptionOf("Unarmed Strike").Should().Be("+5 to hit, 4 bludgeoning damage.");
    }

    // One weapon is sacred. With one in each hand the sheet cannot tell which, so neither line adds the bonus:
    // the feature says it.
    [Test]
    public void TwoWeaponsAddNothing()
    {
        var paladin = Paladin(3, strength: 16, dexterity: 10).With(_rules, "Shortsword").With(_rules, "Shortsword").With(_rules, "Sacred Weapon");

        paladin.Sheet.Features.Where(feature => feature.Name == "Shortsword").Select(feature => feature.Description)
            .Should().Equal(["+5 to hit, 1d6+3 piercing damage.", "+5 to hit, 1d6+3 piercing damage."]);
        paladin.DescriptionOf("Sacred Attack").Should().StartWith("You add 3 to the attack rolls of the sacred weapon.");
    }

    // The sheet says in short what holds while the weapon is sacred.
    [Test]
    public void SheetSaysWhatHoldsNow()
    {
        var paladin = Paladin(3, strength: 16, dexterity: 10);
        paladin.FeatureNames().Should().NotContain("Sacred Attack", "no weapon is sacred");

        paladin.With(_rules, "Sacred Weapon");

        paladin.Sheet.Features.Where(feature => feature.Source == "Sacred Weapon").Select(feature => feature.Name)
            .Should().Equal("Sacred Attack", "Sacred Light");
        paladin.FailedChecks().Should().BeEmpty();
    }

    // Sacred Weapon ends when the paladin falls unconscious: the sheet lists the failed check, and the player takes the layer off.
    [Test]
    public void FallingUnconsciousEndsIt()
    {
        var paladin = Paladin(3, strength: 16, dexterity: 10).With(_rules, "Longsword").With(_rules, "Sacred Weapon");

        paladin.Add(_rules.Layer("Unconscious"));
        paladin.FailedChecks().Should().Equal("Sacred Weapon: Sacred Weapon ends when the paladin falls unconscious");

        paladin.Remove(_rules.Layer("Sacred Weapon"));
        paladin.FailedChecks().Should().BeEmpty();
    }

    // Who has not sworn the oath can be given the layer: the sheet lists the oath missing, and adds nothing.
    [Test]
    public void WhoHasNotSwornTheOathFailsACheck()
    {
        var paladin = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Paladin").WithLevels(_rules, "Paladin", 3);
        paladin.Set("Strength", 16);
        paladin.Set("Charisma", 16);
        paladin.With(_rules, "Longsword").With(_rules, "Sacred Weapon");

        paladin.FailedChecks().Should().Equal("Sacred Weapon: Requires Oath of Devotion");
        paladin.DescriptionOf("Longsword").Should().Be("+5 to hit, 1d8+3 slashing damage.");
    }

    // When the minute is over the player takes the layer off, and the sheet is the one from before.
    [Test]
    public void TheMinuteIsOver()
    {
        var paladin = Paladin(3, strength: 16, dexterity: 14).With(_rules, "Rapier");
        var before = paladin.DescriptionOf("Rapier");

        paladin.Add(_rules.Layer("Sacred Weapon"));
        paladin.DescriptionOf("Rapier").Should().Be("+8 to hit, 1d8+3 piercing damage.");

        paladin.Remove(_rules.Layer("Sacred Weapon"));
        paladin.DescriptionOf("Rapier").Should().Be(before).And.Be("+5 to hit, 1d8+3 piercing damage.");
    }

    private Character Paladin(int level, int strength, int dexterity)
    {
        var paladin = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Paladin").WithLevels(_rules, "Paladin", level);
        paladin.Choose(paladin.ChoiceNamed("Sacred Oath"), _rules.Layer("Oath of Devotion"));
        paladin.Set("Strength", strength);
        paladin.Set("Dexterity", dexterity);
        paladin.Set("Charisma", 16);
        return paladin;
    }
}
