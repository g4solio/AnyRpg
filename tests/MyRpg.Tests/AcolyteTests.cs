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
        acolyte.FeatureNames().Should().Contain(["Shelter of the Faithful", "Languages"]);
        acolyte.OpenChoices.Select(choice => choice.Name).Should().Equal(["First Class"], "the skills are not asked for");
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
        wizard.OpenChoices.Select(choice => choice.Name).Should().Equal(["Cantrips", "Spells"], "the skills are answered");
    }

    [Test]
    public void SkillPickedBeforeTheBackgroundCameIsAskedAgain()
    {
        var wizard = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Wizard").WithLevels(_rules, "Wizard", 1);
        wizard.Choose(wizard.ChoiceNamed("Skills"), _rules.Layer("Arcana Proficiency"), _rules.Layer("Insight Proficiency"));

        wizard.Add(_rules.Layer("Acolyte"));

        wizard.OpenChoices.Select(choice => $"{choice.Name} of {choice.Source}").Should().Equal(
            ["Skills of Wizard as first class", "Cantrips of Wizard 1", "Spells of Wizard 1"],
            "the acolyte has Insight already, and the wizard can take another skill; no cantrip or spell is picked yet");
        wizard.Sheet["InsightProficiency"].Should().Be(1, "proficient once in the meantime");
    }
}
