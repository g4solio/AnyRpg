namespace MyRpg.Tests;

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
            checks:
              Knight needs Renown 1: Renown >= 1
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Paladin"));
        character.Add(rules.Layer("Knight"));

        character.FailedChecks().Should().Equal(
            "Knight: Knight needs Renown 1",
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
