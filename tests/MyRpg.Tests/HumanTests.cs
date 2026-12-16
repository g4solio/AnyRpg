namespace MyRpg.Tests;

public class HumanTests
{
    private static readonly string[] Abilities = ["Strength", "Dexterity", "Constitution", "Intelligence", "Wisdom", "Charisma"];

    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var human = new Character(rules.Layer("Base"));
        foreach (var ability in Abilities)
            human.Set(ability, 10);

        human.Add(rules.Layer("Human"));

        Abilities.Select(ability => human.Sheet[ability]).Should().AllBeEquivalentTo(11, "10 + 1 to every ability");
        human.Sheet["Speed"].Should().Be(30);
        human.Sheet["Darkvision"].Should().Be(0);
        human.OpenChoices.Select(choice => choice.Name)
            .Should().Equal(["First Class", "Extra Language"], "a human has no subrace to pick, only a language");
    }

    [Test]
    public void OnePointCanReachTheNextModifier()
    {
        var rules = TestRulebook.Dnd5e();
        var human = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 1);
        human.Set("Constitution", 13);

        human.Sheet["HP"].Should().Be(11, "10 + 1 Constitution");

        human.Add(rules.Layer("Human"));

        human.Sheet["ConstitutionMod"].Should().Be(2, "14 => +2");
        human.Sheet["HP"].Should().Be(12, "10 + 2 Constitution");
    }
}
