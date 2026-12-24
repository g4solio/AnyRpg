using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnyRpg.Rules;

namespace AnyRpg.Cli;

/// <summary>
/// The language server: the program an editor starts to have the mistakes of the rules marked where they are written,
/// as they are typed. It talks with the editor in the Language Server Protocol, on the input and the output it is given.
/// It finds what <c>anyrpg check</c> finds, with the same code, in the text the editor has: saved or not.
/// It marks the first mistake of each file, as the check prints it, and nothing else: it completes no word and goes to no name.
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

        try
        {
            if (Program.RulesOf(folder, out var mistakes, TextOf) is not { } rules)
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
    private JsonObject Mark(string file, long line, string message)
    {
        var written = "";
        try
        {
            written = TextOf(file).Split('\n').ElementAtOrDefault((int)line - 1)?.TrimEnd() ?? "";
        }
        // A file that cannot be opened is marked at the start of its line.
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
        }

        JsonObject At(int letter) => new() { ["line"] = Math.Max(line - 1, 0), ["character"] = letter };

        return new JsonObject
        {
            ["range"] = new JsonObject { ["start"] = At(written.Length - written.TrimStart().Length), ["end"] = At(written.Length) },
            ["severity"] = Error,
            ["source"] = "anyrpg",
            ["message"] = message,
        };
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
