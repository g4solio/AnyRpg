namespace AnyRpg.Tests;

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
          Spare horses: "Horses to spare: {signed(SpareHorses)}."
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

    [TestCase("Royal Pass", "Horses to spare: +unlimited.")]
    [TestCase("Endless Debt", "Horses to spare: -unlimited.")]
    public void SignedWritesItUnlimited(string layer, string description)
    {
        Rules.CharacterWith(layer).DescriptionOf("Spare horses").Should().Be(description);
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

    // A division by 0, like 100 / Level at level 0, is tested in SheetEngineTests.InfiniteAmountIsAnError.
    [Test]
    public void InfiniteAmountWithoutTheWordIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Share: pow(10, 400)
            """);

        rules.CharacterWith().Invoking(courier => courier.Sheet)
            .Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: 'pow(10, 400)' gives an infinite amount: an endless one is written unlimited.");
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
    public void InfiniteNumberSignedWithoutTheWordIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 0
            features:
              Share: "You get {signed(100 / Level)} coins."
            """);

        rules.CharacterWith().Invoking(courier => courier.Sheet)
            .Should().Throw<RuleFileException>()
            .WithMessage("rules, line 5: 'signed(100 / Level)' gives an infinite amount: an endless one is written unlimited.");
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

    // A formula would read the word, never the value. Unlimited, with a capital, is an ordinary name.
    [TestCase("name: Base\nsheet:\n  Unlimited: 1\n  unlimited: 3", 4)]
    [TestCase("name: Courier\ncounts: [Level, unlimited]\nlevels:\n  1:", 2)]
    public void NoValueCanBeNamedUnlimited(string text, int line)
    {
        var reading = () => Rulebook.Parse(text);

        reading.Should().Throw<RuleFileException>()
            .WithMessage($"rules, line {line}: 'unlimited' is the word for an endless amount, so no value can have it.");
    }
}
