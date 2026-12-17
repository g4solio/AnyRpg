namespace MyRpg.Tests;

public class PaladinTests
{
    // The Paladin table of the SRD: level, proficiency bonus, and the spell slots of each spell level it has.
    [TestCase(1, 2, new int[0])]
    [TestCase(2, 2, new[] { 2 })]
    [TestCase(3, 2, new[] { 3 })]
    [TestCase(4, 2, new[] { 3 })]
    [TestCase(5, 3, new[] { 4, 2 })]
    [TestCase(6, 3, new[] { 4, 2 })]
    [TestCase(7, 3, new[] { 4, 3 })]
    [TestCase(8, 3, new[] { 4, 3 })]
    [TestCase(9, 4, new[] { 4, 3, 2 })]
    [TestCase(10, 4, new[] { 4, 3, 2 })]
    [TestCase(11, 4, new[] { 4, 3, 3 })]
    [TestCase(12, 4, new[] { 4, 3, 3 })]
    [TestCase(13, 5, new[] { 4, 3, 3, 1 })]
    [TestCase(14, 5, new[] { 4, 3, 3, 1 })]
    [TestCase(15, 5, new[] { 4, 3, 3, 2 })]
    [TestCase(16, 5, new[] { 4, 3, 3, 2 })]
    [TestCase(17, 6, new[] { 4, 3, 3, 3, 1 })]
    [TestCase(18, 6, new[] { 4, 3, 3, 3, 1 })]
    [TestCase(19, 6, new[] { 4, 3, 3, 3, 2 })]
    [TestCase(20, 6, new[] { 4, 3, 3, 3, 2 })]
    public void Table(int level, int proficiency, int[] spellSlots)
    {
        var sheet = TestCharacters.Dnd5e("Paladin", level).Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["LayOnHandsPool"].Should().Be(5 * level);
        sheet.SpellSlots().Should().Equal(spellSlots);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = TestCharacters.Dnd5e("Paladin", 1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(12, "10 + 2 Constitution");

        var fifthLevel = TestCharacters.Dnd5e("Paladin", 5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(44, "10 + 4 levels * 6 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var paladin = TestCharacters.Dnd5e("Paladin", 1);
        paladin.Set("Strength", 16);
        paladin.Set("Wisdom", 12);
        paladin.Set("Charisma", 14);
        var skills = paladin.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(6, "the Paladin picks from six of the eighteen skills");

        paladin.Choose(skills, rules.Layer("Athletics Proficiency"), rules.Layer("Persuasion Proficiency"));

        paladin.Sheet["WisdomSave"].Should().Be(3, "proficient: 1 + 2");
        paladin.Sheet["CharismaSave"].Should().Be(4, "proficient: 2 + 2");
        paladin.Sheet["StrengthSave"].Should().Be(3, "not proficient");
        paladin.Sheet["Athletics"].Should().Be(5, "3 Strength + 2 proficiency");
    }

    // The table of multiclassing: a paladin taken later gives all its proficiencies but heavy armor.
    [Test]
    public void OnlyTheFirstClassGivesHeavyArmor()
    {
        var rules = TestRulebook.Dnd5e();
        var first = TestCharacters.Dnd5e("Paladin", 1);
        var later = new Character(rules.Layer("Base")).WithFirstClass(rules, "Rogue").WithLevels(rules, "Rogue", 1)
            .WithLevels(rules, "Paladin", 1);

        first.Sheet.Features.Where(feature => feature.Source.StartsWith("Paladin")).Select(feature => feature.Name)
            .Should().StartWith(["Heavy Armor", "Proficiencies"]);
        first.DescriptionOf("Heavy Armor").Should().Be("You are proficient with heavy armor.");
        later.Sheet.Features.Single(feature => feature.Source == "Paladin 1" && feature.Name == "Proficiencies").Description
            .Should().Be("Light and medium armor, and shields. Simple and martial weapons.");
        later.FeatureNames().Should().NotContain("Heavy Armor");
    }

    [Test]
    public void CastsNoSpellsAtLevel1()
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 1);

        paladin.Sheet.Values.Should().NotContain(["CasterLevel", "CasterClasses", "SpellSlots1", "PaladinSpellSaveDC"]);
        paladin.FeatureNames().Should().NotContain("Spellcasting");
    }

    [Test]
    public void Spellcasting()
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 5);
        paladin.Set("Charisma", 16);

        paladin.Sheet["PaladinSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Charisma");
        paladin.Sheet["PaladinSpellAttack"].Should().Be(6, "3 proficiency + 3 Charisma");
        paladin.Sheet["PaladinSpellsPrepared"].Should().Be(5, "3 Charisma + half of 5 levels, rounded down");
        paladin.Sheet["CasterLevel"].Should().Be(3, "half of 5 levels, rounded up for a paladin alone");
        paladin.DescriptionOf("Spellcasting").Should().Contain("a holy symbol can be your spellcasting focus");
    }

    // The oath spells come on top of those the paladin prepares, whichever oath it swore.
    [Test]
    public void OathSpellsAreNotCountedAmongThePreparedOnes()
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 3);
        paladin.Set("Charisma", 16);

        paladin.DescriptionOf("Oath Spells").Should().Contain("without counting them among the 4 you prepare");
    }

    [Test]
    public void AtLeastOneSpellIsPrepared()
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 2);
        paladin.Set("Charisma", 8);

        paladin.Sheet["PaladinSpellsPrepared"].Should().Be(1, "-1 Charisma + 1 would be 0");
    }

    [Test]
    public void FightingStyleIsOneOfFour()
    {
        var rules = TestRulebook.Dnd5e();

        rules.Options(TestCharacters.Dnd5e("Paladin", 2).ChoiceNamed("Fighting Style")).Select(style => style.Name).Should().BeEquivalentTo(
            "Defense Fighting Style", "Dueling Fighting Style", "Great Weapon Fighting Style", "Protection Fighting Style");
    }

    [Test]
    public void ExtraAttack()
    {
        TestCharacters.Dnd5e("Paladin", 4).Sheet["Attacks"].Should().Be(1);
        TestCharacters.Dnd5e("Paladin", 5).Sheet["Attacks"].Should().Be(2);
    }

    [Test]
    public void AuraOfProtectionAddsCharismaToEverySavingThrow()
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 6);
        paladin.Set("Charisma", 16);
        paladin.Set("Dexterity", 14);

        paladin.Sheet["DexteritySave"].Should().Be(5, "2 Dexterity + 3 of the aura");
        paladin.Sheet["CharismaSave"].Should().Be(9, "3 Charisma + 3 proficiency + 3 of the aura");
        paladin.DescriptionOf("Aura of Protection").Should().Contain("within 10 feet").And.Contain("add 3 to saving throws");
    }

    [Test]
    public void AuraOfProtectionAddsAtLeastOne()
    {
        var paladin = TestCharacters.Dnd5e("Paladin", 6);
        paladin.Set("Charisma", 8);
        paladin.Set("Dexterity", 14);

        paladin.Sheet["DexteritySave"].Should().Be(3, "2 Dexterity + 1, whatever the Charisma");
    }

    [Test]
    public void AurasReach30FeetAtLevel18()
    {
        TestCharacters.Dnd5e("Paladin", 17).DescriptionOf("Aura of Courage").Should().Contain("within 10 feet");
        TestCharacters.Dnd5e("Paladin", 18).DescriptionOf("Aura of Courage").Should().Contain("within 30 feet");
    }

    [Test]
    public void ChannelDivinityOfTwoClassesDoesNotAddUp()
    {
        var rules = TestRulebook.Dnd5e();
        var paladin = TestCharacters.Dnd5e("Paladin", 3);
        paladin.Sheet["ChannelDivinityUses"].Should().Be(1);

        paladin.WithLevels(rules, "Cleric", 6);
        paladin.Sheet["ChannelDivinityUses"].Should().Be(2, "the 2 of a cleric of level 6, not 1 more");
    }

    // A paladin who is a cleric too has Channel Divinity once, with the uses of the class that gives more.
    [Test]
    public void ChannelDivinityOfTwoClassesIsListedOnce()
    {
        var rules = TestRulebook.Dnd5e();
        var paladin = TestCharacters.Dnd5e("Paladin", 3).WithLevels(rules, "Cleric", 2);

        paladin.Sheet.Features.Where(feature => feature.Name == "Channel Divinity").Select(feature => feature.Source)
            .Should().Equal("Channel Divinity");
        paladin.DescriptionOf("Channel Divinity").Should().Be(
            "You channel divine energy into an effect that your class, your domain or your oath gives. " +
            "The number of uses between short or long rests is 1.");
        paladin.FeatureNames().Should().Contain("Turn Undead", "the cleric's effects come all the same");

        var clericFirst = new Character(rules.Layer("Base")).WithFirstClass(rules, "Cleric")
            .WithLevels(rules, "Cleric", 6).WithLevels(rules, "Paladin", 3);
        clericFirst.Sheet.Features.Count(feature => feature.Name == "Channel Divinity").Should().Be(1);
        clericFirst.DescriptionOf("Channel Divinity").Should().EndWith("is 2.", "the 2 of a cleric of level 6");
    }

    // Aura of Protection: the paladin has to be conscious to give its bonus, to others and to itself.
    [Test]
    public void AuraOfProtectionNeedsThePaladinConscious()
    {
        var rules = TestRulebook.Dnd5e();
        var paladin = TestCharacters.Dnd5e("Paladin", 6);
        paladin.Set("Charisma", 16);
        paladin.Set("Dexterity", 14);

        paladin.Add(rules.Layer("Unconscious"));

        paladin.Sheet["AuraOfProtection"].Should().Be(0);
        paladin.Sheet["DexteritySave"].Should().Be(2, "2 Dexterity, without the aura");
        paladin.FeatureNames().Should().NotContain("Aura of Protection", "the sheet says what holds now");

        paladin.Remove(rules.Layer("Unconscious"));
        paladin.Sheet["DexteritySave"].Should().Be(5, "2 Dexterity + 3 of the aura");
    }

    // Aura of Courage: a conscious paladin of level 10 cannot be frightened.
    // One who is frightened all the same fails a check, which names the condition the player takes off.
    [Test]
    public void PaladinOfLevel10CannotBeFrightenedWhileConscious()
    {
        var rules = TestRulebook.Dnd5e();
        TestCharacters.Dnd5e("Paladin", 9).With(rules, "Frightened").FailedChecks().Should().BeEmpty("the aura comes at level 10");

        var paladin = TestCharacters.Dnd5e("Paladin", 10).With(rules, "Frightened");
        paladin.FailedChecks().Should().Equal("Frightened: Immune to being frightened");

        paladin.Add(rules.Layer("Unconscious"));
        paladin.FailedChecks().Should().BeEmpty("the aura holds only while the paladin is conscious");
        paladin.FeatureNames().Should().NotContain("Aura of Courage");
    }

    // Aura of Devotion: a conscious paladin of devotion of level 7 cannot be charmed.
    [Test]
    public void DevotionPaladinOfLevel7CannotBeCharmedWhileConscious()
    {
        var rules = TestRulebook.Dnd5e();
        DevotionPaladin(6).With(rules, "Charmed").FailedChecks().Should().BeEmpty("the aura comes at level 7");
        TestCharacters.Dnd5e("Paladin", 7).With(rules, "Charmed").FailedChecks().Should().BeEmpty("the aura belongs to the oath");

        var paladin = DevotionPaladin(7).With(rules, "Charmed");
        paladin.FailedChecks().Should().Equal("Charmed: Immune to being charmed");

        paladin.Add(rules.Layer("Unconscious"));
        paladin.FailedChecks().Should().BeEmpty("the aura holds only while the paladin is conscious");
        paladin.FeatureNames().Should().NotContain("Aura of Devotion");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        TestCharacters.Dnd5e("Paladin", 20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForStrengthAndCharisma()
    {
        var rules = TestRulebook.Dnd5e();
        var paladin = TestCharacters.Dnd5e("Paladin", 1);
        paladin.Set("Strength", 13);
        paladin.Set("Charisma", 12);
        paladin.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        paladin.Add(rules.Layer("Fighter 1"));
        paladin.FailedChecks().Should().Equal("Paladin 1: Paladin with another class needs Strength 13 and Charisma 13");

        paladin.Set("Charisma", 13);
        paladin.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void OathOfDevotionFeaturesComeWithThePaladinLevels()
    {
        TestCharacters.Dnd5e("Paladin", 3).FeatureNames().Should().NotContain("Sacred Weapon", "no oath is picked");

        DevotionPaladin(3).FeatureNames().Should().Contain(["Sacred Weapon", "Turn the Unholy"]).And.NotContain("Aura of Devotion");
        DevotionPaladin(7).FeatureNames().Should().Contain("Aura of Devotion").And.NotContain("Purity of Spirit");
        DevotionPaladin(15).FeatureNames().Should().Contain("Purity of Spirit").And.NotContain("Holy Nimbus");
        DevotionPaladin(20).FeatureNames().Should().Contain("Holy Nimbus");
    }

    [Test]
    public void SacredWeaponAddsCharisma()
    {
        var paladin = DevotionPaladin(3);
        paladin.Set("Charisma", 16);
        paladin.Sheet["SacredWeaponBonus"].Should().Be(3);
        paladin.DescriptionOf("Sacred Weapon").Should().Contain("You add 3 to its attack rolls");

        paladin.Set("Charisma", 8);
        paladin.Sheet["SacredWeaponBonus"].Should().Be(1, "at least 1");
    }

    [Test]
    public void TurnTheUnholyUsesTheSpellSaveDC()
    {
        var paladin = DevotionPaladin(3);
        paladin.Set("Charisma", 16);

        paladin.DescriptionOf("Turn the Unholy").Should().Contain("Wisdom saving throw against DC 13").And.Contain("takes no reactions");
    }

    // The tenets are facts about the oath: shown with it, and read by no rule.
    [Test]
    public void TenetsOfDevotion()
    {
        TestCharacters.Dnd5e("Paladin", 3).Sheet.About.Should().NotContainKey("Oath of Devotion");

        DevotionPaladin(3).Sheet.About["Oath of Devotion"].Keys.Should().Equal("Honesty", "Courage", "Compassion", "Honor", "Duty");
    }

    private static Character DevotionPaladin(int level)
    {
        var paladin = TestCharacters.Dnd5e("Paladin", level);
        paladin.Choose(paladin.ChoiceNamed("Sacred Oath"), TestRulebook.Dnd5e().Layer("Oath of Devotion"));
        return paladin;
    }
}
