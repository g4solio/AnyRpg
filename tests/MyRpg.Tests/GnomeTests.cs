namespace MyRpg.Tests;

public class GnomeTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var gnome = new Character(rules.Layer("Base"));
        gnome.Set("Intelligence", 14);

        gnome.Add(rules.Layer("Gnome"));

        gnome.Sheet["Intelligence"].Should().Be(16, "14 + 2");
        gnome.Sheet["Speed"].Should().Be(25);
        gnome.Sheet["Darkvision"].Should().Be(60);
        gnome.FeatureNames().Should().Contain("Gnome Cunning");
        gnome.Sheet.About["Gnome"]["Size"].Should().StartWith("Small");
    }

    [Test]
    public void RockGnome()
    {
        var rules = TestRulebook.Dnd5e();
        var gnome = new Character(rules.Layer("Base"));
        gnome.Set("Constitution", 12);
        gnome.Add(rules.Layer("Gnome"));
        var subrace = gnome.ChoiceNamed("Subrace");
        rules.Options(subrace).Select(option => option.Name).Should().Equal("Rock Gnome");

        gnome.Choose(subrace, rules.Layer("Rock Gnome"));

        gnome.Sheet["Constitution"].Should().Be(13, "12 + 1");
        gnome.FeatureNames().Should().Contain(["Artificer's Lore", "Tinker", "Tinker's Tools"]);
        gnome.Sheet.Features.Single(feature => feature.Name == "Tinker's Tools").Source.Should().Be("Tinker's Tools Proficiency");
        gnome.Sheet.Explain("Constitution").Last().Source.Should().Be("Gnome: Rock Gnome");
    }
}
