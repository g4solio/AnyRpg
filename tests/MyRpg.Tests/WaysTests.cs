namespace MyRpg.Tests;

/// <summary>A choice the player can answer in more than one way: docs/rule-files.md, "More than one way to answer".</summary>
public class WaysTests
{
    // A squire trains twice, or learns one talent. An elf is born with a talent. A mentor adds a drill.
    private readonly Rulebook _rules = Rulebook.Parse("""
        name: Base
        sheet:
          Strength: 0
          Wits: 0
          ExtraDrills: 0
        ---
        name: Squire
        choose:
          Training:
            - pick: 2 + ExtraDrills
              from: Drill
            - pick: 1
              from: Talent
        ---
        name: Elf
        choose:
          Gift:
            pick: 1
            from: Talent
        ---
        name: Knight
        choose:
          Oath:
            - pick: 2
              from: Talent
            - pick: 1
              from: Tough
        ---
        name: Mentor
        sheet:
          ExtraDrills: { add: 1 }
        ---
        name: Strength Drill
        groups: Drill
        stacks: true
        sheet:
          Strength: { add: 1 }
        ---
        name: Wits Drill
        groups: Drill
        stacks: true
        sheet:
          Wits: { add: 1 }
        ---
        name: Tough
        groups: Talent
        ---
        name: Quick
        groups: Talent
        """);

    [Test]
    public void EachWayAloneFits()
    {
        var drilled = _rules.CharacterWith("Squire");
        var gifted = _rules.CharacterWith("Squire");

        drilled.Choose(drilled.ChoiceNamed("Training"), Layer("Strength Drill"), Layer("Wits Drill"));
        gifted.Choose(gifted.ChoiceNamed("Training"), Layer("Tough"));

        drilled.OpenChoices.Should().BeEmpty("two drills are the first way");
        drilled.Sheet["Strength"].Should().Be(1);
        gifted.OpenChoices.Should().BeEmpty("one talent is the second way");
    }

    [TestCase(new[] { "Strength Drill" },
        "For Training, Squire asks for 2 of Drill or 1 of Talent, not Strength Drill.",
        Description = "too few")]
    [TestCase(new[] { "Strength Drill", "Strength Drill", "Wits Drill" },
        "For Training, Squire asks for 2 of Drill or 1 of Talent, not Strength Drill, Strength Drill and Wits Drill.",
        Description = "too many")]
    [TestCase(new[] { "Tough", "Strength Drill" },
        "For Training, Squire asks for 2 of Drill or 1 of Talent, not Tough and Strength Drill.",
        Description = "a mix of the two ways")]
    [TestCase(new string[0],
        "For Training, Squire asks for 2 of Drill or 1 of Talent, not an empty answer.")]
    public void AnswerThatFitsNoWayIsRefused(string[] picks, string problem)
    {
        var squire = _rules.CharacterWith("Squire");

        squire.Invoking(s => s.Choose(s.ChoiceNamed("Training"), [.. picks.Select(Layer)]))
            .Should().Throw<ArgumentException>().WithMessage(problem);
        squire.OpenChoices.Should().ContainSingle("nothing was kept");
    }

    // A way is named as the rule file writes it, without what the layers add to its group.
    // The names of a way of more than one are in brackets, so they read apart from the next way.
    [Test]
    public void WaysAreNamedAsTheyAreWritten()
    {
        var rules = Rulebook.Parse("""
            name: Mule
            adds_to:
              Gear: Extra Gear
            choose:
              Load:
                - pick: 3
                  from: [Gear, Rope]
                - pick: 1
                  from: Tent
            ---
            name: Rope
            stacks: true
            ---
            name: Lamp
            groups: Extra Gear
            ---
            name: Tent
            """);
        var mule = new Character(rules.Layer("Mule"));

        mule.Invoking(m => m.Choose(m.ChoiceNamed("Load"), rules.Layer("Tent"), rules.Layer("Rope")))
            .Should().Throw<ArgumentException>()
            .WithMessage("For Load, Mule asks for 3 of [Gear, Rope] or 1 of Tent, not Tent and Rope.");
    }

    [Test]
    public void ChoiceOfOneWayKeepsItsMessage()
    {
        var elf = _rules.CharacterWith("Elf");

        elf.Invoking(e => e.Choose(e.ChoiceNamed("Gift"), Layer("Tough"), Layer("Quick")))
            .Should().Throw<ArgumentException>().WithMessage("Elf asks for 1 Gift, not 2.");
    }

    [Test]
    public void ChoiceOfOneWayTakesATalentAlone()
    {
        var elf = _rules.CharacterWith("Elf");

        elf.Choose(elf.ChoiceNamed("Gift"), Layer("Tough"));

        elf.OpenChoices.Should().BeEmpty("a talent is a whole answer to the gift, as it is to the second way of the training");
    }

    [Test]
    public void AnswerCanChangeFromOneWayToTheOther()
    {
        var squire = _rules.CharacterWith("Squire");
        var training = squire.ChoiceNamed("Training");

        squire.Choose(training, Layer("Strength Drill"), Layer("Strength Drill"));
        squire.Choose(training, Layer("Quick"));

        squire.Sheet["Strength"].Should().Be(0, "the drills left with the first answer");
        squire.Picks(training).Select(pick => pick.Name).Should().Equal("Quick");

        squire.Choose(training, Layer("Wits Drill"), Layer("Wits Drill"));
        squire.Sheet["Wits"].Should().Be(2);
        squire.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void SavedMixLoadsWithTheChoiceOpenAndItsPicksOnTheSheet()
    {
        var squire = CharacterFile.Read("""
            base: Base
            layers:
              - Squire
            picks:
              Squire:
                Training: [Tough, Strength Drill]
            """, _rules);

        squire.OpenChoices.Select(choice => choice.Name).Should().Equal("Training");
        squire.Sheet["Strength"].Should().Be(1, "the picks stay until the player answers again");
        squire.Picks(squire.ChoiceNamed("Training")).Select(pick => pick.Name).Should().Equal("Tough", "Strength Drill");
    }

    [Test]
    public void EveryWayFollowsTheSheetOnItsOwn()
    {
        var drilled = _rules.CharacterWith("Squire");
        var gifted = _rules.CharacterWith("Squire");
        drilled.Choose(drilled.ChoiceNamed("Training"), Layer("Strength Drill"), Layer("Wits Drill"));
        gifted.Choose(gifted.ChoiceNamed("Training"), Layer("Quick"));

        drilled.Add(Layer("Mentor"));
        gifted.Add(Layer("Mentor"));

        var training = drilled.ChoiceNamed("Training");
        training.Ways.Select(way => drilled.PicksAsked(training, way)).Should().Equal(3, 1);
        drilled.OpenChoices.Should().ContainSingle("the first way asks for one drill more");
        gifted.OpenChoices.Should().BeEmpty("the second way still asks for one talent");
    }

    [Test]
    public void OptionOfTwoWaysIsListedOnce()
    {
        var oath = _rules.Layer("Knight").Choices.Single();

        _rules.Options(oath).Select(option => option.Name).Should().Equal("Tough", "Quick");
        _rules.Options(oath.Ways[1]).Select(option => option.Name).Should().Equal("Tough");
    }

    [Test]
    public void ChoiceWrittenAsAnEmptyListIsRefused()
    {
        var parsing = () => Rulebook.Parse("""
            name: Squire
            choose:
              Training: []
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: Squire asks for Training with no way to answer it.");
    }

    // Nobody could ever answer it: the choice would stay open for good.
    [TestCase("""
        name: Squire
        choose:
          Training:
            pick: 1
            from: []
        """, "rules, line 5: Squire asks for Training from an empty list.")]
    [TestCase("""
        name: Squire
        choose:
          Training:
            - pick: 1
              from: Knight
            - pick: 1
              from: []
        ---
        name: Knight
        """, "rules, line 7: Squire asks for Training from an empty list.", Description = "in the second way")]
    public void WayThatOffersAnEmptyListIsRefused(string rules, string problem)
    {
        var parsing = () => Rulebook.Parse(rules);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [TestCase("    - pick: 1\n      form: Talent", "rules, line 7: unknown key 'form'; expected one of: pick, from.")]
    [TestCase("    - from: Talent", "rules, line 6: 'pick' is missing.")]
    [TestCase("    - pick: 1\n      from: Talnet",
        "rules, line 7: Squire offers 'Talnet' for Training, which is no layer and no group.")]
    [TestCase("    - Talent", "rules, line 6: expected 'name: value' lines here.")]
    public void MistakeInTheSecondWayIsReportedAtItsLine(string secondWay, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Squire
            choose:
              Training:
                - pick: 2
                  from: Drill
            {secondWay}
            ---
            name: Strength Drill
            groups: Drill
            ---
            name: Tough
            groups: Talent
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    private Layer Layer(string name) => _rules.Layer(name);
}
