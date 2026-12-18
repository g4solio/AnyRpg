namespace MyRpg.Tests;

public class WarlockTests
{
    // The Warlock table of the SRD: level, proficiency bonus, cantrips known, spells known,
    // spell slots, the spell level of the slots, and invocations known.
    [TestCase(1, 2, 2, 2, 1, 1, 0)]
    [TestCase(2, 2, 2, 3, 2, 1, 2)]
    [TestCase(3, 2, 2, 4, 2, 2, 2)]
    [TestCase(4, 2, 3, 5, 2, 2, 2)]
    [TestCase(5, 3, 3, 6, 2, 3, 3)]
    [TestCase(6, 3, 3, 7, 2, 3, 3)]
    [TestCase(7, 3, 3, 8, 2, 4, 4)]
    [TestCase(8, 3, 3, 9, 2, 4, 4)]
    [TestCase(9, 4, 3, 10, 2, 5, 5)]
    [TestCase(10, 4, 4, 10, 2, 5, 5)]
    [TestCase(11, 4, 4, 11, 3, 5, 5)]
    [TestCase(12, 4, 4, 11, 3, 5, 6)]
    [TestCase(13, 5, 4, 12, 3, 5, 6)]
    [TestCase(14, 5, 4, 12, 3, 5, 6)]
    [TestCase(15, 5, 4, 13, 3, 5, 7)]
    [TestCase(16, 5, 4, 13, 3, 5, 7)]
    [TestCase(17, 6, 4, 14, 4, 5, 7)]
    [TestCase(18, 6, 4, 14, 4, 5, 8)]
    [TestCase(19, 6, 4, 15, 4, 5, 8)]
    [TestCase(20, 6, 4, 15, 4, 5, 8)]
    public void Table(int level, int proficiency, int cantrips, int spellsKnown, int slots, int slotLevel, int invocations)
    {
        var warlock = Warlock(level);
        var sheet = warlock.Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["WarlockCantrips"].Should().Be(cantrips);
        sheet["WarlockSpellsKnown"].Should().Be(spellsKnown);
        warlock.SpellsAsked().Should().Be(spellsKnown);
        sheet["PactSlots"].Should().Be(slots);
        sheet["PactSlotLevel"].Should().Be(slotLevel);
        sheet.ValueOrZero("WarlockInvocations").Should().Be(invocations);
    }

    // Each level that gives spells known asks for them with a choice of its own: two at level 1, then one.
    // A swap, when the warlock gains a level, is answering the choice of one level again.
    [Test]
    public void EachLevelAsksForTheSpellsItGives()
    {
        var warlock = Warlock(20);

        warlock.Choices.Where(choice => choice.Name == "Spells").Select(choice => $"{choice.Source}: {warlock.PicksAsked(choice)}")
            .Should().Equal("Warlock 1: 2", "Warlock 2: 1", "Warlock 3: 1", "Warlock 4: 1", "Warlock 5: 1", "Warlock 6: 1",
                "Warlock 7: 1", "Warlock 8: 1", "Warlock 9: 1", "Warlock 11: 1", "Warlock 13: 1", "Warlock 15: 1",
                "Warlock 17: 1", "Warlock 19: 1");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Warlock(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(10, "8 + 2 Constitution");

        var fifthLevel = Warlock(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(38, "8 + 4 levels * 5 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(1);
        warlock.Set("Charisma", 16);
        warlock.Set("Wisdom", 12);
        warlock.Set("Dexterity", 14);
        var skills = warlock.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(7, "the Warlock picks from seven of the eighteen skills");

        warlock.Choose(skills, rules.Layer("Deception Proficiency"), rules.Layer("Arcana Proficiency"));

        warlock.Sheet["CharismaSave"].Should().Be(5, "proficient: 3 + 2");
        warlock.Sheet["WisdomSave"].Should().Be(3, "proficient: 1 + 2");
        warlock.Sheet["DexteritySave"].Should().Be(2, "not proficient");
        warlock.Sheet["Deception"].Should().Be(5, "3 Charisma + 2 proficiency");
    }

    [Test]
    public void PactMagic()
    {
        var warlock = Warlock(5);
        warlock.Set("Charisma", 16);

        warlock.Sheet["WarlockSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Charisma");
        warlock.Sheet["WarlockSpellAttack"].Should().Be(6, "3 proficiency + 3 Charisma");
        warlock.DescriptionOf("Pact Magic").Should()
            .Contain("The number of your spell slots is 2. All of them are of spell level 3,")
            .And.Contain("You can use an arcane focus for your warlock spells.");
    }

    [Test]
    public void PactSlotsAreNotThoseOfTheTable()
    {
        Warlock(20).Sheet.Values.Should().NotContain(["CasterLevel", "CasterClasses", "SpellSlots1"]);
    }

    // With the Spellcasting of another class, either kind of slot casts the spells of both. The two stay apart.
    [Test]
    public void PactSlotsAndSpellSlotsCastTheSpellsOfBoth()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(1);
        warlock.FeatureNames().Should().NotContain("Pact Magic and Spellcasting", "no other class casts");

        warlock.Add(rules.Layer("Paladin 1"));
        warlock.FeatureNames().Should().NotContain("Pact Magic and Spellcasting", "a paladin casts from level 2");

        warlock.Add(rules.Layer("Wizard 1"));
        warlock.FeatureNames().Should().Contain("Pact Magic and Spellcasting");
        warlock.Sheet["PactSlots"].Should().Be(1);
        warlock.Sheet["SpellSlots1"].Should().Be(2, "the slots of the table are counted apart");
    }

    // A warlock taken as a later class gives the same proficiencies as the first class.
    [Test]
    public void ProficienciesComeAlsoAsALaterClass()
    {
        var rules = TestRulebook.Dnd5e();
        Warlock(1).Sheet.Features.Where(feature => feature.Name == "Proficiencies").Select(feature => feature.Source)
            .Should().Equal("Warlock 1");

        var wizard = TestCharacters.Dnd5e("Wizard", 1);
        wizard.Add(rules.Layer("Warlock 1"));

        var proficiencies = wizard.Sheet.Features.Where(feature => feature.Name == "Proficiencies").ToList();
        proficiencies.Select(feature => feature.Source).Should().Equal("Warlock 1");
        proficiencies[0].Description.Should().Be("Light armor. Simple weapons.");
        wizard.Sheet["SimpleWeaponProficiency"].Should().Be(1);
    }

    [Test]
    public void PactBoonIsOneOfThree()
    {
        var rules = TestRulebook.Dnd5e();
        Warlock(2).Choices.Should().NotContain(choice => choice.Name == "Pact Boon", "it comes at level 3");
        var warlock = Warlock(3);
        var boon = warlock.ChoiceNamed("Pact Boon");
        rules.Options(boon).Select(option => option.Name)
            .Should().BeEquivalentTo("Pact of the Chain", "Pact of the Blade", "Pact of the Tome");

        warlock.Choose(boon, rules.Layer("Pact of the Tome"));

        warlock.FeatureNames().Should().Contain("Pact of the Tome");
    }

    // Invocations known at the levels of the table that raise the number. A warlock with no pact boon and no eldritch blast
    // is offered the 11 without a prerequisite, and those of the warlock levels it has: 3 more at level 5 and at 7,
    // 4 at 9 and 3 at 15.
    [TestCase(2, 2, 11)]
    [TestCase(5, 3, 14)]
    [TestCase(7, 4, 17)]
    [TestCase(9, 5, 21)]
    [TestCase(12, 6, 21)]
    [TestCase(15, 7, 24)]
    [TestCase(18, 8, 24)]
    public void EldritchInvocationsFollowTheTable(int level, int invocations, int offered)
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(level);
        var asked = warlock.ChoiceNamed("Eldritch Invocations");

        warlock.PicksAsked(asked).Should().Be(invocations);
        rules.Options(asked).Should().HaveCount(offered);
    }

    [Test]
    public void EldritchInvocationsComeAtLevel2()
    {
        Warlock(1).Choices.Should().NotContain(choice => choice.Name == "Eldritch Invocations");
        Warlock(2).Choices.Should().Contain(choice => choice.Name == "Eldritch Invocations");
    }

    // The prerequisites of the SRD: a warlock level, a pact boon or the cantrip eldritch blast.
    // The choice offers an invocation once the warlock meets all of them, and not while one is missing.
    // The invocation requires them too, for one picked before the warlock lost them:
    // on a warlock of level 2 with no pact boon and no cantrip, it fails each of them.
    [TestCase("Agonizing Blast", "Eldritch Blast")]
    [TestCase("Armor of Shadows")]
    [TestCase("Ascendant Step", "Warlock 9")]
    [TestCase("Beast Speech")]
    [TestCase("Beguiling Influence")]
    [TestCase("Bewitching Whispers", "Warlock 7")]
    [TestCase("Book of Ancient Secrets", "Pact of the Tome")]
    [TestCase("Chains of Carceri", "Warlock 15", "Pact of the Chain")]
    [TestCase("Devil's Sight")]
    [TestCase("Dreadful Word", "Warlock 7")]
    [TestCase("Eldritch Sight")]
    [TestCase("Eldritch Spear", "Eldritch Blast")]
    [TestCase("Eyes of the Rune Keeper")]
    [TestCase("Fiendish Vigor")]
    [TestCase("Gaze of Two Minds")]
    [TestCase("Lifedrinker", "Warlock 12", "Pact of the Blade")]
    [TestCase("Mask of Many Faces")]
    [TestCase("Master of Myriad Forms", "Warlock 15")]
    [TestCase("Minions of Chaos", "Warlock 9")]
    [TestCase("Mire the Mind", "Warlock 5")]
    [TestCase("Misty Visions")]
    [TestCase("One with Shadows", "Warlock 5")]
    [TestCase("Otherworldly Leap", "Warlock 9")]
    [TestCase("Repelling Blast", "Eldritch Blast")]
    [TestCase("Sculptor of Flesh", "Warlock 7")]
    [TestCase("Sign of Ill Omen", "Warlock 5")]
    [TestCase("Thief of Five Fates")]
    [TestCase("Thirsting Blade", "Warlock 5", "Pact of the Blade")]
    [TestCase("Visions of Distant Realms", "Warlock 15")]
    [TestCase("Voice of the Chain Master", "Pact of the Chain")]
    [TestCase("Whispers of the Grave", "Warlock 9")]
    [TestCase("Witch Sight", "Warlock 15")]
    public void InvocationNeedsItsPrerequisites(string invocation, params string[] prerequisites)
    {
        Offers(WarlockWith(prerequisites), invocation).Should().BeTrue();

        foreach (var missing in prerequisites)
            Offers(WarlockWith(prerequisites, missing), invocation).Should().BeFalse($"{missing} is missing");

        Warlock(2).With(TestRulebook.Dnd5e(), invocation).FailedChecks()
            .Should().Equal(prerequisites.Select(needed => $"{invocation}: Requires {needed}"));
    }

    // An invocation picked when the warlock met its prerequisite, then lost it: the choice is open again,
    // and the sheet lists the prerequisite missing until the player answers again.
    [Test]
    public void InvocationWhosePrerequisiteIsGoneIsAskedAgain()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = BladeWarlock(5);
        var invocations = warlock.ChoiceNamed("Eldritch Invocations");
        warlock.Choose(invocations, rules.Layers("Thirsting Blade", "Devil's Sight", "Eldritch Sight"));

        warlock.Choose(warlock.ChoiceNamed("Pact Boon"), rules.Layer("Pact of the Tome"));

        warlock.OpenChoices.Should().Contain(choice => choice.Name == "Eldritch Invocations");
        warlock.FailedChecks().Should().Equal("Thirsting Blade: Requires Pact of the Blade");
    }

    // A saved warlock whose invocations met their prerequisites reads back with its choice answered,
    // whatever brings each prerequisite: the level, the pact boon picked at level 3, the cantrip picked at level 1.
    [Test]
    public void SavedWarlockKeepsItsInvocations()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = BladeWarlock(5);
        warlock.Choose(warlock.ChoiceNamed("Cantrips"), rules.Layers("Eldritch Blast", "Mage Hand", "Minor Illusion"));
        var picked = rules.Layers("Thirsting Blade", "Agonizing Blast", "Mire the Mind");
        warlock.Choose(warlock.ChoiceNamed("Eldritch Invocations"), picked);

        var text = CharacterFile.Write(warlock);
        var copy = CharacterFile.Read(text, rules);

        copy.Picks(copy.ChoiceNamed("Eldritch Invocations")).Should().Equal(picked);
        copy.OpenChoices.Should().NotContain(choice => choice.Name == "Eldritch Invocations");
        copy.FailedChecks().Should().BeEmpty();
        CharacterFile.Write(copy).Should().Be(text);
    }

    // The cantrip itself adds the invocations that need it, however the character learned it:
    // here a lore bard who learned it with Additional Magical Secrets, and took two warlock levels.
    [Test]
    public void EldritchBlastFromAdditionalMagicalSecretsOffersItsInvocations()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = TestCharacters.Dnd5e(("Bard", 6), ("Warlock", 2));
        bard.Choose(bard.ChoiceNamed("Bard College"), rules.Layer("College of Lore"));
        Offers(bard, "Agonizing Blast").Should().BeFalse("the bard does not know eldritch blast yet");

        bard.Choose(bard.ChoiceNamed("Additional Magical Secrets"), rules.Layers("Eldritch Blast", "Counterspell"));

        Offers(bard, "Agonizing Blast").Should().BeTrue();
        Offers(bard, "Eldritch Spear").Should().BeTrue();
        Offers(bard, "Repelling Blast").Should().BeTrue();
    }

    [Test]
    public void InvocationsWithTheirPrerequisitesPass()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(15);
        warlock.Choose(warlock.ChoiceNamed("Cantrips"), rules.Layers("Eldritch Blast", "Mage Hand", "Minor Illusion", "True Strike"));
        warlock.Choose(warlock.ChoiceNamed("Pact Boon"), rules.Layer("Pact of the Chain"));

        warlock.Choose(warlock.ChoiceNamed("Eldritch Invocations"), rules.Layers("Agonizing Blast", "Chains of Carceri",
            "Voice of the Chain Master", "Witch Sight", "Minions of Chaos", "Dreadful Word", "Sign of Ill Omen"));

        warlock.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void AgonizingBlastAddsCharismaToEachBeam()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(2);
        warlock.Set("Charisma", 16);
        warlock.Choose(warlock.ChoiceNamed("Cantrips"), rules.Layers("Eldritch Blast", "Mage Hand"));

        warlock.Choose(warlock.ChoiceNamed("Eldritch Invocations"), rules.Layers("Agonizing Blast", "Repelling Blast"));

        warlock.DescriptionOf("Agonizing Blast").Should().Contain("deals 1d10+3 force damage", "3 Charisma");
        warlock.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void BeguilingInfluenceBringsDeceptionAndPersuasion()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(2);
        warlock.Choose(warlock.ChoiceNamed("Skills"), rules.Layers("Deception Proficiency", "Arcana Proficiency"));

        warlock.Choose(warlock.ChoiceNamed("Eldritch Invocations"), rules.Layers("Beguiling Influence", "Devil's Sight"));

        warlock.Sheet["DeceptionProficiency"].Should().Be(1);
        warlock.Sheet["PersuasionProficiency"].Should().Be(1);
        warlock.OpenChoices.Should().Contain(choice => choice.Name == "Skills",
            "Deception comes with the invocation now: the player picks another skill");
    }

    [Test]
    public void BookOfAncientSecretsPicksTwoRitualsOfLevel1()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(3);
        warlock.Choose(warlock.ChoiceNamed("Pact Boon"), rules.Layer("Pact of the Tome"));
        warlock.Choose(warlock.ChoiceNamed("Eldritch Invocations"), rules.Layers("Book of Ancient Secrets", "Eldritch Sight"));
        var rituals = warlock.ChoiceNamed("Rituals");

        rules.Options(rituals).Select(spell => spell.Name).Should().BeEquivalentTo(
            "Alarm", "Comprehend Languages", "Detect Magic", "Detect Poison and Disease", "Find Familiar", "Floating Disk",
            "Identify", "Illusory Script", "Purify Food and Drink", "Speak with Animals", "Unseen Servant");
        rules.Options(rituals).Should().OnlyContain(spell => spell.About["Level"] == "1" && spell.About["School"].EndsWith("(ritual)"));

        warlock.Choose(rituals, rules.Layers("Find Familiar", "Identify"));

        warlock.FeatureNames().Should().Contain(["Find Familiar", "Identify"]);
        warlock.SpellsAsked().Should().Be(4, "the rituals are not among the spells the warlock knows");
        warlock.DescriptionOf("Book of Ancient Secrets").Should().Contain("of up to level 2,", "half the warlock level, rounded up");
    }

    [Test]
    public void LifedrinkerFollowsCharismaAndIsAtLeast1()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = BladeWarlock(12);
        warlock.Set("Charisma", 18);
        warlock.Choose(warlock.ChoiceNamed("Eldritch Invocations"), rules.Layers("Lifedrinker", "Thirsting Blade",
            "Devil's Sight", "Eldritch Sight", "Beast Speech", "Misty Visions"));

        warlock.DescriptionOf("Lifedrinker").Should().Contain("takes 4 more necrotic damage");
        warlock.FailedChecks().Should().BeEmpty();

        warlock.Set("Charisma", 8);
        warlock.DescriptionOf("Lifedrinker").Should().Contain("takes 1 more necrotic damage", "at least 1");
    }

    // The pact weapon is a layer the player adds next to the weapon while it is in hand, like a rage.
    [Test]
    public void PactWeaponIsProficientWhileInHand()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = BladeWarlock(3);
        warlock.Add(rules.Layer("Longsword"));

        warlock.Sheet["LongswordProficiency"].Should().Be(0, "a longsword that is no pact weapon");

        warlock.Add(rules.Layer("Pact Weapon"));

        warlock.Sheet["LongswordProficiency"].Should().Be(1);
        warlock.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void PactWeaponNeedsThePactOfTheBlade()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = Warlock(3);
        warlock.Choose(warlock.ChoiceNamed("Pact Boon"), rules.Layer("Pact of the Tome"));

        warlock.Add(rules.Layer("Pact Weapon"));

        warlock.FailedChecks().Should().Equal("Pact Weapon: Requires Pact of the Blade");
    }

    [Test]
    public void ThirstingBladeAttacksTwiceWithThePactWeapon()
    {
        var rules = TestRulebook.Dnd5e();
        var warlock = BladeWarlock(5);
        warlock.Choose(warlock.ChoiceNamed("Eldritch Invocations"), rules.Layers("Thirsting Blade", "Devil's Sight", "Eldritch Sight"));

        warlock.Sheet["Attacks"].Should().Be(1, "the pact weapon is not in hand");

        warlock.Add(rules.Layer("Pact Weapon"));
        warlock.Sheet["Attacks"].Should().Be(2);

        warlock.WithLevels(rules, "Fighter", 5);
        warlock.Sheet["Attacks"].Should().Be(2, "Extra Attack does not add to Thirsting Blade");
    }

    [Test]
    public void MysticArcanumComesAtLevel11()
    {
        Warlock(10).FeatureNames().Should().NotContain("Mystic Arcanum");
        Warlock(11).FeatureNames().Should().Contain("Mystic Arcanum");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Warlock(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void FiendFeaturesComeWithTheWarlockLevels()
    {
        Warlock(1).FeatureNames().Should().NotContain("Dark One's Blessing", "no patron is picked");

        FiendWarlock(1).FeatureNames().Should().Contain("Dark One's Blessing").And.NotContain("Dark One's Own Luck");
        FiendWarlock(6).FeatureNames().Should().Contain("Dark One's Own Luck").And.NotContain("Fiendish Resilience");
        FiendWarlock(10).FeatureNames().Should().Contain("Fiendish Resilience").And.NotContain("Hurl Through Hell");
        FiendWarlock(14).FeatureNames().Should().Contain("Hurl Through Hell");
    }

    // The thirteen types of damage of the SRD.
    [Test]
    public void FiendishResilienceIsOneOfThirteenTypesOfDamage()
    {
        var rules = TestRulebook.Dnd5e();
        FiendWarlock(9).Choices.Should().NotContain(choice => choice.Name == "Fiendish Resilience");
        var warlock = FiendWarlock(10);
        var resilience = warlock.ChoiceNamed("Fiendish Resilience");
        rules.Options(resilience).Select(option => option.Name).Should().Equal(
            "Fiendish Resilience to Acid", "Fiendish Resilience to Bludgeoning", "Fiendish Resilience to Cold",
            "Fiendish Resilience to Fire", "Fiendish Resilience to Force", "Fiendish Resilience to Lightning",
            "Fiendish Resilience to Necrotic", "Fiendish Resilience to Piercing", "Fiendish Resilience to Poison",
            "Fiendish Resilience to Psychic", "Fiendish Resilience to Radiant", "Fiendish Resilience to Slashing",
            "Fiendish Resilience to Thunder");

        warlock.Choose(resilience, rules.Layer("Fiendish Resilience to Fire"));
        warlock.DescriptionOf("Fiendish Resilience to Fire").Should().Be("You have resistance to fire damage.");

        // After a rest the warlock answers again.
        warlock.Choose(resilience, rules.Layer("Fiendish Resilience to Cold"));
        warlock.FeatureNames().Should().Contain("Fiendish Resilience to Cold").And.NotContain("Fiendish Resilience to Fire");
    }

    [Test]
    public void DarkOnesBlessingFollowsCharismaAndTheWarlockLevel()
    {
        var warlock = FiendWarlock(5);
        warlock.Set("Charisma", 16);
        warlock.DescriptionOf("Dark One's Blessing").Should().Contain("you gain 8 temporary hit points", "3 Charisma + 5 levels");

        var weak = FiendWarlock(1);
        weak.Set("Charisma", 10);
        weak.DescriptionOf("Dark One's Blessing").Should().Contain("you gain 1 temporary hit point.", "0 Charisma + 1 level");
        weak.Set("Charisma", 6);
        weak.DescriptionOf("Dark One's Blessing").Should().Contain("you gain 1 temporary hit point.", "at least 1");
    }

    private static Character FiendWarlock(int level)
    {
        var warlock = Warlock(level);
        warlock.Choose(warlock.ChoiceNamed("Otherworldly Patron"), TestRulebook.Dnd5e().Layer("The Fiend"));
        return warlock;
    }

    private static Character BladeWarlock(int level)
    {
        var warlock = Warlock(level);
        warlock.Choose(warlock.ChoiceNamed("Pact Boon"), TestRulebook.Dnd5e().Layer("Pact of the Blade"));
        return warlock;
    }

    private static Character Warlock(int level) => TestCharacters.Dnd5e("Warlock", level);

    /// <summary>
    /// A warlock that meets these prerequisites of an invocation but the one missing: a level one lower,
    /// another pact boon, or cantrips without eldritch blast. Without a level to meet it is of level 2,
    /// or 3 when it needs the pact boon that level asks for.
    /// </summary>
    private static Character WarlockWith(string[] prerequisites, string? missing = null)
    {
        var rules = TestRulebook.Dnd5e();
        var pacts = prerequisites.Where(needed => needed.StartsWith("Pact of ")).ToList();
        var levels = prerequisites.Where(needed => needed.StartsWith("Warlock "))
            .Select(needed => int.Parse(needed["Warlock ".Length..]) - (needed == missing ? 1 : 0));
        var warlock = Warlock(levels.DefaultIfEmpty(pacts.Count > 0 ? 3 : 2).Max());

        foreach (var pact in pacts)
        {
            var another = pact == "Pact of the Tome" ? "Pact of the Chain" : "Pact of the Tome";
            warlock.Choose(warlock.ChoiceNamed("Pact Boon"), rules.Layer(pact == missing ? another : pact));
        }

        if (prerequisites.Contains("Eldritch Blast"))
            warlock.Choose(warlock.ChoiceNamed("Cantrips"),
                rules.Layers(missing == "Eldritch Blast" ? "Chill Touch" : "Eldritch Blast", "Mage Hand"));

        return warlock;
    }

    private static bool Offers(Character warlock, string invocation) =>
        TestRulebook.Dnd5e().Options(warlock.ChoiceNamed("Eldritch Invocations")).Any(offered => offered.Name == invocation);
}
