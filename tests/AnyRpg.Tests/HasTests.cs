namespace AnyRpg.Tests;

/// <summary>What docs/rule-files.md says in "Whether the sheet has a value".</summary>
public class HasTests
{
    // Every creature walks, and one with wings flies too. Haste doubles how fast it moves, and heavy boots slow a walker.
    private static readonly Rulebook Rules = Rulebook.Parse("""
        name: Base
        sheet:
          Speed: 30
          Flying: if(has(FlySpeed), 1, 0)
        features:
          Moves: "{if(has(FlySpeed), 'Flies', 'Walks')} at {if(has(FlySpeed), FlySpeed, Speed)} feet."
        checks:
          Keeps to the ground: not has(FlySpeed)
        ---
        name: Wings
        sheet:
          FlySpeed: 60
        ---
        name: Hasted
        sheet:
          Speed: { times: 2 }
          FlySpeed: { times: 2, if: has(FlySpeed) }
        ---
        name: Heavy Boots
        sheet:
          Speed: { add: -10, if: not has(FlySpeed) }
        """);

    [Test]
    public void HasIsTrueWhenTheSheetHasTheValue()
    {
        var flier = Rules.CharacterWith("Wings");

        flier.Sheet["Flying"].Should().Be(1);
        flier.Sheet.Explain("Flying").Single().Reads.Should().Equal("FlySpeed");
        flier.FailedChecks().Should().Equal("Base: Keeps to the ground");
    }

    [Test]
    public void HasIsFalseWhenTheSheetHasNotTheValue()
    {
        var walker = Rules.CharacterWith();

        walker.Sheet["Flying"].Should().Be(0, "asking is no read of a value nothing defines");
        walker.Sheet.Explain("Flying").Single().Reads.Should().BeEmpty();
        walker.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void HasWorksInAnIf()
    {
        Rules.CharacterWith("Heavy Boots").Sheet["Speed"].Should().Be(20);
        Rules.CharacterWith("Wings", "Heavy Boots").Sheet["Speed"].Should().Be(30, "the boots do not slow a flier");
    }

    [Test]
    public void HasWorksInADescription()
    {
        Rules.CharacterWith().DescriptionOf("Moves").Should().Be("Walks at 30 feet.");
        Rules.CharacterWith("Wings").DescriptionOf("Moves").Should().Be("Flies at 60 feet.");
    }

    // FlySpeed: { times: 2 } alone would give a creature that only walks a FlySpeed of 0.
    [Test]
    public void LineThatAsksForItsOwnValueGivesNoValueToACreatureWithoutIt()
    {
        var walker = Rules.CharacterWith("Hasted");

        walker.Sheet["Speed"].Should().Be(60);
        walker.Sheet.Defines("FlySpeed").Should().BeFalse();

        var flier = Rules.CharacterWith("Wings", "Hasted");

        flier.Sheet["FlySpeed"].Should().Be(120);
        flier.Sheet.Explain("FlySpeed").Select(step => (step.Source, step.Operation, step.Amount))
            .Should().Equal(("Wings", Operation.Add, 60), ("Hasted", Operation.Times, 2));
    }

    [Test]
    public void NameNoLayerGivesIsRefusedAsTheRulesAreRead()
    {
        var parsing = () => Rulebook.Parse("""
            name: Base
            sheet:
              Speed: 30
            checks:
              Flies: has(FlySped)
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 5: 'has(FlySped)' reads 'FlySped', which no layer defines.");
    }

    [TestCase("has(Speed + 1)", "has")]
    [TestCase("has(30)", "has")]
    [TestCase("has('Speed')", "has")]
    [TestCase("has()", "has")]
    [TestCase("has(Speed, Speed)", "has")]
    [TestCase("HAS(30)", "HAS")]
    public void HasTakesTheNameOfOneValue(string formula, string written)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            sheet:
              Speed: 30
            checks:
              Flies: {formula}
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage($"rules, line 5: '{formula}' calls '{written}', which takes the name of one value and nothing else.");
    }
}
