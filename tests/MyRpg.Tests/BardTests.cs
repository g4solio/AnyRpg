namespace MyRpg.Tests;

public class BardTests
{
    // The Bard table of the SRD: level, proficiency bonus, cantrips known, spells known,
    // and the sides of the dice of Bardic Inspiration and Song of Rest.
    // Then how many of the spells known come from Magical Secrets, two at each of levels 10, 14 and 18:
    // the Spells choices ask for the others.
    [TestCase(1, 2, 2, 4, 6, 0, 0)]
    [TestCase(2, 2, 2, 5, 6, 6, 0)]
    [TestCase(3, 2, 2, 6, 6, 6, 0)]
    [TestCase(4, 2, 3, 7, 6, 6, 0)]
    [TestCase(5, 3, 3, 8, 8, 6, 0)]
    [TestCase(6, 3, 3, 9, 8, 6, 0)]
    [TestCase(7, 3, 3, 10, 8, 6, 0)]
    [TestCase(8, 3, 3, 11, 8, 6, 0)]
    [TestCase(9, 4, 3, 12, 8, 8, 0)]
    [TestCase(10, 4, 4, 14, 10, 8, 2)]
    [TestCase(11, 4, 4, 15, 10, 8, 2)]
    [TestCase(12, 4, 4, 15, 10, 8, 2)]
    [TestCase(13, 5, 4, 16, 10, 10, 2)]
    [TestCase(14, 5, 4, 18, 10, 10, 4)]
    [TestCase(15, 5, 4, 19, 12, 10, 4)]
    [TestCase(16, 5, 4, 19, 12, 10, 4)]
    [TestCase(17, 6, 4, 20, 12, 12, 4)]
    [TestCase(18, 6, 4, 22, 12, 12, 6)]
    [TestCase(19, 6, 4, 22, 12, 12, 6)]
    [TestCase(20, 6, 4, 22, 12, 12, 6)]
    public void Table(int level, int proficiency, int cantrips, int spellsKnown, int inspirationDie, int songOfRestDie,
        int magicalSecrets)
    {
        var bard = Bard(level);
        var sheet = bard.Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["BardCantrips"].Should().Be(cantrips);
        sheet["BardSpellsKnown"].Should().Be(spellsKnown);
        sheet["BardicInspirationDie"].Should().Be(inspirationDie);
        sheet.ValueOrZero("SongOfRestDie").Should().Be(songOfRestDie);
        sheet["MagicalSecrets"].Should().Be(magicalSecrets);
        bard.SpellsAsked().Should().Be(spellsKnown - magicalSecrets);
    }

    // Each level that gives spells known asks for them with a choice of its own: four at level 1, then one.
    // Levels 10, 14 and 18 ask for theirs with Magical Secrets.
    [Test]
    public void EachLevelAsksForTheSpellsItGives()
    {
        var bard = Bard(20);

        bard.Choices.Where(choice => choice.Name == "Spells").Select(choice => $"{choice.Source}: {bard.PicksAsked(choice)}")
            .Should().Equal("Bard 1: 4", "Bard 2: 1", "Bard 3: 1", "Bard 4: 1", "Bard 5: 1", "Bard 6: 1", "Bard 7: 1", "Bard 8: 1",
                "Bard 9: 1", "Bard 11: 1", "Bard 13: 1", "Bard 15: 1", "Bard 17: 1");
    }

    // A swap, when the bard gains a level, is answering the choice of one level again: here the spell of Bard 2,
    // for one of 2nd level, which Bard 3 casts. The others stay as they are.
    [Test]
    public void SpellKnownIsSwappedByAnsweringItsLevelAgain()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(3);
        bard.Choose(bard.ChoiceNamed("Spells", "Bard 1"), rules.Layers("Charm Person", "Cure Wounds", "Healing Word", "Sleep"));
        bard.Choose(bard.ChoiceNamed("Spells", "Bard 2"), rules.Layer("Thunderwave"));
        bard.Choose(bard.ChoiceNamed("Spells", "Bard 3"), rules.Layer("Heat Metal"));

        bard.Invoking(b => b.Choose(b.ChoiceNamed("Spells", "Bard 2"), rules.Layer("Sleep")))
            .Should().Throw<ArgumentException>().WithMessage("'Sleep' is already picked for Spells of Bard 1.");
        bard.Choose(bard.ChoiceNamed("Spells", "Bard 2"), rules.Layer("Shatter"));

        bard.FeatureNames().Should().Contain(["Charm Person", "Sleep", "Shatter", "Heat Metal"]).And.NotContain("Thunderwave");
        bard.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
    }

    // A saved bard keeps the spells of each level under that level.
    [Test]
    public void SavedBardKeepsTheSpellsOfEachLevel()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(2);
        bard.Choose(bard.ChoiceNamed("Spells", "Bard 1"), rules.Layers("Charm Person", "Cure Wounds", "Healing Word", "Sleep"));
        bard.Choose(bard.ChoiceNamed("Spells", "Bard 2"), rules.Layer("Thunderwave"));

        var text = CharacterFile.Write(bard);
        var copy = CharacterFile.Read(text, rules);

        text.Lines().Should().ContainInConsecutiveOrder("  Bard 2:", "    Spells: Thunderwave");
        copy.Picks(copy.ChoiceNamed("Spells", "Bard 2")).Select(spell => spell.Name).Should().Equal("Thunderwave");
        copy.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
        CharacterFile.Write(copy).Should().Be(text);
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Bard(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(10, "8 + 2 Constitution");

        var fifthLevel = Bard(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(38, "8 + 4 levels * 5 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(1);
        bard.Set("Charisma", 16);
        bard.Set("Dexterity", 14);
        bard.Set("Wisdom", 12);
        var skills = bard.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(18, "the Bard picks from all the skills");

        bard.Choose(skills,
            rules.Layer("Performance Proficiency"), rules.Layer("Persuasion Proficiency"), rules.Layer("Stealth Proficiency"));

        bard.Sheet["CharismaSave"].Should().Be(5, "proficient: 3 + 2");
        bard.Sheet["DexteritySave"].Should().Be(4, "proficient: 2 + 2");
        bard.Sheet["WisdomSave"].Should().Be(1, "not proficient");
        bard.Sheet["Performance"].Should().Be(5, "3 Charisma + 2 proficiency");
    }

    [Test]
    public void Spellcasting()
    {
        var bard = Bard(5);
        bard.Set("Charisma", 16);

        bard.Sheet["BardSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Charisma");
        bard.Sheet["BardSpellAttack"].Should().Be(6, "3 proficiency + 3 Charisma");
        bard.Sheet["CasterLevel"].Should().Be(5, "every level of a bard casts");
        bard.Sheet.SpellSlots().Should().Equal(4, 3, 2);
        bard.DescriptionOf("Spellcasting").Should().Contain("as a ritual").And.Contain("a musical instrument can be your spellcasting focus");
    }

    [Test]
    public void ThreeMusicalInstruments()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(5);
        var instruments = bard.ChoiceNamed("Musical Instruments");
        // In the order of the SRD's table of tools, which equipment/tools.yml follows.
        rules.Options(instruments).Select(option => option.Name).Should().Equal(
            "Bagpipes Proficiency", "Drum Proficiency", "Dulcimer Proficiency", "Flute Proficiency", "Lute Proficiency",
            "Lyre Proficiency", "Horn Proficiency", "Pan Flute Proficiency", "Shawm Proficiency", "Viol Proficiency");

        bard.Choose(instruments, rules.Layer("Drum Proficiency"), rules.Layer("Lute Proficiency"), rules.Layer("Viol Proficiency"));

        bard.OpenChoices.Should().NotContain(instruments);
        bard.Sheet["DrumProficiency"].Should().Be(1);
        bard.Sheet["LuteProficiency"].Should().Be(1);
        bard.Sheet["ViolProficiency"].Should().Be(1);
        bard.With(rules, "Lute");
        bard.DescriptionOf("Lute").Should().Be("You add 3 to ability checks to play it.", "the proficiency bonus");
    }

    // A bard taken after another class gives light armor, and one skill and one musical instrument of the player's choice.
    [Test]
    public void LaterClassAsksForOneSkillAndOneInstrument()
    {
        var rules = TestRulebook.Dnd5e();
        var character = TestCharacters.Dnd5e(("Fighter", 1), ("Bard", 1));
        var skill = character.ChoiceNamed("Skill");
        var instrument = character.ChoiceNamed("Musical Instrument");

        character.PicksAsked(skill).Should().Be(1);
        rules.Options(skill).Should().HaveCount(18, "any skill");
        character.PicksAsked(instrument).Should().Be(1);
        rules.Options(instrument).Should().HaveCount(10);
        character.Sheet.Features.Single(feature => feature.Name == "Proficiencies" && feature.Source == "Bard 1")
            .Description.Should().Be("Light armor.");
        character.FeatureNames().Should().NotContain("Weapons", "only a bard as the first class has them");

        character.Choose(skill, rules.Layer("Performance Proficiency"));
        character.Choose(instrument, rules.Layer("Flute Proficiency"));

        character.Sheet["PerformanceProficiency"].Should().Be(1);
        character.Sheet["FluteProficiency"].Should().Be(1);
        character.OpenChoices.Should().NotContain([skill, instrument]);
    }

    [Test]
    public void FirstClassIsNotAskedWhatALaterClassGives()
    {
        var bard = Bard(1);

        bard.PicksAsked(bard.ChoiceNamed("Skill")).Should().Be(0);
        bard.PicksAsked(bard.ChoiceNamed("Musical Instrument")).Should().Be(0);
        bard.OpenChoices.Select(choice => choice.Name).Should().NotContain(["Skill", "Musical Instrument"]);
        bard.Sheet.Features.Where(feature => feature.Name == "Proficiencies").Select(feature => feature.Source)
            .Should().Equal(["Bard 1"], "every bard has those of Bard 1");
        bard.DescriptionOf("Weapons")
            .Should().Be("You are proficient with simple weapons, hand crossbows, longswords, rapiers and shortswords.");
    }

    [Test]
    public void BardicInspirationFollowsCharisma()
    {
        var bard = Bard(1);
        bard.Set("Charisma", 16);
        bard.Sheet["BardicInspirationUses"].Should().Be(3);

        bard.Set("Charisma", 8);
        bard.Sheet["BardicInspirationUses"].Should().Be(1, "at least one, whatever the Charisma");
    }

    [Test]
    public void BardicInspirationComesBackAfterAShortRestFromLevel5()
    {
        Bard(4).DescriptionOf("Bardic Inspiration").Should().Contain("a d6 to").And.Contain("between long rests is");
        Bard(5).DescriptionOf("Bardic Inspiration").Should().Contain("a d8 to").And.Contain("between short or long rests is");
    }

    [Test]
    public void JackOfAllTradesAddsHalfTheProficiencyBonusWithoutProficiency()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(2);
        bard.Set("Dexterity", 14);
        bard.Choose(bard.ChoiceNamed("Skills"),
            rules.Layer("Acrobatics Proficiency"), rules.Layer("Persuasion Proficiency"), rules.Layer("Arcana Proficiency"));

        bard.Sheet["Stealth"].Should().Be(3, "2 Dexterity + half of 2");
        bard.Sheet["Acrobatics"].Should().Be(4, "2 Dexterity + 2 proficiency, and no half on top");
        bard.Sheet["Initiative"].Should().Be(3, "it is a Dexterity check");

        var ninthLevel = Bard(9);
        ninthLevel.Set("Dexterity", 14);
        ninthLevel.Sheet["Stealth"].Should().Be(4, "2 Dexterity + half of 4");
    }

    // Without Remarkable Athlete: half of each proficiency bonus from 2 to 6, rounded down.
    [TestCase(2, 1)]
    [TestCase(5, 1)]
    [TestCase(9, 2)]
    [TestCase(13, 2)]
    [TestCase(17, 3)]
    public void JackOfAllTradesAtEveryProficiencyBonus(int level, int half)
    {
        var bard = Bard(level);
        bard.Set("Strength", 14);
        bard.Set("Dexterity", 14);

        bard.Sheet["Initiative"].Should().Be(2 + half);
        bard.Sheet["Athletics"].Should().Be(2 + half);
        bard.Sheet["Acrobatics"].Should().Be(2 + half);
        bard.Sheet["SleightOfHand"].Should().Be(2 + half);
        bard.Sheet["Stealth"].Should().Be(2 + half);
    }

    [Test]
    public void JackOfAllTradesStartsAtLevel2()
    {
        var bard = Bard(1);
        bard.Set("Dexterity", 14);

        bard.Sheet["Stealth"].Should().Be(2);
    }

    [Test]
    public void ExpertiseAtLevels3And10()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(10);
        bard.Set("Charisma", 16);
        bard.Choices.Where(choice => choice.Name == "Expertise").Select(choice => choice.Source)
            .Should().Equal("Bard 3", "Bard 10");
        bard.Choose(bard.ChoiceNamed("Skills"),
            rules.Layer("Performance Proficiency"), rules.Layer("Persuasion Proficiency"), rules.Layer("Stealth Proficiency"));

        bard.Choose(bard.Choices.First(choice => choice.Source == "Bard 3" && choice.Name == "Expertise"),
            rules.Layer("Performance Expertise"), rules.Layer("Persuasion Expertise"));

        bard.Sheet["Performance"].Should().Be(11, "3 Charisma + 2 * 4 proficiency");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Bard(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void CollegeOfLoreFeaturesComeWithTheBardLevels()
    {
        Bard(3).FeatureNames().Should().NotContain("Cutting Words", "no college is picked");

        LoreBard(3).FeatureNames().Should().Contain(["Bonus Proficiencies", "Cutting Words"])
            .And.NotContain("Additional Magical Secrets");
        LoreBard(6).FeatureNames().Should().Contain("Additional Magical Secrets").And.NotContain("Peerless Skill");
        LoreBard(14).FeatureNames().Should().Contain("Peerless Skill");
    }

    [Test]
    public void CollegeOfLoreGivesThreeMoreSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = LoreBard(3);
        bard.Set("Intelligence", 14);
        var bonus = bard.ChoiceNamed("Bonus Proficiencies");
        rules.Options(bonus).Should().HaveCount(18);

        bard.Choose(bonus,
            rules.Layer("Arcana Proficiency"), rules.Layer("History Proficiency"), rules.Layer("Nature Proficiency"));

        bard.Sheet["Arcana"].Should().Be(4, "2 Intelligence + 2 proficiency");
    }

    [Test]
    public void CuttingWordsUsesTheDieOfBardicInspiration()
    {
        LoreBard(3).DescriptionOf("Cutting Words").Should().Contain("subtract a d6 from");
        LoreBard(10).DescriptionOf("Cutting Words").Should().Contain("subtract a d10 from");
    }

    // Magical Secrets offers the cantrips and the spells of every class, up to the level the bard can cast when it learns them:
    // the 24 cantrips and the 49, 54, 42, 31 and 37 spells of levels 1 to 5 at level 10,
    // at level 14 also the 31 and 20 of levels 6 and 7, at level 18 the 16 and 15 of levels 8 and 9.
    // Each choice keeps its levels as the bard grows: that of Bard 10 offers a Bard 18 no spell above 5th.
    [TestCase(10, new[] { "Bard 10" }, new[] { 237 })]
    [TestCase(14, new[] { "Bard 10", "Bard 14" }, new[] { 237, 288 })]
    [TestCase(18, new[] { "Bard 10", "Bard 14", "Bard 18" }, new[] { 237, 288, 319 })]
    public void MagicalSecretsOffersTheSpellsOfEveryClass(int level, string[] levels, int[] offered)
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(level);
        var secrets = bard.Choices.Where(choice => choice.Name == "Magical Secrets").ToList();

        secrets.Select(choice => choice.Source).Should().Equal(levels);
        secrets.Should().OnlyContain(choice => bard.PicksAsked(choice) == 2);
        secrets.Select(choice => rules.Options(choice).Count()).Should().Equal(offered);
    }

    // The SRD asks for a spell of a level the bard can cast when it learns it. A Bard 17 casts 9th level,
    // and the two spells of Bard 10, answered again, still stop at 5th.
    [Test]
    public void MagicalSecretsKeepTheLevelTheyWereLearnedAt()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(17);
        var secrets = bard.ChoiceNamed("Magical Secrets", "Bard 10");

        bard.Invoking(b => b.Choose(secrets, rules.Layer("Fire Bolt"), rules.Layer("Disintegrate")))
            .Should().Throw<ArgumentException>().WithMessage("Bard 10 does not offer 'Disintegrate' for Magical Secrets.",
                "a spell of 6th level is above what a Bard 10 casts");
        bard.Choose(secrets, rules.Layer("Fire Bolt"), rules.Layer("Cone of Cold"));

        bard.FeatureNames().Should().Contain(["Fire Bolt", "Cone of Cold"]);
        bard.OpenChoices.Should().NotContain(secrets);
        bard.DescriptionOf("Magical Secrets").Should().Contain("of a level the Bard table gives you slots for when you learn it");
    }

    // At Bard 18 the bard casts 9th level, and learns two such spells. The two of Bard 14 still stop at 7th.
    [Test]
    public void MagicalSecretsOfBard18TakeSpellsOf9thLevel()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(18);

        bard.Invoking(b => b.Choose(b.ChoiceNamed("Magical Secrets", "Bard 14"), rules.Layer("Wish"), rules.Layer("Disintegrate")))
            .Should().Throw<ArgumentException>().WithMessage("Bard 14 does not offer 'Wish' for Magical Secrets.");
        bard.Choose(bard.ChoiceNamed("Magical Secrets", "Bard 18"), rules.Layer("Wish"), rules.Layer("Meteor Swarm"));

        bard.FeatureNames().Should().Contain(["Wish", "Meteor Swarm"]);
    }

    // They count among the spells the bard knows: at level 10 it knows 14, and picks 12 of them from the bard list.
    [Test]
    public void MagicalSecretsAreAmongTheSpellsKnown()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(10);
        var secrets = bard.ChoiceNamed("Magical Secrets");

        bard.Invoking(b => b.Choose(secrets, rules.Layer("Fire Bolt"), rules.Layer("Disintegrate")))
            .Should().Throw<ArgumentException>().WithMessage("Bard 10 does not offer 'Disintegrate' for Magical Secrets.",
                "a spell of 6th level is above what a Bard 10 casts");
        bard.Choose(secrets, rules.Layer("Fire Bolt"), rules.Layer("Fireball"));

        bard.FeatureNames().Should().Contain(["Fire Bolt", "Fireball"]);
        bard.SpellsAsked().Should().Be(12);
        bard.DescriptionOf("Magical Secrets").Should().Contain("You know 2 of them.");
        Bard(9).Choices.Should().NotContain(choice => choice.Name == "Magical Secrets");
    }

    // The level comes from the Bard table, not from the slots: a Bard 10 who is a Wizard 3 too
    // has a slot of 7th level, and still learns no spell above 5th.
    [Test]
    public void MagicalSecretsFollowTheBardTable()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = Bard(10).WithLevels(rules, "Wizard", 3);
        bard.Sheet["SpellSlots7"].Should().Be(1, "caster level 13");

        var offered = rules.Options(bard.ChoiceNamed("Magical Secrets")).ToList();

        offered.Should().HaveCount(237, "the cantrips and the spells of levels 1 to 5, as for a Bard 10 alone")
            .And.NotContain(rules.Layer("Disintegrate"));
    }

    // The two of the College of Lore come at level 6, up to the 3rd level the bard can cast, and on top of the spells known.
    [Test]
    public void AdditionalMagicalSecretsAreNotAmongTheSpellsKnown()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = LoreBard(6);
        var secrets = bard.ChoiceNamed("Additional Magical Secrets");

        bard.PicksAsked(secrets).Should().Be(2);
        rules.Options(secrets).Should().HaveCount(169, "the 24 cantrips and the 49, 54 and 42 spells of levels 1 to 3");
        bard.Choose(secrets, rules.Layer("Counterspell"), rules.Layer("Shield Spell"));

        bard.FeatureNames().Should().Contain(["Counterspell", "Shield"]);
        bard.SpellsAsked().Should().Be(9, "all the spells known come from the bard list");
        LoreBard(5).Choices.Should().NotContain(choice => choice.Name == "Additional Magical Secrets");
    }

    // A lore bard of level 7 casts 4th level, and the two spells of Bard 6 still stop at 3rd.
    [Test]
    public void AdditionalMagicalSecretsKeepTheLevelTheyWereLearnedAt()
    {
        var rules = TestRulebook.Dnd5e();
        var bard = LoreBard(7);
        var secrets = bard.ChoiceNamed("Additional Magical Secrets");

        rules.Options(secrets).Should().HaveCount(169, "the cantrips and the spells of levels 1 to 3, as at Bard 6");
        bard.Invoking(b => b.Choose(secrets, rules.Layer("Counterspell"), rules.Layer("Fire Shield")))
            .Should().Throw<ArgumentException>()
            .WithMessage("College of Lore with Bard 6 does not offer 'Fire Shield' for Additional Magical Secrets.");
        bard.DescriptionOf("Additional Magical Secrets").Should().Contain("of a level the Bard table gives you slots for when you learn it");
    }

    private static Character LoreBard(int level)
    {
        var bard = Bard(level);
        bard.Choose(bard.ChoiceNamed("Bard College"), TestRulebook.Dnd5e().Layer("College of Lore"));
        return bard;
    }

    private static Character Bard(int level) => TestCharacters.Dnd5e("Bard", level);
}
