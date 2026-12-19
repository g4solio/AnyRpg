namespace MyRpg.Tests;

/// <summary>What docs/rule-files.md says in "Adding up to a cap".</summary>
public class UpToTests
{
    // A courier's scores are at most 5. The charm and the medal add, but not past their caps.
    private static readonly Rulebook Rules = Rulebook.Parse("""
        name: Base
        sheet:
          Grit: 0
          GritMaximum: 5
        ---
        name: Hill Folk
        sheet:
          Grit: { add: 1 }
        ---
        name: Lucky Charm
        sheet:
          Grit: { add: 1, up_to: 5 }
        ---
        name: Saint's Medal
        sheet:
          Grit: { add: 2, up_to: 8 }
        ---
        name: Unlucky Charm
        sheet:
          Grit: { add: -1, up_to: 5 }
        ---
        name: Curse of Doubt
        sheet:
          Grit: { at_most: 3 }
        ---
        name: Iron Will
        sheet:
          Grit: { at_least: 4 }
        ---
        name: Crown of the Road
        sheet:
          GritMaximum: { add: 2 }
          Grit: { add: 3, up_to: GritMaximum }
        """);

    [TestCase(3, 4)]
    [TestCase(4, 5)]
    [TestCase(5, 5, Description = "nothing past the cap")]
    [TestCase(7, 7, Description = "it never lowers a value")]
    public void AddStopsAtTheCap(double grit, double withTheCharm)
    {
        var courier = Rules.CharacterWith("Lucky Charm");
        courier.Set("Grit", grit);

        courier.Sheet["Grit"].Should().Be(withTheCharm);
    }

    [TestCase(3)]
    [TestCase(7, Description = "past the cap too")]
    public void CappedAddBelowZeroChangesNothing(double grit)
    {
        var courier = Rules.CharacterWith("Unlucky Charm");
        courier.Set("Grit", grit);

        courier.Sheet["Grit"].Should().Be(grit, "a capped add never lowers a value");
    }

    [Test]
    public void CappedAddComesAfterEveryPlainAdd()
    {
        var courier = Rules.CharacterWith("Lucky Charm", "Hill Folk");
        courier.Set("Grit", 4);

        courier.Sheet["Grit"].Should().Be(5, "4, and 1 from the hills, is at the cap already; not 4 + 1 + 1");
        courier.Sheet.Explain("Grit").Select(step => (step.Source, step.Operation, step.Amount, step.UpTo))
            .Should().Equal(
                ("Base", Operation.Add, 0, null),
                ("Player", Operation.Add, 4, null),
                ("Hill Folk", Operation.Add, 1, null),
                ("Lucky Charm", Operation.Add, 1, 5));
    }

    [Test]
    public void TwoCappedAddsGoLowestCapFirst()
    {
        var courier = Rules.CharacterWith("Saint's Medal", "Lucky Charm");
        courier.Set("Grit", 4);

        courier.Sheet["Grit"].Should().Be(7, "4, the charm's 1 up to 5, then the medal's 2 up to 8; the other way it is 6");
        courier.Sheet.Explain("Grit").Select(step => step.Source)
            .Should().Equal("Base", "Player", "Lucky Charm", "Saint's Medal");
    }

    [Test]
    public void CappedAddComesBeforeAtLeastAndAtMost()
    {
        var doubting = Rules.CharacterWith("Curse of Doubt", "Lucky Charm");
        doubting.Set("Grit", 3);
        var stubborn = Rules.CharacterWith("Iron Will", "Lucky Charm");

        doubting.Sheet["Grit"].Should().Be(3, "3, 4 with the charm, then at most 3");
        stubborn.Sheet["Grit"].Should().Be(4, "0, 1 with the charm, then at least 4; not 4, then 5");
    }

    [Test]
    public void CapCanBeAFormula()
    {
        var courier = Rules.CharacterWith("Crown of the Road");
        courier.Set("Grit", 5);

        courier.Sheet["Grit"].Should().Be(7, "the crown raises the cap to 7, and adds 3 up to it");
        courier.Sheet.Explain("Grit").Last().Reads.Should().Equal("GritMaximum");
    }

    [Test]
    public void CapThatIsNotANumberIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Grit: 0
            ---
            name: Cracked Charm
            sheet:
              Grit: { add: 1, up_to: Sqrt(-1) }
            """);

        rules.CharacterWith("Cracked Charm").Invoking(courier => courier.Sheet)
            .Should().Throw<MistakeException>()
            .WithMessage("Cracked Charm (Grit: add 1 up_to Sqrt(-1)) gives 'Grit' a cap that is not a number.");
    }

    [TestCase("{ at_least: 2, up_to: 5 }", "rules, line 7: 'up_to' goes only with 'add'.")]
    [TestCase("{ up_to: 5 }", "rules, line 7: expected exactly one of: add, at_least, at_most, times.")]
    public void UpToGoesOnlyWithAdd(string line, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            sheet:
              Grit: 0
            ---
            name: Charm
            sheet:
              Grit: {line}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }
}
