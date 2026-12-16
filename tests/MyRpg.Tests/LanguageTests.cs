namespace MyRpg.Tests;

/// <summary>The languages, in languages.yml: standard or exotic, and the script each is written in.</summary>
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
}
