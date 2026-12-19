namespace MyRpg.Tests;

public class RangerTests
{
    // The Ranger table of the SRD: level, proficiency bonus, spells known,
    // and the spell slots of each spell level it has.
    [TestCase(1, 2, 0, new int[0])]
    [TestCase(2, 2, 2, new[] { 2 })]
    [TestCase(3, 2, 3, new[] { 3 })]
    [TestCase(4, 2, 3, new[] { 3 })]
    [TestCase(5, 3, 4, new[] { 4, 2 })]
    [TestCase(6, 3, 4, new[] { 4, 2 })]
    [TestCase(7, 3, 5, new[] { 4, 3 })]
    [TestCase(8, 3, 5, new[] { 4, 3 })]
    [TestCase(9, 4, 6, new[] { 4, 3, 2 })]
    [TestCase(10, 4, 6, new[] { 4, 3, 2 })]
    [TestCase(11, 4, 7, new[] { 4, 3, 3 })]
    [TestCase(12, 4, 7, new[] { 4, 3, 3 })]
    [TestCase(13, 5, 8, new[] { 4, 3, 3, 1 })]
    [TestCase(14, 5, 8, new[] { 4, 3, 3, 1 })]
    [TestCase(15, 5, 9, new[] { 4, 3, 3, 2 })]
    [TestCase(16, 5, 9, new[] { 4, 3, 3, 2 })]
    [TestCase(17, 6, 10, new[] { 4, 3, 3, 3, 1 })]
    [TestCase(18, 6, 10, new[] { 4, 3, 3, 3, 1 })]
    [TestCase(19, 6, 11, new[] { 4, 3, 3, 3, 2 })]
    [TestCase(20, 6, 11, new[] { 4, 3, 3, 3, 2 })]
    public void Table(int level, int proficiency, int spellsKnown, int[] spellSlots)
    {
        var ranger = Ranger(level);
        var sheet = ranger.Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet.ValueOrZero("RangerSpellsKnown").Should().Be(spellsKnown);
        sheet.SpellSlots().Should().Equal(spellSlots);
        ranger.SpellsAsked().Should().Be(spellsKnown);
    }

    // Each level that gives spells known asks for them with a choice of its own: two at level 2, then one at each odd level.
    // A swap, when the ranger gains a level, is answering the choice of one level again.
    [Test]
    public void EachLevelAsksForTheSpellsItGives()
    {
        var ranger = Ranger(20);

        ranger.Choices.Where(choice => choice.Name == "Spells").Select(choice => $"{choice.Source}: {ranger.PicksAsked(choice)}")
            .Should().Equal("Ranger 2: 2", "Ranger 3: 1", "Ranger 5: 1", "Ranger 7: 1", "Ranger 9: 1", "Ranger 11: 1",
                "Ranger 13: 1", "Ranger 15: 1", "Ranger 17: 1", "Ranger 19: 1");
    }

    // A favored enemy is asked for at levels 1, 6 and 14, a favored terrain at levels 1, 6 and 10.
    [TestCase(1, 1, 1)]
    [TestCase(5, 1, 1)]
    [TestCase(6, 2, 2)]
    [TestCase(10, 2, 3)]
    [TestCase(14, 3, 3)]
    [TestCase(20, 3, 3)]
    public void FavoredEnemiesAndTerrains(int level, int enemies, int terrains)
    {
        var ranger = Ranger(level);

        ranger.Choices.Count(choice => choice.Name == "Favored Enemy").Should().Be(enemies);
        ranger.Choices.Count(choice => choice.Name == "Favored Terrain").Should().Be(terrains);
    }

    [Test]
    public void FavoredEnemyIsAKindOfCreatureOrTwoRacesOfHumanoid()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(6);
        var first = ranger.ChoiceNamed("Favored Enemy", "Ranger 1");
        rules.Options(first).Select(enemy => enemy.Name).Should().BeEquivalentTo(
            new[] { "Aberration", "Beast", "Celestial", "Construct", "Dragon", "Elemental", "Fey", "Fiend", "Giant",
                "Humanoid", "Monstrosity", "Ooze", "Plant", "Undead" }.Select(kind => $"{kind} Favored Enemy"));

        ranger.Choose(first, rules.Layer("Undead Favored Enemy"));

        ranger.DescriptionOf("Undead").Should().StartWith("Your favored enemies include the undead");
        ranger.Invoking(r => r.Choose(r.ChoiceNamed("Favored Enemy", "Ranger 6"), rules.Layer("Undead Favored Enemy")))
            .Should().Throw<ArgumentException>().WithMessage("'Undead Favored Enemy' is already picked for Favored Enemy of Ranger 1.");
    }

    // Two races of humanoid can be chosen again at a later level: two other races.
    [Test]
    public void HumanoidsCanBeChosenMoreThanOnce()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(6);

        ranger.Choose(ranger.ChoiceNamed("Favored Enemy", "Ranger 1"), rules.Layer("Humanoid Favored Enemy"));
        ranger.Choose(ranger.ChoiceNamed("Favored Enemy", "Ranger 6"), rules.Layer("Humanoid Favored Enemy"));

        ranger.FeatureNames().Count(name => name == "Humanoids").Should().Be(2);
        ranger.OpenChoices.Should().NotContain(choice => choice.Name == "Favored Enemy");
    }

    // With each favored enemy the ranger learns a language it speaks, if it speaks one. In the SRD no beast, construct or ooze
    // speaks one of the sixteen languages; among the plants the treant speaks Common, Elvish and Sylvan.
    [TestCase("Aberration", 1)]
    [TestCase("Beast", 0)]
    [TestCase("Celestial", 1)]
    [TestCase("Construct", 0)]
    [TestCase("Dragon", 1)]
    [TestCase("Elemental", 1)]
    [TestCase("Fey", 1)]
    [TestCase("Fiend", 1)]
    [TestCase("Giant", 1)]
    [TestCase("Humanoid", 1)]
    [TestCase("Monstrosity", 1)]
    [TestCase("Ooze", 0)]
    [TestCase("Plant", 1)]
    [TestCase("Undead", 1)]
    public void FavoredEnemyTeachesALanguageIfItSpeaksOne(string kind, int languages)
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(1);

        ranger.Choose(ranger.ChoiceNamed("Favored Enemy"), rules.Layer($"{kind} Favored Enemy"));

        ranger.PicksAsked(ranger.ChoiceNamed("Favored Enemy Language")).Should().Be(languages);
        ranger.OpenChoices.Any(choice => choice.Name == "Favored Enemy Language").Should().Be(languages > 0);
    }

    // The feature lets the ranger learn what its enemy speaks, so an exotic language needs no table rule.
    [Test]
    public void FavoredEnemyLanguageIsAnyOfTheSixteen()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(1);
        ranger.Choose(ranger.ChoiceNamed("Favored Enemy"), rules.Layer("Fiend Favored Enemy"));
        var language = ranger.ChoiceNamed("Favored Enemy Language");
        rules.Options(language).Should().HaveCount(16);

        ranger.Choose(language, rules.Layer("Infernal Language"));

        ranger.FeatureNames().Should().Contain("Infernal");
        ranger.OpenChoices.Should().NotContain(choice => choice.Name == "Favored Enemy Language");
    }

    // One choice grows with the enemies. Two humanoid enemies are the same layer twice, and ask for two languages.
    [Test]
    public void EachFavoredEnemyAsksForOneMoreLanguage()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(14);

        ranger.Choose(ranger.ChoiceNamed("Favored Enemy", "Ranger 1"), rules.Layer("Humanoid Favored Enemy"));
        ranger.Choose(ranger.ChoiceNamed("Favored Enemy", "Ranger 6"), rules.Layer("Humanoid Favored Enemy"));
        ranger.Choose(ranger.ChoiceNamed("Favored Enemy", "Ranger 14"), rules.Layer("Ooze Favored Enemy"));

        ranger.Choices.Where(choice => choice.Name == "Favored Enemy Language").Select(choice => choice.Source).Should().Equal("Ranger 1");
        ranger.PicksAsked(ranger.ChoiceNamed("Favored Enemy Language")).Should().Be(2);
    }

    [Test]
    public void FavoredEnemySaysThePlayerPicksTheLanguage()
    {
        Ranger(1).DescriptionOf("Favored Enemy")
            .Should().EndWith("For each one that speaks a language, you pick one it speaks and learn it.");
    }

    [Test]
    public void FavoredTerrainIsOneOfSeven()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(1);
        var terrain = ranger.ChoiceNamed("Favored Terrain");
        rules.Options(terrain).Select(option => option.Name).Should().BeEquivalentTo(
            new[] { "Arctic", "Coast", "Desert", "Forest", "Grassland", "Mountain", "Swamp" }.Select(name => $"{name} Favored Terrain"));

        ranger.Choose(terrain, rules.Layer("Forest Favored Terrain"));

        ranger.DescriptionOf("Forest").Should().Be("Your favored terrains include forests.");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Ranger(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(12, "10 + 2 Constitution");

        var fifthLevel = Ranger(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(44, "10 + 4 levels * 6 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(1);
        ranger.Set("Dexterity", 16);
        ranger.Set("Strength", 12);
        ranger.Set("Wisdom", 14);
        var skills = ranger.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(8, "the Ranger picks from eight of the eighteen skills");

        ranger.Choose(skills,
            rules.Layer("Stealth Proficiency"), rules.Layer("Survival Proficiency"), rules.Layer("Perception Proficiency"));

        ranger.Sheet["DexteritySave"].Should().Be(5, "proficient: 3 + 2");
        ranger.Sheet["StrengthSave"].Should().Be(3, "proficient: 1 + 2");
        ranger.Sheet["WisdomSave"].Should().Be(2, "not proficient");
        ranger.Sheet["Stealth"].Should().Be(5, "3 Dexterity + 2 proficiency");
    }

    // The table of multiclassing: a ranger taken later gives the same armor and weapons, and one skill of its list.
    [Test]
    public void LaterRangerPicksOneSkill()
    {
        var rules = TestRulebook.Dnd5e();
        var later = TestCharacters.Dnd5e(("Fighter", 1), ("Ranger", 1));
        var skill = later.ChoiceNamed("Skill");
        skill.Source.Should().Be("Ranger 1");
        later.PicksAsked(skill).Should().Be(1);
        rules.Options(skill).Should().HaveCount(8, "the skills of the Ranger");

        later.Choose(skill, rules.Layer("Survival Proficiency"));

        later.Sheet["SurvivalProficiency"].Should().Be(1);
        later.Sheet.Features.Single(feature => feature.Source == "Ranger 1" && feature.Name == "Proficiencies").Description
            .Should().Be("Light and medium armor, and shields. Simple and martial weapons.");
    }

    [Test]
    public void FirstRangerPicksItsSkillsOnlyOnce()
    {
        var ranger = Ranger(1);

        ranger.PicksAsked(ranger.ChoiceNamed("Skill")).Should().Be(0, "the three of Ranger as first class are its skills");
        ranger.OpenChoices.Select(choice => choice.Name).Should().Contain("Skills").And.NotContain("Skill");
        ranger.Sheet.Features.Where(feature => feature.Name == "Proficiencies").Select(feature => feature.Source)
            .Should().Equal("Ranger 1");
    }

    [Test]
    public void CastsNoSpellsAtLevel1()
    {
        var ranger = Ranger(1);

        ranger.Sheet.Values.Should().NotContain(["CasterLevel", "CasterClasses", "SpellSlots1", "RangerSpellSaveDC"]);
        ranger.FeatureNames().Should().NotContain("Spellcasting");
    }

    [Test]
    public void Spellcasting()
    {
        var ranger = Ranger(5);
        ranger.Set("Wisdom", 16);

        ranger.Sheet["RangerSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Wisdom");
        ranger.Sheet["RangerSpellAttack"].Should().Be(6, "3 proficiency + 3 Wisdom");
        ranger.Sheet["CasterLevel"].Should().Be(3, "half of 5 levels, rounded up for a ranger alone");
        ranger.DescriptionOf("Spellcasting").Should().Contain("You know 4 ranger spells, of levels the Ranger table gives you slots for");
    }

    [Test]
    public void FightingStyleIsOneOfFour()
    {
        var rules = TestRulebook.Dnd5e();

        rules.Options(Ranger(2).ChoiceNamed("Fighting Style")).Select(style => style.Name).Should().BeEquivalentTo(
            "Archery Fighting Style", "Defense Fighting Style", "Dueling Fighting Style", "Two-Weapon Fighting Style");
    }

    [Test]
    public void ExtraAttack()
    {
        Ranger(4).Sheet["Attacks"].Should().Be(1);
        Ranger(5).Sheet["Attacks"].Should().Be(2);
    }

    // Hide in Plain Sight: the player adds the layer while the ranger stays still in its camouflage.
    [Test]
    public void CamouflageAddsTenToStealth()
    {
        var rules = TestRulebook.Dnd5e();
        var ranger = Ranger(10);
        ranger.Set("Dexterity", 16);
        ranger.Sheet["Stealth"].Should().Be(3);

        ranger.Add(rules.Layer("Camouflaged"));

        ranger.Sheet["Stealth"].Should().Be(13, "3 Dexterity + 10");
        ranger.FeatureNames().Should().Contain("Camouflage");
        ranger.FailedChecks().Should().BeEmpty();
    }

    // As a rage without the Barbarian: below Ranger 10 the layer adds nothing, and the sheet lists the level missing.
    [Test]
    public void CamouflageComesAtLevel10()
    {
        var ranger = Ranger(9);
        ranger.Set("Dexterity", 16);

        ranger.Add(TestRulebook.Dnd5e().Layer("Camouflaged"));

        ranger.Sheet["Stealth"].Should().Be(3, "the 10 comes with Hide in Plain Sight");
        ranger.DescriptionOf("Camouflage").Should().StartWith("Your Dexterity (Stealth) checks add 0 ");
        ranger.FailedChecks().Should().Equal("Camouflaged: Requires Ranger 10");
    }

    [Test]
    public void FoeSlayerAddsWisdom()
    {
        var ranger = Ranger(20);
        ranger.Set("Wisdom", 18);

        ranger.DescriptionOf("Foe Slayer").Should().Contain("you add 4 to");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Ranger(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    // The Hunter asks for one option at each of its four levels.
    [TestCase(3, "Hunter's Prey", 3, "Colossus Slayer")]
    [TestCase(7, "Defensive Tactics", 3, "Steel Will")]
    [TestCase(11, "Multiattack", 2, "Volley")]
    [TestCase(15, "Superior Hunter's Defense", 3, "Uncanny Dodge")]
    public void HunterPicksOneOptionAtEachOfItsLevels(int level, string choice, int options, string picked)
    {
        var rules = TestRulebook.Dnd5e();
        var hunter = Hunter(level);
        var asked = hunter.ChoiceNamed(choice);
        rules.Options(asked).Should().HaveCount(options);

        hunter.Choose(asked, rules.Layer(picked));

        hunter.FeatureNames().Should().Contain(picked);
    }

    [Test]
    public void HunterOptionsComeWithTheRangerLevels()
    {
        Hunter(6).Choices.Select(choice => choice.Name).Should().Contain("Hunter's Prey").And.NotContain("Defensive Tactics");
        Hunter(14).Choices.Select(choice => choice.Name).Should().Contain("Multiattack").And.NotContain("Superior Hunter's Defense");
    }

    [Test]
    public void RangerWithoutArchetypeIsNotAskedForHuntersPrey()
    {
        Ranger(3).Choices.Should().NotContain(choice => choice.Name == "Hunter's Prey");
    }

    private static Character Hunter(int level)
    {
        var ranger = Ranger(level);
        ranger.Choose(ranger.ChoiceNamed("Ranger Archetype"), TestRulebook.Dnd5e().Layer("Hunter"));
        return ranger;
    }

    private static Character Ranger(int level) => TestCharacters.Dnd5e("Ranger", level);
}
