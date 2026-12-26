using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnyRpg.Cli;

namespace AnyRpg.Tests;

/// <summary>
/// The language server, talked with as an editor does: what it is told of the files, what it marks in them,
/// where it goes from the name of a layer or of a value, and who it says uses the name.
/// No program is started: the server reads what the editor says from memory, and its answers are read back from there.
/// </summary>
public class LanguageServerTests
{
    private const string Helmet = "name: Helmet\nsheet:\n  Armor: { add: 1 }";
    private const string Typo = "name: Helmet\nsheet:\n  Armor: { ad: 1 }";
    private const string UnknownKey = "unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.";

    // A rule file that names four other layers, each in its own way. The squire is on line 11, the oath on 13, the steed on 15.
    private const string Knight = """
        name: Knight
        brings: Helmet
        requires: Squire
        choose:
          Oath: { pick: 1, from: [Iron Oath] }
        with:
          Steed:
            sheet:
              Pace: { add: 1 }
        ---
        name: Squire
        ---
        name: Iron Oath
        ---
        name: Steed
        """;

    private DirectoryInfo _folder = null!;

    // What the server is started with: the rulebook folder, then the characters.
    private string[] _paths = null!;

    [SetUp]
    public void MakeFolder()
    {
        _folder = Directory.CreateTempSubdirectory("anyrpg-tests");
        _paths = ["rules", "party"];

        Write("rules/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3");
        Write("rules/helmet.yml", Helmet);
        Write("party/ada.yml", "base: Base\nvalues:\n  Grit: 2\nlayers: [Helmet]");
        Write("party/bo.yml", "base: Base\nvalues:\n  Grit: 1");
    }

    [TearDown]
    public void RemoveFolder() => _folder.Delete(recursive: true);

    [Test]
    public void FilesWithNoMistakeAreNotMarked() =>
        Marks().Should().Equal(Nothing);

    // The first thing the editor sees when it opens the folder: no file is open yet, and the mistake is on the disk.
    [Test]
    public void MistakeOfARuleFileIsMarkedAtItsLine()
    {
        Write("rules/helmet.yml", Typo);

        Marks().Should().Equal($"rules/helmet.yml, line 3: {UnknownKey}");
    }

    [Test]
    public void MarkIsOnTheWordsOfTheLineAndNotOnTheSpacesBeforeThem()
    {
        Write("rules/helmet.yml", Typo);

        var mark = Talk(Zero).Single(message => (string?)message["method"] == "textDocument/publishDiagnostics")["params"]!["diagnostics"]![0]!;

        // "  Armor: { ad: 1 }": lines and letters are counted from 0.
        mark["range"]!.ToJsonString().Should().Be("""{"start":{"line":2,"character":2},"end":{"line":2,"character":18}}""");
        mark["severity"]!.GetValue<int>().Should().Be(1, "it is a mistake, not a warning");
        mark["source"]!.GetValue<string>().Should().Be("anyrpg");
    }

    // The disk has no mistake all along: the server reads the text the editor has.
    [Test]
    public void WhatIsTypedIsMarkedBeforeItIsSavedAndNoLongerOnceItIsMended()
    {
        var steps = Steps(Zero, [Open("rules/helmet.yml", Typo)], [Change("rules/helmet.yml", Helmet)]);

        steps.Should().BeEquivalentTo(
            [Nothing, [$"rules/helmet.yml, line 3: {UnknownKey}"], ["rules/helmet.yml: no mistake"]], order => order.WithStrictOrdering());
        File.ReadAllText(In("rules/helmet.yml")).Should().Be(Helmet);
    }

    [Test]
    public void FileThatIsClosedIsReadFromTheDiskAgain() =>
        Steps(Zero, [Open("rules/helmet.yml", Typo)], [Close("rules/helmet.yml")])[2].Should().Equal("rules/helmet.yml: no mistake");

    // The first mistake of each file, as anyrpg check prints them.
    [Test]
    public void EveryRuleFileWithAMistakeIsMarked()
    {
        Write("rules/helmet.yml", Typo);
        Write("rules/boots.yml", "name: Boots\nsheet:\n  Pace: { add: 1, when: Grit > 0 }");

        Marks().Should().Equal(
            "rules/boots.yml, line 3: unknown key 'when'; expected one of: add, up_to, at_least, at_most, times, round, if.",
            $"rules/helmet.yml, line 3: {UnknownKey}");
    }

    [Test]
    public void MistakeOfACharacterFileIsMarkedInThatFile()
    {
        Write("party/bo.yml", "base: Base\nlayers: [Helmt]");

        Marks().Should().Equal("party/bo.yml, line 2: 'Helmt' is no layer.");
    }

    // Both ride a horse onto a ferry, and the two round their pace two ways. Their files are right:
    // the mark is on the rule, once, and says whose sheets it is found on.
    [Test]
    public void MistakeOfASheetIsMarkedOnTheRuleItBlamesOnceForAllTheCharacters()
    {
        Write("rules/horse.yml", "name: Horse\nsheet:\n  Pace: { times: 0.5, round: down }");
        Write("rules/ferry.yml", "name: Ferry\nsheet:\n  Pace: { times: 1.5, round: up }");
        Write("party/ada.yml", "base: Base\nlayers: [Horse, Ferry]");
        Write("party/bo.yml", "base: Base\nlayers: [Horse, Ferry]");

        Marks().Should().Equal(
            "rules/ferry.yml, line 3: ada.yml and 1 more: Horse rounds 'Pace' down and Ferry rounds it up: a value is rounded one way.");
    }

    [Test]
    public void MistakeOfOneSheetNamesItsCharacter()
    {
        Write("rules/horse.yml", "name: Horse\nsheet:\n  Pace: { times: 0.5, round: down }");
        Write("rules/ferry.yml", "name: Ferry\nsheet:\n  Pace: { times: 1.5, round: up }");
        Write("party/bo.yml", "base: Base\nlayers: [Horse, Ferry]");

        Marks().Should().Equal("rules/ferry.yml, line 3: bo.yml: Horse rounds 'Pace' down and Ferry rounds it up: a value is rounded one way.");
    }

    // Two changes with no pause between them: the first text is never checked, so its mistake, on line 3, is never marked.
    [Test]
    public void FilesAreCheckedOnceNothingWasTypedForAMoment()
    {
        var later = "name: Helmet\nsheet:\n  Armor: { add: 1 }\n  Pace: { ad: 1 }";

        Steps(TimeSpan.FromMilliseconds(300), [Open("rules/helmet.yml", Typo), Change("rules/helmet.yml", later)])[1]
            .Should().Equal($"rules/helmet.yml, line 4: {UnknownKey}");
    }

    // An editor can write the drive small and its colon as %3A. The marks go to the address the editor gave, letter for letter.
    [Test]
    [Platform("Win")]
    public void MarksOfAnOpenFileGoToTheAddressTheEditorGaveIt()
    {
        var path = In("rules/helmet.yml").Replace('\\', '/');
        var address = $"file:///{char.ToLowerInvariant(path[0])}%3A{path[2..]}";
        var open = Told("textDocument/didOpen", new JsonObject { ["textDocument"] = new JsonObject { ["uri"] = address, ["text"] = Typo } });

        Talk(Zero, [open]).Where(message => (string?)message["method"] == "textDocument/publishDiagnostics")
            .Select(message => (string?)message["params"]!["uri"]).Should().Equal(address);
    }

    // The cursor is on Helmet, under layers, and the editor asks where that is defined.
    [Test]
    public void NameOfALayerInACharacterFileGoesToWhereTheLayerIsWritten() =>
        Definition("party/ada.yml", "Helmet").Should().Be("rules/helmet.yml, line 1");

    // Under brings, requires, from and with. The server knows no keyword: a name goes to its layer wherever a file writes it.
    [TestCase("Helmet", "rules/helmet.yml, line 1")]
    [TestCase("Squire", "rules/knight.yml, line 11")]
    [TestCase("Iron Oath", "rules/knight.yml, line 13")]
    [TestCase("Steed", "rules/knight.yml, line 15")]
    public void NameOfALayerInARuleFileGoesToWhereTheLayerIsWritten(string name, string place)
    {
        Write("rules/knight.yml", Knight);

        Definition("rules/knight.yml", name).Should().Be(place);
    }

    // A level is a layer named after its number, and is written where the number is: "  2:", on its two letters.
    [Test]
    public void NameOfALevelGoesToTheWordsOfTheLineOfItsNumber()
    {
        Write("rules/rider.yml", "name: Rider\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }\n  2:\n    sheet:\n      Pace: { add: 1 }");
        Write("party/bo.yml", "base: Base\nlayers: [Rider 1, Rider 2]");

        Definition("party/bo.yml", "Rider 2").Should().Be("rules/rider.yml, line 6");
        Answer("party/bo.yml", "Rider 2")!["range"]!.ToJsonString().Should().Be("""{"start":{"line":5,"character":2},"end":{"line":5,"character":4}}""");
    }

    // An editor has the cursor between two letters: before the first letter of the name and after its last, it is on the name.
    // One letter further out, before the bracket that opens the list and after the one that closes it, it is not.
    [TestCase(0, "rules/helmet.yml, line 1")]
    [TestCase(6, "rules/helmet.yml, line 1")]
    [TestCase(-1, null)]
    [TestCase(7, null)]
    public void CursorAtEitherEndOfANameIsOnTheName(int letter, string? place) =>
        Definition("party/ada.yml", "Helmet", letter).Should().Be(place);

    // A keyword and a number.
    [TestCase("values")]
    [TestCase("2")]
    public void WordThatIsNoNameOfALayerGoesNowhere(string word) =>
        Definition("party/ada.yml", word).Should().BeNull();

    // A value, a feature, a fact and a check are no layers, also when one is called as a layer is: as the helmet, here.
    // Under the words that write those, nothing goes to the layer. The value goes to where it starts, which is its own line here,
    // and the others go nowhere. The name under brings, further down the same file, still goes to its layer.
    [TestCase("sheet:\n  Helmet: 1", "rules/cloak.yml, line 3")]
    [TestCase("features:\n  Helmet: It hides the face.", null)]
    [TestCase("about:\n  Worn with: Helmet", null)]
    [TestCase("checks:\n  Helmet: Grit >= 0", null)]
    [TestCase("with:\n  Base:\n    sheet:\n      Helmet: 1", "rules/cloak.yml, line 5")]
    public void WordUnderWhatWritesNoLayerGoesToNoLayer(string written, string? place)
    {
        Write("rules/cloak.yml", $"name: Cloak\n{written}\nbrings: Helmet");

        Definition("rules/cloak.yml", "Helmet").Should().Be(place);
        Definition("rules/cloak.yml", "brings: Helmet", letter: 9).Should().Be("rules/helmet.yml, line 1");
    }

    // A choice is called as its writer likes, as a keyword here. Where a choice is named, that is its name:
    // the layers under it are named as under any other choice, in the rule file and in the picks of a character.
    [Test]
    public void NameUnderAChoiceCalledAsAKeywordGoesToItsLayer()
    {
        Write("rules/guide.yml", "name: Guide\nchoose:\n  sheet: { pick: 1, from: [Helmet] }");
        Write("party/ada.yml", "base: Base\nlayers: [Guide]\npicks:\n  Guide:\n    sheet: Helmet");

        Definition("rules/guide.yml", "[Helmet", letter: 2).Should().Be("rules/helmet.yml, line 1");
        Definition("party/ada.yml", "sheet: Helmet", letter: 8).Should().Be("rules/helmet.yml, line 1");
    }

    // The same in a character file. A number it enters is of the value, and goes to where the value starts: not to the layer.
    // A fact it says goes nowhere. The name under layers still goes to its layer.
    [TestCase("values:\n  Helmet: 2", "rules/base.yml, line 6")]
    [TestCase("about:\n  Wears: Helmet", null)]
    public void WordUnderWhatWritesNoLayerInACharacterFileGoesToNoLayer(string written, string? place)
    {
        Write("rules/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3\n  Helmet: 0");
        Write("party/ada.yml", $"base: Base\n{written}\nlayers: [Helmet]");

        Definition("party/ada.yml", "Helmet").Should().Be(place);
        Definition("party/ada.yml", "[Helmet", letter: 2).Should().Be("rules/helmet.yml, line 1");
    }

    // A value starts where its first step is written, on the sheet of a character with the base layer and nothing else.
    // The armor starts on line 4 of the base layer, and the helmet adds to it.
    [Test]
    public void ValueARuleIsForGoesToWhereTheValueStarts() =>
        Definition("rules/helmet.yml", "Armor").Should().Be("rules/base.yml, line 4");

    // The cursor is on Grit, in the formula of the armor.
    [Test]
    public void ValueAFormulaReadsGoesToWhereTheValueStarts() =>
        Definition("rules/base.yml", "10 + Grit", letter: 6).Should().Be("rules/base.yml, line 3");

    [Test]
    public void ValueACharacterFileEntersGoesToWhereTheValueStarts() =>
        Definition("party/ada.yml", "Grit").Should().Be("rules/base.yml, line 3");

    // Every place a rule file writes a formula in, or the name of a value.
    [TestCase("sheet:\n  Pace: { add: 1, if: Grit >= 2 }")]
    [TestCase("sheet:\n  Pace: { add: Grit, up_to: 5 }")]
    [TestCase("checks:\n  Tough enough: Grit >= 1")]
    [TestCase("choose:\n  Oath: { pick: Grit, from: [Helmet] }")]
    [TestCase("features:\n  Tough: \"You shrug off {Grit} blows.\"")]
    [TestCase("features:\n  Tough: { text: \"You shrug off {2 * Grit} blows.\" }")]
    [TestCase("with:\n  Helmet:\n    sheet:\n      Pace: { add: Grit }")]
    [TestCase("counts: Grit\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }")]
    [TestCase("counts: [Pace, Grit]\nlevels:\n  1:")]
    [TestCase("follows: Grit\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }")]
    public void ValueGoesToWhereItStartsFromEveryPlaceAFormulaIsWrittenIn(string written)
    {
        Write("rules/cloak.yml", $"name: Cloak\n{written}");

        Definition("rules/cloak.yml", "Grit").Should().Be("rules/base.yml, line 3");
    }

    // A check, a feature and a fact have names of their own, and a text says what it likes outside its braces:
    // a word there is no value, also when a value is called the same. Nor is a group, or a keyword.
    // The name under brings, further down the same file, still goes: the file was read.
    [TestCase("checks:\n  Grit is high: Armor >= 1", "Grit")]
    [TestCase("features:\n  Grit: You are tough.", "Grit")]
    [TestCase("features:\n  Tough: You have Grit.", "Grit")]
    [TestCase("features:\n  Tough: { text: You have Grit. }", "Grit")]
    [TestCase("about:\n  Grit: plenty", "Grit")]
    [TestCase("groups: [Grit]", "Grit")]
    [TestCase("sheet:\n  Pace: { add: 1 }", "add")]
    public void WordThatIsNoValueWhereItIsWrittenGoesNowhere(string written, string word)
    {
        Write("rules/cloak.yml", $"name: Cloak\n{written}\nbrings: Helmet");

        Definition("rules/cloak.yml", word).Should().BeNull();
        Definition("rules/cloak.yml", "brings: Helmet", letter: 9).Should().Be("rules/helmet.yml, line 1");
    }

    // The shield is started by two shields and by no base layer: a character has it or does without.
    // The editor is given every line that starts it. The rust caps it, and starts nothing: its line is not among them.
    // The armor, next to it, starts in the base layer.
    [Test]
    public void ValueThatStartsInNoBaseLayerGoesToEveryLineThatStartsIt()
    {
        Write("rules/buckler.yml", "name: Buckler\nsheet:\n  Shield: 1\n  Armor: { add: Shield }");
        Write("rules/tower.yml", "name: Tower Shield\nsheet:\n  Shield: 2");
        Write("rules/rust.yml", "name: Rust\nsheet:\n  Shield: { at_most: 1 }");

        Definition("rules/buckler.yml", "add: Shield", letter: 6).Should().Be("rules/buckler.yml, line 3 and rules/tower.yml, line 3");
        Definition("rules/rust.yml", "Shield").Should().Be("rules/buckler.yml, line 3 and rules/tower.yml, line 3");
        Definition("rules/buckler.yml", "Armor").Should().Be("rules/base.yml, line 4");
    }

    // The base layer brings the creature, which starts the reach: on line 10 of the file, in its second layer.
    [Test]
    public void ValueThatStartsInALayerTheBaseLayerBringsGoesThere()
    {
        Write("rules/base.yml", "name: Base\nbrings: [Creature]\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3\n---\nname: Creature\nsheet:\n  Reach: 1");
        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Reach: { add: 1 }");

        Definition("rules/helmet.yml", "Reach").Should().Be("rules/base.yml, line 10");
    }

    // The rat is a monster, with a base layer of its own that starts the armor too: the editor is given both places.
    [Test]
    public void ValueThatStartsInTwoBaseLayersGoesToBoth()
    {
        Write("rules/monster.yml", "name: Monster\nsheet:\n  Grit: 5\n  Armor: 8\n  Pace: 2");
        Write("party/rat.yml", "base: Monster");

        Definition("rules/helmet.yml", "Armor").Should().Be("rules/base.yml, line 4 and rules/monster.yml, line 4");
    }

    // Which layer is a base layer is said by the character files alone. With none, the editor is given every line
    // that starts the value, as for a value no base layer starts: the line of the cloak with them, which no character would have alone.
    [Test]
    public void ValueGoesToEveryLineThatStartsItWhileNoCharacterFileNamesABaseLayer()
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Armor: { at_least: 11 }");
        File.Delete(In("party/ada.yml"));
        File.Delete(In("party/bo.yml"));

        Definition("rules/helmet.yml", "Armor").Should().Be("rules/base.yml, line 4 and rules/cloak.yml, line 3");
    }

    // The disk has Helmet on line 1, and names it on the fourth line of ada: the server reads the text the editor has of both.
    [Test]
    public void NameAndItsPlaceAreReadFromTheTextTheEditorHasSavedOrNot() =>
        Definition("party/ada.yml", "Helmet", typed: "base: Base\nlayers: [Helmet]", first: [Open("rules/helmet.yml", $"# Dented.\n{Helmet}")])
            .Should().Be("rules/helmet.yml, line 2");

    // The rules were read with no mistake, and then one is typed: the line a layer was on before may be another now.
    [Test]
    public void WhileTheRulesHaveAMistakeNoNameGoesAnywhere() =>
        Definition("party/ada.yml", "Helmet", first: [Open("rules/helmet.yml", Typo)]).Should().BeNull();

    // The same while a rule file cannot be opened. The file is held, so the server has its text only as long as the editor
    // has it open: the rules are read then, and no longer once the editor closes it.
    [Test]
    public void WhileARuleFileCannotBeOpenedNoNameGoesAnywhere()
    {
        using var held = new FileStream(In("rules/helmet.yml"), FileMode.Open, FileAccess.Read, FileShare.None);

        Definition("party/ada.yml", "Helmet", first: [Open("rules/helmet.yml", Helmet)]).Should().Be("rules/helmet.yml, line 1");
        Definition("party/ada.yml", "Helmet", first: [Open("rules/helmet.yml", Helmet), Close("rules/helmet.yml")]).Should().BeNull();
    }

    // A quote, a bracket and a tag the YAML reader stops at, each before the name. The server answers, and goes on.
    [TestCase("base: 'Base\nlayers: [Helmet]")]
    [TestCase("base: [Base\nlayers: [Helmet]")]
    [TestCase("base: !<> Base\nlayers: [Helmet]")]
    public void NameAfterTextThatCannotBeReadGoesNowhere(string typed) =>
        Definition("party/ada.yml", "Helmet", typed: typed).Should().BeNull();

    // The bracket is still open, as while a list is typed: the YAML reader stops after the name, which it has read.
    [Test]
    public void NameBeforeTextThatCannotBeReadGoesToItsLayer() =>
        Definition("party/ada.yml", "Helmet", typed: "base: Base\nlayers: [Helmet").Should().Be("rules/helmet.yml, line 1");

    // The cursor is on Helmet and the editor asks who uses that name: the helmet where it is named, the knight who brings it,
    // and Ada who wears it. The rule files come first, then the character files. Asked from any of the three, the list is the same.
    [TestCase("party/ada.yml")]
    [TestCase("rules/helmet.yml")]
    [TestCase("rules/knight.yml")]
    public void NameOfALayerIsUsedWhereItIsWrittenAndWhereverAFileNamesIt(string asked)
    {
        Write("rules/knight.yml", Knight);

        Uses(asked, "Helmet").Should().Equal("rules/helmet.yml, line 1", "rules/knight.yml, line 2", "party/ada.yml, line 4");
    }

    // Grit starts in the base layer, and the armor reads it. The cloak reads it twice on one line, adds to it, and says it in a text.
    // Ada and Bo enter it. Asked from the line that starts it, from a formula, from a text or from a character file, the list is the same.
    [TestCase("rules/base.yml", "Grit", 1)]
    [TestCase("rules/base.yml", "10 + Grit", 6)]
    [TestCase("rules/cloak.yml", "{2 * Grit", 6)]
    [TestCase("party/ada.yml", "Grit", 1)]
    public void ValueIsUsedWhereverAFileStartsItChangesItReadsItOrEntersIt(string asked, string word, int letter)
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Pace: { add: Grit, if: Grit >= 2 }\n  Grit: { add: 1 }\nfeatures:\n  Tough: \"You shrug off {2 * Grit} blows.\"");

        Uses(asked, word, letter).Should().Equal(
            "rules/base.yml, line 3", "rules/base.yml, line 4",
            "rules/cloak.yml, line 3", "rules/cloak.yml, line 3", "rules/cloak.yml, line 4", "rules/cloak.yml, line 6",
            "party/ada.yml, line 3", "party/bo.yml, line 3");
    }

    // A use is the letters of the name, and not its line. "  Armor: 10 + Grit" and "layers: [Helmet]": lines and letters are counted from 0.
    [Test]
    public void UseIsOnTheLettersOfTheName()
    {
        Listed("rules/base.yml", "Grit")![1]!["range"]!.ToJsonString()
            .Should().Be("""{"start":{"line":3,"character":14},"end":{"line":3,"character":18}}""");
        Listed("rules/helmet.yml", "Helmet")![1]!["range"]!.ToJsonString()
            .Should().Be("""{"start":{"line":3,"character":9},"end":{"line":3,"character":15}}""");

        // The quotes of YAML are not of the name: name: "Helmet".
        Write("rules/helmet.yml", "name: \"Helmet\"\nsheet:\n  Armor: { add: 1 }");

        Listed("rules/helmet.yml", "Helmet")![0]!["range"]!.ToJsonString()
            .Should().Be("""{"start":{"line":0,"character":7},"end":{"line":0,"character":13}}""");
    }

    // Two uses on one line are two places, each at its own letters: "  Pace: { add: Grit, if: Grit >= 2 }".
    [Test]
    public void TwoUsesOnOneLineAreListedEachAtItsLetters()
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Pace: { add: Grit, if: Grit >= 2 }");

        Listed("rules/base.yml", "Grit")!.Where(use => Said(use) == "rules/cloak.yml, line 3")
            .Select(use => use!["range"]!["start"]!["character"]!.GetValue<long>()).Should().Equal(15, 25);
    }

    // The engine reads a brace written twice as a brace of the text, and a word between quotes as a word the formula says.
    // Neither is a use of Grit, and nothing goes from it. A formula in braces reads it, also next to a brace of the text
    // or after a word between quotes.
    [TestCase("Costs {{Grit}} coins.", false)]
    [TestCase("Costs {Grit} coins.", true)]
    [TestCase("Costs {{{Grit}}} coins.", true)]
    [TestCase("{if(Pace > 0, 'Grit', 'none')} it is.", false)]
    [TestCase("{if(Pace > 0, 'much', 'none')} of {Grit}.", true)]
    [TestCase("{if(Pace > 0, 'much', 'none') + Grit}.", true)]
    public void WordOfATextIsAUseOnlyWhereAFormulaReadsIt(string text, bool read)
    {
        Write("rules/cloak.yml", $"name: Cloak\nfeatures:\n  Tough: \"{text}\"");

        Uses("rules/base.yml", "Grit")!.Contains("rules/cloak.yml, line 3").Should().Be(read);
        (Definition("rules/cloak.yml", "Grit") != null).Should().Be(read);
    }

    // A formula says a word between single quotes or between double ones, and the other quote inside the word is a letter of it.
    // Between the single quotes of YAML a single quote is written twice, and the two are one quote of the formula.
    // Between the double quotes of YAML a double quote has a backslash before it.
    [TestCase("'{if(Pace > 0, ''Grit'', ''none'')} it is.'", false)]
    [TestCase("'{if(Pace > 0, ''much'', ''none'') + Grit}.'", true)]
    [TestCase("'{if(Pace > 0, \"Grit\", \"none\")} it is.'", false)]
    [TestCase("'{if(Pace > 0, \"much\", \"none\") + Grit}.'", true)]
    [TestCase("\"{if(Pace > 0, \\\"Grit\\\", \\\"none\\\")} it is.\"", false)]
    [TestCase("\"{if(Pace > 0, 'so \\\" much', 'none') + Grit}.\"", true)]
    [TestCase("'It''s {Grit} or more.'", true)]
    public void WordAFormulaSaysBetweenQuotesIsNoUseHoweverYamlWritesTheQuotes(string text, bool read)
    {
        Write("rules/cloak.yml", $"name: Cloak\nfeatures:\n  Tough: {text}");

        Uses("rules/base.yml", "Grit")!.Contains("rules/cloak.yml, line 3").Should().Be(read);
        (Definition("rules/cloak.yml", "Grit") != null).Should().Be(read);
    }

    // A formula can be written between the quotes of YAML. They are not of the formula: the name between them is read.
    [TestCase("'Grit'")]
    [TestCase("\"Grit\"")]
    [TestCase("'Grit + 1'")]
    public void ValueAFormulaBetweenTheQuotesOfYamlReadsIsAUse(string formula)
    {
        Write("rules/cloak.yml", $"name: Cloak\nsheet:\n  Pace: {{ add: {formula} }}");

        Uses("rules/base.yml", "Grit").Should().Contain("rules/cloak.yml, line 3");
        Definition("rules/cloak.yml", "Grit").Should().Be("rules/base.yml, line 3");
    }

    // A layer may be called as a keyword is. The keyword, where a file writes it as one, names nothing:
    // it is no use of the layer, and nothing goes from it.
    [Test]
    public void KeywordCalledAsALayerIsNoUseOfTheLayer()
    {
        Write("rules/odd.yml", "name: sheet\nsheet:\n  Pace: { add: 1 }");
        Write("party/bo.yml", "base: Base\nlayers: [sheet]");

        Uses("party/bo.yml", "[sheet", 2).Should().Equal("rules/odd.yml, line 1", "party/bo.yml, line 2");
        Definition("party/bo.yml", "[sheet", 2).Should().Be("rules/odd.yml, line 1");
        Definition("rules/helmet.yml", "sheet").Should().BeNull();
    }

    // A group, a check, a feature and a fact have names of their own, and a text says what it likes outside its braces.
    // A longer name that holds the letters is another name. None of them is a use of Grit.
    [Test]
    public void WordThatIsNoUseOfTheValueIsNotListed()
    {
        Write("rules/cloak.yml", string.Join('\n',
            "name: Cloak",
            "groups: [Grit]",
            "sheet:",
            "  TrueGrit: 1",
            "  Grit_2: 0",
            "  Pace: { add: TrueGrit + Grit_2 }",
            "checks:",
            "  Grit is high: Armor >= 1",
            "features:",
            "  Grit: You have Grit, and {TrueGrit}.",
            "about:",
            "  Grit: plenty"));

        Uses("rules/base.yml", "Grit").Should().Equal(
            "rules/base.yml, line 3", "rules/base.yml, line 4", "party/ada.yml, line 3", "party/bo.yml, line 3");
    }

    // The helmet is a layer, and the cloak has a value called the same. Each is used where a file writes it as what it is.
    [Test]
    public void LayerAndValueOfOneNameAreEachUsedWhereAFileWritesIt()
    {
        Write("rules/cloak.yml", "name: Cloak\nbrings: Helmet\nsheet:\n  Helmet: 1\n  Armor: { add: Helmet }");

        Uses("rules/cloak.yml", "brings: Helmet", letter: 9).Should().Equal("rules/cloak.yml, line 2", "rules/helmet.yml, line 1", "party/ada.yml, line 4");
        Uses("rules/cloak.yml", "  Helmet", letter: 3).Should().Equal("rules/cloak.yml, line 4", "rules/cloak.yml, line 5");
    }

    // A level is written at its number, which is not its name: the line of the number is listed with the lines that name the level.
    [Test]
    public void LevelIsUsedAtTheLineOfItsNumberAndWhereverAFileNamesIt()
    {
        Write("rules/rider.yml", "name: Rider\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }\n  2:\n    sheet:\n      Pace: { add: 1 }");
        Write("party/bo.yml", "base: Base\nlayers: [Rider 1, Rider 2]");

        Uses("party/bo.yml", "Rider 2").Should().Equal("rules/rider.yml, line 6", "party/bo.yml, line 2");
    }

    // The number of a level is the name of no layer, and the layer written on its line is the level: asked from there,
    // the answers are those of a line that names the level. It still has no name to write another over.
    [Test]
    public void LevelIsAskedAboutFromTheLineOfItsNumberToo()
    {
        Write("rules/rider.yml", "name: Rider\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }\n  2:\n    sheet:\n      Pace: { add: 2 }");
        Write("party/bo.yml", "base: Base\nlayers: [Rider 2]");

        Uses("rules/rider.yml", "2:", letter: 0).Should().Equal("rules/rider.yml, line 6", "party/bo.yml, line 2");
        Definition("rules/rider.yml", "2:", letter: 0).Should().Be("rules/rider.yml, line 6");
        Shown("rules/rider.yml", "2:", letter: 0).Should().Be("`rules/rider.yml`, line 6\n\n```yaml\n2:\n  sheet:\n    Pace: { add: 2 }\n```");
        Renamed("rules/rider.yml", "2:", letter: 0).Should().BeNull();

        // The first level, which Bo does not name, from the first number.
        Uses("rules/rider.yml", "1:", letter: 0).Should().Equal("rules/rider.yml, line 3");
    }

    // A key that is the name of no layer on a line where no layer is written names nothing: the choice of the knight is no layer.
    [Test]
    public void NameOfAChoiceIsStillNoLayer()
    {
        Write("rules/knight.yml", Knight);

        Uses("rules/knight.yml", "Oath").Should().BeNull();
        Definition("rules/knight.yml", "Oath").Should().BeNull();
    }

    // A keyword, a number, and a word of a formula that is no value: none names a layer or a value, and nobody is listed.
    [TestCase("party/ada.yml", "values")]
    [TestCase("party/ada.yml", "2")]
    [TestCase("rules/helmet.yml", "add")]
    public void WordThatNamesNothingIsUsedByNobody(string file, string word) =>
        Uses(file, word).Should().BeNull();

    // On the disk Ada wears the helmet and Bo does not. In the editor it is the other way round, and neither file is saved.
    [Test]
    public void UsesAreReadFromTheTextTheEditorHasSavedOrNot() =>
        Uses("rules/helmet.yml", "Helmet", first: [Open("party/ada.yml", "base: Base"), Open("party/bo.yml", "base: Base\n# Found it.\nlayers: [Helmet]")])
            .Should().Equal("rules/helmet.yml, line 1", "party/bo.yml, line 3");

    // The quote of Bo is never closed, as while a name is typed: the YAML reader stops there, and what is after it is not listed.
    // The other files are.
    [Test]
    public void FileThatCannotBeReadIsListedAsFarAsItIsRead()
    {
        Write("party/bo.yml", "base: 'Base\nlayers: [Helmet]");

        Uses("rules/helmet.yml", "Helmet").Should().Equal("rules/helmet.yml, line 1", "party/ada.yml, line 4");
    }

    // Another program holds the file of Bo. A list without his file would say less than it seems to: nobody is listed until it opens.
    [Test]
    public void WhileAFileCannotBeOpenedNobodyIsListed()
    {
        using var held = new FileStream(In("party/bo.yml"), FileMode.Open, FileAccess.Read, FileShare.None);

        Uses("rules/helmet.yml", "Helmet").Should().BeNull();
    }

    // The line a name is on may be another once the mistake is mended, and what the word names is not known until then.
    [Test]
    public void WhileTheRulesHaveAMistakeNobodyIsListed() =>
        Uses("party/ada.yml", "Helmet", first: [Open("rules/helmet.yml", Typo)]).Should().BeNull();

    // Ada wears the helmet, and the knight brings it. Asked from the line that writes the name or from one that names it,
    // the helmet is called a great helm on all three lines, and the check finds no mistake after.
    [TestCase("rules/helmet.yml")]
    [TestCase("party/ada.yml")]
    public void LayerIsRenamedWhereItIsWrittenAndWhereverAFileNamesIt(string asked)
    {
        Write("rules/knight.yml", Knight);

        Rename(asked, "Helmet", "Great Helm").Should().Equal("rules/helmet.yml, line 1", "rules/knight.yml, line 2", "party/ada.yml, line 4");

        Text("rules/helmet.yml").Should().StartWith("name: Great Helm\n");
        Text("rules/knight.yml").Should().Contain("brings: Great Helm");
        Text("party/ada.yml").Should().EndWith("layers: [Great Helm]");
        Marks().Should().Equal(Nothing);
    }

    // Grit starts in the base layer, and the armor reads it. The cloak adds to it and says it in a text. Ada and Bo enter it.
    // The word "grit" of the text, outside its braces, is no name and stays.
    [TestCase("rules/base.yml", "Grit", 1)]
    [TestCase("rules/base.yml", "10 + Grit", 6)]
    [TestCase("party/ada.yml", "Grit", 1)]
    public void ValueIsRenamedWhereverAFileStartsItChangesItReadsItOrEntersIt(string asked, string word, int letter)
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Grit: { add: 1 }\nfeatures:\n  Tough: Your Grit is {Grit}.");

        Rename(asked, word, "Nerve", letter).Should().Equal(
            "rules/base.yml, line 3", "rules/base.yml, line 4", "rules/cloak.yml, line 3", "rules/cloak.yml, line 5",
            "party/ada.yml, line 3", "party/bo.yml, line 3");

        Text("rules/base.yml").Should().Be("name: Base\nsheet:\n  Nerve: 0\n  Armor: 10 + Nerve\n  Pace: 3");
        Text("rules/cloak.yml").Should().Be("name: Cloak\nsheet:\n  Nerve: { add: 1 }\nfeatures:\n  Tough: Your Grit is {Nerve}.");
        Text("party/ada.yml").Should().Be("base: Base\nvalues:\n  Nerve: 2\nlayers: [Helmet]");
        Text("party/bo.yml").Should().Be("base: Base\nvalues:\n  Nerve: 1");
        Marks().Should().Equal(Nothing);
    }

    // Two uses on one line are each written over, and what is around the letters of a name stays: also the quotes of YAML.
    [Test]
    public void RenameWritesOverTheLettersOfTheNameAndNothingAroundThem()
    {
        Write("rules/helmet.yml", "name: \"Helmet\"   # of iron\nsheet:\n  Armor: { add: Grit, if: Grit >= 2 }");

        Rename("party/ada.yml", "Helmet", "Great Helm");
        Rename("rules/base.yml", "Grit", "Nerve");

        Text("rules/helmet.yml").Should().Be("name: \"Great Helm\"   # of iron\nsheet:\n  Armor: { add: Nerve, if: Nerve >= 2 }");
        Marks().Should().Equal(Nothing);
    }

    // Between the single quotes of YAML a quote of the name is written twice, and between the double ones with a backslash before it.
    // The list of Ada has no quotes, and takes the name as it is.
    [TestCase("'Helmet'", "Knight's Helm", "'Knight''s Helm'")]
    [TestCase("\"Helmet\"", "The \"Good\" Helm", "\"The \\\"Good\\\" Helm\"")]
    [TestCase("Helmet", "Knight's Helm", "Knight's Helm")]
    public void NewNameIsWrittenAsTheQuotesAroundItAsk(string written, string to, string after)
    {
        Write("rules/helmet.yml", $"name: {written}");

        Rename("party/ada.yml", "Helmet", to);

        Text("rules/helmet.yml").Should().Be($"name: {after}");
        Text("party/ada.yml").Should().EndWith($"layers: [{to}]");
        Marks().Should().Equal(Nothing);
    }

    // The editor asks first what it would write a new name over: the letters of the name under the cursor.
    // "  Armor: 10 + Grit" and "layers: [Helmet]": lines and letters are counted from 0.
    [Test]
    public void EditorIsToldTheLettersANewNameGoesOver()
    {
        Renamed("rules/base.yml", "10 + Grit", 6).Should().Be("""{"start":{"line":3,"character":14},"end":{"line":3,"character":18}}""");
        Renamed("party/ada.yml", "Helmet").Should().Be("""{"start":{"line":3,"character":9},"end":{"line":3,"character":15}}""");
    }

    // A keyword and a number name nothing. A level is named after its layer and its number, and no line writes that name.
    // None is renamed, and the editor is told so before it asks for a new name.
    [TestCase("party/ada.yml", "values")]
    [TestCase("party/ada.yml", "2")]
    [TestCase("rules/helmet.yml", "add")]
    [TestCase("party/bo.yml", "Rider 2")]
    [TestCase("rules/rider.yml", "2:")]
    public void WordNoLineWritesAsANameIsNotRenamed(string file, string word)
    {
        Write("rules/rider.yml", "name: Rider\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }\n  2:\n    sheet:\n      Pace: { add: 1 }");
        Write("party/bo.yml", "base: Base\nlayers: [Rider 1, Rider 2]");

        Renamed(file, word).Should().BeNull();
        Rename(file, word, "Other").Should().BeNull();
    }

    // A file the server does not check is none it would change: asked from there, its own line would be left naming nothing.
    [Test]
    public void NameIsNotRenamedFromAFileTheServerDoesNotCheck()
    {
        Write("elsewhere/cy.yml", "base: Base\nlayers: [Helmet]");

        Definition("elsewhere/cy.yml", "Helmet").Should().Be("rules/helmet.yml, line 1");
        Renamed("elsewhere/cy.yml", "Helmet").Should().BeNull();
        Rename("elsewhere/cy.yml", "Helmet", "Great Helm").Should().BeNull();
    }

    // Two layers of one name, or two values, would be one after the rename.
    [Test]
    public void NameThatIsTakenIsRefused()
    {
        Write("rules/knight.yml", Knight);

        Refused("party/ada.yml", "Helmet", "Squire").Should().Be("'Squire' is a layer already.");
        Refused("rules/base.yml", "Grit", "Pace").Should().Be("'Pace' is a value already.");
        Text("rules/helmet.yml").Should().Be(Helmet);
    }

    // A layer and a value are told apart, so each may take a name the other has. And a name may be asked for again as it is.
    [Test]
    public void NameOfTheOtherKindIsNotTaken()
    {
        Refused("party/ada.yml", "Helmet", "Grit").Should().BeNull();
        Refused("rules/base.yml", "Grit", "Helmet").Should().BeNull();
        Refused("party/ada.yml", "Helmet", "Helmet").Should().BeNull();
    }

    // The check is asked before anything is changed. Two words are no name a formula reads, so the armor would read a value nothing gives.
    [Test]
    public void NameThatWouldLeaveAMistakeIsRefusedWithTheMistake() =>
        Refused("rules/base.yml", "Grit", "True Grit")
            .Should().Be("With the new name: rules/base.yml, line 4: '10 + True Grit' is not a valid formula.");

    // The part of the knight is named after the knight, and Bo answers its choice under that name, written whole.
    // That line is no use of the knight: it would be left naming nothing, and the check says so.
    [Test]
    public void NameBuiltFromTheLayerAndWrittenWholeElsewhereRefusesTheRename()
    {
        Write("rules/knight.yml", "name: Knight\nwith:\n  Steed:\n    choose:\n      Barding: { pick: 1, from: [Helmet] }\n---\nname: Steed");
        Write("party/bo.yml", "base: Base\nlayers: [Knight, Steed]\npicks:\n  Knight with Steed:\n    Barding: Helmet");

        Refused("rules/knight.yml", "Knight", "Paladin")
            .Should().Be("With the new name: party/bo.yml, line 5: no layer of the character asks for Barding of Knight with Steed.");
    }

    // YAML ends a name at " #", and drops the space before one. No file would have a mistake,
    // and none would say the name that was asked for.
    [TestCase("Helm # of iron")]
    [TestCase(" Helm")]
    public void NameYamlWouldNotReadBackIsRefused(string to)
    {
        Write("party/ada.yml", "base: Base\nlayers:\n  - Helmet");

        Refused("party/ada.yml", "Helmet", to).Should().Be($"'{to}' would not be read as a name where it is written.");
    }

    // Whatever YAML or the engine makes of these, no file is left with them.
    [TestCase("")]
    [TestCase("Helm: heavy")]
    [TestCase("[Helm")]
    [TestCase("Helm\nof iron")]
    public void NameThatBreaksAFileIsRefused(string to)
    {
        Refused("party/ada.yml", "Helmet", to).Should().NotBeNull();
        Rename("party/ada.yml", "Helmet", "Great Helm").Should().HaveCount(2);
    }

    // Bo names a layer that is not there. A rename is checked against files with no mistake, so it waits for his to be mended.
    [Test]
    public void WhileAFileHasAMistakeNothingIsRenamed()
    {
        Write("party/bo.yml", "base: Base\nlayers: [Helmt]");

        Refused("party/ada.yml", "Helmet", "Great Helm")
            .Should().Be("Nothing is renamed while a file has a mistake: party/bo.yml, line 2: 'Helmt' is no layer.");
    }

    // What a word names is not known until the rules are read.
    [Test]
    public void WhileTheRulesHaveAMistakeNothingIsRenamed()
    {
        Renamed("party/ada.yml", "Helmet", first: [Open("rules/helmet.yml", Typo)]).Should().BeNull();
        Rename("party/ada.yml", "Helmet", "Great Helm", first: [Open("rules/helmet.yml", Typo)]).Should().BeNull();
    }

    // On the disk Bo wears nothing. In the editor he wears the helmet, two lines further down, and his file is not saved:
    // the change is for the text the editor has.
    [Test]
    public void RenameIsWorkedOutOnTheTextTheEditorHasSavedOrNot()
    {
        var changes = Answer("rules/helmet.yml", "Helmet", what: "textDocument/rename", with: new JsonObject { ["newName"] = "Great Helm" },
            first: [Open("party/bo.yml", "base: Base\n# Found it.\nlayers: [Helmet]")])!["changes"]!;

        changes[Address("party/bo.yml")]!.ToJsonString()
            .Should().Be("""[{"range":{"start":{"line":2,"character":9},"end":{"line":2,"character":15}},"newText":"Great Helm"}]""");
        Text("party/bo.yml").Should().Be("base: Base\nvalues:\n  Grit: 1");
    }

    // Ada wears the helmet. With the mouse on its name in her file, the editor shows where the helmet is written,
    // and under it what its file writes of it. A file read with the line ends of Windows shows the same.
    [TestCase("\n")]
    [TestCase("\r\n")]
    public void LayerSaysWhatItsFileWritesOfIt(string end)
    {
        Write("rules/helmet.yml", Helmet.Replace("\n", end));

        Shown("party/ada.yml", "Helmet").Should().Be("`rules/helmet.yml`, line 1\n\n```yaml\nname: Helmet\nsheet:\n  Armor: { add: 1 }\n```");
    }

    // A file can write several layers, with --- between them: only the lines of the one asked about are shown, with the comment
    // right above them. A comment a blank line away is of the file, and is left out.
    [Test]
    public void LayerOfAFileWithSeveralSaysItsOwnLines()
    {
        Write("rules/knight.yml", "# The riders.\n\n# Who rides.\nname: Knight\nrequires: Squire\n\n---\n# Who serves.\nname: Squire\nsheet:\n  Pace: { add: 1 }\n---\nname: Steed");
        Write("party/bo.yml", "base: Base\nlayers: [Squire, Knight]");

        Shown("party/bo.yml", "Knight").Should().Be("`rules/knight.yml`, line 4\n\n```yaml\n# Who rides.\nname: Knight\nrequires: Squire\n```");
        Shown("party/bo.yml", "Squire").Should().Be("`rules/knight.yml`, line 9\n\n```yaml\n# Who serves.\nname: Squire\nsheet:\n  Pace: { add: 1 }\n```");
    }

    // A level is written under its number: the number and the lines under it are shown, moved to the margin.
    [Test]
    public void LevelSaysTheLinesUnderItsNumber()
    {
        Write("rules/rider.yml", "name: Rider\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }\n\n  2:\n    sheet:\n      Pace: { add: 2 }\n---\nname: Other");
        Write("party/bo.yml", "base: Base\nlayers: [Rider 1, Rider 2]");

        Shown("party/bo.yml", "Rider 1").Should().Be("`rules/rider.yml`, line 3\n\n```yaml\n1:\n  sheet:\n    Pace: { add: 1 }\n```");
        Shown("party/bo.yml", "Rider 2").Should().Be("`rules/rider.yml`, line 7\n\n```yaml\n2:\n  sheet:\n    Pace: { add: 2 }\n```");
    }

    // The helmet has 42 lines here: the first 30 are shown, and how many more there are.
    [Test]
    public void LongLayerIsShownAsFarAsItsFirstLines()
    {
        Write("rules/helmet.yml", "name: Helmet\nabout:\n" + string.Concat(Enumerable.Range(1, 40).Select(fact => $"  Fact{fact}: {fact}\n")));

        Shown("party/ada.yml", "Helmet").Should().Contain("\n  Fact28: 28\n```").And.NotContain("Fact29").And.EndWith("\n\nand 12 more lines");
    }

    // The helmet is typed heavier in the editor, and not saved.
    [Test]
    public void LayerIsShownAsTheEditorHasItSavedOrNot() =>
        Shown("party/ada.yml", "Helmet", first: [Open("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 5 }")])
            .Should().Contain("\n  Armor: { add: 5 }\n");

    // With the mouse on a value in a character file, the editor shows the steps of the value on the sheet of that character,
    // as the console prints them.
    [Test]
    public void ValueOfACharacterFileSaysItsStepsOnThatSheet()
    {
        Shown("party/ada.yml", "Grit").Should().Be("Grit 2, on the sheet of `party/ada.yml`\n\n```\nBase    add 0\nPlayer  add 2\n```");
        Shown("party/bo.yml", "Grit").Should().Be("Grit 1, on the sheet of `party/bo.yml`\n\n```\nBase    add 0\nPlayer  add 1\n```");
    }

    // In a rule file, the sheet is that of the first character with a step of the value written on the line of the mouse:
    // Ada wears the helmet, and Bo the cloak. Then of the first with a step written in the file, and then of the first who has the value.
    [Test]
    public void ValueOfARuleFileSaysItsStepsOnTheSheetOfACharacterTheLineIsOn()
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Armor: { add: 2 }\n  Pace: { add: Armor - Grit }");
        Write("party/bo.yml", "base: Base\nvalues:\n  Grit: 1\nlayers: [Cloak]");

        Shown("rules/helmet.yml", "Armor").Should().Be(
            "Armor 13, on the sheet of `party/ada.yml`\n\n```\nBase    add 12  reads Grit\nHelmet  add 1\n```");
        Shown("rules/cloak.yml", "Armor").Should().Be(
            "Armor 13, on the sheet of `party/bo.yml`\n\n```\nBase   add 11  reads Grit\nCloak  add 2\n```");

        // The second line of the cloak reads the armor and writes no step of it: Bo has one written in this file, and Ada has none.
        Shown("rules/cloak.yml", "add: Armor", 6).Should().StartWith("Armor 13, on the sheet of `party/bo.yml`");
        // And no step of Grit is written in this file at all: Ada is the first who has the value.
        Shown("rules/cloak.yml", "Grit").Should().StartWith("Grit 2, on the sheet of `party/ada.yml`");
    }

    // Nobody wears the cloak, so no sheet has its warmth: a value nobody has is said to be one.
    [Test]
    public void ValueNoSheetHasSaysSo()
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Warmth: 1");

        Shown("rules/cloak.yml", "Warmth").Should().Be("No character file has Warmth on its sheet.");
    }

    // Ada rides a horse onto a ferry, and the two round her pace two ways: her sheet has a mistake, and Bo's is shown.
    [Test]
    public void SheetWithAMistakeIsPassedOver()
    {
        Write("rules/horse.yml", "name: Horse\nsheet:\n  Pace: { times: 0.5, round: down }");
        Write("rules/ferry.yml", "name: Ferry\nsheet:\n  Pace: { times: 1.5, round: up }");
        Write("party/ada.yml", "base: Base\nlayers: [Horse, Ferry]");

        Shown("rules/base.yml", "Grit").Should().StartWith("Grit 1, on the sheet of `party/bo.yml`");
    }

    // A keyword, a number, a word a formula knows by itself and a comment name no layer and no value: nothing is shown.
    // Nor is anything while the rules have a mistake.
    [TestCase("party/ada.yml", "values")]
    [TestCase("party/ada.yml", "2")]
    [TestCase("rules/helmet.yml", "add")]
    public void WordThatNamesNothingShowsNothing(string file, string word)
    {
        Shown(file, word).Should().BeNull();
        Shown("party/ada.yml", "Helmet", first: [Open("rules/helmet.yml", Typo)]).Should().BeNull();
    }

    // A number in a formula is a number, also when a value is named as one, and a word before a bracket is a function,
    // also when a value has its name: neither is a use of the value, and a rename of the value leaves both as they are.
    [Test]
    public void NumberAndFunctionOfAFormulaAreNoUseOfAValueNamedAsTheyAre()
    {
        Write("rules/base.yml", "name: Base\nsheet:\n  Grit: 0\n  1: 5\n  max: 2\n  Armor: 10 + 1 + max(Grit, 2) + max\n  Pace: 3");

        Uses("rules/base.yml", "1: 5").Should().Equal("rules/base.yml, line 4");
        Uses("rules/base.yml", "max: 2").Should().Equal("rules/base.yml, line 5", "rules/base.yml, line 6");

        Rename("rules/base.yml", "max: 2", "Most").Should().Equal("rules/base.yml, line 5", "rules/base.yml, line 6");
        Text("rules/base.yml").Should().Contain("  Most: 2\n  Armor: 10 + 1 + max(Grit, 2) + Most\n");
    }

    // The armor reads the grit of who wears it. Called 1, the grit would be written in the formula as a number, and no file
    // would have a mistake: the armor would be 11 for everybody.
    [Test]
    public void NameAFormulaWouldNotReadAsANameIsRefused()
    {
        Refused("rules/base.yml", "Grit", "1").Should().Be("'1' would not be read as a name where it is written.");
        Text("rules/base.yml").Should().Contain("Armor: 10 + Grit");
    }

    // The guide picks a tool, and the tools are a group. A helmet called Tools would be one more thing the choice offers,
    // by its name, with no line of the choice changed and no mistake in any file.
    [Test]
    public void NameTheFilesWriteAlreadyForSomethingElseIsRefused()
    {
        Write("rules/guide.yml", "name: Guide\nchoose:\n  Tool: { pick: 1, from: [Tools] }\n---\nname: Rope\ngroups: Tools");

        Refused("party/ada.yml", "Helmet", "Tools").Should().Be("'Tools' is a name these files write already.");
        Refused("party/ada.yml", "Helmet", "Tool").Should().Be("'Tool' is a name these files write already.");
        Text("rules/helmet.yml").Should().Be(Helmet);
    }

    // A layer can be called 2, and a class writes its second level at a 2 of its own. The number of the level is no use of that layer:
    // asked about, it is the level, and a rename of the layer leaves it where it is.
    [Test]
    public void NumberOfALevelIsNoUseOfALayerCalledAsTheNumber()
    {
        Write("rules/rider.yml", "name: Rider\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }\n  2:\n    sheet:\n      Pace: { add: 1 }\n---\nname: 2\nsheet:\n  Pace: { add: 5 }");
        Write("party/bo.yml", "base: Base\nlayers: [Rider 1, Rider 2, 2]");

        Definition("rules/rider.yml", "2:").Should().Be("rules/rider.yml, line 6");
        Uses("rules/rider.yml", "2:").Should().Equal("rules/rider.yml, line 6", "party/bo.yml, line 2");
        Uses("rules/rider.yml", "name: 2", 7).Should().Equal("rules/rider.yml, line 10", "party/bo.yml, line 2");

        Rename("rules/rider.yml", "name: 2", "Spurs", 7).Should().Equal("rules/rider.yml, line 10", "party/bo.yml, line 2");
        Text("rules/rider.yml").Should().Contain("\n  2:\n    sheet:").And.EndWith("name: Spurs\nsheet:\n  Pace: { add: 5 }");
        Text("party/bo.yml").Should().Be("base: Base\nlayers: [Rider 1, Rider 2, Spurs]");
    }

    // A name between quotes can go on to the next line: the cursor is on the name from either line.
    [Test]
    public void NameWrittenOverTwoLinesIsRenamedFromEitherLine()
    {
        Write("rules/helmet.yml", "name: \"Great\n  Helm\"\nsheet:\n  Armor: { add: 1 }");
        Write("party/ada.yml", "base: Base\nlayers: [Great Helm]");
        const string letters = """{"start":{"line":0,"character":7},"end":{"line":1,"character":6}}""";

        Renamed("rules/helmet.yml", "Great").Should().Be(letters);
        Renamed("rules/helmet.yml", "Helm\"").Should().Be(letters);
        Refused("rules/helmet.yml", "Helm\"", "Great Helmet").Should().BeNull();
    }

    // Ada's note reads a warmth she does not have, and Bo wears the cloak that gives it. In her file the sheet asked about is hers:
    // the answer says she has no such value, and does not show Bo's.
    [Test]
    public void ValueOfACharacterFileThatItsSheetLacksIsNotShownOnAnotherSheet()
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Warmth: 1");
        Write("party/bo.yml", "base: Base\nlayers: [Cloak]");
        Write("party/ada.yml", "base: Base\nabout:\n  Note: \"Warm by {Warmth}\"\nlayers: [Helmet]");

        Shown("party/ada.yml", "Warmth").Should().Be("`party/ada.yml` has no Warmth on its sheet.");
        Shown("rules/cloak.yml", "Warmth").Should().StartWith("Warmth 1, on the sheet of `party/bo.yml`");
    }

    // A file may write a whole layer away from the margin. It is shown whole all the same, moved to the margin.
    [Test]
    public void LayerWrittenAwayFromTheMarginIsShownWhole()
    {
        Write("rules/helmet.yml", "# Keeps the rain off.\n  name: Helmet\n  sheet:\n    Armor: { add: 1 }");

        Shown("party/ada.yml", "Helmet").Should().Be(
            "`rules/helmet.yml`, line 2\n\n```yaml\n# Keeps the rain off.\nname: Helmet\nsheet:\n  Armor: { add: 1 }\n```");
    }

    // An editor asks what to show at the mouse only of a server that says it answers.
    [Test]
    public void EditorIsToldTheServerSaysWhatANameIs() =>
        Talk(Zero).First()["result"]!["capabilities"]!["hoverProvider"]!.GetValue<bool>().Should().BeTrue();

    // An editor offers to rename only with a server that says it does, and asks what it would rename of one that says it answers that.
    [Test]
    public void EditorIsToldTheServerRenames() =>
        Talk(Zero).First()["result"]!["capabilities"]!["renameProvider"]!["prepareProvider"]!.GetValue<bool>().Should().BeTrue();

    [Test]
    public void EditorIsToldWhatTheServerFollows()
    {
        var answer = Talk(Zero).First();

        answer["result"]!["capabilities"]!["textDocumentSync"]!.ToJsonString().Should().Be("""{"openClose":true,"change":1,"save":true}""");
    }

    // An editor asks where a name is defined only of a server that says it answers.
    [Test]
    public void EditorIsToldTheServerSaysWhereANameIsDefined() =>
        Talk(Zero).First()["result"]!["capabilities"]!["definitionProvider"]!.GetValue<bool>().Should().BeTrue();

    // And who uses a name.
    [Test]
    public void EditorIsToldTheServerSaysWhoUsesAName() =>
        Talk(Zero).First()["result"]!["capabilities"]!["referencesProvider"]!.GetValue<bool>().Should().BeTrue();

    [Test]
    public void RequestTheServerDoesNotKnowIsRefusedAndNotLeftWaiting() =>
        Talk(Zero).Last()["error"]!["code"]!.GetValue<int>().Should().Be(-32601);

    // The protocol asks for 0 after a shutdown, and 1 when the editor leaves without one.
    [TestCase(true, 0)]
    [TestCase(false, 1)]
    public void ExitCodeSaysWhetherTheEditorSaidGoodbye(bool shutdown, int code)
    {
        var said = new MemoryStream();
        if (shutdown)
            Say(said, new JsonObject { ["id"] = 1, ["method"] = "shutdown" });
        Say(said, Told("exit", null));
        said.Position = 0;

        new LanguageServer(["rules"], said, new MemoryStream(), TextWriter.Null, Zero).Run().Should().Be(code);
    }

    [Test]
    public void StartedWithNoFolderItSaysHowItIsStarted()
    {
        var errors = new StringWriter();

        Program.Run(["lsp"], new StringWriter(), errors).Should().Be(1);
        errors.ToString().Should().Contain("anyrpg lsp <rulebook folder> [character file or folder ...]");
    }

    // A table is a folder with a table.yml that names its book. The server is started on it as on a rulebook folder:
    // what docs/rule-files.md says in "The folder of a table".
    [Test]
    public void MistakeOfATableIsMarkedInTheFileItIsIn()
    {
        MakeTable();

        Marks().Should().Equal(Nothing);

        Write("friday/table.yml", "bok: ../rules");
        Marks().Should().Equal("friday/table.yml, line 1: unknown key 'bok'; expected one of: book.");

        Write("friday/table.yml", "book: ../rules");
        Write("rules/helmet.yml", Typo);
        Marks().Should().Equal($"rules/helmet.yml, line 3: {UnknownKey}");

        Write("rules/helmet.yml", Helmet);
        Write("friday/rules/gauntlets.yml", "name: Gauntlets\nsheet:\n  Armor: { ad: 2 }");
        Marks().Should().Equal($"friday/rules/gauntlets.yml, line 3: {UnknownKey}");
    }

    [Test]
    public void NameWrittenInATableGoesToItsBookAndIsUsedInBoth()
    {
        MakeTable();

        Definition("friday/party/cy.yml", "Helmet").Should().Be("rules/helmet.yml, line 1");
        Definition("friday/rules/gauntlets.yml", "Armor").Should().Be("rules/base.yml, line 4");

        // The files of the book come first, then the rules of the table, then its characters.
        Uses("friday/rules/gauntlets.yml", "Armor").Should().Equal(
            "rules/base.yml, line 4", "rules/helmet.yml, line 3", "friday/rules/gauntlets.yml, line 3");
        Uses("rules/helmet.yml", "Helmet").Should().Equal("rules/helmet.yml, line 1", "friday/party/cy.yml, line 2");

        // The file of the table and what else its folder holds are no rules: they use no name.
        Write("friday/table.yml", "book: ../rules # Helmet");
        Write("friday/notes.yml", "layers: [Helmet]");
        Uses("rules/helmet.yml", "Helmet").Should().Equal("rules/helmet.yml, line 1", "friday/party/cy.yml, line 2");
    }

    [Test]
    public void RenameFromATableChangesItsBookToo()
    {
        MakeTable();

        Rename("friday/party/cy.yml", "Helmet", "Helm").Should().Equal("rules/helmet.yml, line 1", "friday/party/cy.yml, line 2");

        Text("rules/helmet.yml").Should().StartWith("name: Helm\n");
        Marks().Should().Equal(Nothing);
    }

    // The folder friday is a table that plays the rules of the folder, with a rule and a character of its own.
    private void MakeTable()
    {
        Write("friday/table.yml", "book: ../rules");
        Write("friday/rules/gauntlets.yml", "name: Gauntlets\nsheet:\n  Armor: { add: 2 }");
        Write("friday/party/cy.yml", "base: Base\nlayers: [Helmet, Gauntlets]");
        _paths = ["friday", "friday/party"];
    }

    private static readonly TimeSpan Zero = TimeSpan.Zero;
    private static readonly string[] Nothing = [];

    // What the server marks when the editor opens the folder and says nothing more.
    private List<string> Marks() => Steps(Zero)[0];

    // What the server marks after each step: when the folder is opened, then after each group of things the editor says.
    // A mark reads as a mistake does, "file, line N: what is wrong", and a file told to have none says "no mistake".
    private List<List<string>> Steps(TimeSpan quiet, params JsonObject[][] said)
    {
        var steps = new List<List<string>> { new() };

        foreach (var message in Talk(quiet, said).Skip(1))
        {
            // The answer to the question that ends a step.
            if (message["error"] != null)
            {
                steps.Add([]);
                continue;
            }

            var file = FileAt((string)message["params"]!["uri"]!);
            var marks = message["params"]!["diagnostics"]!.AsArray()
                .Select(mark => $"{file}, line {mark!["range"]!["start"]!["line"]!.GetValue<long>() + 1}: {mark["message"]}").ToList();

            steps[^1].AddRange(marks.Count == 0 ? [$"{file}: no mistake"] : marks);
        }

        // The last answer ends the last step, and opens none.
        return steps[..^1];
    }

    // Where the server goes from a word of a file, as a mistake names a place: "rules/helmet.yml, line 1". Nothing when it goes nowhere,
    // and each place with "and" between them when it gives the editor more than one.
    private string? Definition(string file, string word, int letter = 1, string? typed = null, JsonObject[]? first = null) =>
        Answer(file, word, letter, typed, first) switch
        {
            null => null,
            JsonArray places => string.Join(" and ", places.Select(Said)),
            var place => Said(place),
        };

    private string Said(JsonNode? place) =>
        $"{FileAt((string)place!["uri"]!)}, line {place["range"]!["start"]!["line"]!.GetValue<long>() + 1}";

    // Who the server says uses a word of a file, each place as a mistake names one, in the order the server lists them.
    // Nothing when it lists nobody.
    private List<string>? Uses(string file, string word, int letter = 1, JsonObject[]? first = null) =>
        Listed(file, word, letter, first)?.Select(Said).ToList();

    // An editor says with the question whether it wants the line that declares the name in the list too.
    private JsonArray? Listed(string file, string word, int letter = 1, JsonObject[]? first = null) =>
        Answer(file, word, letter, first: first, what: "textDocument/references",
            with: new JsonObject { ["context"] = new JsonObject { ["includeDeclaration"] = true } }) as JsonArray;

    // What the server gives the editor to show at the mouse, on a word of a file: its text, which is Markdown. Nothing when it shows nothing.
    private string? Shown(string file, string word, int letter = 1, JsonObject[]? first = null)
    {
        var answer = Answer(file, word, letter, first: first, what: "textDocument/hover");
        answer?["contents"]!["kind"]!.GetValue<string>().Should().Be("markdown");

        return (string?)answer?["contents"]!["value"];
    }

    // The letters the server says a new name would go over, when the editor asks before it renames the word under the cursor.
    private string? Renamed(string file, string word, int letter = 1, JsonObject[]? first = null) =>
        Answer(file, word, letter, first: first, what: "textDocument/prepareRename")?.ToJsonString();

    // The lines the server changes to call the word under the cursor another name, each as a mistake names a place and in the order
    // the server gives them. The changes are then made in the files of the folder, as an editor makes them and saves.
    // Nothing when the server changes nothing.
    private List<string>? Rename(string file, string word, string to, int letter = 1, JsonObject[]? first = null)
    {
        if (Answer(file, word, letter, first: first, what: "textDocument/rename", with: new JsonObject { ["newName"] = to }) is not { } answer)
            return null;

        var lines = new List<string>();

        foreach (var (address, changes) in answer["changes"]!.AsObject())
        {
            var path = new Uri(address).LocalPath;
            var text = File.ReadAllText(path).Split('\n');

            lines.AddRange(changes!.AsArray().Select(change => $"{FileAt(address)}, line {change!["range"]!["start"]!["line"]!.GetValue<int>() + 1}"));

            // From the last to the first, so the letters of a change are still where the server counted them.
            foreach (var change in changes.AsArray().Reverse())
            {
                var (start, end) = (change!["range"]!["start"]!, change["range"]!["end"]!);
                var line = start["line"]!.GetValue<int>();
                end["line"]!.GetValue<int>().Should().Be(line, "a name is on one line");

                text[line] = text[line][..start["character"]!.GetValue<int>()] + change["newText"] + text[line][end["character"]!.GetValue<int>()..];
            }

            File.WriteAllText(path, string.Join('\n', text));
        }

        return lines;
    }

    // What the server says when it refuses to call the word under the cursor another name, and nothing when it does not refuse.
    private string? Refused(string file, string word, string to, int letter = 1) =>
        (string?)Reply(file, word, letter, null, null, "textDocument/rename", new JsonObject { ["newName"] = to })["error"]?["message"];

    private string Text(string path) => File.ReadAllText(In(path));

    // What the server answers when the editor asks where the word under the cursor is defined, or something else of it.
    // It asks as an editor does: the file is open, with the text of the disk unless another is typed, and the cursor is
    // so many letters into the word, its line and its letter counted from 0. What the editor said first goes before.
    private JsonNode? Answer(string file, string word, int letter = 1, string? typed = null, JsonObject[]? first = null,
        string what = "textDocument/definition", JsonObject? with = null)
    {
        var answer = Reply(file, word, letter, typed, first, what, with);
        answer["error"].Should().BeNull("the server knows the question, and does not refuse it");

        return answer["result"];
    }

    // The whole answer, which says what the server refuses too. What goes with the question is said beside the file and the cursor.
    private JsonObject Reply(string file, string word, int letter, string? typed, JsonObject[]? first, string what, JsonObject? with)
    {
        var text = typed ?? File.ReadAllText(In(file));
        var before = text[..(text.IndexOf(word, StringComparison.Ordinal) + letter)];
        var ask = new JsonObject
        {
            ["id"] = "go",
            ["method"] = what,
            ["params"] = new JsonObject
            {
                ["textDocument"] = new JsonObject { ["uri"] = Address(file) },
                ["position"] = new JsonObject { ["line"] = before.Count(end => end == '\n'), ["character"] = before.Length - before.LastIndexOf('\n') - 1 },
            },
        };

        foreach (var (name, said) in with ?? [])
            ask["params"]![name] = said?.DeepClone();

        // Each thing said first is checked before the next, so the server has read the rules as they were after each.
        return Talk(Zero, [.. (first ?? []).Select(message => new[] { message }), [Open(file, text), ask]])
            .Single(message => message["id"]?.ToString() == "go");
    }

    // The file of an address, by its path from the folder the editor has open.
    private string FileAt(string address) =>
        Path.GetRelativePath(_folder.FullName, new Uri(address).LocalPath).Replace('\\', '/');

    // Everything the server says back, in order. The editor opens the folder, then says each group of things,
    // and after each it asks something the server does not know: that is answered once the check asked for before it is done,
    // so what is marked before the answer is what that step marks.
    private List<JsonObject> Talk(TimeSpan quiet, params JsonObject[][] said)
    {
        var editor = new MemoryStream();
        var asked = 0;
        void Ask(string what, JsonObject? with = null) => Say(editor, new JsonObject { ["id"] = ++asked, ["method"] = what, ["params"] = with });

        Ask("initialize", new JsonObject { ["rootUri"] = new Uri(_folder.FullName).AbsoluteUri });
        Say(editor, Told("initialized", new JsonObject()));
        Ask("anyrpg/wait");

        foreach (var step in said)
        {
            foreach (var message in step)
                Say(editor, message);

            Ask("anyrpg/wait");
        }

        editor.Position = 0;
        var server = new MemoryStream();
        // The paths are written from the folder the editor has open, as in the settings of an editor.
        _ = new LanguageServer(_paths, editor, server, TextWriter.Null, quiet).Run();

        return Heard(server.ToArray()).ToList();
    }

    internal static IEnumerable<JsonObject> Heard(byte[] bytes)
    {
        var at = 0;

        while (at < bytes.Length)
        {
            var end = bytes.AsSpan(at).IndexOf("\r\n\r\n"u8) + at;
            var length = int.Parse(Encoding.ASCII.GetString(bytes, at, end - at).Split(':')[1]);

            yield return JsonNode.Parse(bytes.AsSpan(end + 4, length))!.AsObject();
            at = end + 4 + length;
        }
    }

    // A message as the protocol frames it: its length in bytes, an empty line, and its JSON.
    internal static void Say(Stream to, JsonObject message)
    {
        message["jsonrpc"] = "2.0";
        var body = JsonSerializer.SerializeToUtf8Bytes(message);

        to.Write(Encoding.ASCII.GetBytes($"Content-Length: {body.Length}\r\n\r\n"));
        to.Write(body);
    }

    private static JsonObject Told(string what, JsonObject? with) => new() { ["method"] = what, ["params"] = with };

    private JsonObject Open(string file, string text) =>
        Told("textDocument/didOpen", new JsonObject { ["textDocument"] = new JsonObject { ["uri"] = Address(file), ["text"] = text } });

    private JsonObject Change(string file, string text) => Told("textDocument/didChange", new JsonObject
    {
        ["textDocument"] = new JsonObject { ["uri"] = Address(file) },
        ["contentChanges"] = new JsonArray(new JsonObject { ["text"] = text }),
    });

    private JsonObject Close(string file) =>
        Told("textDocument/didClose", new JsonObject { ["textDocument"] = new JsonObject { ["uri"] = Address(file) } });

    private string Address(string file) => new Uri(In(file)).AbsoluteUri;

    private string In(string path) => Path.Combine(_folder.FullName, path.Replace('/', Path.DirectorySeparatorChar));

    private void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(In(path))!);
        File.WriteAllText(In(path), text);
    }
}
