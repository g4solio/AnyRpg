namespace MyRpg.Tests;

public class FighterTests
{
    // The Fighter table of the SRD: level, proficiency bonus, attacks, uses of Action Surge, uses of Indomitable.
    [TestCase(1, 2, 1, 0, 0)]
    [TestCase(2, 2, 1, 1, 0)]
    [TestCase(3, 2, 1, 1, 0)]
    [TestCase(4, 2, 1, 1, 0)]
    [TestCase(5, 3, 2, 1, 0)]
    [TestCase(6, 3, 2, 1, 0)]
    [TestCase(7, 3, 2, 1, 0)]
    [TestCase(8, 3, 2, 1, 0)]
    [TestCase(9, 4, 2, 1, 1)]
    [TestCase(10, 4, 2, 1, 1)]
    [TestCase(11, 4, 3, 1, 1)]
    [TestCase(12, 4, 3, 1, 1)]
    [TestCase(13, 5, 3, 1, 2)]
    [TestCase(14, 5, 3, 1, 2)]
    [TestCase(15, 5, 3, 1, 2)]
    [TestCase(16, 5, 3, 1, 2)]
    [TestCase(17, 6, 3, 2, 3)]
    [TestCase(18, 6, 3, 2, 3)]
    [TestCase(19, 6, 3, 2, 3)]
    [TestCase(20, 6, 4, 2, 3)]
    public void Table(int level, int proficiency, int attacks, int actionSurgeUses, int indomitableUses)
    {
        var sheet = Fighter(level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["Attacks"].Should().Be(attacks);
        sheet.ValueOrZero("ActionSurgeUses").Should().Be(actionSurgeUses);
        sheet.ValueOrZero("IndomitableUses").Should().Be(indomitableUses);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Fighter(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(12, "10 + 2 Constitution");

        var fifthLevel = Fighter(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(44, "10 + 4 levels * 6 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrows()
    {
        var fighter = Fighter(5);
        fighter.Set("Strength", 16);
        fighter.Set("Dexterity", 16);

        fighter.Sheet["StrengthSave"].Should().Be(6, "proficient: 3 + 3");
        fighter.Sheet["DexteritySave"].Should().Be(3, "not proficient");
    }

    [Test]
    public void Skills()
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Set("Strength", 16);
        var skills = fighter.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(8, "the Fighter picks from eight of the eighteen skills");

        fighter.Choose(skills, rules.Layer("Athletics Proficiency"), rules.Layer("Perception Proficiency"));

        fighter.Sheet["Athletics"].Should().Be(5, "3 Strength + 2 proficiency");
    }

    // The table of multiclassing: a fighter taken later is proficient with all but heavy armor.
    [Test]
    public void ProficienciesAsTheFirstClassAndAsALaterOne()
    {
        var rules = TestRulebook.Dnd5e();
        var first = Fighter(1);
        var later = new Character(rules.Layer("Base")).WithLevels(rules, "Fighter", 1);

        first.DescriptionOf("Heavy Armor").Should().Be("You are proficient with heavy armor.");
        first.DescriptionOf("Proficiencies").Should().Be("Light and medium armor, and shields. Simple and martial weapons.");
        later.FeatureNames().Should().Contain("Proficiencies").And.NotContain("Heavy Armor");
    }

    [Test]
    public void FightingStyle()
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Set("Dexterity", 14);
        var style = fighter.ChoiceNamed("Fighting Style");
        rules.Options(style).Should().HaveCount(6);

        fighter.Choose(style, rules.Layer("Defense Fighting Style"));

        fighter.FeatureNames().Should().NotContain("Defense", "it holds only in armor");
        fighter.Sheet["AC"].Should().Be(12, "10 + 2 Dexterity: Defense gives nothing without armor");

        fighter.Add(rules.Layer("Chain Mail"));
        fighter.FeatureNames().Should().Contain("Defense");
        fighter.Sheet["AC"].Should().Be(17, "16 chain mail + 1 Defense");
    }

    // Protection holds while a shield is held, against an attacker the fighter can see.
    [Test]
    public void ProtectionNeedsAShieldAndAnAttackerYouCanSee()
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Choose(fighter.ChoiceNamed("Fighting Style"), rules.Layer("Protection Fighting Style"));

        fighter.FeatureNames().Should().NotContain("Protection", "it holds only with a shield");

        fighter.Add(rules.Layer("Shield"));
        fighter.DescriptionOf("Protection").Should().Contain("when a creature you can see attacks a target other than you within 5 feet of you");
    }

    // Great Weapon Fighting holds with a two-handed or versatile melee weapon held in two hands.
    [TestCase(true, "Greatsword")]
    [TestCase(true, "Longsword")]
    [TestCase(false, "Longsword", "Shield")]
    [TestCase(false, "Longsword", "Dagger")]
    [TestCase(false, "Dagger")]
    [TestCase(false, "Longbow")]
    [TestCase(false)]
    public void GreatWeaponFightingNeedsAWeaponInTwoHands(bool holds, params string[] held)
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Choose(fighter.ChoiceNamed("Fighting Style"), rules.Layer("Great Weapon Fighting Style"));
        foreach (var layer in held)
            fighter.Add(rules.Layer(layer));

        fighter.FeatureNames().Contains("Great Weapon Fighting").Should().Be(holds);
    }

    // The weapon table of the SRD: a melee weapon that is two-handed or versatile, held alone.
    [TestCaseSource(typeof(WeaponTests), nameof(WeaponTests.Table))]
    public void GreatWeaponFightingWithEachWeapon(WeaponTests.Weapon weapon)
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Choose(fighter.ChoiceNamed("Fighting Style"), rules.Layer("Great Weapon Fighting Style"));
        fighter.Add(rules.Layer(weapon.Name));

        fighter.FeatureNames().Contains("Great Weapon Fighting")
            .Should().Be(!weapon.Ranged && (weapon.TwoHanded || weapon.VersatileDie != null));
    }

    // The bonus attack with the second light melee weapon adds no ability modifier above 0 to its damage,
    // unless the fighter has the Two-Weapon Fighting style.
    [TestCase(null, 16, "+5 to hit, 1d6+3 slashing damage.", "+5 to hit, 1d6+0 slashing damage.")]
    [TestCase("Two-Weapon", 16, "+5 to hit, 1d6+3 slashing damage.", "+5 to hit, 1d6+3 slashing damage.")]
    [TestCase(null, 8, "+1 to hit, 1d6-1 slashing damage.", "+1 to hit, 1d6-1 slashing damage.")]
    public void BonusAttackWithTheSecondWeapon(string? style, int strength, string handaxe, string bonusAttack)
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Set("Strength", strength);
        if (style != null)
            fighter.Choose(fighter.ChoiceNamed("Fighting Style"), rules.Layer($"{style} Fighting Style"));
        fighter.Add(rules.Layer("Handaxe"));
        fighter.Add(rules.Layer("Dagger"));

        fighter.DescriptionOf("Handaxe").Should().Be(handaxe);
        fighter.DescriptionOf("Handaxe as a bonus attack").Should().Be(bonusAttack);
        fighter.FeatureNames().Should().Contain("Dagger as a bonus attack", "either weapon can make it");
        fighter.FeatureNames().Contains("Two-Weapon Fighting").Should().Be(style != null);

        fighter.Remove(rules.Layer("Dagger"));
        fighter.Add(rules.Layer("Longsword"));

        fighter.FeatureNames().Should().NotContain("Handaxe as a bonus attack", "a longsword is no light weapon");
        fighter.FeatureNames().Should().NotContain("Two-Weapon Fighting");
    }

    // The weapon table of the SRD: the bonus attack needs a light melee weapon in each hand, here one of them a dagger.
    [TestCaseSource(typeof(WeaponTests), nameof(WeaponTests.Table))]
    public void BonusAttackWithEachWeaponAndADagger(WeaponTests.Weapon weapon)
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1);
        fighter.Add(rules.Layer(weapon.Name));
        fighter.Add(rules.Layer("Dagger"));
        var lightMelee = !weapon.Ranged && weapon.Has("light");

        fighter.FeatureNames().Contains($"{weapon.Name} as a bonus attack").Should().Be(lightMelee);
        fighter.FeatureNames().Contains("Dagger as a bonus attack").Should().Be(lightMelee);
    }

    // A rage adds to the damage of a melee weapon attack with Strength: to that of the bonus attack too.
    [Test]
    public void BonusAttackKeepsTheDamageOfARage()
    {
        var rules = TestRulebook.Dnd5e();
        var fighter = Fighter(1).WithLevels(rules, "Barbarian", 1);
        fighter.Set("Strength", 16);
        fighter.Add(rules.Layer("Handaxe"));
        fighter.Add(rules.Layer("Light Hammer"));
        fighter.Add(rules.Layer("Raging"));

        fighter.DescriptionOf("Handaxe").Should().Be("+5 to hit, 1d6+5 slashing damage.", "3 Strength and 2 of the rage");
        fighter.DescriptionOf("Handaxe as a bonus attack").Should().Be("+5 to hit, 1d6+2 slashing damage.", "the rage alone");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Fighter(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(7, "levels 4, 6, 8, 12, 14, 16 and 19");
    }

    [Test]
    public void ChampionCriticalHits()
    {
        Fighter(3).Sheet["CriticalOn"].Should().Be(20, "no archetype is picked");

        Champion(3).Sheet["CriticalOn"].Should().Be(19, "Improved Critical");
        Champion(14).Sheet["CriticalOn"].Should().Be(19);
        Champion(15).Sheet["CriticalOn"].Should().Be(18, "Superior Critical");

        Champion(14).FeatureNames().Should().Contain("Improved Critical").And.NotContain("Superior Critical");
        Champion(15).FeatureNames().Should().Contain("Superior Critical").And.NotContain("Improved Critical", "Superior Critical takes its place");
    }

    [Test]
    public void ChampionRemarkableAthlete()
    {
        var rules = TestRulebook.Dnd5e();
        var champion = Champion(7);
        champion.Set("Strength", 16);
        champion.Set("Dexterity", 14);
        champion.Choose(
            champion.ChoiceNamed("Skills"),
            rules.Layer("Athletics Proficiency"), rules.Layer("Perception Proficiency"));

        champion.Sheet["RemarkableAthlete"].Should().Be(2, "half of 3 proficiency, rounded up");
        champion.Sheet["Initiative"].Should().Be(4, "2 Dexterity + 2");
        champion.Sheet["Acrobatics"].Should().Be(4, "not proficient: 2 Dexterity + 2");
        champion.Sheet["Athletics"].Should().Be(6, "proficient, so nothing more: 3 Strength + 3 proficiency");
        champion.Sheet["StrengthCheck"].Should().Be(5, "a check without a skill: 3 Strength + 2");
        champion.Sheet["LongJump"].Should().Be(19, "16 Strength, and 3 more for the Strength modifier");
        champion.Sheet["HighJump"].Should().Be(6, "3 + 3 Strength: only the long jump goes farther");
        champion.DescriptionOf("Remarkable Athlete").Should().StartWith("You add 2, half your proficiency bonus rounded up,")
            .And.EndWith("Your running long jump covers 19 feet.");

        Champion(6).Sheet.Defines("RemarkableAthlete").Should().BeFalse("it waits for Fighter 7");
        Champion(6).Sheet["LongJump"].Should().Be(0, "Strength 0, and nothing on top");
        Champion(6).Sheet["StrengthCheck"].Should().Be(-5, "Strength 0, and nothing on top");
    }

    // Without Jack of All Trades: half of each proficiency bonus from 3 to 6, rounded up.
    [TestCase(7, 2)]
    [TestCase(9, 2)]
    [TestCase(13, 3)]
    [TestCase(17, 3)]
    public void ChampionRemarkableAthleteAtEveryProficiencyBonus(int level, int half)
    {
        var champion = Champion(level);
        champion.Set("Strength", 14);
        champion.Set("Dexterity", 14);

        champion.Sheet["Initiative"].Should().Be(2 + half);
        champion.Sheet["StrengthCheck"].Should().Be(2 + half);
        champion.Sheet["DexterityCheck"].Should().Be(2 + half);
        champion.Sheet["ConstitutionCheck"].Should().Be(-5 + half, "Constitution 0");
        champion.Sheet["Athletics"].Should().Be(2 + half);
        champion.Sheet["Acrobatics"].Should().Be(2 + half);
        champion.Sheet["SleightOfHand"].Should().Be(2 + half);
        champion.Sheet["Stealth"].Should().Be(2 + half);
    }

    [Test]
    public void ChampionAdditionalFightingStyle()
    {
        var rules = TestRulebook.Dnd5e();
        Champion(9).Choices.Should().NotContain(choice => choice.Name == "Additional Fighting Style");

        var champion = Champion(10);
        var second = champion.ChoiceNamed("Additional Fighting Style");
        second.Source.Should().Be("Champion with Fighter 10");

        champion.Choose(second, rules.Layer("Archery Fighting Style"));

        champion.FeatureNames().Should().Contain("Archery");
    }

    [Test]
    public void ChampionCannotTakeTheSameFightingStyleTwice()
    {
        var rules = TestRulebook.Dnd5e();
        var champion = Champion(10);
        champion.Choose(champion.ChoiceNamed("Fighting Style"), rules.Layer("Defense Fighting Style"));

        champion.Invoking(c => c.Choose(
                c.ChoiceNamed("Additional Fighting Style"), rules.Layer("Defense Fighting Style")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Defense Fighting Style' is already picked for Fighting Style of Fighter 1.");

        champion.Choose(champion.ChoiceNamed("Additional Fighting Style"), rules.Layer("Archery Fighting Style"));
        champion.Add(rules.Layer("Chain Mail"));
        champion.FeatureNames().Should().Contain("Defense", "in armor").And.Contain("Archery");
    }

    [Test]
    public void ChampionSurvivor()
    {
        var champion = Champion(18);
        champion.Set("Constitution", 16);

        champion.Sheet["SurvivorHealing"].Should().Be(8, "5 + 3 Constitution");
        champion.DescriptionOf("Survivor").Should().StartWith("At the start of each of your turns you regain 8 hit points,");
    }

    [Test]
    public void SecondWindSaysHowMuchItHeals()
    {
        Fighter(1).DescriptionOf("Second Wind").Should().StartWith("As a bonus action, regain 1d10 + 1 hit points.");
        Fighter(4).DescriptionOf("Second Wind").Should().StartWith("As a bonus action, regain 1d10 + 4 hit points.");
    }

    // The texts say what the table of the Fighter gives at each level, as the values do.
    [TestCase(5, "Extra Attack", "The Attack action on your turn gives you 2 attacks, not one.")]
    [TestCase(11, "Extra Attack", "The Attack action on your turn gives you 3 attacks, not one.")]
    [TestCase(20, "Extra Attack", "The Attack action on your turn gives you 4 attacks, not one.")]
    [TestCase(16, "Action Surge", "The number of uses between short or long rests is 1.")]
    [TestCase(17, "Action Surge", "The number of uses between short or long rests is 2.")]
    [TestCase(9, "Indomitable", "The number of uses between long rests is 1.")]
    [TestCase(13, "Indomitable", "The number of uses between long rests is 2.")]
    [TestCase(17, "Indomitable", "The number of uses between long rests is 3.")]
    public void FeaturesSayTheirNumbers(int level, string feature, string text)
    {
        Fighter(level).DescriptionOf(feature).Should().EndWith(text);
    }

    private static Character Champion(int level)
    {
        var fighter = Fighter(level);
        fighter.Choose(fighter.ChoiceNamed("Martial Archetype"), TestRulebook.Dnd5e().Layer("Champion"));
        return fighter;
    }

    private static Character Fighter(int level) => TestCharacters.Dnd5e("Fighter", level);
}
