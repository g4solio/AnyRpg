namespace MyRpg.Tests;

/// <summary>What docs/rule-files.md says in "An unlimited amount".</summary>
public class UnlimitedTests
{
    // A courier changes horses twice a day, and as often as they like with a royal pass.
    private static readonly Rulebook Rules = Rulebook.Parse("""
        name: Base
        sheet:
          HorseChanges: 2
          SpareHorses: HorseChanges - 1
          Pace: 3
        features:
          Relays: "Changes of horse a day: {HorseChanges}."
        checks:
          Few changes of horse: HorseChanges <= 1000000
        ---
        name: Royal Pass
        sheet:
          HorseChanges: { at_least: unlimited }
        ---
        name: Snowed In
        sheet:
          Pace: { at_most: 0 }
        ---
        name: Wings
        sheet:
          Pace: { times: unlimited }
        ---
        name: Lost Horses
        sheet:
          HorseChanges: { times: 0 }
        ---
        name: Royal Stable
        sheet:
          HorseChanges: unlimited
        ---
        name: Endless Debt
        sheet:
          HorseChanges: -unlimited
        """);

    [Test]
    public void UnlimitedIsLargerThanAnyNumber()
    {
        var courier = Rules.CharacterWith("Royal Pass");

        courier.Sheet["HorseChanges"].Should().Be(double.PositiveInfinity);
        courier.FailedChecks().Should().Equal("Base: Few changes of horse");
    }

    [TestCase("Royal Pass", "Changes of horse a day: unlimited.")]
    [TestCase("Endless Debt", "Changes of horse a day: -unlimited.")]
    public void DescriptionWritesItUnlimited(string layer, string description)
    {
        Rules.CharacterWith(layer).DescriptionOf("Relays").Should().Be(description);
    }

    [Test]
    public void FormulaThatReadsAnUnlimitedValueCanGiveAnUnlimitedAmount()
    {
        Rules.CharacterWith("Royal Pass").Sheet["SpareHorses"].Should().Be(double.PositiveInfinity);
    }

    [Test]
    public void NothingMultipliedByUnlimitedStaysNothing()
    {
        Rules.CharacterWith("Snowed In", "Wings").Sheet["Pace"].Should().Be(0, "0 times unlimited is no number to a computer");
        Rules.CharacterWith("Wings").Sheet["Pace"].Should().Be(double.PositiveInfinity);
        Rules.CharacterWith("Royal Pass", "Lost Horses").Sheet["HorseChanges"].Should().Be(0, "and unlimited times 0 is 0");
    }

    [Test]
    public void UnlimitedTakenFromUnlimitedIsAnError()
    {
        Rules.CharacterWith("Royal Stable", "Endless Debt").Invoking(courier => courier.Sheet)
            .Should().Throw<MistakeException>()
            .WithMessage("'HorseChanges' comes out as no number: its steps add an endless amount and take one away.");
    }

    [TestCase("100 / Level", "rules, line 4: '100 / Level' gives an infinite amount: an endless one is written unlimited.")]
    [TestCase("pow(10, 400)", "rules, line 4: 'pow(10, 400)' gives an infinite amount: an endless one is written unlimited.")]
    public void InfiniteAmountWithoutTheWordIsAnError(string formula, string problem)
    {
        var rules = Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 0
              Share: {formula}
            """);

        rules.CharacterWith().Invoking(courier => courier.Sheet)
            .Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [Test]
    public void InfiniteNumberInADescriptionWithoutTheWordIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 0
            features:
              Share: "You get {100 / Level} coins."
            """);

        rules.CharacterWith().Invoking(courier => courier.Sheet)
            .Should().Throw<RuleFileException>()
            .WithMessage("rules, line 5: '100 / Level' gives an infinite amount: an endless one is written unlimited.");
    }

    [Test]
    public void UnlimitedLessUnlimitedIsNotANumber()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Odds: unlimited - unlimited
            """);

        rules.CharacterWith().Invoking(courier => courier.Sheet)
            .Should().Throw<MistakeException>()
            .WithMessage("Base (Odds: add unlimited - unlimited) gives 'Odds' an amount that is not a number.");
    }

    [Test]
    public void RuleInCSharpGivesAnUnlimitedAmountAsInfinity()
    {
        var sheet = SheetEngine.Settle([new Layer("Base", [new ConstantRule("HorseChanges", double.PositiveInfinity)])]);

        sheet["HorseChanges"].Should().Be(double.PositiveInfinity);
    }

    [Test]
    public void UnlimitedIsAWordAndNoValue()
    {
        var reading = () => Rulebook.Parse("""
            name: Base
            sheet:
              HorseChanges: { at_least: unlimited }
            checks:
              Sane: HorseChanges < unlimited or HorseChanges == unlimited
            """);

        reading.Should().NotThrow("no layer gives a value named unlimited, and none needs to");
    }
}
