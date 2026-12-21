namespace AnyRpg.Tests;

/// <summary>What docs/rule-files.md says in "A layer that requires another".</summary>
public class RequiresTests
{
    private readonly Rulebook _rules = Rulebook.Parse("""
        name: Base
        choose:
          Training:
            pick: 1
            from: Squire
        ---
        name: Squire
        ---
        name: Oath
        ---
        name: Knight
        requires: Squire
        ---
        name: Paladin
        requires: [Squire, Oath]
        ---
        name: Banner
        stacks: true
        requires: Knight
        ---
        name: Order
        with:
          Squire:
            requires: Base
          Knight:
            requires: Oath
        """);

    // A knight without a squire: the Knight gives nothing of its own, and what comes with it gives all the same.
    private readonly Rulebook _knights = Rulebook.Parse("""
        name: Base
        sheet:
          Renown: 0
          Riding: 0
        ---
        name: Squire
        ---
        name: Banner
        sheet:
          Renown: { add: 1 }
        ---
        name: Pony
        ---
        name: Warhorse
        sheet:
          Riding: { add: 5 }
        ---
        name: Knight
        requires: Squire
        about:
          Motto: Faith and steel
        brings: Banner
        sheet:
          Renown: { add: 2 }
        features:
          Charge: You charge on horseback.
        checks:
          Knight needs Renown 5: Renown >= 5
        choose:
          Mount:
            pick: 1
            from: Steed
        adds_to:
          Steed: Warhorse
        with:
          Pony:
            sheet:
              Riding: { add: 1 }
            features:
              Jousting: You joust on a pony.
        ---
        name: Herald
        with:
          Knight:
            sheet:
              Renown: { add: 3 }
        ---
        name: Lance
        requires: Knight
        sheet:
          Renown: { add: 1 }
        """);

    [Test]
    public void LayerGivesNothingWhileWhatItRequiresIsNotThere()
    {
        var character = _knights.CharacterWith("Knight");

        character.Sheet.Explain("Renown").Select(step => step.Source).Should().Equal(["Base", "Knight: Banner"], "no line of the Knight");
        character.FeatureNames().Should().BeEmpty();
        character.FailedChecks().Should().Equal("Knight: Requires Squire");

        character.Add(_knights.Layer("Squire"));
        character.Sheet.Explain("Renown").Select(step => step.Source).Should().Equal("Base", "Knight", "Knight: Banner");
        character.FeatureNames().Should().Equal("Charge");
    }

    [Test]
    public void WhatComesWithTheLayerStays()
    {
        var character = _knights.CharacterWith("Knight");

        character.OpenChoices.Select(choice => choice.Name).Should().Equal(["Mount"], "its choice is still asked");
        character.Choose(character.ChoiceNamed("Mount"), _knights.Layer("Warhorse"));

        character.Sheet["Riding"].Should().Be(5, "the pick gives, and what the Knight adds to Steed is still offered");
        character.Sheet["Renown"].Should().Be(1, "the Banner it brings gives too");
        character.Sheet.About["Knight"]["Motto"].Should().Be("Faith and steel");
    }

    // They would read what the layer does not give.
    [Test]
    public void ChecksOfTheLayerAreNotAskedWhileItGivesNothing()
    {
        var character = _knights.CharacterWith("Knight");

        character.FailedChecks().Should().Equal("Knight: Requires Squire");

        character.Add(_knights.Layer("Squire"));
        character.FailedChecks().Should().Equal("Knight: Knight needs Renown 5");
    }

    // A part is the layer's own: it joins, and gives nothing either.
    [Test]
    public void PartsOfTheLayerGiveNothingEither()
    {
        var character = _knights.CharacterWith("Knight", "Pony");

        character.Sheet["Riding"].Should().Be(0);
        character.FeatureNames().Should().BeEmpty();

        character.Add(_knights.Layer("Squire"));
        character.Sheet["Riding"].Should().Be(1);
        character.FeatureNames().Should().Equal("Charge", "Jousting");
    }

    // The Knight is on the character, though it gives nothing: what waits for it joins, and what requires it has it.
    [Test]
    public void LayerThatGivesNothingIsStillOnTheCharacter()
    {
        var character = _knights.CharacterWith("Knight", "Herald", "Lance");

        character.Sheet["Renown"].Should().Be(5, "1 from the Banner, 3 from the Herald with Knight, 1 from the Lance");
        character.FailedChecks().Should().Equal("Knight: Requires Squire");
    }

    [Test]
    public void LayerIsListedWhileWhatItRequiresIsNotThere()
    {
        var character = new Character(_rules.Layer("Base"));
        character.Add(_rules.Layer("Knight"));

        character.FailedChecks().Should().Equal("Knight: Requires Squire");

        character.Add(_rules.Layer("Squire"));
        character.FailedChecks().Should().BeEmpty("the order in which the layers came does not matter");

        character.Remove(_rules.Layer("Squire"));
        character.FailedChecks().Should().Equal("Knight: Requires Squire");
    }

    [Test]
    public void OnlyWhatIsMissingOfAListIsListed()
    {
        var character = new Character(_rules.Layer("Base"));
        character.Add(_rules.Layer("Paladin"));
        character.Add(_rules.Layer("Oath"));

        character.FailedChecks().Should().Equal("Paladin: Requires Squire");
    }

    [Test]
    public void MissingLayersAreListedAfterTheChecksInTheOrderOfTheStack()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Renown: 0
            ---
            name: Squire
            ---
            name: Oath
            ---
            name: Paladin
            requires: [Squire, Oath]
            ---
            name: Knight
            requires: Squire
            ---
            name: Herald
            checks:
              Herald needs Renown 1: Renown >= 1
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Paladin"));
        character.Add(rules.Layer("Knight"));
        character.Add(rules.Layer("Herald"));

        character.FailedChecks().Should().Equal(
            "Herald: Herald needs Renown 1",
            "Paladin: Requires Squire",
            "Paladin: Requires Oath",
            "Knight: Requires Squire");
    }

    [Test]
    public void LayerPickedForAChoiceCounts()
    {
        var character = new Character(_rules.Layer("Base"));
        character.Add(_rules.Layer("Knight"));

        character.Choose(character.ChoiceNamed("Training"), _rules.Layer("Squire"));

        character.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void PartRequiresOnceItHasJoined()
    {
        var character = new Character(_rules.Layer("Base"));
        character.Add(_rules.Layer("Order"));
        character.Add(_rules.Layer("Squire"));

        character.FailedChecks().Should().BeEmpty("the base layer counts, and the part with Knight has not joined");

        character.Add(_rules.Layer("Knight"));
        character.FailedChecks().Should().Equal("Order with Knight: Requires Oath");
    }

    [Test]
    public void LayerThatStacksIsListedOnce()
    {
        var character = new Character(_rules.Layer("Base"));
        character.Add(_rules.Layer("Banner"));
        character.Add(_rules.Layer("Banner"));

        character.FailedChecks().Should().Equal("Banner: Requires Knight");
    }

    [Test]
    public void LevelCanRequireTheOneBefore()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Squire
            levels:
              1:
              2:
                requires: Squire 1
              3:
                requires: Squire 2
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Squire 1"));
        character.Add(rules.Layer("Squire 3"));

        character.FailedChecks().Should().Equal("Squire 3: Requires Squire 2");
    }

    // What a level counts is a line of the level: a level after a gap adds 1 to nothing.
    [Test]
    public void LevelThatLacksTheOneBeforeCountsNothing()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Squire
            counts: SquireLevel
            levels:
              1:
              2:
                requires: Squire 1
              3:
                requires: Squire 2
            """);
        var character = rules.CharacterWith("Squire 1", "Squire 3");

        character.Sheet["SquireLevel"].Should().Be(1);

        character.Add(rules.Layer("Squire 2"));
        character.Sheet["SquireLevel"].Should().Be(3);
    }

    [TestCase("name: Knight\nrequires: Squier", "rules, line 5: Knight requires 'Squier', which is no layer.")]
    [TestCase("name: Knight\nlevels:\n  1:\n  2:\n    requires: Knigt 1",
        "rules, line 8: Knight 2 requires 'Knigt 1', which is no layer.")]
    [TestCase("name: Knight\nrequires: Pages", "rules, line 5: Knight requires 'Pages', which is no layer.",
        Description = "a group is no layer")]
    public void RequiringNoLayerIsRejected(string content, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Squire
            groups: Pages
            ---
            {content}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }
}
