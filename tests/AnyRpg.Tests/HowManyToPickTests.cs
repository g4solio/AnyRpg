namespace AnyRpg.Tests;

/// <summary>A number of picks that follows the sheet: docs/rule-files.md, "How many to pick".</summary>
public class HowManyToPickTests
{
    [Test]
    public void PickCanFollowTheSheet()
    {
        var rules = Prayers("PriestLevel + Wisdom");
        var priest = new Character(rules.Layer("Base"));
        priest.Set("Wisdom", 1);
        priest.Add(rules.Layer("Priest 1"));
        var prayers = priest.OpenChoices.Single();

        priest.PicksAsked(prayers).Should().Be(2, "1 Priest level + 1 Wisdom");
        priest.Choose(prayers, rules.Layer("Bless"), rules.Layer("Light"));
        priest.OpenChoices.Should().BeEmpty();

        priest.Add(rules.Layer("Priest 2"));

        priest.OpenChoices.Select(choice => choice.Name).Should().Equal(["Prayers"], "it asks for one more now");
        priest.PicksAsked(prayers).Should().Be(3);
        priest.Sheet["Blessings"].Should().Be(1, "the earlier picks stay until the player answers again");

        priest.Choose(prayers, rules.Layer("Bless"), rules.Layer("Light"), rules.Layer("Guidance"));
        priest.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void AnswerWithMorePicksThanAskedStaysUntilTheChoiceIsAnsweredAgain()
    {
        var rules = Prayers("PriestLevel + Wisdom");
        var priest = new Character(rules.Layer("Base"));
        priest.Set("Wisdom", 1);
        priest.Add(rules.Layer("Priest 1"));
        priest.Choose(priest.OpenChoices.Single(), rules.Layer("Bless"), rules.Layer("Light"));

        priest.Set("Wisdom", 0);

        priest.OpenChoices.Should().ContainSingle("it asks for 1 now, and 2 are picked");
        priest.Sheet["Blessings"].Should().Be(1, "nothing the player picked is lost");

        priest.Set("Wisdom", 1);
        priest.OpenChoices.Should().BeEmpty("the answer fits again");
    }

    [Test]
    public void ChoiceThatAsksForNoneIsNotOpen()
    {
        var rules = Prayers("PriestLevel - 1");
        var priest = new Character(rules.Layer("Base"));
        priest.Add(rules.Layer("Priest 1"));

        priest.OpenChoices.Should().BeEmpty("level 1 asks for no prayer");
        priest.Choose(priest.ChoiceNamed("Prayers"));

        priest.Add(rules.Layer("Priest 2"));
        priest.PicksAsked(priest.OpenChoices.Single()).Should().Be(1);
    }

    // OpenChoices is worked out when it is read, not while it is walked: reading it, and nothing more, throws.
    [TestCase("PriestLevel / 2",
        "Priest 1 asks for 0.5 Prayers: the number of picks must be a whole number, starting from 0.")]
    [TestCase("PriestLevel - 2",
        "Priest 1 asks for -1 Prayers: the number of picks must be a whole number, starting from 0.")]
    [TestCase("unlimited",
        "Priest 1 asks for unlimited Prayers: the number of picks must be a whole number, starting from 0.")]
    [TestCase("-unlimited",
        "Priest 1 asks for -unlimited Prayers: the number of picks must be a whole number, starting from 0.")]
    public void PickMustBeAWholeNumberFromZero(string pick, string problem)
    {
        var rules = Prayers(pick);
        var priest = new Character(rules.Layer("Base"));
        priest.Add(rules.Layer("Priest 1"));

        priest.Invoking(p => p.OpenChoices)
            .Should().Throw<MistakeException>().WithMessage(problem);
    }

    [Test]
    public void PickReadingAValueNothingDefinesIsAnError()
    {
        var rules = Prayers("Missing");
        var priest = new Character(rules.Layer("Base"));
        priest.Add(rules.Layer("Priest 1"));

        priest.Invoking(p => p.OpenChoices)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Priest 1 (Prayers) reads 'Missing', which nothing defines.");

        priest.Invoking(p => p.Choose(p.ChoiceNamed("Prayers"), rules.Layer("Bless")))
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Priest 1 (Prayers) reads 'Missing', which nothing defines.");
    }

    [Test]
    public void PickThatFailsAfterReadingAValueNothingDefinesIsReportedAsThatRead()
    {
        var rules = Prayers("Round(PriestLevel, 10 / Missing)");
        var priest = new Character(rules.Layer("Base"));
        priest.Add(rules.Layer("Priest 1"));

        priest.Invoking(p => p.OpenChoices)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Priest 1 (Prayers) reads 'Missing', which nothing defines.");
    }

    // As for a rule, the message names the file and the line of the formula, and ends with what the library says.
    [Test]
    public void PickThatCannotBeWorkedOutIsReportedWithItsFileAndLine()
    {
        var rules = Prayers("Wisdom + 'one'");
        var priest = new Character(rules.Layer("Base"));
        priest.Add(rules.Layer("Priest 1"));

        priest.Invoking(p => p.OpenChoices)
            .Should().Throw<RuleFileException>()
            .WithMessage("rules, line 13: 'Wisdom + 'one'' cannot be worked out: *");
    }

    [Test]
    public void PickThatRaisesItsOwnCountOpensTheChoiceAgain()
    {
        var rules = Prayers("1 + Blessings");
        var priest = new Character(rules.Layer("Base"));
        priest.Add(rules.Layer("Priest 1"));
        var prayers = priest.OpenChoices.Single();

        priest.Choose(prayers, rules.Layer("Bless"));

        priest.PicksAsked(prayers).Should().Be(2, "Bless adds to what the count reads");
        priest.OpenChoices.Should().ContainSingle();

        priest.Choose(prayers, rules.Layer("Bless"), rules.Layer("Light"));
        priest.OpenChoices.Should().BeEmpty();
    }

    // A priest says as many prayers as the formula given for "pick". Bless counts the blessings.
    private static Rulebook Prayers(string pick) => Rulebook.Parse($$"""
        name: Base
        sheet:
          Level: 0
          Wisdom: 0
          Blessings: 0
        ---
        name: Priest
        counts: [Level, PriestLevel]
        levels:
          1:
            choose:
              Prayers:
                pick: {{pick}}
                from: Prayer
          2:
        ---
        name: Bless
        groups: Prayer
        sheet:
          Blessings: { add: 1 }
        ---
        name: Light
        groups: Prayer
        ---
        name: Guidance
        groups: Prayer
        ---
        # No priest of these tests has it, so nothing gives Missing.
        name: Amulet
        sheet:
          Missing: 1
        """);
}
