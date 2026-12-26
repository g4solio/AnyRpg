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

    // A program that gives a layer to a character writes one line, as a person would have typed it: every other line stays as it was.
    [TestCase("base: Base\nlayers:\n  - Bless\n", "base: Base\nlayers:\n  - Bless\n  - Light\n", 4)]
    [TestCase("base: Base\nlayers:\n  - Bless", "base: Base\nlayers:\n  - Bless\n  - Light", 4, Description = "a file that ends with no new line")]
    [TestCase("base: Base\nlayers:\n  - Bless  # the first\nabout:\n  Name: Ada\n", "base: Base\nlayers:\n  - Bless  # the first\n  - Light\nabout:\n  Name: Ada\n", 4)]
    [TestCase("base: Base\nlayers:\n  - Bless\n  # more to come\nabout:\n  Name: Ada\n", "base: Base\nlayers:\n  - Bless\n  - Light\n  # more to come\nabout:\n  Name: Ada\n", 4)]
    [TestCase("base: Base\nlayers:\n- Bless\n", "base: Base\nlayers:\n- Bless\n- Light\n", 4, Description = "a list that is not indented")]
    [TestCase("# \u00e8 forte \ud83d\udee1\nbase: Base\nlayers:\n  - Bless\n", "# \u00e8 forte \ud83d\udee1\nbase: Base\nlayers:\n  - Bless\n  - Light\n", 5,
        Description = "letters of more than one byte, and of two parts, before the list")]
    [TestCase("# \u00e8 forte \ud83d\udee1\nbase: Base\nlayers: [Bless]\n", "# \u00e8 forte \ud83d\udee1\nbase: Base\nlayers: [Bless, Light]\n", 3)]
    [TestCase("base: Base\nlayers:\n    - Bless\n", "base: Base\nlayers:\n    - Bless\n    - Light\n", 4)]
    [TestCase("base: Base\r\nlayers:\r\n  - Bless\r\n", "base: Base\r\nlayers:\r\n  - Bless\r\n  - Light\r\n", 4, Description = "the line endings of Windows")]
    [TestCase("base: Base\nlayers: [Bless]\n", "base: Base\nlayers: [Bless, Light]\n", 2)]
    [TestCase("base: Base\nlayers: []\n", "base: Base\nlayers: [Light]\n", 2)]
    [TestCase("base: Base\nlayers: [\n  Bless\n]\n", "base: Base\nlayers: [\n  Bless, Light\n]\n", 3)]
    [TestCase("base: Base\nlayers: [Bless,]\n", "base: Base\nlayers: [Bless, Light,]\n", 2, Description = "a comma after the last name")]
    [TestCase("base: Base\nlayers: [\n  Bless  # the ] first\n]\n", "base: Base\nlayers: [\n  Bless, Light  # the ] first\n]\n", 3)]
    [TestCase("base: Base\nlayers: [ \"Bless\" ]  # one\n", "base: Base\nlayers: [ \"Bless\", Light ]  # one\n", 2)]
    [TestCase("base: Base\n", "base: Base\nlayers:\n  - Light\n", 3, Description = "a file with no layers yet")]
    [TestCase("base: Base", "base: Base\nlayers:\n  - Light\n", 3)]
    [TestCase("base: Base\r\n", "base: Base\r\nlayers:\r\n  - Light\r\n", 3)]
    [TestCase("base: Base\rlayers: [Bless]\r", "base: Base\rlayers: [Bless, Light]\r", 2, Description = "the line endings of an old Mac, which YAML reads too")]
    [TestCase("base: Base\rlayers:\r  - Bless\r", "base: Base\rlayers:\r  - Bless\r  - Light\r", 4)]
    [TestCase("base: Base\r", "base: Base\rlayers:\r  - Light\r", 3)]
    [TestCase("base: Base\r\nlayers:\n  - Bless\nabout:\r\n  Name: Ada\r\n", "base: Base\r\nlayers:\n  - Bless\n  - Light\r\nabout:\r\n  Name: Ada\r\n", 4,
        Description = "line endings of two kinds")]
    public void LayerIsWrittenAtTheEndOfTheLayersOfACharacterFile(string text, string with, int line)
    {
        var rules = Rulebook.Parse("name: Base\n---\nname: Bless\n---\nname: Light");

        CharacterFile.WithLayer(text, "Light").Should().Be((with, (long)line));

        // And the text is the character with one more layer, after those it had.
        Stack(CharacterFile.Read(with, rules)).Should().Equal(Stack(CharacterFile.Read(text, rules)).Append("Light"));
        with.ReplaceLineEndings("\n").Split('\n')[line - 1].Should().Contain("Light");
    }

    [TestCase("Cloak of Night", "Cloak of Night")]
    [TestCase("Smith's Tools", "Smith's Tools")]
    [TestCase("Strength +1", "Strength +1")]
    [TestCase("Cloak: of Night", "\"Cloak: of Night\"", Description = "YAML would read a name and its value")]
    [TestCase("Night, and Day", "\"Night, and Day\"", Description = "a comma ends a name in a list between brackets")]
    [TestCase("- Dash", "\"- Dash\"")]
    [TestCase("Night #2", "\"Night #2\"", Description = "YAML would read a comment")]
    [TestCase("The \"Old\" One", "\"The \\\"Old\\\" One\"")]
    [TestCase("Back\\slash", "\"Back\\\\slash\"")]
    [TestCase("Two\nLines", "\"Two\\nLines\"")]
    [TestCase("Caf\u00e9: au lait", "\"Caf\u00e9: au lait\"", Description = "a letter of another alphabet stays as it is")]
    [TestCase("12", "\"12\"", Description = "YAML would read a number")]
    [TestCase("True", "\"True\"")]
    [TestCase("2 Daggers", "2 Daggers")]
    public void LayerWhoseNameYamlWouldReadAnotherWayIsWrittenBetweenQuotes(string name, string written)
    {
        var rules = Rulebook.Parse($"name: Base\n---\nname: Bless\n---\nname: {System.Text.Json.JsonSerializer.Serialize(name)}");

        foreach (var (text, with) in new[]
        {
            ("base: Base\nlayers:\n  - Bless\n", $"base: Base\nlayers:\n  - Bless\n  - {written}\n"),
            ("base: Base\nlayers: [Bless]\n", $"base: Base\nlayers: [Bless, {written}]\n"),
        })
        {
            CharacterFile.WithLayer(text, name).Should().NotBeNull();
            CharacterFile.WithLayer(text, name)!.Value.Text.Should().Be(with);
            Stack(CharacterFile.Read(with, rules)).Should().EndWith(name);
        }
    }

    // What is written another way is left alone: the program says so, and the person writes the line.
    [TestCase("base: Base\nlayers: Bless\n", Description = "one name, and no list")]
    [TestCase("{ base: Base, layers: [Bless] }", Description = "a file between braces")]
    [TestCase("base: Base\nlayers:\n  - [Bless]\n", Description = "a list in the list")]
    [TestCase("base: Base\nlayers:\n  -\n    Bless\n", Description = "a name on the line after its dash")]
    [TestCase("base: Base\nlayers: [[Bless], Rope]\n", Description = "a list in the list, before a name")]
    [TestCase("base: Base\nlayers:\n  - [Bless]\n  - Rope\n")]
    [TestCase("base: Base\nlayers:\n  - { Bless: 1 }\n  - Rope\n", Description = "a name with a value in the list")]
    [TestCase("base: Base\nlayers:\n  -", Description = "a dash with no name, where the text ends")]
    [TestCase("base: Base\nlayers:\n  - Bless\n  -\n", Description = "a dash with no name")]
    [TestCase("base: Base\nlayers: [Bless, \"\"]\n", Description = "a name with no letter")]
    [TestCase("base: Base\n...\n", Description = "a mark that ends the text: what is after it is another text")]
    [TestCase("base: Base\n---\nbase: Base\n", Description = "two texts")]
    [TestCase("base: Base\nspare: &them [Bless]\nlayers: *them\n", Description = "layers said by another line: the name would be added there")]
    [TestCase("base: Base\nlayers: &them [Bless]\nspare: *them\n", Description = "layers another line says again: the name would be there too")]
    public void LayerIsNotWrittenInAFileWhoseLayersAreWrittenAnotherWay(string text) =>
        CharacterFile.WithLayer(text, "Light").Should().BeNull();

    [Test]
    public void LayerIsNotWrittenInATextThatCannotBeRead()
    {
        var writing = () => CharacterFile.WithLayer("base: Base\nlayers: [Bless\nabout: {}", "Light");

        writing.Should().Throw<RuleFileException>().WithMessage("character, line 3: *");
    }

    private static IEnumerable<string> Stack(Character character) => character.Stack().Select(layer => layer.Name);

    private static IEnumerable<string> Open(Character character) =>
        character.OpenChoices.Select(choice => $"{choice.Source}: {choice.Name}");
}
