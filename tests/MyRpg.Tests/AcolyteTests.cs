namespace MyRpg.Tests;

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

    [Test]
    public void TwoLanguagesOfAnyKind()
    {
        var acolyte = new Character(_rules.Layer("Base")).With(_rules, "Acolyte");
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
}
