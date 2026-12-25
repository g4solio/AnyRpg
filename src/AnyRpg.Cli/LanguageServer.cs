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
/// It marks the first mistake of each file, as the check prints it. It goes from the name of a layer to where the layer is written,
/// and from the name of a value to where the value starts, and it lists who uses the name. Nothing else: it completes no word.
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

    // The base layers the character files name, as the last check read them. Where a value starts is asked of each.
    private readonly HashSet<string> _bases = [];

    // What a file writes at a word: the name of a layer, the name of a value, a formula,
    // a text with its formulas in braces, or none of them.
    private enum Writes { Layer, Value, Formula, Text, Nothing }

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
                            // And it says where the name under the cursor is defined, and who uses it, when the editor asks.
                            ["definitionProvider"] = true,
                            ["referencesProvider"] = true,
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

                case "textDocument/references":
                    Answer(id, Uses(said));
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
        _bases.Clear();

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

    // Where the editor goes from the word under the cursor: to where the layer it names is written, or to where the value
    // it names starts. A place is a rule file and the words of a line, since a place keeps the line and no letter.
    // A value that starts in two base layers has two places, and the editor is given both.
    // Nothing when the word names neither where it is written, and nothing while the rules have a mistake:
    // the line a layer was on when they were last read may be another now.
    // ponytail: where a file names layers, any word that is the name of a layer goes to that layer, also a group or a choice
    // called as one. Go only from the keys that name a layer when that misleads.
    private JsonNode? Definition(JsonNode? said)
    {
        if (_rules is not { } rules
            || PathOf((string?)said?["textDocument"]?["uri"]) is not { } asked
            || (long?)said?["position"]?["line"] is not { } line
            || (long?)said?["position"]?["character"] is not { } letter)
            return null;

        try
        {
            if (NamedAt(TextOf(asked), line, letter) is not (var layer, var name))
                return null;

            Core.Place[] places = layer switch
            {
                true => rules.Layer(name).At is { } at ? [at] : [],
                false => StartsOf(name, rules),
            };

            JsonNode Where(Core.Place at)
            {
                var file = Path.Combine(Whole(_paths[0]), at.File);

                return new JsonObject { ["uri"] = AddressOf(file), ["range"] = Words(file, at.Line) };
            }

            return places.Length switch { 0 => null, 1 => Where(places[0]), _ => new JsonArray([.. places.Select(Where)]) };
        }
        // The word is no name of a layer, or the file the cursor is in cannot be opened.
        catch (Exception problem) when (problem is KeyNotFoundException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // Who uses the name under the cursor: every place a rule file or a character file writes the name of that layer,
    // or the name of that value. A value is written where a line starts it or changes it, where a formula or the braces
    // of a text read it, and where a character file enters it. A place is the letters of the name.
    // The rule files come first and the character files after them, each in the order the check reads them, a file from its top.
    // Nothing when the word names no layer and no value where it is written, and nothing while the rules have a mistake:
    // what a word names is not known until they are read.
    // ponytail: a use is told by the words that say where to go from, so a group or a choice called as a layer is listed with it.
    // ponytail: a level is asked about from a line that names it, as "Fighter 3" does. Its own line has its number alone,
    // which is the name of no layer: ask the engine which layer is written there when levels are asked about from their own line.
    // ponytail: the line that writes the name is listed whether the editor asks for it or not.
    // Read includeDeclaration when an editor that asks to leave it out is used.
    // ponytail: every file is read again at each question. Keep the words of each from the check if that is ever felt.
    private JsonNode? Uses(JsonNode? said)
    {
        if (_rules is not { } rules
            || PathOf((string?)said?["textDocument"]?["uri"]) is not { } asked
            || (long?)said?["position"]?["line"] is not { } line
            || (long?)said?["position"]?["character"] is not { } letter)
            return null;

        try
        {
            if (NamedAt(TextOf(asked), line, letter) is not (var layer, var name))
                return null;

            // A word that names nothing is used by nobody. A name that is no layer is refused where the layer is asked for.
            var written = layer ? rules.Layer(name).At : null;

            if (!layer && !rules.Starts(name).Any())
                return null;

            // The rule files are those of a folder, found as the character files of one are.
            // A path that is not there has no file, as for the check: a rulebook may have no characters yet.
            var files = _paths.Select(Whole)
                .Where(path => File.Exists(path) || Directory.Exists(path))
                .SelectMany(Program.CharacterFiles)
                .Select(file => file.File)
                .Distinct()
                .ToList();

            // Each file is read once, so every place of the list is of one text of the file.
            var texts = files.Select(TextOf).ToList();

            // Each use is a file, the line and the letter it starts at, and the line and the letter it ends before, counted from 0.
            var uses = new List<(int File, long Line, long Letter, long LastLine, long End)>();

            // A file is said by its number among the files.
            foreach (var (file, text) in texts.Index())
            {
                var lines = text.Split('\n');

                foreach (var word in WordsIn(text))
                {
                    var writes = WrittenAt(word.Under, word.Key);

                    // The name, where a file writes the name of a layer or of a value and nothing else.
                    if (writes == (layer ? Writes.Layer : Writes.Value) && word.Text == name)
                        uses.Add((file, word.From.Line - 1, word.From.Column - 1 + word.Quote, word.To.Line - 1, word.To.Column - 1 - word.Quote));

                    if (layer || writes is not (Writes.Formula or Writes.Text))
                        continue;

                    // A formula, or a text with its formulas in braces: the names it reads, on each of its lines.
                    for (var at = (int)word.From.Line; at <= word.To.Line; at++)
                    {
                        var read = lines.ElementAtOrDefault(at - 1) ?? "";
                        var first = at == word.From.Line ? (int)Math.Min(word.From.Column - 1 + word.Quote, read.Length) : 0;
                        var last = at == word.To.Line ? Math.Min(word.To.Column - 1, read.Length) : read.Length;

                        for (var found = read.IndexOf(name, first, StringComparison.Ordinal);
                             found >= 0 && found + name.Length <= last;
                             found = read.IndexOf(name, found + 1, StringComparison.Ordinal))
                        {
                            if (NameAt(read, found, first, writes == Writes.Text, word.Twice) == name)
                                uses.Add((file, at - 1, found, at - 1, found + name.Length));
                        }
                    }
                }
            }

            // A level is written at its number, which is not its name: the words of that line are its place among the uses.
            if (written != null
                && files.IndexOf(Path.GetFullPath(Path.Combine(Whole(_paths[0]), written.File))) is >= 0 and var of
                && !uses.Any(use => use.File == of && use.Line == written.Line - 1))
            {
                var (from, to) = WordsOf(texts[of], written.Line);

                uses.Add((of, written.Line - 1, from, written.Line - 1, to));
            }

            return new JsonArray([.. uses.Order().Select(use => new JsonObject
            {
                ["uri"] = AddressOf(files[use.File]),
                ["range"] = Range(use.Line, use.Letter, use.LastLine, use.End),
            })]);
        }
        // The word is no name of a layer, or a file cannot be opened: a list without that file would say less than it seems to.
        catch (Exception problem) when (problem is KeyNotFoundException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // What the word under the cursor names, a layer or a value, and which. Nothing where the file writes neither.
    // The name is not looked up here: a word in the place of a name may be the name of nothing.
    private static (bool Layer, string Name)? NamedAt(string text, long line, long letter)
    {
        if (WordAt(text, line, letter) is not { } word)
            return null;

        var read = text.Split('\n').ElementAtOrDefault((int)line) ?? "";

        // A formula and a text are looked at from where they start on the line of the cursor: what is before is not of them.
        var from = word.From.Line == line + 1 ? word.From.Column - 1 + word.Quote : 0;

        return WrittenAt(word.Under, word.Key) switch
        {
            Writes.Layer => (true, word.Text),
            Writes.Value => (false, word.Text),
            Writes.Formula => (false, NameAt(read, letter, from, text: false, word.Twice)),
            Writes.Text => (false, NameAt(read, letter, from, text: true, word.Twice)),
            _ => null,
        };
    }

    // What is written at a word under these keys, the outermost first: what the keyword it is under writes.
    // A key is a name its writer chose, and no keyword whatever it is called, where a file names things: a value under sheet
    // and values, a check, a feature, a fact, a choice, a level, the layer a part waits for, and under picks the layer
    // that asks and then its choice. A key in the place of such a name is that name, and what it names is said last.
    // Any other key is a keyword, and names nothing: also when a layer or a value is called as it is.
    // ponytail: the keywords are written here again, as the readers of the engine keep theirs to themselves.
    // Ask the engine when it says them.
    private static Writes WrittenAt(string[] under, bool key)
    {
        var (writes, names, named) = (Writes.Layer, 0, Writes.Layer);

        foreach (var word in under)
        {
            if (names > 0)
            {
                names--;
                continue;
            }

            (writes, names, named) = word switch
            {
                "sheet" or "values" => (Writes.Formula, 1, Writes.Value),
                "checks" => (Writes.Formula, 1, Writes.Nothing),
                "features" or "about" => (Writes.Text, 1, Writes.Nothing),
                "text" => (Writes.Text, 0, Writes.Nothing),
                "counts" or "follows" => (Writes.Value, 0, Writes.Nothing),
                "pick" or "if" => (Writes.Formula, 0, Writes.Nothing),
                "picks" => (Writes.Layer, 2, Writes.Layer),
                "choose" or "with" or "levels" => (Writes.Layer, 1, Writes.Layer),
                _ => (writes, 0, Writes.Nothing),
            };
        }

        return !key ? writes : names > 0 ? named : Writes.Nothing;
    }

    // Where a value starts: where its first step is written, on the sheet of a character with a base layer and nothing else.
    // Which layers are base layers is said by the character files, and each is asked: two may start a value in two places.
    // A value no base layer starts is one that some layers give and the others do without: it starts at every line
    // the rules say starts it, a bare formula, an at_least or a counts, in whichever layer. A word that is no value has no place.
    // ponytail: the sheet of each base layer is worked out again at each question, in a few hundredths of a second.
    // Keep the sheets from the check to the question if that is ever felt.
    private Core.Place[] StartsOf(string value, Rulebook rules)
    {
        // A base layer whose sheet has a mistake alone starts nothing: the others still say where they start the value.
        Core.Sheet? Alone(string layer)
        {
            try
            {
                return new Core.Character(rules.Layer(layer)).Sheet;
            }
            catch (Core.MistakeException)
            {
                return null;
            }
        }

        var starts = _bases
            .Select(Alone)
            .Where(sheet => sheet?.Defines(value) == true)
            .Select(sheet => sheet!.Explain(value).Select(step => step.At).OfType<Core.Place>().FirstOrDefault())
            .OfType<Core.Place>()
            .Distinct()
            .ToList();

        return [.. (starts.Count > 0 ? starts : rules.Starts(value)).OrderBy(place => place.File, StringComparer.Ordinal).ThenBy(place => place.Line)];
    }

    // The name the cursor is on in a formula: the letters, the digits and the underscores around it, on the line it is written on.
    // The formula starts at a letter of the line. In a text, which starts there too, only a formula in braces has names,
    // and the braces are read as the engine reads them: outside a formula, one written twice is a brace of the text.
    // A name outside braces is a word of the text, and none is said. Neither is a word between quotes, single or double,
    // which a formula says and does not read. Between the single quotes of YAML a single quote is written twice.
    // ponytail: a line at a time, and one word at a time. A formula in braces that goes on from the line before is not seen as one,
    // nor a word between quotes opened there, and a name with a space, which a formula reads between square brackets, is not seen whole.
    // The letters are those of the line as it is written: a name spelled with an escape of YAML is not seen.
    // Read the formula as the engine does when one is written so.
    private static string NameAt(string written, long letter, long from, bool text, bool twice)
    {
        var start = (int)Math.Min(letter, written.Length);
        var end = start;

        while (start > 0 && IsOfAName(written[start - 1]))
            start--;

        while (end < written.Length && IsOfAName(written[end]))
            end++;

        var first = (int)Math.Min(from, start);

        if (text)
        {
            // Where the formula the name is in starts, and less than nothing outside a formula.
            var formula = -1;

            for (var at = first; at < start; at++)
            {
                if (written[at] is not ('{' or '}'))
                    continue;

                if (formula < 0 && at + 1 < start && written[at + 1] == written[at])
                    at++;
                else
                    formula = formula < 0 && written[at] == '{' ? at + 1 : -1;
            }

            if (formula < 0)
                return "";

            first = formula;
        }

        // The quote that opened the word the name is in, and none outside a word. The other quote, in a word, is a letter of it.
        var quote = '\0';

        for (var at = first; at < start; at++)
        {
            var mark = written[at];

            if (mark is not ('\'' or '"'))
                continue;

            if (twice && mark == '\'')
                at++;

            quote = quote == '\0' ? mark : quote == mark ? '\0' : quote;
        }

        return quote == '\0' ? written[start..end] : "";
    }

    private static bool IsOfAName(char letter) => char.IsLetterOrDigit(letter) || letter == '_';

    // A word of a YAML text, a name, a keyword, a formula or a text: with the keys it is under, the outermost first,
    // whether it is a key itself, and where it starts and where it ends, as the YAML reader counts. That is from 1,
    // and a word ends at the letter after its last.
    private readonly record struct Word(string Text, string[] Under, bool Key, Mark From, Mark To, ScalarStyle Style)
    {
        // A word between the quotes of YAML starts and ends at them: its own letters are one further in, at either end.
        public int Quote => Style is ScalarStyle.SingleQuoted or ScalarStyle.DoubleQuoted ? 1 : 0;

        // Between the single quotes of YAML, a single quote of the word is written twice.
        public bool Twice => Style == ScalarStyle.SingleQuoted;
    }

    // The word of a YAML text the cursor is on. An editor has the cursor between two letters, so before the first letter
    // of a word and after its last it is on the word. Between two words it is on none.
    private static Word? WordAt(string text, long line, long letter)
    {
        // The YAML reader counts lines and letters from 1, and the editor from 0.
        var cursor = (line + 1, letter + 1);

        return WordsIn(text)
            .Where(word => (word.From.Line, word.From.Column).CompareTo(cursor) <= 0 && cursor.CompareTo((word.To.Line, word.To.Column)) <= 0)
            .Select(word => (Word?)word)
            .FirstOrDefault();
    }

    // The words of a YAML text, from its top.
    private static IEnumerable<Word> WordsIn(string text)
    {
        var yaml = new Parser(new StringReader(text));

        // The maps and the lists the reader is in. A map says whether a key comes next, and which key the reader is under.
        var open = new List<(bool Map, bool KeyNext, string? Key)>();

        // A text being typed is often no YAML: the reader stops there, in any of these ways, and a word after that place is not found.
        bool Next()
        {
            try
            {
                return yaml.MoveNext();
            }
            catch (Exception problem) when (problem is YamlException or InvalidOperationException or ArgumentException)
            {
                return false;
            }
        }

        while (Next())
        {
            if (yaml.Current is MappingEnd or SequenceEnd && open.Count > 0)
                open.RemoveAt(open.Count - 1);

            if (yaml.Current is not (Scalar or MappingStart or SequenceStart or AnchorAlias))
                continue;

            // In a map a key and its value take turns. A key is under the keys of the maps around it, and not under the key before it.
            var key = open.Count > 0 && open[^1] is { Map: true, KeyNext: true };

            if (open.Count > 0 && open[^1].Map)
                open[^1] = (true, !key, key ? (yaml.Current as Scalar)?.Value : open[^1].Key);

            if (yaml.Current is Scalar word)
                yield return new(word.Value, [.. open.SkipLast(key ? 1 : 0).Select(around => around.Key).OfType<string>()], key, word.Start, word.End, word.Style);

            if (yaml.Current is MappingStart or SequenceStart)
                open.Add((yaml.Current is MappingStart, yaml.Current is MappingStart, null));
        }
    }

    // The first mistake of a character file, with the file and the line to mark: its own, or the rule it blames.
    // A mistake of the file itself says only what is wrong there. One of a rule names the character, to say whose sheet it is on.
    private (string File, long Line, string Problem, string? Of)? MistakeOf(string file, string name, Rulebook rules, string folder) =>
        Program.Read(() => TextOf(file), name, rules, character =>
        {
            _bases.Add(character.BaseLayer.Name);

            return Program.SheetOf(character, rules);
        }) switch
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

    // Where the words of a line are, as the protocol says it.
    private JsonObject Words(string file, long line)
    {
        var text = "";
        try
        {
            text = TextOf(file);
        }
        // The words of a file that cannot be opened are not known: the start of the line stands for them.
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
        }

        var (from, to) = WordsOf(text, line);
        var at = Math.Max(line - 1, 0);

        return Range(at, from, at, to);
    }

    // The letter the words of a line of a text start at, and the one they end before, counted from 0. The line is counted from 1.
    private static (int From, int To) WordsOf(string text, long line)
    {
        var written = text.Split('\n').ElementAtOrDefault((int)line - 1)?.TrimEnd() ?? "";

        return (written.Length - written.TrimStart().Length, written.Length);
    }

    // From a letter of a line to a letter of a line, as the protocol says it: lines and letters are counted from 0.
    private static JsonObject Range(long line, long letter, long lastLine, long end) => new()
    {
        ["start"] = new JsonObject { ["line"] = line, ["character"] = letter },
        ["end"] = new JsonObject { ["line"] = lastLine, ["character"] = end },
    };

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
