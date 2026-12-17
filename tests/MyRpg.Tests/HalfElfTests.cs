namespace MyRpg.Tests;

public class HalfElfTests
{
    [Test]
    public void Traits()
    {
        var rules = TestRulebook.Dnd5e();
        var halfElf = new Character(rules.Layer("Base"));
        halfElf.Set("Charisma", 14);

        halfElf.Add(rules.Layer("Half-Elf"));

        halfElf.Sheet["Charisma"].Should().Be(16, "14 + 2");
        halfElf.Sheet["Speed"].Should().Be(30);
        halfElf.Sheet["Darkvision"].Should().Be(60);
        halfElf.FeatureNames().Should().Contain(["Fey Ancestry", "Skill Versatility"]);
        halfElf.OpenChoices.Select(choice => choice.Name)
            .Should().Equal("First Class", "Ability Score Increase", "Skill Versatility", "Extra Language");
    }

    // Any two of the five go up by one: the three pairs try each of them.
    [TestCase("Dexterity", "Constitution")]
    [TestCase("Strength", "Intelligence")]
    [TestCase("Wisdom", "Dexterity")]
    public void TwoOtherAbilitiesGoUpByOne(string first, string second)
    {
        var rules = TestRulebook.Dnd5e();
        var halfElf = new Character(rules.Layer("Base"));
        halfElf.Set(first, 14);
        halfElf.Set(second, 13);
        halfElf.Add(rules.Layer("Half-Elf"));
        var increase = halfElf.ChoiceNamed("Ability Score Increase");
        rules.Options(increase).Select(option => option.Name).Should().Equal(
            ["Half-Elf Strength +1", "Half-Elf Dexterity +1", "Half-Elf Constitution +1",
             "Half-Elf Intelligence +1", "Half-Elf Wisdom +1"],
            "any ability but Charisma");

        halfElf.Choose(increase, rules.Layer($"Half-Elf {first} +1"), rules.Layer($"Half-Elf {second} +1"));

        halfElf.Sheet[first].Should().Be(15, "14 + 1");
        halfElf.Sheet[second].Should().Be(14, "13 + 1");
        halfElf.Sheet.Explain(first).Last().Source.Should().Be($"Half-Elf: Half-Elf {first} +1");
    }

    [Test]
    public void TheTwoAbilitiesAreDifferent()
    {
        var rules = TestRulebook.Dnd5e();
        var halfElf = new Character(rules.Layer("Base"));
        halfElf.Add(rules.Layer("Half-Elf"));

        halfElf.Invoking(h => h.Choose(
                h.ChoiceNamed("Ability Score Increase"), rules.Layer("Half-Elf Dexterity +1"), rules.Layer("Half-Elf Dexterity +1")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Half-Elf Dexterity +1' can be picked only once for Ability Score Increase of Half-Elf.");
    }

    [Test]
    public void SkillVersatility()
    {
        var rules = TestRulebook.Dnd5e();
        var halfElf = new Character(rules.Layer("Base")).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 1);
        halfElf.Set("Charisma", 14);
        halfElf.Add(rules.Layer("Half-Elf"));
        var versatility = halfElf.ChoiceNamed("Skill Versatility");
        rules.Options(versatility).Should().HaveCount(18, "any skill");

        halfElf.Choose(versatility, rules.Layer("Persuasion Proficiency"), rules.Layer("Perception Proficiency"));

        halfElf.Sheet["Persuasion"].Should().Be(5, "3 Charisma + 2 proficiency");
        halfElf.Invoking(h => h.Choose(
                h.ChoiceNamed("Skills"), rules.Layer("Perception Proficiency"), rules.Layer("Athletics Proficiency")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Perception Proficiency' is already picked for Skill Versatility of Half-Elf.");
    }
}
