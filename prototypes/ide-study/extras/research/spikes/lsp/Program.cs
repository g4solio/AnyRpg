using System.Text.RegularExpressions;
using EmmyLua.LanguageServer.Framework.Protocol.Capabilities.Client.ClientCapabilities;
using EmmyLua.LanguageServer.Framework.Protocol.Capabilities.Server;
using EmmyLua.LanguageServer.Framework.Protocol.Message.Client.PublishDiagnostics;
using EmmyLua.LanguageServer.Framework.Protocol.Message.Definition;
using EmmyLua.LanguageServer.Framework.Protocol.Message.Hover;
using EmmyLua.LanguageServer.Framework.Protocol.Message.TextDocument;
using EmmyLua.LanguageServer.Framework.Protocol.Model;
using EmmyLua.LanguageServer.Framework.Protocol.Model.Diagnostic;
using EmmyLua.LanguageServer.Framework.Protocol.Model.Markup;
using EmmyLua.LanguageServer.Framework.Server;
using EmmyLua.LanguageServer.Framework.Server.Handler;
using MyRpg.Core;
using MyRpg.Rules;
using YamlDotNet.RepresentationModel;

// A spike of a language server for rule files, on the real engine.
// Usage: myrpg-language-server <rulebook folder> <sample character file>
// It reads the whole rulebook again on every change (about 50 ms), with the open files as the editor holds them.
var workspace = new Workspace(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]));
var server = LanguageServer.From(Console.OpenStandardInput(), Console.OpenStandardOutput());
server.OnInitialize((_, info) => { info.Name = "myrpg"; info.Version = "0.0.1"; return Task.CompletedTask; });
server.AddHandler(new Documents(server, workspace));
server.AddHandler(new Hovers(workspace));
server.AddHandler(new Definitions(workspace));
await server.Run();

/// <summary>The rulebook as the editor sees it: the files on disk, with the open ones as they are being written.</summary>
class Workspace(string folder, string characterFile)
{
    private readonly Dictionary<string, string> _open = new(StringComparer.OrdinalIgnoreCase);
    public string Folder => folder;

    public void Write(string path, string text) => _open[Path.GetFullPath(path)] = text;

    public IEnumerable<(string Path, string Text)> Files() =>
        Directory.EnumerateFiles(folder, "*.yml", SearchOption.AllDirectories)
            .Select(path => (path, _open.TryGetValue(path, out var text) ? text : File.ReadAllText(path)));

    // The engine reads a folder, so the spike copies the files as the editor holds them to one.
    // The real thing would be Rulebook.Read(files): see tech.md, "What the engine needs to give".
    public (Rulebook? Rules, string? Mistake) Load()
    {
        var mirror = Path.Combine(Path.GetTempPath(), "myrpg-lsp-mirror");
        if (Directory.Exists(mirror)) Directory.Delete(mirror, recursive: true);
        foreach (var (path, text) in Files())
        {
            var copy = Path.Combine(mirror, Path.GetRelativePath(folder, path));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.WriteAllText(copy, text);
        }
        try { return (Rulebook.Load(mirror), null); }
        catch (MistakeException mistake) { return (null, mistake.Message); }
    }

    public Character? Sample(Rulebook rules)
    {
        try { return CharacterFile.Load(characterFile, rules); } catch (MistakeException) { return null; }
    }

    /// <summary>Where every layer is named and every value is written, read with the YAML reader the engine uses.</summary>
    public Index Index() => new(Files().ToList());
}

record Place(string Path, int Line, int Column, string Layer, string Text);

/// <summary>
/// What the engine reads and throws away: where each layer is named, and each line of a sheet.
/// The real thing would come from MyRpg.Rules itself.
/// </summary>
class Index
{
    public Dictionary<string, Place> Layers { get; } = new();
    public Dictionary<string, List<Place>> Lines { get; } = new();

    public Index(List<(string Path, string Text)> files)
    {
        foreach (var (path, text) in files)
        {
            var stream = new YamlStream();
            try { stream.Load(new StringReader(text)); } catch { continue; }
            foreach (var document in stream.Documents)
            {
                if (document.RootNode is not YamlMappingNode layer || !layer.Children.TryGetValue("name", out var nameNode)) continue;
                var name = nameNode.ToString();
                Layers[name] = At(path, nameNode, name, name);
                Read(path, name, layer);
                if (layer.Children.TryGetValue("levels", out var levels) && levels is YamlMappingNode written)
                    foreach (var (number, content) in written.Children)
                    {
                        Layers[$"{name} {number}"] = At(path, number, $"{name} {number}", $"level {number} of {name}");
                        if (content is YamlMappingNode level) Read(path, $"{name} {number}", level);
                    }
                if (layer.Children.TryGetValue("with", out var parts) && parts is YamlMappingNode waiting)
                    foreach (var (waitsFor, content) in waiting.Children)
                        if (content is YamlMappingNode part) Read(path, $"{name} with {waitsFor}", part);
            }
        }
    }

    private void Read(string path, string layer, YamlMappingNode content)
    {
        if (!content.Children.TryGetValue("sheet", out var sheet) || sheet is not YamlMappingNode lines) return;
        foreach (var (value, line) in lines.Children)
        {
            var said = line is YamlScalarNode bare ? $"add {bare.Value}"
                : string.Join(", ", ((YamlMappingNode)line).Children.Select(option => $"{option.Key} {option.Value}"));
            if (!Lines.TryGetValue(value.ToString(), out var list)) Lines[value.ToString()] = list = [];
            list.Add(At(path, value, layer, said));
        }
    }

    private static Place At(string path, YamlNode node, string layer, string text) =>
        new(path, (int)node.Start.Line - 1, (int)node.Start.Column - 1, layer, text);
}

static class Text
{
    // The words under the cursor: a layer name runs to the end of the YAML scalar, a value name is one word.
    public static (string? Phrase, string? Word) At(string text, Position position)
    {
        var lines = text.Split('\n');
        if (position.Line >= lines.Length) return (null, null);
        var line = lines[position.Line].TrimEnd('\r');
        var word = Regex.Matches(line, @"[A-Za-z_][A-Za-z0-9_]*")
            .FirstOrDefault(m => m.Index <= position.Character && position.Character <= m.Index + m.Length)?.Value;
        // "requires: Monk 1", "- Monk 1", "from: [A, B]": the phrase between separators around the cursor.
        var start = line.LastIndexOfAny([':', '[', ',', '-'], Math.Max(0, Math.Min(position.Character, line.Length - 1))) + 1;
        var end = line.IndexOfAny([',', ']', '#'], Math.Min(position.Character, line.Length));
        var phrase = line[start..(end < 0 ? line.Length : end)].Trim();
        return (phrase, word);
    }

    public static DocumentUri Uri(string path) => new(new Uri(path));
}

class Documents(LanguageServer server, Workspace workspace) : TextDocumentHandlerBase
{
    protected override Task Handle(DidOpenTextDocumentParams request, CancellationToken token)
    {
        workspace.Write(request.TextDocument.Uri.FileSystemPath, request.TextDocument.Text);
        return Publish();
    }

    protected override Task Handle(DidChangeTextDocumentParams request, CancellationToken token)
    {
        workspace.Write(request.TextDocument.Uri.FileSystemPath, request.ContentChanges[^1].Text);
        return Publish();
    }

    protected override Task Handle(DidCloseTextDocumentParams request, CancellationToken token) => Task.CompletedTask;
    protected override Task Handle(WillSaveTextDocumentParams request, CancellationToken token) => Task.CompletedTask;
    protected override Task<List<EmmyLua.LanguageServer.Framework.Protocol.Model.TextEdit.TextEdit>?> HandleRequest(WillSaveTextDocumentParams request, CancellationToken token) =>
        Task.FromResult<List<EmmyLua.LanguageServer.Framework.Protocol.Model.TextEdit.TextEdit>?>(null);

    public override void RegisterCapability(ServerCapabilities serverCapabilities, ClientCapabilities clientCapabilities) =>
        serverCapabilities.TextDocumentSync = TextDocumentSyncKind.Full;

    // The engine stops at the first mistake, and says where only in its message: "races/dwarf.yml, line 8: ...".
    private readonly HashSet<string> _withMistakes = [];

    private async Task Publish()
    {
        var (_, mistake) = workspace.Load();
        foreach (var cleared in _withMistakes)
            await server.Client.PublishDiagnostics(new PublishDiagnosticsParams { Uri = Text.Uri(cleared), Diagnostics = [] });
        _withMistakes.Clear();
        if (mistake == null) return;

        var where = Regex.Match(mistake, @"^(?<file>[^,]+), line (?<line>\d+): (?<problem>.*)$", RegexOptions.Singleline);
        if (!where.Success) return;
        var path = Path.GetFullPath(Path.Combine(workspace.Folder, where.Groups["file"].Value));
        var line = int.Parse(where.Groups["line"].Value) - 1;
        _withMistakes.Add(path);
        await server.Client.PublishDiagnostics(new PublishDiagnosticsParams
        {
            Uri = Text.Uri(path),
            Diagnostics = [new Diagnostic
            {
                Range = new DocumentRange(new Position(line, 0), new Position(line, 200)),
                Severity = DiagnosticSeverity.Error,
                Source = "myrpg",
                Message = where.Groups["problem"].Value,
            }],
        });
    }
}

class Hovers(Workspace workspace) : HoverHandlerBase
{
    protected override Task<HoverResponse?> Handle(HoverParams request, CancellationToken token)
    {
        var path = request.TextDocument.Uri.FileSystemPath;
        var text = workspace.Files().First(file => file.Path.Equals(path, StringComparison.OrdinalIgnoreCase)).Text;
        var (phrase, word) = Text.At(text, request.Position);
        var index = workspace.Index();
        string? markdown = null;

        if (phrase != null && index.Layers.TryGetValue(phrase, out var layer))
            markdown = $"**{phrase}**, a layer: {Path.GetRelativePath(workspace.Folder, layer.Path)}, line {layer.Line + 1}\n\n" +
                       string.Join("\n", index.Lines.SelectMany(l => l.Value.Where(p => p.Layer == phrase).Select(p => $"- `{l.Key}`: {p.Text}")));
        else if (word != null && index.Lines.TryGetValue(word, out var lines))
        {
            var (rules, _) = workspace.Load();
            var sample = rules == null ? null : workspace.Sample(rules);
            var steps = sample != null && sample.Sheet.Defines(word)
                ? $"\n\n**For the sample character: {sample.Sheet[word]}**\n\n" + string.Join("\n", sample.Sheet.Explain(word).Select(s => $"- {s.Source}: {s.Operation} {s.Amount}"))
                : "";
            markdown = $"**{word}**, a value. {lines.Count} lines of the rules change it:\n\n" +
                       string.Join("\n", lines.Take(8).Select(p => $"- {p.Layer}: {p.Text}")) + (lines.Count > 8 ? $"\n- and {lines.Count - 8} more" : "") + steps;
        }

        return Task.FromResult(markdown == null ? null : new HoverResponse { Contents = new MarkupContent { Kind = MarkupKind.Markdown, Value = markdown } });
    }

    public override void RegisterCapability(ServerCapabilities serverCapabilities, ClientCapabilities clientCapabilities) =>
        serverCapabilities.HoverProvider = true;
}

class Definitions(Workspace workspace) : DefinitionHandlerBase
{
    protected override Task<DefinitionResponse?> Handle(DefinitionParams request, CancellationToken token)
    {
        var path = request.TextDocument.Uri.FileSystemPath;
        var text = workspace.Files().First(file => file.Path.Equals(path, StringComparison.OrdinalIgnoreCase)).Text;
        var (phrase, word) = Text.At(text, request.Position);
        var index = workspace.Index();

        // A layer goes to its name; a value goes to the line that starts it, the first of the base layer if any.
        var place = phrase != null && index.Layers.TryGetValue(phrase, out var layer) ? layer
            : word != null && index.Lines.TryGetValue(word, out var lines) ? lines.FirstOrDefault(p => p.Layer == "Base") ?? lines[0]
            : null;

        return Task.FromResult(place == null ? null : new DefinitionResponse(
            new Location(Text.Uri(place.Path), new DocumentRange(new Position(place.Line, place.Column), new Position(place.Line, place.Column + 1)))));
    }

    public override void RegisterCapability(ServerCapabilities serverCapabilities, ClientCapabilities clientCapabilities) =>
        serverCapabilities.DefinitionProvider = true;
}
