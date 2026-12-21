namespace AnyRpg.Tests;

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
        ---
        name: Shrine
        choose:
          Blessing:
            pick: 1
            from: [Boon]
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
    public void CopyTakenOffForgetsOnlyItsOwnAnswer()
    {
        var courier = Rules.CharacterWith("Boon", "Boon");
        courier.Choose(courier.Choices.First(), Rules.Layer("Mighty"));
        courier.Choose(courier.Choices.Last(), Rules.Layer("Swift"));

        courier.Remove(Rules.Layer("Boon"));
        courier.Add(Rules.Layer("Boon"));

        courier.Picks(courier.Choices.First()).Select(pick => pick.Name)
            .Should().Equal(["Mighty"], "the first boon still asks for its gift");
        courier.OpenChoices.Select(choice => choice.AskedBy).Should().Equal(["Boon (2)"], "the second boon asks again");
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
    public void PickThatLeadsBackThroughAnyCopyIsRefused()
    {
        // A shrine grants a boon, and a boon's gift can be a shrine: here the second boon's.
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Boon
            stacks: true
            choose:
              Gift:
                pick: 1
                from: [Mighty, Shrine]
            ---
            name: Mighty
            stacks: true
            ---
            name: Shrine
            choose:
              Blessing:
                pick: 1
                from: [Boon]
            """);
        var courier = rules.CharacterWith("Boon", "Boon");
        courier.Choose(courier.Choices.First(), rules.Layer("Mighty"));
        courier.Choose(courier.Choices.Last(), rules.Layer("Shrine"));

        courier.Invoking(c => c.Choose(c.Choices.Single(choice => choice.Source == "Shrine"), rules.Layer("Boon")))
            .Should().Throw<ArgumentException>().WithMessage("Shrine cannot pick 'Boon' for Blessing: it leads back to Shrine.");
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
    public void CopiesThatAnswerAlikeHaveAnEntryEach()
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
                - Gift: Mighty
                - Gift: Mighty
            """.Lines(), "a boon added to the file later asks for its own gift");
    }

    [Test]
    public void LayerWithNoAnswerYetIsNotWritten()
    {
        CharacterFile.Write(Rules.CharacterWith("Boon")).Should().NotContain("picks:");
        CharacterFile.Write(Rules.CharacterWith("Boon", "Boon")).Should().NotContain("picks:", "no copy has an answer to keep");
    }

    [Test]
    public void LayerOnTheCharacterOnceIsWrittenWithoutTheList()
    {
        var courier = Rules.CharacterWith("Boon");
        courier.Choose(courier.Choices.Single(), Rules.Layer("Mighty"));

        CharacterFile.Write(courier).Lines().Should().Equal("""
            base: Base
            layers:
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
        CharacterFile.Write(courier).Lines().Should().EndWith("""
              Boon:
                - Gift: Mighty
                - Gift: Mighty
            """.Lines(), "written again, it has the list");
    }

    [Test]
    public void OneAnswerForALayerAlsoAnswersTheCopyAnotherPickBrings()
    {
        var courier = CharacterFile.Read("""
            base: Base
            layers: [Shrine, Boon]
            picks:
              Shrine:
                Blessing: Boon
              Boon:
                Gift: Mighty
            """, Rules);

        courier.Sheet["Grit"].Should().Be(2, "the boon the shrine picks answers as the boon of the layers");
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
