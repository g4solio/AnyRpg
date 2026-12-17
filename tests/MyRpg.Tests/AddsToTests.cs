namespace MyRpg.Tests;

/// <summary>What docs/rule-files.md says in "A group a layer adds to".</summary>
public class AddsToTests
{
    private const string Rules = """
        name: Base
        sheet:
          Faith: 0
        ---
        name: Priest
        levels:
          1:
            adds_to:
              Prayer Book: First Prayer
            choose:
              Prayers:
                pick: 2
                from: Prayer Book
              Order:
                pick: 1
                from: Order
          2:
            requires: Priest 1
            adds_to:
              Prayer Book: Second Prayer
        ---
        name: Blessing
        groups: First Prayer
        ---
        name: Ward
        groups: First Prayer
        ---
        name: Miracle
        groups: Second Prayer
        ---
        name: Vigil
        ---
        name: Hermit
        groups: Order
        adds_to:
          Prayer Book: Vigil
        ---
        name: Wanderer
        groups: Order
        """;

    private readonly Rulebook _rules = Rulebook.Parse(Rules);

    [Test]
    public void ChoiceOffersWhatTheLayersOfTheCharacterAddToItsGroup()
    {
        var priest = Priest(1);
        Offered(priest).Should().Equal("Blessing", "Ward");

        priest.Add(_rules.Layer("Priest 2"));
        Offered(priest).Should().Equal("Blessing", "Ward", "Miracle");

        priest.Choose(priest.ChoiceNamed("Order"), _rules.Layer("Hermit"));
        Offered(priest).Should().Equal(["Blessing", "Ward", "Miracle", "Vigil"], "a picked layer adds too");
    }

    [Test]
    public void WhatIsNotAddedYetIsNotOffered()
    {
        var priest = Priest(1);
        var prayers = priest.ChoiceNamed("Prayers");

        priest.Invoking(p => p.Choose(prayers, _rules.Layer("Blessing"), _rules.Layer("Miracle")))
            .Should().Throw<ArgumentException>().WithMessage("Priest 1 does not offer 'Miracle' for Prayers.");

        priest.Add(_rules.Layer("Priest 2"));
        priest.Choose(prayers, _rules.Layer("Blessing"), _rules.Layer("Miracle"));
        priest.OpenChoices.Select(choice => choice.Name).Should().Equal("Order");
    }

    // The answer stays, as any answer that no longer fits: the choice is open, and a saved character loads.
    [Test]
    public void PickOfALayerTakenOffOpensTheChoice()
    {
        var priest = Priest(2);
        priest.Choose(priest.ChoiceNamed("Prayers"), _rules.Layer("Blessing"), _rules.Layer("Miracle"));

        priest.Remove(_rules.Layer("Priest 2"));

        priest.OpenChoices.Select(choice => choice.Name).Should().Contain("Prayers");
        var copy = CharacterFile.Read(CharacterFile.Write(priest), _rules);
        copy.Picks(copy.ChoiceNamed("Prayers")).Select(pick => pick.Name).Should().Equal("Blessing", "Miracle");
        copy.OpenChoices.Select(choice => choice.Name).Should().Contain("Prayers");
    }

    // A saved character lists its answers in any order: the pick that adds Vigil can come after the answer that holds it.
    [Test]
    public void AnswerCanComeBeforeThePickThatAddsToItsGroup()
    {
        var priest = CharacterFile.Read("""
            base: Base
            layers: [Priest 1]
            picks:
              Priest 1:
                Prayers: [Blessing, Vigil]
                Order: Hermit
            """, _rules);

        priest.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void SavedPickThatNoLayerCanAddIsRefused()
    {
        var reading = () => CharacterFile.Read("""
            base: Base
            layers: [Priest 1]
            picks:
              Priest 1:
                Prayers: [Blessing, Wanderer]
            """, _rules);

        reading.Should().Throw<RuleFileException>()
            .WithMessage("character, line 5: Priest 1 does not offer 'Wanderer' for Prayers.");
    }

    // A group that only adds_to fills can be added to another one, which a choice offers.
    [Test]
    public void GroupCanBeAddedToAnother()
    {
        var rules = Rulebook.Parse(Rules + """

            ---
            name: Hermitage
            adds_to:
              Prayer Book: Hermit Prayer
              Hermit Prayer: Vigil
            """);
        var priest = new Character(rules.Layer("Base"));
        priest.Add(rules.Layer("Priest 1"));
        priest.Add(rules.Layer("Hermitage"));

        rules.Options(priest.ChoiceNamed("Prayers")).Select(option => option.Name).Should().Equal("Blessing", "Ward", "Vigil");
    }

    // A program can walk the choices and answer them on the way: what it walks stays as it was read.
    [Test]
    public void ChoicesAreWorkedOutWhenTheyAreRead()
    {
        var priest = Priest(1);
        var choices = priest.Choices;

        priest.Choose(priest.ChoiceNamed("Order"), _rules.Layer("Hermit"));
        priest.Choose(priest.ChoiceNamed("Prayers"), _rules.Layer("Blessing"), _rules.Layer("Vigil"));

        _rules.Options(choices.Single(choice => choice.Name == "Prayers")).Select(option => option.Name)
            .Should().Equal(["Blessing", "Ward"], "Hermit was not picked yet when the choices were read");
    }

    // Choose sees the choice before its answer, so what the answer adds is not on offer for it.
    [Test]
    public void PickDoesNotPutItselfOnOfferForItsOwnChoice()
    {
        var rules = Rulebook.Parse("""
            name: Base
            choose:
              Spell:
                pick: 1
                from: Common Spell
            ---
            name: Spark
            groups: Common Spell
            ---
            name: Wish
            adds_to:
              Common Spell: Wish
            """);
        var character = CharacterFile.Read("""
            base: Base
            picks:
              Base:
                Spell: Wish
            """, rules);
        var spell = character.ChoiceNamed("Spell");

        character.OpenChoices.Select(choice => choice.Name).Should().Equal("Spell");
        rules.Options(spell).Select(option => option.Name).Should().Equal("Spark");
        character.Invoking(c => c.Choose(spell, rules.Layer("Wish")))
            .Should().Throw<ArgumentException>().WithMessage("Base does not offer 'Wish' for Spell.");
    }

    [TestCase("Prayer Bok: First Prayer", "rules, line 9: Priest 1 adds to 'Prayer Bok', which no choice offers.")]
    [TestCase("Prayer Bok: []", "rules, line 9: Priest 1 adds to 'Prayer Bok', which no choice offers.")]
    [TestCase("Prayer Bok: Prayer Bok", "rules, line 9: Priest 1 adds to 'Prayer Bok', which no choice offers.",
        Description = "a group added to itself")]
    [TestCase("Prayer Bok: Hymn Bok\n      Hymn Bok: Prayer Bok",
        "rules, line 9: Priest 1 adds to 'Prayer Bok', which no choice offers.",
        Description = "two groups added to each other, and to no group a choice offers")]
    [TestCase("Prayer Book: First Prayr",
        "rules, line 9: Priest 1 adds 'First Prayr' to Prayer Book, which is no layer and no group.")]
    public void MistakeInAddsToIsRefused(string line, string problem)
    {
        var reading = () => Rulebook.Parse(Rules.Replace("Prayer Book: First Prayer", line));

        reading.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    private Character Priest(int level) => new Character(_rules.Layer("Base")).WithLevels(_rules, "Priest", level);

    private IEnumerable<string> Offered(Character priest) =>
        _rules.Options(priest.ChoiceNamed("Prayers")).Select(option => option.Name);
}
