namespace MyRpg.Tests;

/// <summary>Raging, in classes/barbarian.yml: the layer a barbarian has while a rage lasts.</summary>
public class RagingTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // The rage damage of the Barbarian table, on a longsword in one hand and in two, and on the unarmed strike.
    // Strength 16: +3. The attack stays as it is.
    [TestCase(1, 2, 2)]
    [TestCase(9, 4, 3)]
    [TestCase(16, 5, 4)]
    public void RageAddsItsDamageToMeleeAttacksWithStrength(int level, int proficiency, int rageDamage)
    {
        var barbarian = Barbarian(level, strength: 16, dexterity: 10).With(_rules, "Longsword").With(_rules, "Raging");
        var toHit = $"+{3 + proficiency} to hit";

        barbarian.DescriptionOf("Longsword").Should().Be($"{toHit}, 1d8+{3 + rageDamage} slashing damage.");
        barbarian.DescriptionOf("Longsword in two hands").Should().Be($"{toHit}, 1d10+{3 + rageDamage} slashing damage.");
        barbarian.DescriptionOf("Unarmed Strike").Should().Be($"{toHit}, {1 + 3 + rageDamage} bludgeoning damage.");
        barbarian.Sheet.Explain("MeleeDamage").Select(step => step.Source).Should().Equal("Base: Weapon Attacks", "Raging");
    }

    // A raging barbarian of level 1 with each weapon of the table, Dexterity 16 (+3) and Strength above, equal to and below it.
    // A melee weapon adds the rage damage, 2. A finesse weapon uses the better of the two abilities for the attack
    // and the damage alike, and adds it only where that is Strength. A ranged weapon never adds it, nor a melee weapon thrown.
    [Test]
    public void EachWeapon(
        [ValueSource(typeof(WeaponTests), nameof(WeaponTests.Table))] WeaponTests.Weapon weapon,
        [Values(18, 16, 14)] int strength)
    {
        var barbarian = Barbarian(1, strength, dexterity: 16).With(_rules, weapon.Name).With(_rules, "Raging");
        var strengthMod = (strength - 10) / 2;
        var ability = weapon.Finesse ? Math.Max(strengthMod, 3) : weapon.Ranged ? 3 : strengthMod;
        var rage = !weapon.Ranged && (!weapon.Finesse || strengthMod >= 3) ? 2 : 0;

        barbarian.DescriptionOf(weapon.Name).Should().Be(weapon.Line(ability + 2, weapon.Die, ability + rage));
        if (weapon.VersatileDie != null)
            barbarian.DescriptionOf($"{weapon.Name} in two hands").Should().Be(weapon.Line(ability + 2, weapon.VersatileDie, ability + rage));
        if (weapon.Thrown)
            barbarian.DescriptionOf($"{weapon.Name} thrown").Should().Be(weapon.Line(ability + 2, weapon.Die, ability));
    }

    // The lines checked by hand. Barbarian 1: proficiency 2, rage damage 2.
    // The handaxe shows its melee line. The dart is a ranged weapon, also where it uses Strength.
    [TestCase(18, 14, "Rapier", "+6 to hit, 1d8+6 piercing damage.")]
    [TestCase(16, 16, "Rapier", "+5 to hit, 1d8+5 piercing damage.")]
    [TestCase(14, 18, "Rapier", "+6 to hit, 1d8+4 piercing damage.")]
    [TestCase(18, 14, "Longbow", "+4 to hit, 1d8+2 piercing damage.")]
    [TestCase(14, 18, "Handaxe", "+4 to hit, 1d6+4 slashing damage.")]
    [TestCase(18, 14, "Dart", "+6 to hit, 1d4+4 piercing damage.")]
    public void CheckedByHand(int strength, int dexterity, string weapon, string line)
    {
        Barbarian(1, strength, dexterity).With(_rules, weapon).With(_rules, "Raging").DescriptionOf(weapon).Should().Be(line);
    }

    // A barbarian who is a monk too: level 2, proficiency 2. With Martial Arts a monk weapon and the unarmed strike
    // use the better of Strength and Dexterity, for the attack and the damage alike, and add the rage damage only
    // where that is Strength. In armor they use Strength, as a melee weapon does.
    [TestCase(16, 14, null, "Quarterstaff", "+5 to hit, 1d6+5 bludgeoning damage.")]
    [TestCase(16, 14, null, "Unarmed Strike", "+5 to hit, 1d4+5 bludgeoning damage.")]
    [TestCase(14, 16, null, "Quarterstaff", "+5 to hit, 1d6+3 bludgeoning damage.")]
    [TestCase(14, 16, null, "Quarterstaff in two hands", "+5 to hit, 1d8+3 bludgeoning damage.")]
    [TestCase(14, 16, null, "Unarmed Strike", "+5 to hit, 1d4+3 bludgeoning damage.")]
    [TestCase(14, 16, "Hide Armor", "Quarterstaff", "+4 to hit, 1d6+4 bludgeoning damage.")]
    [TestCase(14, 16, "Hide Armor", "Unarmed Strike", "+4 to hit, 5 bludgeoning damage.")]
    public void MonkBarbarian(int strength, int dexterity, string? armor, string feature, string line)
    {
        var monk = Barbarian(1, strength, dexterity).With(_rules, "Monk 1").With(_rules, "Quarterstaff").With(_rules, "Raging");
        monk.Set("Wisdom", 13);
        if (armor != null)
            monk.Add(_rules.Layer(armor));

        monk.FailedChecks().Should().BeEmpty();
        monk.DescriptionOf(feature).Should().Be(line);
    }

    // Dueling adds to a melee weapon in one hand, the rage to any melee weapon with Strength: both count.
    [Test]
    public void DuelingAddsToo()
    {
        var barbarian = Barbarian(1, strength: 16, dexterity: 10).With(_rules, "Fighter 1");
        barbarian.Choose(barbarian.ChoiceNamed("Fighting Style"), _rules.Layer("Dueling Fighting Style"));
        barbarian.With(_rules, "Longsword").With(_rules, "Raging");

        barbarian.DescriptionOf("Longsword").Should().Be("+5 to hit, 1d8+7 slashing damage.", "3 Strength, 2 Dueling, 2 rage");
        barbarian.DescriptionOf("Longsword in two hands").Should().Be("+5 to hit, 1d10+5 slashing damage.", "Dueling asks for one hand");
    }

    // The sheet says in short what holds while the rage lasts: the three benefits, and no spells.
    [Test]
    public void SheetSaysWhatHoldsNow()
    {
        var barbarian = Barbarian(9, strength: 16, dexterity: 10);
        barbarian.FeatureNames().Should().NotContain("Rage Damage", "the barbarian does not rage");

        barbarian.With(_rules, "Raging");

        barbarian.Sheet.Features.Where(feature => feature.Source == "Raging").Select(feature => feature.Name)
            .Should().Equal("Strength Advantage", "Rage Damage", "Damage Resistance", "No Spellcasting");
        barbarian.DescriptionOf("Rage Damage").Should().Contain("3 more damage");
        barbarian.FailedChecks().Should().BeEmpty();
    }

    // Heavy armor takes the benefits of the rage away: the damage, and what the sheet says of them. Not the spells.
    [Test]
    public void HeavyArmorTakesTheBenefitsAway()
    {
        var barbarian = Barbarian(1, strength: 16, dexterity: 10).With(_rules, "Longsword").With(_rules, "Raging");

        barbarian.Add(_rules.Layer("Chain Mail"));

        barbarian.DescriptionOf("Longsword").Should().Be("+5 to hit, 1d8+3 slashing damage.");
        barbarian.DescriptionOf("Unarmed Strike").Should().Be("+5 to hit, 4 bludgeoning damage.");
        barbarian.Sheet.Features.Where(feature => feature.Source == "Raging").Select(feature => feature.Name)
            .Should().Equal("No Spellcasting");

        barbarian.Remove(_rules.Layer("Chain Mail"));
        barbarian.Add(_rules.Layer("Half Plate Armor"));

        barbarian.DescriptionOf("Longsword").Should().Be("+5 to hit, 1d8+5 slashing damage.", "medium armor keeps them");
        barbarian.FeatureNames().Should().Contain(["Strength Advantage", "Rage Damage", "Damage Resistance"]);
    }

    // What holds only in a rage is listed only then: Relentless Rage, and the Mindless Rage of a berserker.
    // Heavy armor takes away the three benefits of the rage, not these.
    [Test]
    public void WhatHoldsOnlyInARageIsListedOnlyThen()
    {
        var barbarian = Barbarian(11, strength: 16, dexterity: 10);
        barbarian.Choose(barbarian.ChoiceNamed("Primal Path"), _rules.Layer("Path of the Berserker"));
        barbarian.Sheet["Raging"].Should().Be(0);
        barbarian.FeatureNames().Should().NotContain(["Relentless Rage", "Mindless Rage"]);

        barbarian.Add(_rules.Layer("Raging"));
        barbarian.Sheet["Raging"].Should().Be(1);
        barbarian.FeatureNames().Should().Contain(["Relentless Rage", "Mindless Rage"]);

        barbarian.Add(_rules.Layer("Chain Mail"));
        barbarian.FeatureNames().Should().Contain(["Relentless Rage", "Mindless Rage"]);

        Barbarian(10, strength: 16, dexterity: 10).With(_rules, "Raging").FeatureNames()
            .Should().NotContain("Relentless Rage", "it comes at level 11");
    }

    // Mindless Rage: a raging berserker of level 6 cannot be charmed or frightened,
    // and a charm or a fear it had when the rage started waits until the rage ends.
    [TestCase("Charmed", "Charm Suspended")]
    [TestCase("Frightened", "Fear Suspended")]
    public void MindlessRageSuspendsCharmAndFear(string condition, string suspended)
    {
        var berserker = Barbarian(6, strength: 16, dexterity: 10);
        berserker.Choose(berserker.ChoiceNamed("Primal Path"), _rules.Layer("Path of the Berserker"));
        berserker.Add(_rules.Layer(condition));
        berserker.FeatureNames().Should().Contain(condition).And.NotContain(suspended);

        berserker.Add(_rules.Layer("Raging"));
        berserker.FeatureNames().Should().Contain(suspended).And.NotContain(condition);
        berserker.DescriptionOf(suspended).Should().Contain("until the rage ends");
        berserker.FailedChecks().Should().BeEmpty();

        berserker.Remove(_rules.Layer("Raging"));
        berserker.FeatureNames().Should().Contain(condition).And.NotContain(suspended);
    }

    // Before level 6 a berserker's rage suspends nothing.
    [Test]
    public void MindlessRageComesAtLevel6()
    {
        var berserker = Barbarian(5, strength: 16, dexterity: 10);
        berserker.Choose(berserker.ChoiceNamed("Primal Path"), _rules.Layer("Path of the Berserker"));

        berserker.With(_rules, "Charmed").With(_rules, "Raging").FeatureNames()
            .Should().Contain("Charmed").And.NotContain("Charm Suspended");
    }

    // A rage ends early when the barbarian falls unconscious: the sheet lists the failed check, and the player takes Raging off.
    [Test]
    public void FallingUnconsciousEndsTheRage()
    {
        var barbarian = Barbarian(1, strength: 16, dexterity: 10).With(_rules, "Raging");

        barbarian.Add(_rules.Layer("Unconscious"));
        barbarian.Sheet["Unconscious"].Should().Be(1);
        barbarian.FailedChecks().Should().Equal("Raging: A rage ends when the barbarian falls unconscious");

        barbarian.Remove(_rules.Layer("Raging"));
        barbarian.FailedChecks().Should().BeEmpty();
    }

    // Who is no barbarian can be given the layer: the sheet lists the class missing, and adds no damage.
    [Test]
    public void WhoIsNoBarbarianFailsACheck()
    {
        var fighter = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Fighter").WithLevels(_rules, "Fighter", 1);
        fighter.Set("Strength", 16);
        fighter.With(_rules, "Longsword").With(_rules, "Raging");

        fighter.FailedChecks().Should().Equal("Raging: Requires Barbarian 1");
        fighter.DescriptionOf("Longsword").Should().Be("+5 to hit, 1d8+3 slashing damage.");
    }

    // When the rage ends the player takes the layer off, and the sheet is the one from before.
    [Test]
    public void TheRageEnds()
    {
        var barbarian = Barbarian(1, strength: 16, dexterity: 14).With(_rules, "Rapier").With(_rules, "Greataxe");
        var before = Everything(barbarian.Sheet);

        barbarian.Add(_rules.Layer("Raging"));
        Everything(barbarian.Sheet).Should().NotEqual(before);

        barbarian.Remove(_rules.Layer("Raging"));
        Everything(barbarian.Sheet).Should().Equal(before);
    }

    // Every value with its number, and every feature with its text.
    private static string[] Everything(Sheet sheet) =>
    [
        .. sheet.Values.Select(value => $"{value} {sheet[value]}"),
        .. sheet.Features.Select(feature => $"{feature.Name} ({feature.Source}): {feature.Description}"),
    ];

    private Character Barbarian(int level, int strength, int dexterity)
    {
        var barbarian = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Barbarian").WithLevels(_rules, "Barbarian", level);
        barbarian.Set("Strength", strength);
        barbarian.Set("Dexterity", dexterity);
        return barbarian;
    }
}
