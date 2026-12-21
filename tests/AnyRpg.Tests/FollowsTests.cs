namespace AnyRpg.Tests;

/// <summary>What docs/rule-files.md says in "Levels that follow a value".</summary>
public class FollowsTests
{
    // A guild pays by rank. The squires and the scribes both count in the rank, and the pay follows it.
    private readonly Rulebook _rules = Rulebook.Parse("""
        name: Base
        brings: Pay
        sheet:
          Rank: 0
          Mounted: 0
        ---
        name: Pay
        follows: Rank
        levels:
          1:
            sheet:
              Coins: { at_least: 2 }
            features:
              Purse: The guild pays you {Coins} coins a week.
          3:
            sheet:
              Coins: { at_least: 5 }
              Fodder: { at_least: 1, if: Mounted == 1 }
            features:
              Seat: You sit at the table of the guild.
              Stable:
                text: The guild feeds your horse.
                if: Mounted == 1
        ---
        name: Squire
        counts: Rank
        levels:
          1:
          2:
        ---
        name: Scribe
        counts: Rank
        levels:
          1:
        ---
        name: Horse
        sheet:
          Mounted: { at_least: 1 }
        """);

    private Character _character = null!;

    [SetUp]
    public void Character()
    {
        _character = new Character(_rules.Layer("Base"));
    }

    [Test]
    public void LevelCountsOnceTheValueReachesIt()
    {
        _character.Sheet.Defines("Coins").Should().BeFalse("rank 0 reaches no level");

        _character.Add(_rules.Layer("Squire 1"));
        _character.Sheet["Coins"].Should().Be(2);

        _character.Add(_rules.Layer("Squire 2"));
        _character.Sheet["Coins"].Should().Be(2, "no level is written for rank 2");

        _character.Add(_rules.Layer("Scribe 1"));
        _character.Sheet["Coins"].Should().Be(5, "two layers count in the rank: 2 + 1");

        _character.Remove(_rules.Layer("Scribe 1"));
        _character.Sheet["Coins"].Should().Be(2, "the level goes when the rank drops");
    }

    [Test]
    public void StepsNameTheLevel()
    {
        RiseTo(3);

        var steps = _character.Sheet.Explain("Coins");

        steps.Select(step => step.Source).Should().Equal("Base: Pay: Pay 1", "Base: Pay: Pay 3");
        steps.Last().Reads.Should().Equal("Rank");
    }

    [Test]
    public void FeatureOfALevelShowsOnceTheValueReachesIt()
    {
        _character.FeatureNames().Should().BeEmpty();

        RiseTo(1);
        _character.FeatureNames().Should().Equal("Purse");
        _character.DescriptionOf("Purse").Should().Be("The guild pays you 2 coins a week.");

        RiseTo(3);
        _character.FeatureNames().Should().Equal("Purse", "Seat");
    }

    [Test]
    public void LineAndFeatureKeepTheConditionOfTheirOwn()
    {
        _character.Add(_rules.Layer("Horse"));
        RiseTo(2);
        _character.Sheet.Defines("Fodder").Should().BeFalse("a horse, and not the rank yet");
        _character.FeatureNames().Should().NotContain("Stable");

        RiseTo(3);
        _character.Sheet["Fodder"].Should().Be(1);
        _character.FeatureNames().Should().Contain("Stable");

        _character.Remove(_rules.Layer("Horse"));
        _character.Sheet.Defines("Fodder").Should().BeFalse("the rank, and no horse");
        _character.FeatureNames().Should().NotContain("Stable");
    }

    [Test]
    public void ConditionOfItsOwnIsNotAskedBeforeTheValueReachesTheLevel()
    {
        // Coins is on the sheet from rank 1 only, and the conditions of that level read it.
        var rules = Rulebook.Parse("""
            name: Base
            brings: Pay
            sheet:
              Rank: 0
            ---
            name: Pay
            follows: Rank
            levels:
              1:
                sheet:
                  Coins: 2
                  Tips: { at_least: 1, if: Coins > 0 }
                features:
                  Purse: { text: You carry a purse., if: Coins > 0 }
            ---
            name: Squire
            counts: Rank
            levels:
              1:
            """);
        var character = new Character(rules.Layer("Base"));

        character.Sheet.Defines("Tips").Should().BeFalse("at rank 0 nothing reads the coins that are not there");
        character.FeatureNames().Should().BeEmpty();

        character.Add(rules.Layer("Squire 1"));
        character.Sheet["Tips"].Should().Be(1);
        character.FeatureNames().Should().Equal("Purse");
    }

    // The level waits for the rank before its own condition is asked, and a mistake names that condition alone.
    [Test]
    public void ConditionOfItsOwnThatCannotBeWorkedOutIsReportedAtItsLine()
    {
        var rules = Rulebook.Parse("""
            name: Base
            brings: Pay
            sheet:
              Rank: 1
            ---
            name: Pay
            follows: Rank
            levels:
              1:
                sheet:
                  Coins:
                    at_least: 2
                    if: Rank + 'one' > 0
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet).Should().Throw<RuleFileException>()
            .WithMessage("rules, line 13: 'Rank + 'one' > 0' cannot be worked out: *");
    }

    // The wait for the rank is written nowhere, so the line is shown without it.
    [Test]
    public void LineIsShownAsItIsWritten()
    {
        var rules = Rulebook.Parse("""
            name: Base
            brings: Pay
            sheet:
              Rank: 1
            ---
            name: Pay
            follows: Rank
            levels:
              1:
                sheet:
                  Coins: { at_least: 2 + Bonus, if: Rank > 0 }
            ---
            name: Guild
            sheet:
              Bonus: 1
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet).Should().Throw<UndefinedValueException>()
            .WithMessage("Base: Pay: Pay 1 (Coins: at_least 2 + Bonus if Rank > 0) reads 'Bonus', which nothing defines.");
    }

    [Test]
    public void ValueNamedLikeANumberIsFollowedAsAValue()
    {
        var rules = Rulebook.Parse("""
            name: Base
            brings: Pay
            sheet:
              1: 0
            ---
            name: Pay
            follows: 1
            levels:
              1:
                sheet:
                  Coins: { at_least: 2 }
            ---
            name: Promotion
            sheet:
              1: { add: 1 }
            """);
        var character = new Character(rules.Layer("Base"));

        character.Sheet.Defines("Coins").Should().BeFalse("the value named 1 is 0, whatever the number 1 is");

        character.Add(rules.Layer("Promotion"));
        character.Sheet["Coins"].Should().Be(2);
    }

    [Test]
    public void LayerBringsTheLevelsThatAreWritten()
    {
        _rules.Layer("Pay").Brings.Select(level => level.Name).Should().Equal("Pay 1", "Pay 3");

        var missing = () => _rules.Layer("Pay 2");
        missing.Should().Throw<KeyNotFoundException>("a level the file skips is no layer: nothing waits for it");
    }

    [Test]
    public void ValueHasToBeOnTheSheetOfWhoHasTheLevels()
    {
        var rules = Rulebook.Parse("""
            name: Base
            brings: Pay
            ---
            name: Pay
            follows: Rank
            levels:
              1:
                sheet:
                  Coins: { at_least: 2 }
            ---
            name: Squire
            counts: Rank
            levels:
              1:
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet).Should().Throw<UndefinedValueException>()
            .WithMessage("Base: Pay: Pay 1 (Coins: at_least 2) reads 'Rank', which nothing defines.");

        character.Add(rules.Layer("Squire 1"));
        character.Sheet["Coins"].Should().Be(2);
    }

    [TestCase("name: Pay\nfollows: Rank",
        "rules, line 6: 'follows' goes only next to 'levels'.")]
    [TestCase("name: Pay\nfollows: Rank\ncounts: Weeks\nlevels:\n  1:",
        "rules, line 6: levels that follow a value count nothing: 'follows' and 'counts' do not go together.")]
    [TestCase("name: Pay\nfollows: Rnk\nlevels:\n  1:",
        "rules, line 6: Pay follows 'Rnk', which no layer defines.")]
    [TestCase("name: Pay\nfollows: Rank + 1\nlevels:\n  1:",
        "rules, line 6: Pay follows 'Rank + 1', which no layer defines.", Description = "a value, not a formula")]
    [TestCase("name: Pay\nfollows: Rank\nlevels:\n  1:\n    requires: Base",
        "rules, line 9: unknown key 'requires'; expected one of: sheet, features.",
        Description = "nobody takes such a level, so it asks and brings nothing")]
    public void MistakeIsRejected(string content, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            sheet:
              Rank: 0
            ---
            {content}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    // Every level of a squire or a scribe counts 1 in the rank.
    private void RiseTo(int rank)
    {
        string[] levels = ["Squire 1", "Squire 2", "Scribe 1"];

        foreach (var level in levels.Take(rank).Skip((int)_character.Sheet["Rank"]))
            _character.Add(_rules.Layer(level));
    }
}
