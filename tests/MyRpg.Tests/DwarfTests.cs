namespace MyRpg.Tests;

public class DwarfTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var dwarf = new Character(rules.Layer("Base"));
        dwarf.Set("Constitution", 14);

        dwarf.Add(rules.Layer("Dwarf"));

        dwarf.Sheet["Constitution"].Should().Be(16, "14 + 2");
        dwarf.Sheet["Speed"].Should().Be(25);
        dwarf.Sheet["Darkvision"].Should().Be(60);
        dwarf.FeatureNames().Should().Contain("Dwarven Resilience");
    }

    [Test]
    public void HillDwarf()
    {
        var rules = TestRulebook.Dnd5e();
        var dwarf = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 3);
        dwarf.Set("Constitution", 14);
        dwarf.Set("Wisdom", 12);
        dwarf.Add(rules.Layer("Dwarf"));
        var subrace = dwarf.ChoiceNamed("Subrace");
        rules.Options(subrace).Select(option => option.Name).Should().Equal("Hill Dwarf");

        dwarf.Sheet["HP"].Should().Be(31, "10 + 2 levels * 6 + 3 levels * 3 Constitution");

        dwarf.Choose(subrace, rules.Layer("Hill Dwarf"));

        dwarf.Sheet["Wisdom"].Should().Be(13, "12 + 1");
        dwarf.Sheet["HP"].Should().Be(34, "Dwarven Toughness: 1 more for each of the 3 levels");
        dwarf.Sheet.Explain("Wisdom").Last().Source.Should().Be("Dwarf: Hill Dwarf");
    }

    [Test]
    public void ToolProficiencyIsOneOfThree()
    {
        var rules = TestRulebook.Dnd5e();
        var dwarf = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 1);
        dwarf.Add(rules.Layer("Dwarf"));
        var tool = dwarf.ChoiceNamed("Tool Proficiency");
        rules.Options(tool).Select(option => option.Name)
            .Should().Equal("Brewer's Supplies Proficiency", "Mason's Tools Proficiency", "Smith's Tools Proficiency");

        dwarf.Choose(tool, rules.Layer("Smith's Tools Proficiency"));

        dwarf.Sheet["SmithsToolsProficiency"].Should().Be(1);
        dwarf.Add(rules.Layer("Smith's Tools"));
        dwarf.DescriptionOf("Smith's Tools").Should().Be("You add 2 to ability checks to work at your craft with them.", "the proficiency bonus");
        dwarf.OpenChoices.Should().NotContain(choice => choice.Name == "Tool Proficiency");
    }

    // Stonecunning counts as proficient in History and adds double the bonus: Intelligence 12 (+1) and twice 2.
    // The stone of good luck adds 1 to every ability check, this one too.
    [Test]
    public void Stonecunning()
    {
        var rules = TestRulebook.Dnd5e();
        var dwarf = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 1);
        dwarf.Set("Intelligence", 12);
        dwarf.Add(rules.Layer("Dwarf"));

        dwarf.DescriptionOf("Stonecunning").Should().StartWith("+5 on Intelligence (History) checks about the origin of stonework");

        dwarf.With(rules, "Stone of Good Luck");

        dwarf.DescriptionOf("Stonecunning").Should().StartWith("+6 on Intelligence (History) checks");
    }

    // Jack of All Trades adds only to a check without the proficiency bonus, and Stonecunning adds it twice:
    // a bard of level 2 gets the same +5.
    [Test]
    public void StonecunningTakesNoJackOfAllTrades()
    {
        var rules = TestRulebook.Dnd5e();
        var dwarf = new Character(rules.Layer("Base")).WithFirstClass(rules, "Bard").WithLevels(rules, "Bard", 2);
        dwarf.Set("Intelligence", 12);
        dwarf.Add(rules.Layer("Dwarf"));

        dwarf.Sheet["JackOfAllTrades"].Should().Be(1);
        dwarf.DescriptionOf("Stonecunning").Should().StartWith("+5 on Intelligence (History) checks");
    }

    [Test]
    public void SpeedOfTheRaceAndOfTheClassAddUp()
    {
        var rules = TestRulebook.Dnd5e();
        var dwarf = new Character(rules.Layer("Base")).WithLevels(rules, "Monk", 2);

        dwarf.Add(rules.Layer("Dwarf"));

        dwarf.Sheet["Speed"].Should().Be(35, "25 Dwarf + 10 Unarmored Movement");
    }
}
