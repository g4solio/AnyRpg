namespace MyRpg.Tests;

public class TieflingTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var tiefling = new Character(rules.Layer("Base"));
        tiefling.Set("Intelligence", 12);
        tiefling.Set("Charisma", 15);

        tiefling.Add(rules.Layer("Tiefling"));

        tiefling.Sheet["Intelligence"].Should().Be(13, "12 + 1");
        tiefling.Sheet["Charisma"].Should().Be(17, "15 + 2");
        tiefling.Sheet["Speed"].Should().Be(30);
        tiefling.Sheet["Darkvision"].Should().Be(60);
        tiefling.FeatureNames().Should().Contain("Hellish Resistance");
        tiefling.DescriptionOf("Infernal Legacy").Should().StartWith("You know the thaumaturgy cantrip.");
        tiefling.OpenChoices.Select(choice => choice.Name).Should().Equal(["First Class"], "a tiefling has no subrace to pick");
    }
}
