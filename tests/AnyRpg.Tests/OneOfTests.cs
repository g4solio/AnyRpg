namespace AnyRpg.Tests;

/// <summary>What docs/rule-files.md says in "One of a list".</summary>
public class OneOfTests
{
    // A courier's pass, which any of three guilds can stamp.
    private static readonly Rulebook Rules = Rulebook.Parse("""
        name: Base
        sheet:
          Stamps: 0
        ---
        name: Carters
        ---
        name: Boatmen
        ---
        name: Riders
        ---
        name: Guild Pass
        requires: { one_of: [Carters, Boatmen, Riders] }
        sheet:
          Stamps: { add: 1 }
        ---
        name: Toll Waiver
        requires: { one_of: [Carters, Boatmen] }
        ---
        name: Ferry Pass
        requires: { one_of: [Boatmen] }
        ---
        name: Night Pass
        requires: Guild Pass
        """);

    [TestCase("Boatmen")]
    [TestCase("Riders", "Carters")]
    public void OneOfTheListIsEnough(params string[] guilds)
    {
        Rules.CharacterWith([.. guilds, "Guild Pass"]).FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void PassGivesNothingWithoutAnyOfTheList()
    {
        Rules.CharacterWith("Guild Pass").Sheet["Stamps"].Should().Be(0);

        Rules.CharacterWith("Riders", "Guild Pass").Sheet["Stamps"].Should().Be(1);
    }

    [Test]
    public void FailedCheckNamesTheWholeList()
    {
        Rules.CharacterWith("Guild Pass", "Toll Waiver", "Ferry Pass", "Night Pass").FailedChecks().Should().Equal(
            "Guild Pass: Requires Carters, Boatmen or Riders",
            "Toll Waiver: Requires Carters or Boatmen",
            "Ferry Pass: Requires Boatmen");
    }

    [Test]
    public void ListCanHoldOneOfNextToTheLayersItNeedsAll()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Squire
            ---
            name: Iron Oath
            ---
            name: Silver Oath
            ---
            name: Knight
            requires: [Squire, { one_of: [Iron Oath, Silver Oath] }]
            """);

        rules.CharacterWith("Knight").FailedChecks().Should().Equal(
            "Knight: Requires Squire",
            "Knight: Requires Iron Oath or Silver Oath");
        rules.CharacterWith("Silver Oath", "Knight").FailedChecks().Should().Equal("Knight: Requires Squire");
        rules.CharacterWith("Squire", "Silver Oath", "Knight").FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void ListHoldsOnlyOneOneOf()
    {
        var parsing = () => Rulebook.Parse("""
            name: Carters
            ---
            name: Boatmen
            ---
            name: Guild Pass
            requires:
              - { one_of: [Carters, Boatmen] }
              - { one_of: [Boatmen] }
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 8: Guild Pass requires a second 'one_of': a list holds only one.");
    }

    [Test]
    public void LayerMadeInCSharpRequiresOneOfAList()
    {
        var sheet = SheetEngine.Settle(
        [
            new Layer("Base", []),
            new Layer("Guild Pass", []) { RequiresOneOf = ["Carters", "Boatmen"] },
        ]);

        sheet.FailedChecks.Select(check => (check.Name, check.Source)).Should().Equal(("Requires Carters or Boatmen", "Guild Pass"));
    }

    [TestCase("{ one_of: [Carters, Smugglers] }", "rules, line 6: Guild Pass requires 'Smugglers', which is no layer.")]
    [TestCase("[Smugglers, { one_of: [Carters] }]", "rules, line 6: Guild Pass requires 'Smugglers', which is no layer.",
        Description = "next to a one_of")]
    [TestCase("{ one_of: [] }", "rules, line 6: Guild Pass requires one of an empty list.")]
    [TestCase("{ any_of: [Carters] }", "rules, line 6: unknown key 'any_of'; expected one of: one_of.")]
    [TestCase("{ }", "rules, line 6: 'one_of' is missing.")]
    public void ListMustNameLayers(string requires, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            ---
            name: Carters
            ---
            name: Guild Pass
            requires: {requires}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }
}
