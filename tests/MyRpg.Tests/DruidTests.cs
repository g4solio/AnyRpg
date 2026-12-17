namespace MyRpg.Tests;

public class DruidTests
{
    // The circle spells of the SRD: each land gives two at druid levels 3, 5, 7 and 9, of spell levels 2, 3, 4 and 5.
    // Some are on the lists of other classes only, like misty step: they are druid spells all the same.
    private static readonly object[][] CircleSpells =
    [
        ["Arctic Land", 3, 2, new[] { "Hold Person", "Spike Growth" }],
        ["Arctic Land", 5, 3, new[] { "Sleet Storm", "Slow" }],
        ["Arctic Land", 7, 4, new[] { "Freedom of Movement", "Ice Storm" }],
        ["Arctic Land", 9, 5, new[] { "Commune with Nature", "Cone of Cold" }],
        ["Coast Land", 3, 2, new[] { "Mirror Image", "Misty Step" }],
        ["Coast Land", 5, 3, new[] { "Water Breathing", "Water Walk" }],
        ["Coast Land", 7, 4, new[] { "Control Water", "Freedom of Movement" }],
        ["Coast Land", 9, 5, new[] { "Conjure Elemental", "Scrying" }],
        ["Desert Land", 3, 2, new[] { "Blur", "Silence" }],
        ["Desert Land", 5, 3, new[] { "Create Food and Water", "Protection from Energy" }],
        ["Desert Land", 7, 4, new[] { "Blight", "Hallucinatory Terrain" }],
        ["Desert Land", 9, 5, new[] { "Insect Plague", "Wall of Stone" }],
        ["Forest Land", 3, 2, new[] { "Barkskin", "Spider Climb" }],
        ["Forest Land", 5, 3, new[] { "Call Lightning", "Plant Growth" }],
        ["Forest Land", 7, 4, new[] { "Divination", "Freedom of Movement" }],
        ["Forest Land", 9, 5, new[] { "Commune with Nature", "Tree Stride" }],
        ["Grassland Land", 3, 2, new[] { "Invisibility", "Pass without Trace" }],
        ["Grassland Land", 5, 3, new[] { "Daylight", "Haste" }],
        ["Grassland Land", 7, 4, new[] { "Divination", "Freedom of Movement" }],
        ["Grassland Land", 9, 5, new[] { "Dream", "Insect Plague" }],
        ["Mountain Land", 3, 2, new[] { "Spider Climb", "Spike Growth" }],
        ["Mountain Land", 5, 3, new[] { "Lightning Bolt", "Meld into Stone" }],
        ["Mountain Land", 7, 4, new[] { "Stone Shape", "Stoneskin" }],
        ["Mountain Land", 9, 5, new[] { "Passwall", "Wall of Stone" }],
        ["Swamp Land", 3, 2, new[] { "Acid Arrow", "Darkness" }],
        ["Swamp Land", 5, 3, new[] { "Water Walk", "Stinking Cloud" }],
        ["Swamp Land", 7, 4, new[] { "Freedom of Movement", "Locate Creature" }],
        ["Swamp Land", 9, 5, new[] { "Insect Plague", "Scrying" }],
    ];

    private static readonly string[] Lands =
        ["Arctic Land", "Coast Land", "Desert Land", "Forest Land", "Grassland Land", "Mountain Land", "Swamp Land"];

    // The Druid table of the SRD: level, proficiency bonus, cantrips known,
    // and the highest challenge rating of a Wild Shape, which starts at level 2: on the sheet, and in words.
    [TestCase(1, 2, 2, 0, "")]
    [TestCase(2, 2, 2, 0.25, "1/4")]
    [TestCase(3, 2, 2, 0.25, "1/4")]
    [TestCase(4, 2, 3, 0.5, "1/2")]
    [TestCase(5, 3, 3, 0.5, "1/2")]
    [TestCase(6, 3, 3, 0.5, "1/2")]
    [TestCase(7, 3, 3, 0.5, "1/2")]
    [TestCase(8, 3, 3, 1, "1")]
    [TestCase(9, 4, 3, 1, "1")]
    [TestCase(10, 4, 4, 1, "1")]
    [TestCase(11, 4, 4, 1, "1")]
    [TestCase(12, 4, 4, 1, "1")]
    [TestCase(13, 5, 4, 1, "1")]
    [TestCase(14, 5, 4, 1, "1")]
    [TestCase(15, 5, 4, 1, "1")]
    [TestCase(16, 5, 4, 1, "1")]
    [TestCase(17, 6, 4, 1, "1")]
    [TestCase(18, 6, 4, 1, "1")]
    [TestCase(19, 6, 4, 1, "1")]
    [TestCase(20, 6, 4, 1, "1")]
    public void Table(int level, int proficiency, int cantrips, double beastShapes, string beastShapesInWords)
    {
        var druid = Druid(level);
        var sheet = druid.Sheet;

        sheet["Level"].Should().Be(level);
        sheet["Proficiency"].Should().Be(proficiency);
        sheet["DruidCantrips"].Should().Be(cantrips);
        sheet.ValueOrZero("WildShapeMaxCR").Should().Be(beastShapes);

        if (beastShapesInWords == "")
            druid.FeatureNames().Should().NotContain("Beast Shapes");
        else
            druid.DescriptionOf("Beast Shapes").Should().Contain($"challenge rating {beastShapesInWords} or lower");
    }

    [Test]
    public void HitPoints()
    {
        var firstLevel = Druid(1);
        firstLevel.Set("Constitution", 14);

        firstLevel.Sheet["HP"].Should().Be(10, "8 + 2 Constitution");

        var fifthLevel = Druid(5);
        fifthLevel.Set("Constitution", 14);

        fifthLevel.Sheet["HP"].Should().Be(38, "8 + 4 levels * 5 + 5 levels * 2 Constitution");
    }

    [Test]
    public void SavingThrowsAndSkills()
    {
        var rules = TestRulebook.Dnd5e();
        var druid = Druid(1);
        druid.Set("Wisdom", 16);
        druid.Set("Intelligence", 12);
        druid.Set("Charisma", 14);
        var skills = druid.ChoiceNamed("Skills");
        rules.Options(skills).Should().HaveCount(8, "the Druid picks from eight of the eighteen skills");

        druid.Choose(skills, rules.Layer("Nature Proficiency"), rules.Layer("Survival Proficiency"));

        druid.Sheet["WisdomSave"].Should().Be(5, "proficient: 3 + 2");
        druid.Sheet["IntelligenceSave"].Should().Be(3, "proficient: 1 + 2");
        druid.Sheet["CharismaSave"].Should().Be(2, "not proficient");
        druid.Sheet["Survival"].Should().Be(5, "3 Wisdom + 2 proficiency");
    }

    [Test]
    public void Spellcasting()
    {
        var druid = Druid(5);
        druid.Set("Wisdom", 16);

        druid.Sheet["DruidSpellSaveDC"].Should().Be(14, "8 + 3 proficiency + 3 Wisdom");
        druid.Sheet["DruidSpellAttack"].Should().Be(6, "3 proficiency + 3 Wisdom");
        druid.Sheet["DruidSpellsPrepared"].Should().Be(8, "3 Wisdom + 5 levels");
        druid.Sheet["CasterLevel"].Should().Be(5, "every level of a druid casts");
        druid.Sheet.SpellSlots().Should().Equal(4, 3, 2);
        druid.DescriptionOf("Spellcasting").Should().Contain("prepare 8 spells from the druid list");
        Druid(1).DescriptionOf("Spellcasting").Should().Contain("prepare 1 spell from the druid list", "at least 1");
    }

    // The spells of the rulebook say in their school that they are rituals, as the Spellcasting text reads it.
    [Test]
    public void SpellcastingSaysRitualsAndTheFocus()
    {
        var spellcasting = Druid(1).DescriptionOf("Spellcasting");

        spellcasting.Should().Contain("A prepared spell marked ritual can also be cast as a ritual.");
        spellcasting.Should().Contain("A druidic focus can be your spellcasting focus.");
        TestRulebook.Dnd5e().Layer("Speak with Animals").About["School"].Should().Be("Divination (ritual)");
    }

    [Test]
    public void WildShapeSaysHowLongAndHowOften()
    {
        Druid(1).Sheet.Defines("WildShapeUses").Should().BeFalse("Wild Shape comes at level 2");

        var second = Druid(2);
        second.Sheet["WildShapeUses"].Should().Be(2);
        second.Sheet["WildShapeHours"].Should().Be(1, "half the druid level, rounded down");
        second.DescriptionOf("Wild Shape").Should().Contain("rounded down (1).").And.Contain("do it 2 times between");

        var ninth = Druid(9);
        ninth.Sheet["WildShapeHours"].Should().Be(4);
        ninth.DescriptionOf("Wild Shape").Should().Contain("rounded down (4).");

        Druid(20).DescriptionOf("Wild Shape")
            .Should().Contain("do it any number of times between", "Archdruid lifts the limit");
    }

    [Test]
    public void AbilityScoreImprovements()
    {
        Druid(20).Choices.Count(choice => choice.Name == "Ability Score Improvement")
            .Should().Be(5, "levels 4, 8, 12, 16 and 19");
    }

    [Test]
    public void SecondClassAsksForWisdom()
    {
        var rules = TestRulebook.Dnd5e();
        var druid = Druid(1);
        druid.Set("Wisdom", 12);
        druid.Set("Strength", 13);
        druid.FailedChecks().Should().BeEmpty("a class alone asks for no ability score");

        druid.Add(rules.Layer("Fighter 1"));
        druid.FailedChecks().Should().Equal("Druid 1: Druid with another class needs Wisdom 13");
    }

    // A druid taken later gives the armor of the multiclassing table, and none of the weapons of the first class.
    [Test]
    public void SecondClassGivesItsArmor()
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base")).WithFirstClass(rules, "Cleric")
            .WithLevels(rules, "Cleric", 1).WithLevels(rules, "Druid", 1);

        character.Sheet.Features.Where(feature => feature.Name == "Proficiencies")
            .Select(feature => $"{feature.Source}: {feature.Description}")
            .Should().Equal(
                "Cleric 1: Light and medium armor, and shields.",
                "Druid 1: Light and medium armor, and shields, none of them made of metal.");
        character.FeatureNames().Should().Contain("Simple Weapons").And.NotContain("Weapons and Herbalism Kit");
        character.Sheet.ValueOrZero("ScimitarProficiency").Should().Be(0, "only a druid as first class has the scimitar");
    }

    [Test]
    public void CircleOfTheLandFeaturesComeWithTheDruidLevels()
    {
        Druid(2).FeatureNames().Should().NotContain("Natural Recovery", "no circle is picked");

        LandDruid(2).FeatureNames().Should().Contain(["Bonus Cantrip", "Natural Recovery", "Circle Spells"]).And.NotContain("Land's Stride");
        LandDruid(6).FeatureNames().Should().Contain("Land's Stride").And.NotContain("Nature's Ward");
        LandDruid(10).FeatureNames().Should().Contain("Nature's Ward").And.NotContain("Nature's Sanctuary");
        LandDruid(14).FeatureNames().Should().Contain("Nature's Sanctuary");
        LandDruid(14).DescriptionOf("Nature's Sanctuary").Should().StartWith(
            "When a beast or a plant creature attacks you, it first makes a Wisdom saving throw", "every one that attacks, not only the first");
    }

    // Land's Stride is the layer that Ranger 8 brings too: a druid of the land who is a ranger has it once.
    [Test]
    public void LandsStrideIsTheLayerTheRangerBringsToo()
    {
        var rules = TestRulebook.Dnd5e();
        TestCharacters.Dnd5e("Ranger", 7).FeatureNames().Should().NotContain("Land's Stride");
        TestCharacters.Dnd5e("Ranger", 8).FeatureNames().Should().Contain("Land's Stride");

        LandDruid(6).WithLevels(rules, "Ranger", 8).FeatureNames().Should().ContainSingle(name => name == "Land's Stride");
    }

    // Nature's Ward makes a druid of the land of level 10 immune to poison: one who is poisoned all the same fails a check.
    // Its ward against the charm and fear of elementals and fey holds against them only, so it stays in words.
    [Test]
    public void NaturesWardMakesThePoisonedFailACheck()
    {
        var rules = TestRulebook.Dnd5e();
        LandDruid(9).With(rules, "Poisoned").FailedChecks().Should().BeEmpty("the ward comes at level 10");
        Druid(10).With(rules, "Poisoned").FailedChecks().Should().BeEmpty("the ward belongs to the circle");

        LandDruid(10).With(rules, "Poisoned").FailedChecks().Should().Equal("Poisoned: Immune to being poisoned");
        LandDruid(10).With(rules, "Charmed").FailedChecks().Should().BeEmpty();
        LandDruid(10).With(rules, "Frightened").FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void CircleOfTheLandAddsACantrip()
    {
        LandDruid(2).Sheet["DruidCantrips"].Should().Be(3, "2 of the Druid and 1 of the circle");
        LandDruid(10).Sheet["DruidCantrips"].Should().Be(5, "4 of the Druid and 1 of the circle");
    }

    [Test]
    public void NaturalRecoverySaysHowMuchItRecovers()
    {
        var second = LandDruid(2);
        second.Sheet["NaturalRecoveryLevels"].Should().Be(1);
        second.DescriptionOf("Natural Recovery").Should().Contain("up to 1,")
            .And.EndWith("Then you cannot do it again until you finish a long rest.");

        var fifth = LandDruid(5);
        fifth.Sheet["NaturalRecoveryLevels"].Should().Be(3, "half the level, rounded up");
        fifth.DescriptionOf("Natural Recovery").Should().Contain("up to 3,");

        Druid(5).Sheet.Defines("NaturalRecoveryLevels").Should().BeFalse("it belongs to the circle");
    }

    // Circle Spells, where the druid chooses its land, has no level of its own in the rules: it comes with the circle, at Druid 2.
    [Test]
    public void LandIsChosenWithTheCircle()
    {
        var rules = TestRulebook.Dnd5e();
        Druid(2).Choices.Should().NotContain(choice => choice.Name == "Land", "no circle is picked");

        var druid = LandDruid(2);
        var land = druid.ChoiceNamed("Land");
        druid.PicksAsked(land).Should().Be(1);
        druid.OpenChoices.Should().Contain(choice => choice.Name == "Land");
        rules.Options(land).Select(option => option.Name).Should().Equal(Lands);

        druid.Choose(land, rules.Layer("Forest Land"));
        druid.OpenChoices.Should().NotContain(choice => choice.Name == "Land");
        druid.FeatureNames().Should().Contain("Forest Land").And.NotContain(["Barkskin", "Spider Climb"], "the spells wait for Druid 3");
    }

    [TestCaseSource(nameof(CircleSpells))]
    public void LandBringsItsCircleSpells(string land, int druidLevel, int spellLevel, string[] spells)
    {
        var rules = TestRulebook.Dnd5e();
        spells.Select(spell => rules.Layer(spell).About["Level"]).Should().AllBe($"{spellLevel}");

        LandDruid(druidLevel - 1, land).FeatureNames().Should().NotContain(spells);

        var druid = LandDruid(druidLevel, land);
        var withoutCircle = Druid(druidLevel);
        druid.Sheet.SpellSlots().Should().HaveCount(spellLevel, "they come with the first slot of their level");
        druid.FeatureNames().Where(spells.Contains).Should().Equal(spells, "each comes once, and nobody picked it");
        druid.PicksAsked(druid.ChoiceNamed("Spells"))
            .Should().Be(withoutCircle.PicksAsked(withoutCircle.ChoiceNamed("Spells")), "they are not counted");
    }

    // After Druid 9 a land gives no more: a druid of level 20 has its eight circle spells, and none of another land.
    [TestCaseSource(nameof(Lands))]
    public void LandBringsNothingAfterDruid9(string land)
    {
        var allCircleSpells = CircleSpells.SelectMany(row => (string[])row[3]).ToHashSet();
        var ofTheLand = CircleSpells.Where(row => (string)row[0] == land).SelectMany(row => (string[])row[3]);

        LandDruid(20, land).FeatureNames().Where(allCircleSpells.Contains).Should().Equal(ofTheLand);
    }

    [Test]
    public void CircleSpellIsNotPickedAgain()
    {
        var rules = TestRulebook.Dnd5e();
        var druid = LandDruid(3, "Arctic Land");
        druid.Set("Wisdom", 10);
        var spells = druid.ChoiceNamed("Spells");

        druid.Invoking(d => d.Choose(spells, rules.Layer("Hold Person"), rules.Layer("Barkskin"), rules.Layer("Entangle")))
            .Should().Throw<ArgumentException>().WithMessage("'Hold Person' already comes with Arctic Land with Druid 3.");

        druid.Choose(spells, rules.Layer("Moonbeam"), rules.Layer("Barkskin"), rules.Layer("Entangle"));
        druid.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
    }

    [Test]
    public void LandIsKeptInACharacterFile()
    {
        var rules = TestRulebook.Dnd5e();
        var copy = CharacterFile.Read(CharacterFile.Write(LandDruid(5, "Swamp Land")), rules);

        copy.Picks(copy.ChoiceNamed("Land")).Select(land => land.Name).Should().Equal("Swamp Land");
        copy.FeatureNames().Should().Contain(["Acid Arrow", "Darkness", "Water Walk", "Stinking Cloud"]);
    }

    private static Character LandDruid(int level)
    {
        var druid = Druid(level);
        druid.Choose(druid.ChoiceNamed("Druid Circle"), TestRulebook.Dnd5e().Layer("Circle of the Land"));
        return druid;
    }

    private static Character LandDruid(int level, string land)
    {
        var druid = LandDruid(level);
        druid.Choose(druid.ChoiceNamed("Land"), TestRulebook.Dnd5e().Layer(land));
        return druid;
    }

    private static Character Druid(int level) => TestCharacters.Dnd5e("Druid", level);
}
