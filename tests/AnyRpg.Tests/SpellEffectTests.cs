namespace AnyRpg.Tests;

/// <summary>
/// The spells in spells/ that are followed by the layer of their effect, like mage armor, haste and shield of faith.
/// The player adds the layer while the effect lasts, like Raging.
/// </summary>
public class SpellEffectTests
{
    private static readonly string[] Effects =
    [
        "Under Longstrider", "Under Mage Armor", "Shielded", "Under Shield of Faith",
        "Aided", "Under Barkskin", "Under Darkvision", "Enlarged", "Reduced", "Under Pass without Trace", "Under Spider Climb", "Under Warding Bond",
        "Hasted", "Slowed", "Under True Seeing", "Under Feeblemind",
    ];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // Any creature can be the target, a monster too: each layer reads only what a character and a monster both have.
    [Test]
    public void AnyCreatureCanHaveTheEffect([ValueSource(nameof(Effects))] string effect)
    {
        var goblin = new Character(_rules.Layer("Monster")).With(_rules, "Goblin").With(_rules, effect);
        var dwarf = TestCharacters.DwarfFighter().With(_rules, effect);

        goblin.FeatureNames().Should().Contain(effect);
        goblin.FailedChecks().Should().BeEmpty();
        dwarf.FeatureNames().Should().Contain(effect);
        dwarf.FailedChecks().Should().BeEmpty();
    }

    // Dexterity 16 (+3) and no armor: 10 + 3, and 13 + 3 under mage armor. A shield adds to it.
    [Test]
    public void MageArmorGivesABaseACOf13AndTheDexterityModifier()
    {
        var dwarf = DwarfFighter(dexterity: 16);
        dwarf.Sheet["AC"].Should().Be(13);

        dwarf.Add(_rules.Layer("Under Mage Armor"));
        dwarf.Sheet["AC"].Should().Be(16);

        dwarf.Add(_rules.Layer("Shield"));
        dwarf.Sheet["AC"].Should().Be(18);
    }

    // Armor put on ends the spell: until the player takes the layer off, the sheet counts the armor and lists the check.
    [Test]
    public void ArmorPutOnEndsMageArmor()
    {
        var dwarf = DwarfFighter(dexterity: 16).With(_rules, "Under Mage Armor");

        dwarf.Add(_rules.Layer("Leather Armor"));

        dwarf.Sheet["AC"].Should().Be(14, "11 + 3 of the leather armor");
        dwarf.FailedChecks().Should().Equal("Under Mage Armor: Mage armor ends when armor is put on");
    }

    // Like any other way to work out the base AC, the best one wins: a barbarian's Unarmored Defense is
    // 10 + 3 Dexterity + its Constitution modifier.
    [TestCase(12, 16)]
    [TestCase(20, 18)]
    public void BetterBaseACWins(int constitution, int ac)
    {
        var barbarian = TestCharacters.Dnd5e("Barbarian", 1);
        barbarian.Set("Dexterity", 16);
        barbarian.Set("Constitution", constitution);

        barbarian.Add(_rules.Layer("Under Mage Armor"));

        barbarian.Sheet["AC"].Should().Be(ac);
    }

    // The invocation casts mage armor on the warlock at will: the player adds the same layer.
    [Test]
    public void ArmorOfShadowsUsesTheLayerOfMageArmor()
    {
        var warlock = TestCharacters.Caster("Warlock", 2);
        warlock.Choose(warlock.ChoiceNamed("Eldritch Invocations"), _rules.Layers("Armor of Shadows", "Devil's Sight"));

        warlock.Add(_rules.Layer("Under Mage Armor"));

        warlock.Sheet["AC"].Should().Be(16, "13 + 3 Dexterity");
        warlock.FailedChecks().Should().BeEmpty();
    }

    // 5 more hit points with a slot of 2nd level, and 5 more for each level above. The player types in the level
    // of the slot, which is 2 while nothing is typed in. The dwarf fighter has 13 (Constitution 15, 17 with the dwarf's 2).
    [TestCase(null, 18)]
    [TestCase(2, 18)]
    [TestCase(3, 23)]
    [TestCase(9, 53)]
    public void AidRaisesTheHitPointMaximum(int? slotLevel, int hitPoints)
    {
        var dwarf = TestCharacters.DwarfFighter();
        dwarf.Set("Constitution", 15);
        if (slotLevel is { } level)
            dwarf.Set("AidSlotLevel", level);

        dwarf.Add(_rules.Layer("Aided"));

        dwarf.Sheet["HP"].Should().Be(hitPoints);
        dwarf.DescriptionOf("Aided").Should().StartWith($"Your hit point maximum is {hitPoints - 13} higher");
        dwarf.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void AidHasNoSlotAbove9thLevel()
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, "Aided");

        dwarf.Set("AidSlotLevel", 10);

        dwarf.FailedChecks().Should().Equal("Aided: Aid is cast with a slot of 9th level at most");
    }

    // The flag Small follows the size, and a heavy weapon and a mount read it.
    // An enlarged halfling is Medium, so its greatsword is not too heavy for it.
    [Test]
    public void EnlargedHalflingIsNoLongerSmall()
    {
        var halfling = TestCharacters.Dnd5e("Fighter", 1).With(_rules, "Halfling").With(_rules, "Greatsword");
        halfling.FeatureNames().Should().Contain("Too Heavy");

        halfling.Add(_rules.Layer("Enlarged"));

        halfling.Sheet["Small"].Should().Be(0);
        halfling.FeatureNames().Should().NotContain("Too Heavy");
        halfling.DescriptionOf("Enlarged").Should().Contain("advantage on Strength checks and Strength saving throws")
            .And.Contain("1d4 more damage");
    }

    // A reduced human is Small, so its greatsword is too heavy for it.
    [Test]
    public void ReducedHumanIsSmall()
    {
        var human = TestCharacters.Dnd5e("Fighter", 1).With(_rules, "Human").With(_rules, "Greatsword");
        human.FeatureNames().Should().NotContain("Too Heavy");

        human.Add(_rules.Layer("Reduced"));

        human.Sheet["Small"].Should().Be(1);
        human.FeatureNames().Should().Contain("Too Heavy");
        human.DescriptionOf("Reduced").Should().Contain("disadvantage on Strength checks and Strength saving throws")
            .And.Contain("1d4 less damage");
    }

    // Enlarge/reduce enlarges or reduces a creature, never both.
    [Test]
    public void EnlargedAndReducedAtOnceFailTheCheck()
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, "Enlarged").With(_rules, "Reduced");

        dwarf.FailedChecks().Should().Equal("Size Change: One size change at a time");
    }

    // One size larger or smaller, and what the character carries follows the new size: twice as much for each size past Medium,
    // and half for a Tiny creature. Strength 19 carries 285 pounds as a Small or a Medium creature, and pushes twice that.
    // The dwarf is Medium, the halfling Small.
    [TestCase("Dwarf", "Enlarged", 3, 570)]
    [TestCase("Dwarf", "Reduced", 1, 285)]
    [TestCase("Halfling", "Enlarged", 2, 285)]
    [TestCase("Halfling", "Reduced", 0, 142.5)]
    public void CarryingFollowsTheNewSize(string race, string effect, int sizeCategory, double carryingCapacity)
    {
        var character = TestCharacters.Dnd5e("Fighter", 1).With(_rules, race);
        character.Set("Strength", 19);

        character.Add(_rules.Layer(effect));

        character.Sheet["SizeCategory"].Should().Be(sizeCategory);
        character.Sheet["CarryingCapacity"].Should().Be(carryingCapacity);
        character.Sheet["PushDragLift"].Should().Be(2 * carryingCapacity);
    }

    // A monster changes size as a character does. Reduced, the ogre, Large, is Medium, and the adult red dragon, Huge, is Large:
    // neither is Small. The goblin and the flying sword, Small, are Medium enlarged. Gargantuan is the largest size and Tiny
    // the smallest: the tarrasque enlarged stays Gargantuan, and the homunculus reduced stays Tiny.
    [TestCase("Ogre", "Reduced", 2, 0)]
    [TestCase("Adult Red Dragon", "Reduced", 3, 0)]
    [TestCase("Goblin", "Enlarged", 2, 0)]
    [TestCase("Tarrasque", "Enlarged", 5, 0)]
    [TestCase("Tarrasque", "Reduced", 4, 0)]
    [TestCase("Homunculus", "Enlarged", 1, 1)]
    [TestCase("Homunculus", "Reduced", 0, 1)]
    [TestCase("Flying Sword", "Enlarged", 2, 0)]
    [TestCase("Flying Sword", "Reduced", 0, 1)]
    [TestCase("Hill Giant", "Enlarged", 5, 0)]
    [TestCase("Hill Giant", "Reduced", 3, 0)]
    public void MonsterChangesSize(string monster, string effect, int sizeCategory, int small)
    {
        var creature = new Character(_rules.Layer("Monster")).With(_rules, monster);

        creature.Add(_rules.Layer(effect));

        creature.Sheet["SizeCategory"].Should().Be(sizeCategory);
        creature.Sheet["Small"].Should().Be(small);
    }

    // Haste doubles the speed and adds 2 to AC; slow halves the speed, rounded down, and takes 2 from AC and Dexterity saves.
    // The dwarf fighter with Dexterity 14 (+2): speed 25, AC 12 and a Dexterity save of +2.
    [TestCase(new string[0], 25, 12, 2)]
    [TestCase(new[] { "Hasted" }, 50, 14, 2)]
    [TestCase(new[] { "Slowed" }, 12, 10, 0)]
    [TestCase(new[] { "Hasted", "Slowed" }, 25, 12, 0)]
    public void HasteAndSlow(string[] effects, int speed, int ac, int dexteritySave)
    {
        var dwarf = DwarfFighter(dexterity: 14);

        foreach (var effect in effects)
            dwarf.Add(_rules.Layer(effect));

        dwarf.Sheet["Speed"].Should().Be(speed);
        dwarf.Sheet["AC"].Should().Be(ac);
        dwarf.Sheet["DexteritySave"].Should().Be(dexteritySave);
    }

    // A goblin without its armor: speed 30, AC 12 and a Dexterity save of +2.
    [TestCase("Hasted", 60, 14, 2)]
    [TestCase("Slowed", 15, 10, 0)]
    public void HasteAndSlowOnAMonster(string effect, int speed, int ac, int dexteritySave)
    {
        var goblin = new Character(_rules.Layer("Monster")).With(_rules, "Goblin");

        goblin.Add(_rules.Layer(effect));

        goblin.Sheet["Speed"].Should().Be(speed);
        goblin.Sheet["AC"].Should().Be(ac);
        goblin.Sheet["DexteritySave"].Should().Be(dexteritySave);
    }

    // Slow allows one attack on the creature's turn, whatever its features allow: the fighter's Extra Attack goes.
    [TestCase(5)]
    [TestCase(20)]
    public void SlowAllowsOneAttack(int level)
    {
        var fighter = TestCharacters.Dnd5e("Fighter", level).With(_rules, "Slowed");

        fighter.Sheet["Attacks"].Should().Be(1);
        fighter.FeatureNames().Should().NotContain("Extra Attack");
    }

    [Test]
    public void SlowedMonsterKeepsItsOneAttack()
    {
        var goblin = new Character(_rules.Layer("Monster")).With(_rules, "Goblin").With(_rules, "Slowed");

        goblin.Sheet["Attacks"].Should().Be(1);
    }

    // Haste doubles the speed after every other step: exhaustion's half, rounded once at the end,
    // the striding boots' 30 and a grapple's 0.
    [Test]
    public void HasteDoublesWhatTheOtherLayersLeave()
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, "Hasted");

        dwarf.Set("ExhaustionLevel", 2);
        dwarf.Sheet["Speed"].Should().Be(25, "25 halved and doubled");

        dwarf.Add(_rules.Layer("Grappled"));
        dwarf.Sheet["Speed"].Should().Be(0);

        var halfling = TestCharacters.Dnd5e("Fighter", 1).With(_rules, "Halfling")
            .With(_rules, "Boots of Striding and Springing").With(_rules, "Hasted");
        halfling.Sheet["Speed"].Should().Be(60, "25, at least 30 with the boots, then doubled; not 25 doubled, then at least 30");
    }

    [Test]
    public void HasteSaysWhatTheSheetDoesNot()
    {
        TestCharacters.DwarfFighter().With(_rules, "Hasted").DescriptionOf("Hasted")
            .Should().Contain("advantage on Dexterity saving throws").And.Contain("one more action");
    }

    // The dwarf fighter with Dexterity 14 (+2): AC 12, speed 25 and Stealth +2.
    [TestCase("Under Shield of Faith", "AC", 14)]
    [TestCase("Shielded", "AC", 17)]
    [TestCase("Under Longstrider", "Speed", 35)]
    [TestCase("Under Pass without Trace", "Stealth", 12)]
    public void EffectAddsToAValue(string effect, string value, int raised)
    {
        var dwarf = DwarfFighter(dexterity: 14);

        dwarf.Add(_rules.Layer(effect));

        dwarf.Sheet[value].Should().Be(raised);
    }

    // Barkskin is a floor under the AC, not a bonus: a shield takes the 12 of the dwarf fighter to 14, which is raised to 16.
    // Chain mail and a shield give 18, which stays.
    [TestCase(new string[0], 16)]
    [TestCase(new[] { "Shield" }, 16)]
    [TestCase(new[] { "Chain Mail", "Shield" }, 18)]
    public void BarkskinRaisesTheACTo16(string[] armor, int ac)
    {
        var dwarf = DwarfFighter(dexterity: 14);
        foreach (var layer in armor)
            dwarf.Add(_rules.Layer(layer));

        dwarf.Add(_rules.Layer("Under Barkskin"));

        dwarf.Sheet["AC"].Should().Be(ac);
    }

    // The hide armor of an ogre, with its Dexterity of 8 (-1), gives AC 11.
    [Test]
    public void BarkskinOnAnOgreInHideArmor()
    {
        var ogre = new Character(_rules.Layer("Monster")).With(_rules, "Ogre").With(_rules, "Hide Armor");
        ogre.Sheet["AC"].Should().Be(11);

        ogre.Add(_rules.Layer("Under Barkskin"));

        ogre.Sheet["AC"].Should().Be(16);
    }

    // Darkvision out to 60 feet, for a human who has none and a dwarf who has as much.
    // Goggles of night add 60 feet to it, as to the darkvision of a race.
    [TestCase("Human")]
    [TestCase("Dwarf")]
    public void DarkvisionSeesOutTo60Feet(string race)
    {
        var character = TestCharacters.Dnd5e("Fighter", 1).With(_rules, race).With(_rules, "Under Darkvision");
        character.Sheet["Darkvision"].Should().Be(60);

        character.Add(_rules.Layer("Goggles of Night"));

        character.Sheet["Darkvision"].Should().Be(120);
    }

    // A climbing speed equal to the walking speed: the dwarf fighter climbs at half its 25 feet, then at all of it,
    // at 35 with longstrider too, and at 70 hasted.
    [Test]
    public void SpiderClimbClimbsAsFastAsTheWalk()
    {
        var dwarf = TestCharacters.DwarfFighter();
        dwarf.Sheet["ClimbSpeed"].Should().Be(12);

        dwarf.Add(_rules.Layer("Under Spider Climb"));
        dwarf.Sheet["ClimbSpeed"].Should().Be(25);

        dwarf.Add(_rules.Layer("Under Longstrider"));
        dwarf.Sheet["ClimbSpeed"].Should().Be(35);

        dwarf.Add(_rules.Layer("Hasted"));
        dwarf.Sheet["ClimbSpeed"].Should().Be(70);
    }

    // A goblin has no climbing speed and no truesight: spider climb and true seeing give them.
    // A vampire sees 120 feet in the dark, and keeps it under darkvision.
    // The lich makes Intelligence checks at +5, and at -5 under feeblemind.
    [TestCase("Goblin", "Under Spider Climb", "ClimbSpeed", 30)]
    [TestCase("Goblin", "Under True Seeing", "Truesight", 120)]
    [TestCase("Vampire", "Under Darkvision", "Darkvision", 120)]
    [TestCase("Lich", "Under Feeblemind", "IntelligenceCheck", -5)]
    public void EffectOnAMonster(string monster, string effect, string value, int expected)
    {
        var creature = new Character(_rules.Layer("Monster")).With(_rules, monster);

        creature.Add(_rules.Layer(effect));

        creature.Sheet[value].Should().Be(expected);
    }

    // The dwarf fighter has no truesight.
    [Test]
    public void TrueSeeingGivesTruesightOutTo120Feet()
    {
        var dwarf = TestCharacters.DwarfFighter();
        dwarf.Sheet.Defines("Truesight").Should().BeFalse();

        dwarf.Add(_rules.Layer("Under True Seeing"));

        dwarf.Sheet["Truesight"].Should().Be(120);
    }

    // 1 more to AC, and to each of the six saving throws.
    [Test]
    public void WardingBondAdds1ToACAndEverySave()
    {
        var dwarf = DwarfFighter(dexterity: 14);
        var before = dwarf.Sheet;

        dwarf.Add(_rules.Layer("Under Warding Bond"));

        dwarf.Sheet["AC"].Should().Be(13);
        foreach (var save in TestCharacters.Abilities.Select(ability => $"{ability}Save"))
            dwarf.Sheet[save].Should().Be(before[save] + 1, save);
    }

    // The two scores are 1, whatever raised them: the 19 of a headband of intellect too.
    [Test]
    public void FeeblemindPutsIntelligenceAndCharismaAt1()
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, "Headband of Intellect");
        dwarf.Set("Charisma", 14);
        dwarf.Sheet["Intelligence"].Should().Be(19);

        dwarf.Add(_rules.Layer("Under Feeblemind"));

        dwarf.Sheet["Intelligence"].Should().Be(1);
        dwarf.Sheet["Charisma"].Should().Be(1);
        dwarf.Sheet["IntelligenceMod"].Should().Be(-5);
        dwarf.FailedChecks().Should().BeEmpty();
    }

    [TestCase("Shielded", "until the start of your next turn")]
    [TestCase("Under Warding Bond", "resistance to all damage")]
    [TestCase("Under Feeblemind", "cannot cast spells")]
    public void EffectSaysWhatTheSheetDoesNot(string effect, string words)
    {
        TestCharacters.DwarfFighter().With(_rules, effect).DescriptionOf(effect).Should().Contain(words);
    }

    private static Character DwarfFighter(int dexterity)
    {
        var dwarf = TestCharacters.DwarfFighter();
        dwarf.Set("Dexterity", dexterity);
        return dwarf;
    }
}
