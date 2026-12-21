namespace AnyRpg.Tests;

/// <summary>What docs/rule-files.md says in "Multiplying a value".</summary>
public class TimesTests
{
    // A courier's pace, doubled by a tailwind and halved by a lame horse or a ferry.
    private static readonly Rulebook Rules = Rulebook.Parse("""
        name: Base
        sheet:
          Pace: 3
        ---
        name: Tailwind
        sheet:
          Pace: { times: 2 }
        ---
        name: Lame Horse
        sheet:
          Pace: { times: 0.5, round: down }
        ---
        name: Ferry
        sheet:
          Pace: { times: 0.5, round: up }
        ---
        name: Slow Ferry
        sheet:
          Pace: { times: 0.5 }
        ---
        name: Pack Mule
        sheet:
          Pace: { at_most: 2 }
        ---
        name: Fresh Horse
        sheet:
          Pace: { at_least: 5 }
        """);

    [Test]
    public void TimesMultipliesTheValue()
    {
        Rules.CharacterWith("Tailwind").Sheet["Pace"].Should().Be(6);
    }

    [Test]
    public void TimesComesAfterEveryOtherOperation()
    {
        var courier = Rules.CharacterWith("Tailwind", "Pack Mule");

        courier.Sheet["Pace"].Should().Be(4, "3, at most 2 with the mule, then doubled; not 3 doubled, then at most 2");
        courier.Sheet.Explain("Pace").Select(step => (step.Source, step.Operation, step.Amount))
            .Should().Equal(
                ("Base", Operation.Add, 3),
                ("Pack Mule", Operation.AtMost, 2),
                ("Tailwind", Operation.Times, 2));

        Rules.CharacterWith("Tailwind", "Fresh Horse").Sheet["Pace"].Should().Be(10, "at least 5, then doubled");
    }

    [TestCase("Lame Horse", 1)]
    [TestCase("Ferry", 2)]
    [TestCase("Slow Ferry", 1.5, Description = "the engine does not round on its own")]
    public void RoundSaysWhichWay(string layer, double pace)
    {
        Rules.CharacterWith(layer).Sheet["Pace"].Should().Be(pace);
    }

    [Test]
    public void ValueIsRoundedOnceAtTheEnd()
    {
        var courier = Rules.CharacterWith("Lame Horse", "Tailwind");

        courier.Sheet["Pace"].Should().Be(3, "3 halved and doubled is 3; rounded after the halving, it would be 2");
        courier.Sheet.Explain("Pace").Single(step => step.Source == "Lame Horse").Round.Should().Be(Rounding.Down);

        Rules.CharacterWith("Tailwind", "Lame Horse").Sheet["Pace"].Should().Be(3, "the order of the layers changes nothing");
    }

    [Test]
    public void LinesThatRoundOneValueApartAreAnError()
    {
        Rules.CharacterWith("Lame Horse", "Slow Ferry", "Ferry").Invoking(courier => courier.Sheet)
            .Should().Throw<MistakeException>()
            .WithMessage("Lame Horse rounds 'Pace' down and Ferry rounds it up: a value is rounded one way.");
    }

    [Test]
    public void AmountThatIsNotANumberIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Pace: 3
            ---
            name: Cracked Wheel
            sheet:
              Pace: { times: Sqrt(-1), round: down }
            """);

        rules.CharacterWith("Cracked Wheel").Invoking(courier => courier.Sheet)
            .Should().Throw<MistakeException>()
            .WithMessage("Cracked Wheel (Pace: times Sqrt(-1) round down) gives 'Pace' an amount that is not a number.");
    }

    [TestCase("{ add: 2, round: down }", "rules, line 7: 'round' goes only with 'times'.")]
    [TestCase("{ times: 2, round: sideways }", "rules, line 7: expected up or down here.")]
    [TestCase("{ times: 2, at_most: 4 }", "rules, line 7: expected exactly one of: add, at_least, at_most, times.")]
    [TestCase("{ times: 2, up_to: 4 }", "rules, line 7: 'up_to' goes only with 'add'.")]
    [TestCase("{ time: 2 }",
        "rules, line 7: unknown key 'time'; expected one of: add, up_to, at_least, at_most, times, round, if.")]
    public void MistakeWithTimesOrRoundIsRefused(string line, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            sheet:
              Pace: 3
            ---
            name: Wind
            sheet:
              Pace: {line}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }
}
