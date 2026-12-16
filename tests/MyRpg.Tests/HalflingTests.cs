namespace MyRpg.Tests;

public class HalflingTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var halfling = new Character(rules.Layer("Base"));
        halfling.Set("Dexterity", 15);

        halfling.Add(rules.Layer("Halfling"));

        halfling.Sheet["Dexterity"].Should().Be(17, "15 + 2");
        halfling.Sheet["Speed"].Should().Be(25);
        halfling.Sheet["Darkvision"].Should().Be(0, "a halfling does not see in the dark");
        halfling.FeatureNames().Should().Contain(["Lucky", "Brave", "Halfling Nimbleness"]);
        halfling.Sheet.About["Halfling"]["Size"].Should().StartWith("Small");
    }

    [Test]
    public void Lightfoot()
    {
        var rules = TestRulebook.Dnd5e();
        var halfling = new Character(rules.Layer("Base"));
        halfling.Set("Charisma", 12);
        halfling.Add(rules.Layer("Halfling"));
        var subrace = halfling.ChoiceNamed("Subrace");
        rules.Options(subrace).Select(option => option.Name).Should().Equal("Lightfoot");

        halfling.Choose(subrace, rules.Layer("Lightfoot"));

        halfling.Sheet["Charisma"].Should().Be(13, "12 + 1");
        halfling.FeatureNames().Should().Contain("Naturally Stealthy");
        halfling.Sheet.Explain("Charisma").Last().Source.Should().Be("Halfling: Lightfoot");
    }
}
