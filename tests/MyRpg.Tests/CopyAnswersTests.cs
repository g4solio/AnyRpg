namespace MyRpg.Tests;

/// <summary>What docs/rule-files.md says in "Each copy answers its own choices".</summary>
public class CopyAnswersTests
{
    // A courier can win the road's boon more than once, and each boon gives its own gift.
    private static readonly Rulebook Rules = Rulebook.Parse("""
        name: Base
        sheet:
          Grit: 0
          Pace: 3
        ---
        name: Boon
        stacks: true
        choose:
          Gift:
            pick: 1
            from: [Mighty, Swift]
        ---
        name: Mighty
        stacks: true
        sheet:
          Grit: { add: 1 }
        ---
        name: Swift
        sheet:
          Pace: { add: 1 }
        """);

    [Test]
    public void EachCopyAsksItsOwnChoice()
    {
        var courier = Rules.CharacterWith("Boon", "Boon");

        courier.OpenChoices.Select(choice => (choice.Name, choice.Copy, choice.AskedBy))
            .Should().Equal(("Gift", 0, "Boon"), ("Gift", 1, "Boon (2)"));
    }

    [Test]
    public void EachCopyKeepsItsOwnAnswer()
    {
        var courier = Rules.CharacterWith("Boon", "Boon");
        var (first, second) = (courier.Choices.First(), courier.Choices.Last());

        courier.Choose(first, Rules.Layer("Mighty"));
        courier.Choose(second, Rules.Layer("Swift"));

        courier.Picks(first).Select(pick => pick.Name).Should().Equal("Mighty");
        courier.Picks(second).Select(pick => pick.Name).Should().Equal("Swift");
        (courier.Sheet["Grit"], courier.Sheet["Pace"]).Should().Be((1, 4));
        courier.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void CopyNotAnsweredYetIsOpen()
    {
        var courier = Rules.CharacterWith("Boon", "Boon");
        courier.Choose(courier.Choices.First(), Rules.Layer("Mighty"));

        courier.OpenChoices.Select(choice => choice.AskedBy).Should().Equal("Boon (2)");
        courier.Sheet["Grit"].Should().Be(1);
    }

    [Test]
    public void LayerThatDoesNotStackIsPickedForOneCopyOnly()
    {
        var courier = Rules.CharacterWith("Boon", "Boon");
        courier.Choose(courier.Choices.First(), Rules.Layer("Swift"));

        courier.Invoking(c => c.Choose(c.Choices.Last(), Rules.Layer("Swift")))
            .Should().Throw<ArgumentException>().WithMessage("'Swift' is already picked for Gift of Boon.");
    }

    [Test]
    public void MessageNamesTheCopy()
    {
        var courier = Rules.CharacterWith("Boon", "Boon");

        courier.Invoking(c => c.Choose(c.Choices.Last()))
            .Should().Throw<ArgumentException>().WithMessage("Boon (2) asks for 1 Gift, not 0.");
    }

    [Test]
    public void FileWritesAListWithAnEntryForEachCopy()
    {
        var courier = Rules.CharacterWith("Boon", "Boon", "Boon");
        courier.Choose(courier.Choices.First(), Rules.Layer("Mighty"));
        courier.Choose(courier.Choices.Last(), Rules.Layer("Swift"));

        CharacterFile.Write(courier).Lines().Should().Equal("""
            base: Base
            layers:
              - Boon
              - Boon
              - Boon
            picks:
              Boon:
                - Gift: Mighty
                - {}
                - Gift: Swift
            """.Lines());

        var read = CharacterFile.Read(CharacterFile.Write(courier), Rules);
        read.Choices.Select(choice => string.Join(", ", read.Picks(choice).Select(pick => pick.Name)))
            .Should().Equal("Mighty", "", "Swift");
    }

    [Test]
    public void CopiesThatAnswerAlikeAreWrittenOnce()
    {
        var courier = Rules.CharacterWith("Boon", "Boon");
        courier.Choose(courier.Choices.First(), Rules.Layer("Mighty"));
        courier.Choose(courier.Choices.Last(), Rules.Layer("Mighty"));

        CharacterFile.Write(courier).Lines().Should().Equal("""
            base: Base
            layers:
              - Boon
              - Boon
            picks:
              Boon:
                Gift: Mighty
            """.Lines());
    }

    [Test]
    public void OneAnswerForALayerOnTheCharacterTwiceAnswersEveryCopy()
    {
        var courier = CharacterFile.Read("""
            base: Base
            layers: [Boon, Boon]
            picks:
              Boon:
                Gift: Mighty
            """, Rules);

        courier.Sheet["Grit"].Should().Be(2, "a file written before each copy kept its own answer reads as it did");
        courier.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void AnswerForACopyTheCharacterDoesNotHaveIsAnError()
    {
        var reading = () => CharacterFile.Read("""
            base: Base
            layers: [Boon]
            picks:
              Boon:
                - Gift: Mighty
                - Gift: Swift
            """, Rules);

        reading.Should().Throw<RuleFileException>()
            .WithMessage("character, line 6: no layer of the character asks for Gift of Boon (2).");
    }
}
