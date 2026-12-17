namespace MyRpg.Tests;

/// <summary>The backgrounds, in backgrounds/: the Acolyte, and one the player makes up from the SRD's Customizing a Background.</summary>
public class AcolyteTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    [Test]
    public void SkillsComeWithTheBackground()
    {
        var acolyte = new Character(_rules.Layer("Base"));
        acolyte.Set("Wisdom", 14);

        acolyte.Add(_rules.Layer("Acolyte"));

        acolyte.Sheet["Insight"].Should().Be(3, "2 Wisdom + 1 proficiency, at level 0");
        acolyte.Sheet["ReligionProficiency"].Should().Be(1);
        acolyte.Sheet.Explain("InsightProficiency").Last().Source.Should().Be("Acolyte: Insight Proficiency");
        acolyte.FeatureNames().Should().Contain("Shelter of the Faithful");
        acolyte.OpenChoices.Select(choice => choice.Name).Should().Equal(["First Class", "Languages"], "the skills are not asked for");
    }

    // Celestial is exotic: the GM allows it, with the table rule.
    [Test]
    public void TwoLanguagesOfAnyKind()
    {
        var acolyte = new Character(_rules.Layer("Base")).With(_rules, "Acolyte").With(_rules, "Exotic Languages Allowed");
        var languages = acolyte.ChoiceNamed("Languages");
        acolyte.PicksAsked(languages).Should().Be(2);

        acolyte.Choose(languages, _rules.Layer("Celestial Language"), _rules.Layer("Elvish Language"));

        acolyte.FeatureNames().Should().Contain(["Celestial", "Elvish"]);
        acolyte.OpenChoices.Select(choice => choice.Name).Should().Equal("First Class");
    }

    // What the acolyte starts with, and the ideals the rules suggest: facts no rule reads.
    [Test]
    public void EquipmentAndIdealsAreFactsOfTheBackground()
    {
        var about = new Character(_rules.Layer("Base")).With(_rules, "Acolyte").Sheet.About["Acolyte"];

        about.Keys.Should().Equal("Equipment", "Suggested ideals");
        about["Equipment"].Should().StartWith("A holy symbol").And.EndWith("a pouch with 15 gp");
    }

    [Test]
    public void SkillOfTheBackgroundIsNotPickedAgainForTheClass()
    {
        var wizard = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Wizard").WithLevels(_rules, "Wizard", 1);
        wizard.Add(_rules.Layer("Acolyte"));
        var skills = wizard.ChoiceNamed("Skills");

        wizard.Invoking(w => w.Choose(skills, _rules.Layer("Arcana Proficiency"), _rules.Layer("Insight Proficiency")))
            .Should().Throw<ArgumentException>().WithMessage("'Insight Proficiency' already comes with Acolyte.");

        wizard.Choose(skills, _rules.Layer("Arcana Proficiency"), _rules.Layer("History Proficiency"));
        wizard.OpenChoices.Select(choice => choice.Name).Should().Equal(["Cantrips", "Spells", "Languages"], "the skills are answered");
    }

    [Test]
    public void SkillPickedBeforeTheBackgroundCameIsAskedAgain()
    {
        var wizard = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Wizard").WithLevels(_rules, "Wizard", 1);
        wizard.Choose(wizard.ChoiceNamed("Skills"), _rules.Layer("Arcana Proficiency"), _rules.Layer("Insight Proficiency"));

        wizard.Add(_rules.Layer("Acolyte"));

        wizard.OpenChoices.Select(choice => $"{choice.Name} of {choice.Source}").Should().Equal(
            ["Skills of Wizard as first class", "Cantrips of Wizard 1", "Spells of Wizard 1", "Languages of Acolyte"],
            "the acolyte has Insight already, and the wizard can take another skill; no cantrip, spell or language is picked yet");
        wizard.Sheet["InsightProficiency"].Should().Be(1, "proficient once in the meantime");
    }

    // The feature is a layer of its own, so that a custom background can take it too.
    [Test]
    public void ShelterOfTheFaithfulComesWithTheAcolyte()
    {
        var acolyte = new Character(_rules.Layer("Base")).With(_rules, "Acolyte");

        _rules.Layer("Acolyte").Brings.Select(brought => brought.Name).Should().Contain("Shelter of the Faithful");
        _rules.Layer("Acolyte").Features.Should().BeEmpty("its feature comes with the layer it brings");
        _rules.Layer("Shelter of the Faithful").Groups.Should().Equal("Background Feature");
        acolyte.Sheet.Features.Single(feature => feature.Name == "Shelter of the Faithful").Source
            .Should().Be("Shelter of the Faithful");
    }

    // Customizing a Background: any two skills, two tools or languages in all, and the feature of a background.
    [Test]
    public void CustomBackgroundAsksForSkillsToolsOrLanguagesAndAFeature()
    {
        var custom = new Character(_rules.Layer("Base")).With(_rules, "Custom Background");

        custom.OpenChoices.Select(choice => choice.Name).Should().Equal("First Class", "Skills", "Tools or Languages", "Feature");
        custom.PicksAsked(custom.ChoiceNamed("Skills")).Should().Be(2);
        custom.PicksAsked(custom.ChoiceNamed("Tools or Languages")).Should().Be(2);
        custom.PicksAsked(custom.ChoiceNamed("Feature")).Should().Be(1);
        _rules.Options(custom.ChoiceNamed("Skills")).Should().HaveCount(18, "any skill");
        _rules.Options(custom.ChoiceNamed("Tools or Languages")).Select(option => option.Name)
            .Should().Contain(["Thieves' Tools Proficiency", "Lute Proficiency", "Water Vehicles Proficiency", "Dwarvish Language"]);
        _rules.Options(custom.ChoiceNamed("Feature")).Select(option => option.Name).Should().Equal("Shelter of the Faithful");
    }

    [Test]
    public void CustomBackgroundGivesWhatThePlayerPicks()
    {
        var custom = new Character(_rules.Layer("Base")).With(_rules, "Custom Background");

        custom.Choose(custom.ChoiceNamed("Skills"), _rules.Layer("Stealth Proficiency"), _rules.Layer("Survival Proficiency"));
        custom.Choose(custom.ChoiceNamed("Tools or Languages"), _rules.Layer("Thieves' Tools Proficiency"), _rules.Layer("Goblin Language"));
        custom.Choose(custom.ChoiceNamed("Feature"), _rules.Layer("Shelter of the Faithful"));

        custom.Sheet["StealthProficiency"].Should().Be(1);
        custom.Sheet["SurvivalProficiency"].Should().Be(1);
        custom.Sheet["ThievesToolsProficiency"].Should().Be(1);
        custom.FeatureNames().Should().Contain(["Goblin", "Shelter of the Faithful"]);
        custom.OpenChoices.Select(choice => choice.Name).Should().Equal("First Class");
    }

    [Test]
    public void CustomBackgroundIsTheOneBackground()
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, "Custom Background");
        character.Sheet["Backgrounds"].Should().Be(1);

        character.Add(_rules.Layer("Acolyte"));

        character.FailedChecks().Should().Equal("Base: No more than one background");
    }
}
