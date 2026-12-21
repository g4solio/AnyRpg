namespace AnyRpg.Tests;

/// <summary>What docs/rule-files.md says in "Parts that wait for another layer".</summary>
public class PartTests
{
    [Test]
    public void PartJoinsWithTheLayerItWaitsFor()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Armor: 0
              Riding: 0
            ---
            name: Knight
            ---
            name: Oath
            sheet:
              Armor: { add: 1 }
            with:
              Knight:
                sheet:
                  Armor: { add: 2 }
                choose:
                  Mount:
                    pick: 1
                    from: Horse
            ---
            name: Horse
            sheet:
              Riding: { add: 5 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Oath"));

        character.Sheet["Armor"].Should().Be(1, "the part waits for Knight");
        character.Choices.Should().BeEmpty("so does its choice");

        character.Add(rules.Layer("Knight"));

        character.Sheet["Armor"].Should().Be(3, "1 + 2 with Knight");
        character.Sheet.Explain("Armor").Select(step => step.Source).Should().Equal("Base", "Oath", "Oath with Knight");

        character.Choose(character.OpenChoices.Single(), rules.Layer("Horse"));
        character.Sheet["Riding"].Should().Be(5);
        character.Sheet.Explain("Riding").Last().Source.Should().Be("Oath with Knight: Horse");
    }

    [Test]
    public void PartJoinsAfterWhatWasPickedForTheLayerItWaitsFor()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Armor: 0
            ---
            name: Knight
            sheet:
              Armor: { add: 1 }
            choose:
              Order:
                pick: 1
                from: Oath
            ---
            name: Oath
            sheet:
              Armor: { add: 2 }
            with:
              Knight:
                sheet:
                  Armor: { add: 3 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Knight"));

        character.Choose(character.OpenChoices.Single(), rules.Layer("Oath"));

        character.Sheet.Explain("Armor").Select(step => step.Source)
            .Should().Equal("Base", "Knight", "Knight: Oath", "Oath with Knight");
    }

    // The purse is on the character once, so its part is too, however many coins the character has.
    [Test]
    public void PartJoinsOnceWhenTheLayerItWaitsForIsOnTheCharacterTwice()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Gold: 0
            ---
            name: Coin
            stacks: true
            ---
            name: Purse
            with:
              Coin:
                sheet:
                  Gold: 10
                features:
                  Full Purse: The purse holds coins.
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Purse"));
        character.Add(rules.Layer("Coin"));
        character.Add(rules.Layer("Coin"));

        character.Sheet["Gold"].Should().Be(10);
        character.FeatureNames().Should().Equal("Full Purse");
    }

    // A layer that stacks gives its sheet twice when the character has it twice, and so does its part.
    [Test]
    public void PartOfALayerOnTheCharacterTwiceJoinsTwice()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Gold: 0
            ---
            name: Purse
            ---
            name: Charm
            stacks: true
            with:
              Purse:
                sheet:
                  Gold: 1
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Charm"));
        character.Add(rules.Layer("Charm"));
        character.Add(rules.Layer("Purse"));

        character.Sheet["Gold"].Should().Be(2);
    }

    // Oath picks the horse in a part, and Pact brings it in one: either way the saddlebags wait for it.
    private const string RulesWithAHorseThatComesWithAPart = """
        name: Base
        sheet:
          Load: 6
        ---
        name: Rider
        ---
        name: Oath
        with:
          Rider:
            choose:
              Mount:
                pick: 1
                from: Horse
        ---
        name: Pact
        with:
          Rider:
            brings: Horse
        ---
        name: Horse
        ---
        name: Saddlebags
        with:
          Horse:
            sheet:
              Load: { add: 2 }
        """;

    [Test]
    public void PartWaitsForALayerPickedForTheChoiceOfAPart()
    {
        var rules = Rulebook.Parse(RulesWithAHorseThatComesWithAPart);
        var character = rules.CharacterWith("Rider", "Oath", "Saddlebags");
        character.Sheet["Load"].Should().Be(6, "the saddlebags wait for the horse");

        character.Choose(character.OpenChoices.Single(), rules.Layer("Horse"));

        character.Sheet["Load"].Should().Be(8, "6 + 2 with the horse");
        character.Sheet.Explain("Load").Select(step => step.Source).Should().Equal("Base", "Saddlebags with Horse");
    }

    [Test]
    public void PartWaitsForALayerThatAPartBrings()
    {
        var rules = Rulebook.Parse(RulesWithAHorseThatComesWithAPart);
        var character = rules.CharacterWith("Rider", "Pact", "Saddlebags");

        character.Sheet["Load"].Should().Be(8, "6 + 2 with the horse");
        character.Sheet.Explain("Load").Select(step => step.Source).Should().Equal("Base", "Saddlebags with Horse");
    }

    // Each part brings a layer whose own part waits for Knight: the stack is laid out until no more parts join.
    [Test]
    public void PartsOfLayersThatCameWithPartsJoinThreeLevelsDeep()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Rank: 0
            ---
            name: Knight
            ---
            name: Oath
            with:
              Knight:
                brings: Squire
                sheet:
                  Rank: { add: 1 }
            ---
            name: Squire
            with:
              Knight:
                brings: Page
                sheet:
                  Rank: { add: 10 }
            ---
            name: Page
            with:
              Knight:
                sheet:
                  Rank: { add: 100 }
            """);
        var character = rules.CharacterWith("Knight", "Oath");

        character.Sheet["Rank"].Should().Be(111);
        character.Sheet.Explain("Rank").Select(step => step.Source).Should().Equal(
            "Base", "Oath with Knight", "Squire with Knight", "Page with Knight");
    }

    [Test]
    public void PartThatBringsItsOwnLayerIsReportedWhenTheRulesAreRead()
    {
        var parsing = () => Rulebook.Parse("""
            name: Coin
            stacks: true
            with:
              Purse:
                brings: Coin
            ---
            name: Purse
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 5: Coin with Purse brings 'Coin', which leads back to Coin with Purse.");
    }

    // Each copy of Mirror has the part again, so a part that picked its own layer would join again in every layout.
    [Test]
    public void PartThatPicksItsOwnLayerIsRejected()
    {
        const string loop = "Mirror with Rider cannot pick 'Mirror' for Reflection: it leads back to Mirror with Rider.";
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Rider
            ---
            name: Mirror
            groups: Glass
            with:
              Rider:
                choose:
                  Reflection:
                    pick: 1
                    from: Glass
            ---
            name: Window
            groups: Glass
            """);
        var character = rules.CharacterWith("Rider", "Mirror");
        var reflection = character.OpenChoices.Single();

        character.Invoking(c => c.Choose(reflection, rules.Layer("Mirror")))
            .Should().Throw<ArgumentException>().WithMessage(loop);
        character.Invoking(c => c.Restore(reflection, rules.Layer("Mirror")))
            .Should().Throw<ArgumentException>().WithMessage(loop, "a saved file cannot make the loop either");

        character.Choose(reflection, rules.Layer("Window"));
        character.OpenChoices.Should().BeEmpty("the character still works after the refusals");
    }

    // A part joins once, after the first copy of the layer it waits for, so this ends with one coin more.
    [Test]
    public void PartThatBringsTheLayerItWaitsForJoinsOnce()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Gold: 0
            ---
            name: Coin
            stacks: true
            sheet:
              Gold: { add: 1 }
            ---
            name: Purse
            with:
              Coin:
                brings: Coin
            """);
        var character = rules.CharacterWith("Purse", "Coin");

        character.Sheet["Gold"].Should().Be(2);
        character.Sheet.Explain("Gold").Select(step => step.Source).Should().Equal("Base", "Coin", "Purse with Coin: Coin");
    }

    [Test]
    public void PartThatWaitsForNoLayerIsReportedWhenTheRulesAreRead()
    {
        var parsing = () => Rulebook.Parse("""
            name: Oath
            with:
              Knigth:
                sheet:
                  Armor: { add: 2 }
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: Oath has a part with 'Knigth', which is no layer.");
    }
}
