namespace MyRpg.Tests;

/// <summary>What docs/rule-files.md says in "Where a value starts", about a line that changes a value no layer starts.</summary>
public class ValueNothingStartsTests
{
    [TestCase("Grt: { add: 1 }")]
    [TestCase("Grt: { add: 1, up_to: 5 }")]
    [TestCase("Grt: { at_most: 5 }")]
    [TestCase("Grt: { times: 2 }")]
    [TestCase("Grt:\n    add: 1")]
    public void LineThatChangesAValueNoLayerStartsIsRefused(string line)
    {
        var parsing = () => Rulebook.Parse($$"""
            name: Base
            sheet:
              Grit: 0
            ---
            name: Hill Folk
            sheet:
              {{line}}
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 7: Hill Folk changes 'Grt', which no layer starts.");
    }

    [TestCase("Luck: 1", 3)]
    [TestCase("Luck: { at_least: 1 }", 2, Description = "2, at least 1")]
    public void ValueStartsWithTheShortFormOrAtLeast(string start, double luck)
    {
        var rules = Rulebook.Parse($$"""
            name: Base
            sheet:
              {{start}}
            ---
            name: Lucky Charm
            sheet:
              Luck: { add: 2 }
            """);

        rules.CharacterWith("Lucky Charm").Sheet["Luck"].Should().Be(luck);
    }

    [Test]
    public void ValueStartsInAnyLayer()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Lucky Charm
            sheet:
              Luck: { add: 2 }
            ---
            name: Royal Pass
            sheet:
              Luck: { at_least: 1 }
            """);

        rules.CharacterWith("Lucky Charm", "Royal Pass").Sheet["Luck"].Should().Be(2,
            "a layer written after the charm starts Luck, and the charm adds to it");
    }

    [Test]
    public void LevelsThatCountAValueStartIt()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Courier
            counts: CourierLevel
            levels:
              1:
                sheet:
                  Pace: 3
              2:
                sheet:
                  CourierLevel: { at_most: 1 }
            """);

        rules.CharacterWith("Courier 1", "Courier 2").Sheet["CourierLevel"].Should().Be(1);
    }

    [Test]
    public void MessageNamesTheLevelOrThePart()
    {
        var parsing = () => Rulebook.Parse("""
            name: Base
            sheet:
              Pace: 3
            ---
            name: Courier
            levels:
              1:
                sheet:
                  Pase: { times: 2 }
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 9: Courier 1 changes 'Pase', which no layer starts.");
    }
}
