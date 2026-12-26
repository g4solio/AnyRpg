using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace AnyRpg.Rules;

// The text of a layer of a rule file under another name: what Rulebook.LayerLike gives.
internal sealed class LayerCopy() : YamlFile(Rulebook.NoFile)
{
    public (string Text, long Line)? Of(string yaml, string layer, string name, string? note)
    {
        // No layer has a name of spaces, or none.
        if (string.IsNullOrWhiteSpace(name))
            return null;

        // A layer the text writes whole is a document of its own with that name. One with levels is no layer: its levels are.
        if (Documents(yaml).OfType<YamlMappingNode>().FirstOrDefault(document =>
                NameOf(document)?.Value == layer && !document.Children.ContainsKey(Keywords.Levels)) is not { } from
            || NameOf(from) is not { } named
            || EndOf(yaml, named) is not { } end)
            return null;

        // From the line of its first word, with what that line is indented by, to the next document or the end of the text.
        var first = (int)from.Start.Index;
        var line = first == 0 ? 0 : yaml.LastIndexOfAny(Breaks, first - 1) + 1;
        var start = string.IsNullOrWhiteSpace(yaml[line..first]) ? line : first;
        var newLine = NewLineOf(yaml);
        var copy = (note == null ? "" : $"# {note}{newLine}")
            + (yaml[start..(int)named.Start.Index] + Written(name) + yaml[end..NextDocument(yaml, first)]).TrimEnd() + newLine;

        // YAML has more ways to write a layer than these lines know. So the text is read back,
        // and given only if it is one layer of the new name that says, word for word, what the other says.
        try
        {
            return Documents(copy).ToList() is [YamlMappingNode again]
                && NameOf(again) is { } now && now.Value == name
                && again.Children.Count == from.Children.Count
                && from.Children.All(said => again.Children.TryGetValue(said.Key, out var same) && (said.Value == named || same.Equals(said.Value)))
                ? (copy, now.Start.Line)
                : null;
        }
        catch (RuleFileException)
        {
            return null;
        }
    }

    private static YamlScalarNode? NameOf(YamlMappingNode document) =>
        document.Children.TryGetValue(Keywords.Name, out var name) ? name as YamlScalarNode : null;

    // Where a name ends in the text. Without quotes it is written as it reads, on one line: the mark YAML gives
    // for its end can be lines further, past the comments. Between quotes it ends with its quote.
    private static int? EndOf(string yaml, YamlScalarNode name)
    {
        var (start, end, said) = ((int)name.Start.Index, (int)name.End.Index, name.Value ?? "");

        return name.Style switch
        {
            ScalarStyle.Plain when string.CompareOrdinal(yaml, start, said, 0, said.Length) == 0 => start + said.Length,
            ScalarStyle.SingleQuoted or ScalarStyle.DoubleQuoted when end > start + 1 && end <= yaml.Length && yaml[end - 1] == yaml[start] => end,
            _ => null,
        };
    }

    // The line that begins with the --- or the ... that ends a document, or the end of the text.
    // Inside a document no line begins with one.
    private static int NextDocument(string yaml, int from)
    {
        for (var at = yaml.IndexOfAny(Breaks, from); at >= 0; at = yaml.IndexOfAny(Breaks, at))
        {
            at++;

            if ((string.CompareOrdinal(yaml, at, "---", 0, 3) == 0 || string.CompareOrdinal(yaml, at, "...", 0, 3) == 0)
                && (at + 3 >= yaml.Length || char.IsWhiteSpace(yaml[at + 3])))
                return at;
        }

        return yaml.Length;
    }
}
