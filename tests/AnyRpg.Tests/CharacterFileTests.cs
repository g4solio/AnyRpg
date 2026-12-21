namespace AnyRpg.Tests;

/// <summary>A character written as text and read back: docs/rule-files.md, "Character files".</summary>
public class CharacterFileTests
{
    private Rulebook _rules = null!;
    private Character _priest = null!;

    [SetUp]
    public void Priest()
    {
        _rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 0
              Wisdom: 0
              Stealth: 0
            ---
            name: Priest
            counts: [Level, PriestLevel]
            levels:
              1:
                choose:
                  Prayers:
                    pick: PriestLevel + 1
                    from: Prayer
                  Calling:
                    pick: 1
                    from: Scout
              2:
            ---
            name: Bless
            groups: Prayer
            ---
            name: Light
            groups: Prayer
            ---
            name: Guidance
            groups: Prayer
            ---
            name: Scout
            choose:
              Training:
                pick: 1
                from: Stealth Training
            ---
            name: Stealth Training
            sheet:
              Stealth: { add: 2 }
            ---
            name: Lantern
            stacks: true
            """);
        _priest = new Character(_rules.Layer("Base"));
        _priest.Set("Wisdom", 15);
        _priest.Add(_rules.Layer("Priest 1"));
        _priest.Choose(_priest.ChoiceNamed("Prayers"), _rules.Layer("Bless"), _rules.Layer("Light"));
        _priest.Choose(_priest.ChoiceNamed("Calling"), _rules.Layer("Scout"));
        _priest.Choose(_priest.ChoiceNamed("Training"), _rules.Layer("Stealth Training"));
    }

    [Test]
    public void CharacterIsWrittenAsWhatThePlayerDecided()
    {
        _priest.Describe("Name", "Brena");
        _priest.Set("Wisdom", 15.5);
        _priest.Add(_rules.Layer("Lantern"));
        _priest.Add(_rules.Layer("Lantern"));

        CharacterFile.Write(_priest).Lines().Should().Equal("""
            base: Base
            about:
              Name: Brena
            values:
              Wisdom: 15.5
            layers:
              - Priest 1
              - Lantern
              - Lantern
            picks:
              Priest 1:
                Prayers:
                  - Bless
                  - Light
                Calling: Scout
              Scout:
                Training: Stealth Training
            """.Lines());
    }

    [Test]
    public void CharacterWithNoDecisionIsOnlyItsBase()
    {
        var text = CharacterFile.Write(new Character(_rules.Layer("Base")));

        text.Lines().Should().Equal("base: Base");
        CharacterFile.Read(text, _rules).Sheet["Wisdom"].Should().Be(0);
    }

    [Test]
    public void CharacterReadBackIsTheSame()
    {
        var text = CharacterFile.Write(_priest);

        var copy = CharacterFile.Read(text, _rules);

        copy.Sheet["Wisdom"].Should().Be(15);
        copy.Sheet["Stealth"].Should().Be(2, "Scout was picked, and Stealth Training for it");
        copy.OpenChoices.Should().BeEmpty();
        CharacterFile.Write(copy).Should().Be(text);
    }

    [TestCase("Brena")]
    [TestCase("Brena: the tall")]
    [TestCase("42")]
    [TestCase("true")]
    [TestCase("~")]
    [TestCase("# no comment")]
    [TestCase("- no list")]
    [TestCase("'single' and \"double\"")]
    [TestCase("  kept with its spaces  ")]
    [TestCase("Born in the hills.\nLeft at sixteen.")]
    [TestCase("ends with a line\n")]
    [TestCase("ends with an empty line\n\n")]
    [TestCase(" starts with a space\nand goes on")]
    [TestCase("a line that ends with a space \nand goes on")]
    public void TextAboutTheCharacterIsReadBackAsItWasWritten(string text)
    {
        _priest.Describe("Story", text);

        var copy = CharacterFile.Read(CharacterFile.Write(_priest), _rules);

        copy.About["Story"].Should().Be(text);
    }

    // A line added under the last one of a text written after a > would join the line above.
    [Test]
    public void TextOfSeveralLinesIsWrittenAfterABar()
    {
        var character = new Character(_rules.Layer("Base"));
        character.Describe("Story", "Born in the hills.\nLeft at sixteen.\n");

        CharacterFile.Write(character).Lines().Should().Equal("""
            base: Base
            about:
              Story: |
                Born in the hills.
                Left at sixteen.
            """.Lines(), "a person writes a text of several lines after a |, as docs/rule-files.md says");
    }

    [Test]
    public void ChampionReadBackHasTheSameSheet()
    {
        var rules = TestRulebook.Dnd5e();
        var champion = TestCharacters.Dnd5e("Fighter", 10);
        champion.Set("Strength", 16);
        champion.Set("Dexterity", 12);
        champion.Add(rules.Layer("Dwarf"));
        champion.Add(rules.Layer("Chain Mail"));
        champion.Choose(champion.ChoiceNamed("Subrace"), rules.Layer("Hill Dwarf"));
        champion.Choose(champion.ChoiceNamed("Fighting Style"), rules.Layer("Defense Fighting Style"));
        champion.Choose(champion.ChoiceNamed("Martial Archetype"), rules.Layer("Champion"));
        champion.Choose(champion.ChoiceNamed("Additional Fighting Style"), rules.Layer("Archery Fighting Style"));
        champion.Choose(
            champion.Choices.Single(choice => choice.Source == "Fighter 4"),
            rules.Layer("Strength +1"), rules.Layer("Strength +1"));

        var copy = CharacterFile.Read(CharacterFile.Write(champion), rules);

        copy.Sheet.Numbers().Should().Equal(champion.Sheet.Numbers());
        copy.FeatureNames().Should().Equal(champion.FeatureNames());
        Open(copy).Should().Equal(Open(champion)).And.Contain("Fighter 6: Ability Score Improvement");
    }

    [Test]
    public void AnswerThatNoLongerFitsIsReadBackAsItIs()
    {
        _priest.Add(_rules.Layer("Priest 2"));
        Open(_priest).Should().Equal(["Priest 1: Prayers"], "it asks for one more now");

        var copy = CharacterFile.Read(CharacterFile.Write(_priest), _rules);

        Open(copy).Should().Equal("Priest 1: Prayers");
        copy.Picks(copy.ChoiceNamed("Prayers")).Select(pick => pick.Name)
            .Should().Equal(["Bless", "Light"], "the earlier picks stay until the player answers again");
    }

    // The file writes only the answers the character's layers ask, so a layer taken off takes its answers with it.
    [Test]
    public void LayerTakenOffAndAddedAgainAsksWhatItWouldAfterASave()
    {
        _priest.Remove(_rules.Layer("Priest 1"));
        var copy = CharacterFile.Read(CharacterFile.Write(_priest), _rules);

        _priest.Add(_rules.Layer("Priest 1"));
        copy.Add(_rules.Layer("Priest 1"));

        Open(_priest).Should().Equal(Open(copy)).And.Equal("Priest 1: Prayers", "Priest 1: Calling");
        (_priest.Sheet["Stealth"], copy.Sheet["Stealth"]).Should().Be((0, 0), "Scout and its training went with Priest 1");
    }

    [Test]
    public void AnswerHoldingALayerTheCharacterAlsoListsIsReadAsItIs()
    {
        var priest = CharacterFile.Read("""
            base: Base
            layers:
              - Priest 1
              - Bless
            picks:
              Priest 1:
                Prayers: [Bless, Light]
            """, _rules);

        Open(priest).Should().Equal(
            ["Priest 1: Prayers", "Priest 1: Calling"],
            "Bless is on the character twice, and the player says which one goes");
    }

    [Test]
    public void AnswerCanComeBeforeTheOneThatBringsItsQuestion()
    {
        var priest = CharacterFile.Read("""
            base: Base
            layers:
              - Priest 1
            picks:
              Scout:
                Training: Stealth Training
              Priest 1:
                Calling: Scout
            """, _rules);

        priest.Sheet["Stealth"].Should().Be(2);
        Open(priest).Should().Equal("Priest 1: Prayers");
    }

    [Test]
    public void ValueTypedInIsReadWhenAnyLayerOfTheRulesGivesIt()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Lantern
            sheet:
              Light: 1
            ---
            name: Priest
            counts: PriestLevel
            levels:
              1:
            """);

        var character = CharacterFile.Read("""
            base: Base
            values:
              Light: 2
              PriestLevel: 3
            """, rules);

        character.Sheet["Light"].Should().Be(2, "Lantern gives it, though the character has no Lantern");
        character.Sheet["PriestLevel"].Should().Be(3, "the levels of Priest count it, though the character has none");
    }

    [TestCase("", "character, line 1: expected one character.")]
    [TestCase("base: Base\n---\nbase: Base", "character, line 1: expected one character.")]
    [TestCase("base: Base\n---", "character, line 3: a file must not end with ---.")]
    [TestCase("layers: [Priest 1]", "character, line 1: 'base' is missing.")]
    [TestCase("base: Bse", "character, line 1: 'Bse' is no layer.")]
    [TestCase("base: Base\nlayers: [Priest 1\npicks:\n  Priest 1:\n    Calling: Scout",
        "character, line 3: a '[' or '{' above is still open here: close it, or indent this line more.")]
    [TestCase("base: Base\nabout:\n  Name: !<> Brena",
        "character, line 3: a '!' at the start of a text makes a YAML tag, and this one cannot be read: " +
        "put the text in quotes.")]
    [TestCase("base: Base\nvalue: 1",
        "character, line 2: unknown key 'value'; expected one of: base, about, values, layers, picks.")]
    [TestCase("base: Base\nabout:\n  Name: [Brena, the tall]", "character, line 3: expected a value here.")]
    [TestCase("base: Base\nabout:\n  Name: ' '", "character, line 3: expected a value here.")]
    [TestCase("base: Base\nvalues:\n  ' ': 5", "character, line 3: expected a value here.")]
    [TestCase("base: Base\nvalues:\n  Wisdom: high", "character, line 3: expected a number here.")]
    [TestCase("base: Base\nvalues:\n  Wisdom: NaN", "character, line 3: expected a number here.")]
    [TestCase("base: Base\nvalues:\n  Wisdom: 15\n  Wisdon: 15", "character, line 4: no layer defines 'Wisdon'.")]
    [TestCase("base: Base\nlayers:\n  - Priset 1", "character, line 3: 'Priset 1' is no layer.")]
    [TestCase("base: Base\nlayers:\n  - Priest 1\n  - Priest 1",
        "character, line 4: 'Priest 1' is already on the character, and it does not stack.")]
    [TestCase("base: Base\nlayers:\n  - Base",
        "character, line 3: 'Base' is already on the character, and it does not stack.")]
    [TestCase("base: Base\nlayers: [Priest 1]\npicks:\n  Priest 1:\n    Calling: Scuot",
        "character, line 5: 'Scuot' is no layer.")]
    [TestCase("base: Base\nlayers: [Priest 1]\npicks:\n  Priest 1:\n    Calling: Bless",
        "character, line 5: Priest 1 does not offer 'Bless' for Calling.")]
    [TestCase("base: Base\nlayers: [Priest 1]\npicks:\n  Priest 1:\n    Prayers: [Bless, Bless]",
        "character, line 5: 'Bless' can be picked only once for Prayers of Priest 1.")]
    [TestCase("base: Base\nlayers: [Priest 1]\npicks:\n  Priest 2:\n    Prayers: Bless",
        "character, line 5: no layer of the character asks for Prayers of Priest 2.")]
    public void MistakeInACharacterFileIsReportedWithItsLine(string text, string problem)
    {
        var reading = () => CharacterFile.Read(text, _rules);

        reading.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [TestCase("", "priest.yml, line 1: expected one character.")]
    [TestCase("base: Base\nlayers:\n  - Priset 1", "priest.yml, line 3: 'Priset 1' is no layer.")]
    public void MistakeInACharacterLoadedFromAFileNamesTheFile(string text, string problem)
    {
        var folder = Directory.CreateTempSubdirectory("anyrpg-tests");
        var file = Path.Combine(folder.FullName, "priest.yml");
        File.WriteAllText(file, text);

        try
        {
            var loading = () => CharacterFile.Load(file, _rules);

            loading.Should().Throw<RuleFileException>().WithMessage(problem);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Test]
    public void PickThatLeadsBackToTheLayerThatAskedIsRefused()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Mirror
            choose:
              Reflection:
                pick: 1
                from: Mirror
            """);

        var reading = () => CharacterFile.Read("""
            base: Base
            layers:
              - Mirror
            picks:
              Mirror:
                Reflection: Mirror
            """, rules);

        reading.Should().Throw<RuleFileException>()
            .WithMessage("character, line 6: Mirror cannot pick 'Mirror' for Reflection: it leads back to Mirror.");
    }

    private static IEnumerable<string> Open(Character character) =>
        character.OpenChoices.Select(choice => $"{choice.Source}: {choice.Name}");
}
