namespace MyRpg.Tests;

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
