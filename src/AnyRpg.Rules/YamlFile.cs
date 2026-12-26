using System.Globalization;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace AnyRpg.Rules;

/// <summary>
/// What reading a YAML file takes, a rule file or a character file: a mistake names the file and the line.
/// </summary>
internal abstract class YamlFile
{
    protected YamlFile(string file)
    {
        FileName = file;
    }

    // What a mistake names as its file.
    public string FileName { get; }

    protected IEnumerable<YamlNode> Documents(string yaml)
    {
        var stream = new YamlStream();
        var scanner = new Scanner(new StringReader(yaml));
        try
        {
            stream.Load(new Parser(scanner));
        }
        catch (YamlException problem)
        {
            throw new RuleFileException(FileName, LineOf(problem, scanner), problem.Message);
        }
        // Inside a '[' or a '{', every line goes further in than the name it is the value of. The YAML reader
        // stops at a line that does not, with no word of its own: most often the next name, after a bracket left open.
        // ponytail: it stops the same way at YAML nested more than 100 deep, which no rule file is,
        // and the message names a bracket then too. Tell the two apart if a file ever nests that deep.
        catch (InvalidOperationException problem)
        {
            throw new RuleFileException(FileName, scanner.CurrentPosition.Line,
                "a '[' or '{' above is still open here: close it, or indent this line more.", problem);
        }
        // It refuses a tag it cannot read, like !<>, with no word of its own either.
        catch (ArgumentException problem)
        {
            throw new RuleFileException(FileName, scanner.CurrentPosition.Line,
                "a '!' at the start of a text makes a YAML tag, and this one cannot be read: put the text in quotes.",
                problem);
        }

        // YAML reads a --- that ends a file as the start of one more document, with nothing in it.
        if (stream.Documents is [.., { RootNode: YamlScalarNode { Value: "" } empty }])
            throw Problem(empty, "a file must not end with ---.");

        return stream.Documents.Select(document => document.RootNode);
    }

    // The YAML reader names a tab in the indentation where the mapping or the value before it starts,
    // often lines above, and stops at the tab itself.
    // Only its words tell that mistake from the others of how a text is written.
    private static long LineOf(YamlException problem, IScanner scanner) =>
        problem is SyntaxErrorException && problem.Message.Contains(" tab ")
            ? scanner.CurrentPosition.Line
            : problem.Start.Line;

    protected YamlMappingNode Mapping(YamlNode node, params string[] allowedKeys)
    {
        var mapping = Mapping(node);

        var unknown = mapping.Children.Keys.FirstOrDefault(key => !allowedKeys.Contains(Text(key)));
        if (unknown != null)
            throw Problem(unknown, $"unknown key '{Text(unknown)}'; expected one of: {string.Join(", ", allowedKeys)}.");

        return mapping;
    }

    protected YamlMappingNode Mapping(YamlNode node) =>
        node as YamlMappingNode ?? throw Problem(node, "expected 'name: value' lines here.");

    protected YamlNode Required(YamlMappingNode mapping, string key) =>
        mapping.Children.TryGetValue(key, out var node) ? node : throw Problem(mapping, $"'{key}' is missing.");

    // One name, or a list of them.
    protected static IEnumerable<YamlNode> Items(YamlNode node) =>
        node is YamlSequenceNode list ? list.Children : [node];

    // Only spaces are nothing: no formula can read a name made of them.
    protected string Text(YamlNode node) =>
        node is YamlScalarNode { Value: var text } && !string.IsNullOrWhiteSpace(text)
            ? text
            : throw Problem(node, "expected a value here.");

    protected RuleFileException Problem(YamlNode node, string problem) => new(FileName, node.Start.Line, problem);

    // What a line of text added to a file takes: the signs that end a line, the line break the text has, and a name as YAML reads it.
    protected static readonly char[] Breaks = ['\n', '\r'];

    // The line break of a text: that of Windows, that of Unix, or that of an old Mac, which YAML reads too.
    protected static string NewLineOf(string yaml) =>
        yaml.Contains("\r\n") ? "\r\n" : yaml.Contains('\n') || !yaml.Contains('\r') ? "\n" : "\r";

    // Where one more name goes at the end of a list of names, and what is written there: after the last one between brackets,
    // or on a line of its own under the last one, as far in as its dash. The name is given as YAML reads it.
    // None for a list that has something else than names, like a list in the list or a dash with no name.
    protected static (int At, string Added)? OneMore(string yaml, YamlSequenceNode list, string name)
    {
        if (list.Children.Any(item => item is not YamlScalarNode { Value.Length: > 0 }))
            return null;

        // Right after what the list has last, or after the bracket that opens a list with nothing in it.
        if (list.Style == SequenceStyle.Flow)
            return list.Children is [.., var before] ? ((int)before.End.Index, $", {name}") : ((int)list.Start.Index + 1, name);

        if (list.Children is not [.., var last])
            return null;

        var start = (int)last.Start.Index;
        var line = yaml.LastIndexOfAny(Breaks, start) + 1;
        var dash = yaml.IndexOf('-', line);
        if (dash < 0 || dash >= start || !string.IsNullOrWhiteSpace(yaml[line..dash]))
            return null;

        // The mark of where a name ends can be on the line after it. Its last letter is on its own line.
        var end = yaml.IndexOfAny(Breaks, (int)Math.Clamp(last.End.Index - 1, start, yaml.Length - 1));

        return end < 0
            ? (yaml.Length, $"{NewLineOf(yaml)}{yaml[line..dash]}- {name}")
            : (AfterBreak(yaml, end), $"{yaml[line..dash]}- {name}{NewLineOf(yaml)}");
    }

    // The start of the line after a line break: the break of Windows is two signs.
    protected static int AfterBreak(string yaml, int at) =>
        at + (yaml[at] == '\r' && at + 1 < yaml.Length && yaml[at + 1] == '\n' ? 2 : 1);

    // A name YAML reads as it is written, in a list of either kind: letters, numbers, spaces and a few signs,
    // from a letter or a number to something that is no space, and no number or word YAML has a meaning for.
    // Any other goes between double quotes, written as JSON writes a text, which YAML reads the same.
    protected static string Written(string name) =>
        name.Length > 0 && char.IsLetterOrDigit(name[0]) && !char.IsWhiteSpace(name[^1])
            && name.All(letter => char.IsLetterOrDigit(letter) || " '+()_./-".Contains(letter))
            && !double.TryParse(name, NumberStyles.Any, CultureInfo.InvariantCulture, out _)
            && !new[] { "true", "false", "null" }.Contains(name, StringComparer.OrdinalIgnoreCase)
            ? name
            : $"\"{System.Text.Json.JsonEncodedText.Encode(name, System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping)}\"";
}
