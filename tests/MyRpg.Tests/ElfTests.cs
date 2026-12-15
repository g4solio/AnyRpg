namespace MyRpg.Tests;

public class ElfTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var elf = new Character(rules.Layer("Base")).WithLevels(rules, "Wizard", 1);
        elf.Set("Dexterity", 14);
        elf.Set("Wisdom", 12);

        elf.Add(rules.Layer("Elf"));

        elf.Sheet["Dexterity"].Should().Be(16, "14 + 2");
        elf.Sheet["Speed"].Should().Be(30);
        elf.Sheet["Darkvision"].Should().Be(60);
        elf.Sheet["Perception"].Should().Be(3, "Keen Senses: 1 Wisdom + 2 proficiency");
        elf.Sheet.Explain("PerceptionProficiency").Last().Source.Should().Be("Elf: Perception Proficiency");
        elf.FeatureNames().Should().Contain(["Keen Senses", "Fey Ancestry", "Trance"]);
    }

    [Test]
    public void HighElf()
    {
        var rules = TestRulebook.Dnd5e();
        var elf = new Character(rules.Layer("Base"));
        elf.Set("Intelligence", 15);
        elf.Add(rules.Layer("Elf"));
        var subrace = elf.ChoiceNamed("Subrace");
        rules.Options(subrace).Select(option => option.Name).Should().Equal("High Elf");

        elf.Choose(subrace, rules.Layer("High Elf"));

        elf.Sheet["Intelligence"].Should().Be(16, "15 + 1");
        elf.FeatureNames().Should().Contain(["Elf Weapon Training", "Cantrip", "Extra Language"]);
        elf.Sheet.Explain("Intelligence").Last().Source.Should().Be("Elf: High Elf");
    }

    [Test]
    public void SkillOfKeenSensesIsNotPickedAgainForAClass()
    {
        var rules = TestRulebook.Dnd5e();
        var elf = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 1);
        elf.Add(rules.Layer("Elf"));
        var skills = elf.ChoiceNamed("Skills");

        elf.Invoking(e => e.Choose(skills, rules.Layer("Perception Proficiency"), rules.Layer("Athletics Proficiency")))
            .Should().Throw<ArgumentException>().WithMessage("'Perception Proficiency' already comes with Elf.");

        elf.Choose(skills, rules.Layer("Survival Proficiency"), rules.Layer("Athletics Proficiency"));
        elf.Sheet["PerceptionProficiency"].Should().Be(1);
    }
}
