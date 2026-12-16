namespace MyRpg.Tests;

/// <summary>
/// The languages, in languages.yml: standard or exotic, and the script each is written in.
/// Also the table rule that lets a background teach an exotic one.
/// </summary>
public class LanguageTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // The Standard Languages and Exotic Languages tables of the SRD. Deep Speech has no script.
    [TestCase("Common", "Standard", "Common")]
    [TestCase("Dwarvish", "Standard", "Dwarvish")]
    [TestCase("Elvish", "Standard", "Elvish")]
    [TestCase("Giant", "Standard", "Dwarvish")]
    [TestCase("Gnomish", "Standard", "Dwarvish")]
    [TestCase("Goblin", "Standard", "Dwarvish")]
    [TestCase("Halfling", "Standard", "Common")]
    [TestCase("Orc", "Standard", "Dwarvish")]
    [TestCase("Abyssal", "Exotic", "Infernal")]
    [TestCase("Celestial", "Exotic", "Celestial")]
    [TestCase("Draconic", "Exotic", "Draconic")]
    [TestCase("Deep Speech", "Exotic", null)]
    [TestCase("Infernal", "Exotic", "Infernal")]
    [TestCase("Primordial", "Exotic", "Dwarvish")]
    [TestCase("Sylvan", "Exotic", "Elvish")]
    [TestCase("Undercommon", "Exotic", "Elvish")]
    public void EachLanguageIsStandardOrExoticAndHasItsScript(string language, string kind, string? script)
    {
        var layer = $"{language} Language";
        var character = new Character(_rules.Layer("Base")).With(_rules, layer);

        _rules.Layer(layer).Groups.Should().Equal("Language", $"{kind} Language");
        character.FeatureNames().Should().Contain(language);
        if (script == null)
            character.Sheet.About.Should().NotContainKey(layer);
        else
            character.Sheet.About[layer]["Script"].Should().Be(script);
    }

    // A background teaches standard languages. An exotic one needs the GM's permission: the table rule gives it.
    [TestCase("Acolyte", "Languages")]
    [TestCase("Custom Background", "Tools or Languages")]
    public void ExoticLanguageOfABackgroundNeedsTheTableRule(string background, string choiceName)
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, background);
        var choice = character.ChoiceNamed(choiceName);
        var offered = _rules.Options(choice).Select(option => option.Name).ToList();
        offered.Should().Contain(["Common Language", "Orc Language"]).And.NotContain(["Celestial Language", "Deep Speech Language"]);

        character.Invoking(c => c.Choose(choice, _rules.Layer("Celestial Language"), _rules.Layer("Elvish Language")))
            .Should().Throw<ArgumentException>().WithMessage($"{background} does not offer 'Celestial Language' for {choiceName}.");

        character.Add(_rules.Layer("Exotic Languages Allowed"));
        choice = character.ChoiceNamed(choiceName);
        _rules.Options(choice).Should().HaveCount(offered.Count + 8, "the eight exotic languages too");

        character.Choose(choice, _rules.Layer("Celestial Language"), _rules.Layer("Elvish Language"));
        character.FeatureNames().Should().Contain(["Celestial", "Elvish"]);
        character.OpenChoices.Should().NotContain(open => open.Name == choiceName);
    }
}
