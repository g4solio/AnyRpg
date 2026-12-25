using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnyRpg.Cli;

namespace AnyRpg.Tests;

/// <summary>
/// The language server, talked with as an editor does: what it is told of the files, what it marks in them,
/// and where it goes from the name of a layer.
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

    [SetUp]
    public void MakeFolder()
    {
        _folder = Directory.CreateTempSubdirectory("anyrpg-tests");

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

    // A keyword and a value.
    [TestCase("values")]
    [TestCase("Grit")]
    public void WordThatIsNoNameOfALayerGoesNowhere(string word) =>
        Definition("party/ada.yml", word).Should().BeNull();

    // A value, a feature, a fact and a check are no layers, also when one is called as a layer is: as the helmet, here.
    // Under the words that write those, nothing goes anywhere. The name under brings, further down the same file, still goes to its layer.
    [TestCase("sheet:\n  Helmet: 1")]
    [TestCase("features:\n  Helmet: It hides the face.")]
    [TestCase("about:\n  Worn with: Helmet")]
    [TestCase("checks:\n  Helmet: Grit >= 0")]
    [TestCase("with:\n  Base:\n    sheet:\n      Helmet: 1")]
    public void WordUnderWhatWritesNoLayerGoesNowhere(string written)
    {
        Write("rules/cloak.yml", $"name: Cloak\n{written}\nbrings: Helmet");

        Definition("rules/cloak.yml", "Helmet").Should().BeNull();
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

    // The same in a character file, for a number it enters and a fact it says. The name under layers still goes.
    [TestCase("values:\n  Helmet: 2")]
    [TestCase("about:\n  Wears: Helmet")]
    public void WordUnderWhatWritesNoLayerInACharacterFileGoesNowhere(string written)
    {
        Write("rules/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3\n  Helmet: 0");
        Write("party/ada.yml", $"base: Base\n{written}\nlayers: [Helmet]");

        Definition("party/ada.yml", "Helmet").Should().BeNull();
        Definition("party/ada.yml", "[Helmet", letter: 2).Should().Be("rules/helmet.yml, line 1");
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

    // Where the server goes from a word of a file, as a mistake names a place: "rules/helmet.yml, line 1". Nothing when it goes nowhere.
    private string? Definition(string file, string word, int letter = 1, string? typed = null, JsonObject[]? first = null) =>
        Answer(file, word, letter, typed, first) is { } place
            ? $"{FileAt((string)place["uri"]!)}, line {place["range"]!["start"]!["line"]!.GetValue<long>() + 1}"
            : null;

    // What the server answers when the editor asks where the word under the cursor is defined. It asks as an editor does:
    // the file is open, with the text of the disk unless another is typed, and the cursor is so many letters into the word,
    // its line and its letter counted from 0. What the editor said first goes before.
    private JsonNode? Answer(string file, string word, int letter = 1, string? typed = null, JsonObject[]? first = null)
    {
        var text = typed ?? File.ReadAllText(In(file));
        var before = text[..(text.IndexOf(word, StringComparison.Ordinal) + letter)];
        var ask = new JsonObject
        {
            ["id"] = "go",
            ["method"] = "textDocument/definition",
            ["params"] = new JsonObject
            {
                ["textDocument"] = new JsonObject { ["uri"] = Address(file) },
                ["position"] = new JsonObject { ["line"] = before.Count(end => end == '\n'), ["character"] = before.Length - before.LastIndexOf('\n') - 1 },
            },
        };

        // Each thing said first is checked before the next, so the server has read the rules as they were after each.
        var answer = Talk(Zero, [.. (first ?? []).Select(message => new[] { message }), [Open(file, text), ask]])
            .Single(message => message["id"]?.ToString() == "go");
        answer["error"].Should().BeNull("the server knows the question");

        return answer["result"];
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
        _ = new LanguageServer(["rules", "party"], editor, server, TextWriter.Null, quiet).Run();

        return Heard(server.ToArray()).ToList();
    }

    private static IEnumerable<JsonObject> Heard(byte[] bytes)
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
    private static void Say(Stream to, JsonObject message)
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
