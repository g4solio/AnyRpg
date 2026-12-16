namespace MyRpg.Tests;

/// <summary>The conditions, exhaustion and inspiration, in conditions.yml: what a character has for a while.</summary>
public class ConditionTests
{
    private static readonly string[] Conditions =
    [
        "Blinded", "Charmed", "Deafened", "Frightened", "Grappled", "Incapacitated", "Invisible",
        "Paralyzed", "Petrified", "Poisoned", "Prone", "Restrained", "Stunned", "Unconscious",
    ];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // Each condition says what it does in a feature of its own name, and asks nothing of the character.
    [Test]
    public void EachConditionSaysWhatItDoes([ValueSource(nameof(Conditions))] string condition)
    {
        var dwarf = Dwarf().With(_rules, condition);

        dwarf.FeatureNames().Should().Contain(condition);
        dwarf.FailedChecks().Should().BeEmpty();
        _rules.Layer(condition).Groups.Should().Equal("Condition");
    }

    // What holds the character in place or stops it moving leaves it no speed, whatever adds to it.
    // The rest leaves the speed as it is.
    [TestCase("Grappled", 0)]
    [TestCase("Restrained", 0)]
    [TestCase("Paralyzed", 0)]
    [TestCase("Petrified", 0)]
    [TestCase("Stunned", 0)]
    [TestCase("Unconscious", 0)]
    [TestCase("Prone", 25)]
    [TestCase("Blinded", 25)]
    public void SomeConditionsLeaveNoSpeed(string condition, int speed)
    {
        Dwarf().With(_rules, condition).Sheet["Speed"].Should().Be(speed);
    }

    // Four conditions leave the character incapacitated. With two of them it is incapacitated once,
    // and it stays so until both are gone.
    [Test]
    public void SomeConditionsBringIncapacitated()
    {
        var dwarf = Dwarf().With(_rules, "Stunned").With(_rules, "Paralyzed");

        dwarf.FeatureNames().Where(name => name == "Incapacitated").Should().ContainSingle();

        dwarf.Remove(_rules.Layer("Stunned"));
        dwarf.FeatureNames().Should().Contain("Incapacitated");

        dwarf.Remove(_rules.Layer("Paralyzed"));
        dwarf.FeatureNames().Should().NotContain("Incapacitated");
    }

    // Unconscious does not bring Prone: the character is still prone when it wakes up.
    [Test]
    public void ProneOutlastsUnconscious()
    {
        var dwarf = Dwarf().With(_rules, "Unconscious").With(_rules, "Prone");

        dwarf.Remove(_rules.Layer("Unconscious"));

        dwarf.FeatureNames().Should().Contain("Prone").And.NotContain("Incapacitated");
        dwarf.Sheet["Speed"].Should().Be(25);
    }

    // When the condition ends the player takes the layer off, and the sheet is the one from before.
    [Test]
    public void TheConditionEnds()
    {
        var dwarf = Dwarf();
        var speed = dwarf.Sheet["Speed"];

        dwarf.Add(_rules.Layer("Grappled"));
        dwarf.Remove(_rules.Layer("Grappled"));

        dwarf.Sheet["Speed"].Should().Be(speed);
        dwarf.FeatureNames().Should().NotContain("Grappled");
    }

    // The player types in the level of exhaustion, and the character has that level and all below it.
    [TestCase(0, new string[0], 25)]
    [TestCase(1, new[] { "Disadvantage on Checks" }, 25)]
    [TestCase(3, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves" }, 25)]
    [TestCase(5, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved", "Speed 0" }, 0)]
    public void ExhaustionCountsEveryLevelUpToItsOwn(int level, string[] features, int speed)
    {
        var dwarf = Dwarf();

        dwarf.Set("ExhaustionLevel", level);

        dwarf.Sheet.Features.Where(feature => feature.Source.StartsWith("Exhaustion")).Select(feature => feature.Name)
            .Should().Equal(features);
        dwarf.Sheet["Speed"].Should().Be(speed);
    }

    [Test]
    public void ExhaustionHasSixLevels()
    {
        var dwarf = Dwarf();

        dwarf.Set("ExhaustionLevel", 6);
        dwarf.FeatureNames().Should().Contain("Death");
        dwarf.FailedChecks().Should().BeEmpty();

        dwarf.Set("ExhaustionLevel", 7);
        dwarf.FailedChecks().Should().Equal("Base: Exhaustion has six levels");
    }

    // A character has inspiration or not: a second one is refused.
    [Test]
    public void InspirationDoesNotStack()
    {
        var dwarf = Dwarf().With(_rules, "Inspiration");

        dwarf.FeatureNames().Should().Contain("Inspiration");
        dwarf.Invoking(d => d.Add(_rules.Layer("Inspiration"))).Should().Throw<ArgumentException>()
            .WithMessage("'Inspiration' is already on the character, and it does not stack.");
    }

    // A dwarf fighter of level 1, at speed 25.
    private Character Dwarf()
    {
        var dwarf = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Fighter").WithLevels(_rules, "Fighter", 1);
        dwarf.Add(_rules.Layer("Dwarf"));
        return dwarf;
    }
}
