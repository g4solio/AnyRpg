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

    // What holds the character in place or stops it moving leaves it no speed.
    // The rest leave the speed as it is: that crawling costs a prone character twice the feet is said in words.
    [TestCase("Blinded", 25)]
    [TestCase("Charmed", 25)]
    [TestCase("Deafened", 25)]
    [TestCase("Frightened", 25)]
    [TestCase("Grappled", 0)]
    [TestCase("Incapacitated", 25)]
    [TestCase("Invisible", 25)]
    [TestCase("Paralyzed", 0)]
    [TestCase("Petrified", 0)]
    [TestCase("Poisoned", 25)]
    [TestCase("Prone", 25)]
    [TestCase("Restrained", 0)]
    [TestCase("Stunned", 0)]
    [TestCase("Unconscious", 0)]
    public void SomeConditionsLeaveNoSpeed(string condition, int speed)
    {
        Dwarf().With(_rules, condition).Sheet["Speed"].Should().Be(speed);
    }

    // A grappled or restrained creature cannot benefit from any bonus to its speed.
    // Monk 2: the unarmored movement adds 10 feet.
    [TestCase("Grappled")]
    [TestCase("Restrained")]
    public void NoBonusRaisesASpeedOf0(string condition)
    {
        var monk = new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Monk").WithLevels(_rules, "Monk", 2).With(_rules, "Dwarf");
        monk.Sheet["Speed"].Should().Be(35, "25 and 10 of unarmored movement");

        monk.Add(_rules.Layer(condition));

        monk.Sheet["Speed"].Should().Be(0);
    }

    // A creature has a condition or not: a second one is refused.
    [Test]
    public void ConditionDoesNotStack([ValueSource(nameof(Conditions))] string condition)
    {
        var dwarf = Dwarf().With(_rules, condition);

        dwarf.Invoking(d => d.Add(_rules.Layer(condition))).Should().Throw<ArgumentException>()
            .WithMessage($"'{condition}' is already on the character, and it does not stack.");
    }

    // Paralyzed, petrified, stunned and unconscious creatures are incapacitated. No other condition makes them so.
    [TestCase("Blinded", false)]
    [TestCase("Charmed", false)]
    [TestCase("Deafened", false)]
    [TestCase("Frightened", false)]
    [TestCase("Grappled", false)]
    [TestCase("Invisible", false)]
    [TestCase("Paralyzed", true)]
    [TestCase("Petrified", true)]
    [TestCase("Poisoned", false)]
    [TestCase("Prone", false)]
    [TestCase("Restrained", false)]
    [TestCase("Stunned", true)]
    [TestCase("Unconscious", true)]
    public void SomeConditionsBringIncapacitated(string condition, bool incapacitated)
    {
        Dwarf().With(_rules, condition).FeatureNames().Contains("Incapacitated").Should().Be(incapacitated);
    }

    // With two conditions that bring it, the character is incapacitated once, and stays so until both are gone.
    [Test]
    public void IncapacitatedUntilTheLastConditionThatBringsItEnds()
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
    // Levels 2 and 4 halve the speed and the hit point maximum only in words.
    [TestCase(0, new string[0], 25)]
    [TestCase(1, new[] { "Disadvantage on Checks" }, 25)]
    [TestCase(2, new[] { "Disadvantage on Checks", "Speed Halved" }, 25)]
    [TestCase(3, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves" }, 25)]
    [TestCase(4, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved" }, 25)]
    [TestCase(5, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved", "Speed 0" }, 0)]
    [TestCase(6, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved", "Speed 0", "Death" }, 0)]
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
