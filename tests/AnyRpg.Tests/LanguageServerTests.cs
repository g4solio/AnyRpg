using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnyRpg.Cli;

namespace AnyRpg.Tests;

/// <summary>
/// The language server, talked with as an editor does: what it is told of the files, and what it marks in them.
/// No program is started: the server reads what the editor says from memory, and its answers are read back from there.
/// </summary>
public class LanguageServerTests
{
    private const string Helmet = "name: Helmet\nsheet:\n  Armor: { add: 1 }";
    private const string Typo = "name: Helmet\nsheet:\n  Armor: { ad: 1 }";
    private const string UnknownKey = "unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.";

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

    [Test]
    public void EditorIsToldWhatTheServerFollows()
    {
        var answer = Talk(Zero).First();

        answer["result"]!["capabilities"]!["textDocumentSync"]!.ToJsonString().Should().Be("""{"openClose":true,"change":1,"save":true}""");
    }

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

            var file = Path.GetRelativePath(_folder.FullName, new Uri((string)message["params"]!["uri"]!).LocalPath).Replace('\\', '/');
            var marks = message["params"]!["diagnostics"]!.AsArray()
                .Select(mark => $"{file}, line {mark!["range"]!["start"]!["line"]!.GetValue<long>() + 1}: {mark["message"]}").ToList();

            steps[^1].AddRange(marks.Count == 0 ? [$"{file}: no mistake"] : marks);
        }

        // The last answer ends the last step, and opens none.
        return steps[..^1];
    }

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
