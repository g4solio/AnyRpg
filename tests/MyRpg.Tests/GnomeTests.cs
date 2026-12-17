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
        gnome.FeatureNames().Should().Contain(["Artificer's Lore", "Tinker"]);
        gnome.Sheet["TinkersToolsProficiency"].Should().Be(1, "the Rock Gnome brings Tinker's Tools Proficiency");
        gnome.Sheet.Explain("Constitution").Last().Source.Should().Be("Gnome: Rock Gnome");
    }

    // Artificer's Lore adds double the proficiency bonus, in place of the plain one: Intelligence 14 + 2 (+3) and twice 2.
    // The stone of good luck adds 1 to every ability check, this one too.
    [Test]
    public void ArtificersLore()
    {
        var rules = TestRulebook.Dnd5e();
        var gnome = new Character(rules.Layer("Base")).WithFirstClass(rules, "Wizard").WithLevels(rules, "Wizard", 1);
        gnome.Set("Intelligence", 14);
        gnome.Add(rules.Layer("Gnome"));
        gnome.Choose(gnome.ChoiceNamed("Subrace"), rules.Layer("Rock Gnome"));

        gnome.DescriptionOf("Artificer's Lore").Should().StartWith("+7 on Intelligence (History) checks about magic items");

        gnome.With(rules, "Stone of Good Luck");

        gnome.DescriptionOf("Artificer's Lore").Should().StartWith("+8 on Intelligence (History) checks");
    }

    // Jack of All Trades adds only to a check without the proficiency bonus, and Artificer's Lore adds it twice:
    // a bard of level 2 gets the same +7.
    [Test]
    public void ArtificersLoreTakesNoJackOfAllTrades()
    {
        var rules = TestRulebook.Dnd5e();
        var gnome = new Character(rules.Layer("Base")).WithFirstClass(rules, "Bard").WithLevels(rules, "Bard", 2);
        gnome.Set("Intelligence", 14);
        gnome.Add(rules.Layer("Gnome"));
        gnome.Choose(gnome.ChoiceNamed("Subrace"), rules.Layer("Rock Gnome"));

        gnome.Sheet["JackOfAllTrades"].Should().Be(1);
        gnome.DescriptionOf("Artificer's Lore").Should().StartWith("+7 on Intelligence (History) checks");
    }
}
