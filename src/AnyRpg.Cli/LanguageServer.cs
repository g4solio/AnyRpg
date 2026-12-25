using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnyRpg.Rules;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace AnyRpg.Cli;

/// <summary>
/// The language server: the program an editor starts to have the mistakes of the rules marked where they are written,
/// as they are typed. It talks with the editor in the Language Server Protocol, on the input and the output it is given.
/// It finds what <c>anyrpg check</c> finds, with the same code, in the text the editor has: saved or not.
/// It marks the first mistake of each file, as the check prints it, and goes from the name of a layer to where the layer is written.
/// Nothing else: it completes no word, and goes to no value.
/// </summary>
internal sealed class LanguageServer
{
    // The protocol's numbers: a request the server does not know, and a mistake as an editor marks it.
    private const int MethodNotFound = -32601;
    private const int Error = 1;

    private readonly string[] _paths;
    private readonly Stream _input;
    private readonly Stream _output;
    private readonly TextWriter _errors;
    private readonly TimeSpan _quiet;
    private readonly object _writing = new();
    private readonly object _checking = new();

    // The files the editor has open, by their whole path: the address the editor gives each, and its text as typed.
    // Windows tells no capital from a small letter in a path, and an editor can write the drive either way.
    private readonly ConcurrentDictionary<string, (string Address, string Text)> _open =
        new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    // The addresses that have a mark, to take it away when the mistake is mended.
    private HashSet<string> _marked = [];

    // The folder the editor has open: the paths the server was started with are read from it.
    private string? _root;

    // The rules as the last check read them, and nothing while they have a mistake or cannot be opened:
    // the line a layer was on at an earlier check may be another now.
    private Rulebook? _rules;

    // The keys that write no layer: the values, the features, the facts and the checks of a rule file,
    // and the facts and the numbers of a character file. A word under one of them names none, whatever it is called.
    // ponytail: these words, and those NamesALayer knows, are written here again, as the readers of the engine keep
    // theirs to themselves. Ask the engine when it says them.
    private static readonly string[] NoLayers = ["sheet", "features", "about", "checks", "values"];

    private Task _last = Task.CompletedTask;
    private int _asked;
    private bool _down;

    /// <param name="paths">The rulebook folder, then the character files and folders: what <c>anyrpg check</c> takes.</param>
    /// <param name="input">What the editor says.</param>
    /// <param name="output">What the server answers. Nothing else is written there.</param>
    /// <param name="errors">Where a fault of this program is said: an editor keeps it with what its servers say.</param>
    /// <param name="quiet">How long nothing is typed before the files are checked.</param>
    public LanguageServer(string[] paths, Stream input, Stream output, TextWriter errors, TimeSpan quiet)
    {
        _paths = paths;
        _input = input;
        _output = output;
        _errors = errors;
        _quiet = quiet;
    }

    /// <summary>Talks with the editor until it says to exit, or stops talking. The exit code is the one the protocol asks for.</summary>
    public int Run()
    {
        while (Receive() is { } message)
        {
            var method = (string?)message["method"];
            var id = message["id"];
            var said = message["params"];

            // A request is answered once the check asked for before it is done, so its answer comes after the marks.
            if (id != null)
                _last.Wait();

            switch (method)
            {
                case "initialize":
                    _root = RootOf(said);
                    Answer(id, new JsonObject
                    {
                        // The files as they are opened and closed, the whole text at each change, and each save.
                        ["capabilities"] = new JsonObject
                        {
                            ["textDocumentSync"] = new JsonObject { ["openClose"] = true, ["change"] = 1, ["save"] = true },
                            // And it says where the name under the cursor is defined, when the editor asks.
                            ["definitionProvider"] = true,
                        },
                        ["serverInfo"] = new JsonObject { ["name"] = "anyrpg" },
                    });
                    break;

                case "initialized" or "textDocument/didSave":
                    Soon();
                    break;

                case "textDocument/didOpen":
                    Keep((string?)said?["textDocument"]?["uri"], (string?)said?["textDocument"]?["text"]);
                    break;

                // The whole text comes with each change, as the server asked: the last one is the text now.
                case "textDocument/didChange":
                    Keep((string?)said?["textDocument"]?["uri"], (string?)(said?["contentChanges"] as JsonArray)?.LastOrDefault()?["text"]);
                    break;

                // The text of the disk counts again.
                case "textDocument/didClose":
                    if (PathOf((string?)said?["textDocument"]?["uri"]) is { } closed && _open.TryRemove(closed, out _))
                        Soon();
                    break;

                // The check asked for before it is done by now, so the rules are those of the text the editor has.
                case "textDocument/definition":
                    Answer(id, Definition(said));
                    break;

                case "shutdown":
                    _down = true;
                    Answer(id, null);
                    break;

                case "exit":
                    return _down ? 0 : 1;

                // A request gets an answer, and what else the editor says needs none.
                default:
                    if (id != null && method != null)
                        Send(new JsonObject
                        {
                            ["id"] = id.DeepClone(),
                            ["error"] = new JsonObject { ["code"] = MethodNotFound, ["message"] = $"anyrpg lsp does not answer '{method}'." },
                        });
                    break;
            }
        }

        return _down ? 0 : 1;
    }

    private void Keep(string? address, string? text)
    {
        if (address == null || text == null || PathOf(address) is not { } path)
            return;

        _open[path] = (address, text);
        Soon();
    }

    // Checks once nothing was typed for a moment. A check takes the whole rulebook and every character,
    // so one for each letter typed would be wasted: the last one says all there is.
    private void Soon()
    {
        var mine = Interlocked.Increment(ref _asked);

        _last = Task.Delay(_quiet).ContinueWith(_ =>
        {
            // Something was typed since: the check asked for then does the work of this one.
            if (mine != Volatile.Read(ref _asked))
                return;

            lock (_checking)
            {
                try
                {
                    Check();
                }
                // A fault of this program. The editor goes on, and so does the server: the next check may pass.
                catch (Exception fault)
                {
                    _errors.WriteLine(fault);
                }
            }
        }, TaskScheduler.Default);
    }

    private void Check()
    {
        var folder = Whole(_paths[0]);
        var found = new List<(string File, long Line, string Problem, string? Of)>();

        // The marks stay as they were when the rules cannot be opened. The places to go to do not.
        _rules = null;

        try
        {
            if ((_rules = Program.RulesOf(folder, out var mistakes, TextOf)) is not { } rules)
                found.AddRange(mistakes.Select(mistake => (Path.Combine(folder, mistake.FileName), mistake.Line, mistake.Problem, (string?)null)));
            else
                found.AddRange(_paths.Skip(1).Select(Whole)
                    // A file or a folder that is not there has nothing to mark.
                    .Where(path => File.Exists(path) || Directory.Exists(path))
                    .SelectMany(Program.CharacterFiles)
                    .Select(file => MistakeOf(file.File, file.Name, rules, folder))
                    .OfType<(string, long, string, string?)>());
        }
        // The folder of the rules is not there, or a file cannot be opened right now: the marks stay as they are.
        catch (Exception problem) when (problem is Core.MistakeException or IOException or UnauthorizedAccessException)
        {
            _errors.WriteLine(problem.Message);
            return;
        }

        // One rule can be a mistake on the sheet of every character: it is marked once, and says the first and how many more.
        var marks = found.GroupBy(mistake => (mistake.File, mistake.Line, mistake.Problem))
            .Select(same => (same.Key.File, same.Key.Line, Message: Named(same.Key.Problem, [.. same.Select(mistake => mistake.Of).OfType<string>()])))
            .GroupBy(mark => AddressOf(mark.File))
            .ToDictionary(file => file.Key, file => file.Select(mark => Mark(mark.File, mark.Line, mark.Message)).ToArray());

        foreach (var (address, of) in marks)
            Publish(address, of);

        // A file that had a mark and has no mistake now is told so.
        foreach (var mended in _marked.Except(marks.Keys))
            Publish(mended, []);

        _marked = [.. marks.Keys];
    }

    // Where the layer named under the cursor is written, for the editor to go there: its rule file, and the words of its line,
    // since a place keeps the line and no letter. Nothing when the cursor is on no name of a layer, and nothing while
    // the rules have a mistake: the line a layer was on when they were last read may be another now.
    // Nothing either under a key that writes no layer: a value, a feature, a fact or a check may be called as a layer is.
    // ponytail: any other word that is the name of a layer goes to that layer, also a group or a choice called as one.
    // Go only from the keys that name a layer when that misleads.
    private JsonObject? Definition(JsonNode? said)
    {
        if (_rules is not { } rules
            || PathOf((string?)said?["textDocument"]?["uri"]) is not { } asked
            || (long?)said?["position"]?["line"] is not { } line
            || (long?)said?["position"]?["character"] is not { } letter)
            return null;

        try
        {
            if (WordAt(TextOf(asked), line, letter) is not (var name, var under) || !NamesALayer(under) || rules.Layer(name).At is not { } at)
                return null;

            var file = Path.Combine(Whole(_paths[0]), at.File);

            return new JsonObject { ["uri"] = AddressOf(file), ["range"] = Words(file, at.Line) };
        }
        // The word is no name of a layer, or the file the cursor is in cannot be opened.
        catch (Exception problem) when (problem is KeyNotFoundException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // Whether a word under these keys, the outermost first, can be the name of a layer: not under a key that writes none.
    // A key is a name its writer chose, and no keyword whatever it is called, where a file names things: under picks
    // the layer that asks and then its choice, under choose a choice, and under with the layer a part waits for.
    private static bool NamesALayer(string[] under)
    {
        var names = 0;

        foreach (var key in under)
        {
            if (names > 0)
                names--;
            else if (NoLayers.Contains(key))
                return false;
            else
                names = key switch { "picks" => 2, "choose" or "with" => 1, _ => 0 };
        }

        return true;
    }

    // The word of a YAML text the cursor is on, a name, a keyword or a number, with the keys it is under, the outermost first.
    // An editor has the cursor between two letters, so before the first letter of a word and after its last it is on the word.
    // Between two words it is on none.
    private static (string Word, string[] Under)? WordAt(string text, long line, long letter)
    {
        // The YAML reader counts lines and letters from 1, and the editor from 0.
        var cursor = (line + 1, letter + 1);
        var yaml = new Parser(new StringReader(text));

        // The maps and the lists the reader is in. A map says whether a key comes next, and which key the reader is under.
        var open = new List<(bool Map, bool KeyNext, string? Key)>();

        try
        {
            while (yaml.MoveNext())
            {
                if (yaml.Current is MappingEnd or SequenceEnd)
                    open.RemoveAt(open.Count - 1);

                if (yaml.Current is not (Scalar or MappingStart or SequenceStart or AnchorAlias))
                    continue;

                // In a map a key and its value take turns. A key is under the keys of the maps around it, and not under the key before it.
                var key = open.Count > 0 && open[^1] is { Map: true, KeyNext: true };

                if (open.Count > 0 && open[^1].Map)
                    open[^1] = (true, !key, key ? (yaml.Current as Scalar)?.Value : open[^1].Key);

                if (yaml.Current is Scalar word
                    && (word.Start.Line, word.Start.Column).CompareTo(cursor) <= 0
                    && cursor.CompareTo((word.End.Line, word.End.Column)) <= 0)
                    return (word.Value, [.. open.SkipLast(key ? 1 : 0).Select(around => around.Key).OfType<string>()]);

                if (yaml.Current is MappingStart or SequenceStart)
                    open.Add((yaml.Current is MappingStart, yaml.Current is MappingStart, null));
            }
        }
        // A text being typed is often no YAML: the reader stops there, in any of these ways, and a word after that place is not found.
        catch (Exception problem) when (problem is YamlException or InvalidOperationException or ArgumentException)
        {
        }

        return null;
    }

    // The first mistake of a character file, with the file and the line to mark: its own, or the rule it blames.
    // A mistake of the file itself says only what is wrong there. One of a rule names the character, to say whose sheet it is on.
    private (string File, long Line, string Problem, string? Of)? MistakeOf(string file, string name, Rulebook rules, string folder) =>
        Program.Read(() => TextOf(file), name, rules, character => Program.SheetOf(character, rules)) switch
        {
            (_, null, _, _) => null,
            (_, { } mistake, { } line, { } rule) => (Path.Combine(folder, rule), line, Rest(mistake, $"{name}: "), name),
            (_, { } mistake, { } line, null) => (file, line, Rest(mistake, $"{name}, line {line}: "), null),
            // A mistake that knows no line is marked on the first one of the character file.
            (_, { } mistake, null, _) => (file, 1, Rest(mistake, $"{name}: "), null),
        };

    private static string Rest(string text, string start) =>
        text.StartsWith(start, StringComparison.Ordinal) ? text[start.Length..] : text;

    private static string Named(string problem, IReadOnlyList<string> of) => of.Count switch
    {
        0 => problem,
        1 => $"{of[0]}: {problem}",
        _ => $"{of[0]} and {of.Count - 1} more: {problem}",
    };

    // A mark on the words of a line, not on the spaces before them.
    private JsonObject Mark(string file, long line, string message) => new()
    {
        ["range"] = Words(file, line),
        ["severity"] = Error,
        ["source"] = "anyrpg",
        ["message"] = message,
    };

    // Where the words of a line are, as the protocol says it: lines and letters are counted from 0.
    private JsonObject Words(string file, long line)
    {
        var written = "";
        try
        {
            written = TextOf(file).Split('\n').ElementAtOrDefault((int)line - 1)?.TrimEnd() ?? "";
        }
        // The words of a file that cannot be opened are not known: the start of the line stands for them.
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
        }

        JsonObject At(int letter) => new() { ["line"] = Math.Max(line - 1, 0), ["character"] = letter };

        return new JsonObject { ["start"] = At(written.Length - written.TrimStart().Length), ["end"] = At(written.Length) };
    }

    private void Publish(string address, JsonObject[] marks) => Send(new JsonObject
    {
        ["method"] = "textDocument/publishDiagnostics",
        ["params"] = new JsonObject { ["uri"] = address, ["diagnostics"] = new JsonArray([.. marks]) },
    });

    // The text the editor has of a file, saved or not, and the text of the disk for a file it does not have open.
    private string TextOf(string file) =>
        _open.TryGetValue(Path.GetFullPath(file), out var typed) ? typed.Text : File.ReadAllText(file);

    // An open file keeps the address the editor gave it, so the editor knows the file the marks are of.
    private string AddressOf(string file) =>
        _open.TryGetValue(Path.GetFullPath(file), out var typed) ? typed.Address : new Uri(Path.GetFullPath(file)).AbsoluteUri;

    private string Whole(string path) => Path.GetFullPath(path, _root ?? Environment.CurrentDirectory);

    // A text that is in no file, like one not saved once yet, has an address that is no path.
    // An editor can write the colon of a drive as %3A, and .NET then reads /c:/rules where c:\rules is meant.
    private static string? PathOf(string? address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var parsed) || !parsed.IsFile)
            return null;

        var path = parsed.LocalPath;

        return Path.GetFullPath(OperatingSystem.IsWindows() && path is ['/', _, ':', ..] ? path[1..] : path);
    }

    private static string? RootOf(JsonNode? said) =>
        PathOf((string?)(said?["workspaceFolders"] as JsonArray)?.FirstOrDefault()?["uri"] ?? (string?)said?["rootUri"])
        ?? (string?)said?["rootPath"];

    private void Answer(JsonNode? id, JsonNode? result) =>
        Send(new JsonObject { ["id"] = id?.DeepClone(), ["result"] = result });

    // A message is its length in bytes, an empty line, and its JSON.
    private void Send(JsonObject message)
    {
        message["jsonrpc"] = "2.0";
        var body = JsonSerializer.SerializeToUtf8Bytes(message);

        lock (_writing)
        {
            _output.Write(Encoding.ASCII.GetBytes($"Content-Length: {body.Length}\r\n\r\n"));
            _output.Write(body);
            _output.Flush();
        }
    }

    // The next message of the editor, or nothing once it stops talking. A message that is no JSON object is passed over.
    private JsonObject? Receive()
    {
        while (true)
        {
            var length = -1;

            while (Line() is { } line)
            {
                if (line.Length == 0)
                    break;

                if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                    _ = int.TryParse(line["Content-Length:".Length..].Trim(), out length);
            }

            if (length < 0)
                return null;

            var body = new byte[length];
            try
            {
                _input.ReadExactly(body);
            }
            catch (EndOfStreamException)
            {
                return null;
            }

            try
            {
                if (JsonNode.Parse(body) is JsonObject message)
                    return message;
            }
            catch (JsonException)
            {
            }
        }
    }

    // A line of the headers, without its end, or nothing at the end of the input.
    private string? Line()
    {
        var line = new StringBuilder();

        while (_input.ReadByte() is var letter and >= 0)
        {
            if (letter == '\n')
                return line.ToString().TrimEnd('\r');

            line.Append((char)letter);
        }

        return null;
    }
}
