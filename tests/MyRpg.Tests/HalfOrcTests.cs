namespace MyRpg.Tests;

public class HalfOrcTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var halfOrc = new Character(rules.Layer("Base")).WithLevels(rules, "Barbarian", 1);
        halfOrc.Set("Strength", 15);
        halfOrc.Set("Constitution", 13);
        halfOrc.Set("Charisma", 10);

        halfOrc.Add(rules.Layer("Half-Orc"));

        halfOrc.Sheet["Strength"].Should().Be(17, "15 + 2");
        halfOrc.Sheet["Constitution"].Should().Be(14, "13 + 1");
        halfOrc.Sheet["Speed"].Should().Be(30);
        halfOrc.Sheet["Darkvision"].Should().Be(60);
        halfOrc.Sheet["Intimidation"].Should().Be(2, "Menacing: 0 Charisma + 2 proficiency");
        halfOrc.Sheet.Explain("IntimidationProficiency").Last().Source.Should().Be("Half-Orc: Intimidation Proficiency");
        halfOrc.FeatureNames().Should().Contain(["Menacing", "Relentless Endurance", "Savage Attacks"]);
    }

    [Test]
    public void SkillOfMenacingIsNotPickedAgainForAClass()
    {
        var rules = TestRulebook.Dnd5e();
        var halfOrc = new Character(rules.Layer("Base")).WithFirstClass(rules, "Barbarian").WithLevels(rules, "Barbarian", 1);
        halfOrc.Add(rules.Layer("Half-Orc"));
        var skills = halfOrc.ChoiceNamed("Skills");

        halfOrc.Invoking(h => h.Choose(skills, rules.Layer("Intimidation Proficiency"), rules.Layer("Athletics Proficiency")))
            .Should().Throw<ArgumentException>().WithMessage("'Intimidation Proficiency' already comes with Half-Orc.");

        halfOrc.Choose(skills, rules.Layer("Survival Proficiency"), rules.Layer("Athletics Proficiency"));
        halfOrc.Sheet["IntimidationProficiency"].Should().Be(1);
    }
}
