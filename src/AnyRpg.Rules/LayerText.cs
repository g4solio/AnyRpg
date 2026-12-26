using System.Globalization;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace AnyRpg.Rules;

// The texts a tool writes of a layer, each read back before it is given: a layer under another name (Rulebook.LayerLike),
// a new layer that raises a value (Rulebook.LayerRaising), and a rule file where a layer brings one more (Rulebook.LayerBringing).
internal sealed class LayerText() : YamlFile(Rulebook.NoFile)
{
    public (string Text, long Line)? Raising(string name, string layer, string value, double atLeast, string? note)
    {
        // No layer and no value has a name of spaces, or none, and a number with no end is no number to write.
        if (!double.IsFinite(atLeast) || new[] { name, layer, value }.Any(string.IsNullOrWhiteSpace))
            return null;

        var amount = atLeast.ToString(CultureInfo.InvariantCulture);
        var text = (note == null ? "" : $"# {note}\n")
            + $"{Keywords.Name}: {Written(name)}\n{Keywords.With}:\n  {Written(layer)}:\n    {Keywords.Sheet}:\n"
            + $"      {Written(value)}: {{ {Keywords.AtLeast}: {amount} }}\n";

        // The one thing a mapping says, when it says one thing, under that word.
        static YamlNode? Only(YamlNode? node, string word) =>
            node is YamlMappingNode { Children.Count: 1 } said && said.Children.TryGetValue(word, out var under) ? under : null;

        // Read back, as the others are: a note of two lines would say more than this, and so is not given.
        try
        {
            return Documents(text).ToList() is [YamlMappingNode { Children.Count: 2 } whole]
                && NameOf(whole)?.Value == name
                && whole.Children.TryGetValue(Keywords.With, out var parts)
                && Only(Only(parts, layer), Keywords.Sheet) is YamlMappingNode sheet
                && Only(Only(sheet, value), Keywords.AtLeast) is YamlScalarNode { Value: var said } && said == amount
                ? (text, sheet.Children.Keys.Single().Start.Line)
                : null;
        }
        catch (RuleFileException)
        {
            return null;
        }
    }

    public (string Text, long Line)? Bringing(string yaml, string layer, string brought)
    {
        if (string.IsNullOrWhiteSpace(brought))
            return null;

        // A layer the text writes whole, as for a copy: a level and a part are written inside another, and bring from there.
        var documents = Documents(yaml).ToList();
        var index = documents.FindIndex(document =>
            document is YamlMappingNode whole && NameOf(whole)?.Value == layer && !whole.Children.ContainsKey(Keywords.Levels));

        if (index < 0 || documents[index] is not YamlMappingNode { Style: not MappingStyle.Flow } from || Added(yaml, from, Written(brought)) is not { } added)
            return null;

        // From the end of the text, so that what is added moves no place still to add at.
        var with = added.OrderByDescending(more => more.At).Aggregate(yaml, (text, more) => text.Insert(more.At, more.Added));
        from.Children.TryGetValue(Keywords.Brings, out var before);

        // YAML has more ways to write a layer than these lines know. So the text is read back, and given only if every other
        // layer of it says what it said, and this one too, but for the layers it brings: those it brought, and the new one after them.
        try
        {
            var again = Documents(with).ToList();

            return again.Count == documents.Count
                && again.Where((_, at) => at != index).SequenceEqual(documents.Where((_, at) => at != index))
                && again[index] is YamlMappingNode now
                && now.Children.Count == from.Children.Count + (before == null ? 1 : 0)
                // By its word, and not by what it says: a line that says the list again says the very same thing, and is to stay as it was.
                && from.Children.All(said => said.Key is YamlScalarNode { Value: Keywords.Brings }
                    || (now.Children.TryGetValue(said.Key, out var same) && same.Equals(said.Value)))
                && now.Children.TryGetValue(Keywords.Brings, out var brings)
                && Names(brings).SequenceEqual(Names(before).Append(brought))
                ? (with, Items(brings).Last().Start.Line)
                : null;
        }
        catch (RuleFileException)
        {
            return null;
        }
    }

    // What is added to the text for a layer to bring one more, and where.
    private static (int At, string Added)[]? Added(string yaml, YamlMappingNode from, string name)
    {
        if (from.Children.TryGetValue(Keywords.Brings, out var brings))
            return brings switch
            {
                // One name and no list: the two go between brackets.
                YamlScalarNode { Value.Length: > 0 } one when EndOf(yaml, one) is { } end => [((int)one.Start.Index, "["), (end, $", {name}]")],
                YamlSequenceNode list when OneMore(yaml, list, name) is var (at, added) => [(at, added)],
                _ => null,
            };

        // It brings none yet: a line of its own under the line of its name, as far in as its name is.
        var word = (int)from.Children.First(said => said.Key is YamlScalarNode { Value: Keywords.Name }).Key.Start.Index;
        var line = word == 0 ? 0 : yaml.LastIndexOfAny(Breaks, word - 1) + 1;

        if (NameOf(from) is not { } named || EndOf(yaml, named) is not { } ends || !string.IsNullOrWhiteSpace(yaml[line..word]))
            return null;

        var said = $"{yaml[line..word]}{Keywords.Brings}: [{name}]";
        var stop = yaml.IndexOfAny(Breaks, ends);

        return stop < 0 ? [(yaml.Length, NewLineOf(yaml) + said)] : [(AfterBreak(yaml, stop), said + NewLineOf(yaml))];
    }

    private static IEnumerable<string?> Names(YamlNode? brought) =>
        brought == null ? [] : Items(brought).Select(name => (name as YamlScalarNode)?.Value);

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
                && from.Children.All(said => again.Children.TryGetValue(said.Key, out var same)
                    && (said.Key is YamlScalarNode { Value: Keywords.Name } || same.Equals(said.Value)))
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
