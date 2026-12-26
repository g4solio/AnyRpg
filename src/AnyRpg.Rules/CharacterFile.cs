using System.Globalization;
using AnyRpg.Core;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.EventEmitters;

namespace AnyRpg.Rules;

/// <summary>
/// A character as text, to keep in a file: what the player decided, and nothing the rules work out.
/// <code>
/// base: Base
/// about:
///   Name: Borin Flintbeard
/// values:
///   Strength: 16
/// layers:
///   - Dwarf
///   - Fighter 1
/// picks:
///   Dwarf:
///     Subrace: Hill Dwarf
///   Fighter 1:
///     Fighting Style: Defense Fighting Style
/// </code>
/// See docs/rule-files.md, "Character files".
/// </summary>
public static class CharacterFile
{
    // The words of a character file.
    internal const string Base = "base";
    private const string About = "about";
    private const string Values = "values";
    private const string Layers = "layers";
    private const string Picks = "picks";

    // All of them, in the order a file writes them.
    internal static readonly string[] Words = [Base, About, Values, Layers, Picks];

    // What a mistake names as its file when the character was not read from one.
    private const string NoFile = "character";

    /// <summary>Writes what the player decided: the base layer, the texts, the numbers, the layers and the picks.</summary>
    public static string Write(Character character)
    {
        var file = new OrderedDictionary<string, object> { [Base] = character.BaseLayer.Name };

        if (character.About.Count > 0)
            file[About] = character.About;

        if (character.Entered.Count > 0)
            file[Values] = character.Entered;

        if (character.Layers.Count > 0)
            file[Layers] = character.Layers.Select(layer => layer.Name).ToList();

        var picks = PicksByLayer(character);
        if (picks.Count > 0)
            file[Picks] = picks;

        return new SerializerBuilder()
            .WithIndentedSequences()
            .WithEventEmitter(next => new LiteralTexts(next))
            .Build()
            .Serialize(file);
    }

    // A text of several lines is written after a |, as people write it. Left to itself, the YAML writer puts it
    // after a >, with an empty line between its lines, and a line a person adds under the last would join it.
    private sealed class LiteralTexts(IEventEmitter next) : ChainedEventEmitter(next)
    {
        public override void Emit(ScalarEventInfo info, IEmitter emitter)
        {
            if (info.Source.Value is string text && text.Contains('\n'))
                info.Style = ScalarStyle.Literal;

            base.Emit(info, emitter);
        }
    }

    /// <summary>
    /// Reads a character back, with the layers of the rulebook. A name the rulebook does not have,
    /// a value no layer gives and a pick its choice can never take are mistakes, reported with their line.
    /// An answer that no longer fits is read as it is: <see cref="Character.OpenChoices"/> says so.
    /// </summary>
    public static Character Read(string yaml, Rulebook rules) => new Reader(rules, NoFile).Read(yaml);

    /// <summary>
    /// The text of a character file with one more layer at the end of its layers, and the line the layer is written at.
    /// It is the line a person would have typed: no other line of the text is changed, so its comments and its spacing stay.
    /// A file with no layers yet gets the word and the line at its end.
    /// <para>
    /// None when the layers are written in a way one line cannot be added to: one name and no list, a list that has
    /// something else than names, like a list in the list or a dash with no name, or a file between braces.
    /// The text given is read back first: it has the layers it had and this one after them, or none is given.
    /// It is read with no rules: whether the character can have the layer is for <see cref="Read"/> to say, of the text this gives.
    /// </para>
    /// </summary>
    /// <exception cref="RuleFileException">The text cannot be read as YAML.</exception>
    public static (string Text, long Line)? WithLayer(string yaml, string layer) => new Lines().With(yaml, layer);

    private sealed class Lines() : YamlFile(NoFile)
    {
        public (string Text, long Line)? With(string yaml, string layer)
        {
            if (Documents(yaml).ToList() is not [YamlMappingNode { Style: not MappingStyle.Flow } file])
                return null;

            // The line break of the text: that of Windows, that of Unix, or that of an old Mac, which YAML reads too.
            var newLine = yaml.Contains("\r\n") ? "\r\n" : yaml.Contains('\n') || !yaml.Contains('\r') ? "\n" : "\r";
            var name = Written(layer);
            int at;
            string added;

            if (!file.Children.TryGetValue(Layers, out var layers))
            {
                at = yaml.Length;
                added = $"{(yaml.Length == 0 || yaml[^1] is '\n' or '\r' ? "" : newLine)}{Layers}:{newLine}  - {name}{newLine}";
            }
            // A list, and only names in it: a list in the list, a name with a value or a dash with no name is another way.
            else if (layers is not YamlSequenceNode list || list.Children.Any(item => item is not YamlScalarNode { Value.Length: > 0 }))
            {
                return null;
            }
            // Between brackets: right after what the list has last, or after the bracket that opens a list with nothing in it.
            else if (list.Style == SequenceStyle.Flow)
            {
                (at, added) = list.Children is [.., var before] ? ((int)before.End.Index, $", {name}") : ((int)list.Start.Index + 1, name);
            }
            // A line of its own under the last layer, as far in as the dash of that one.
            else if (list.Children is [.., var last])
            {
                var start = (int)last.Start.Index;
                var line = yaml.LastIndexOfAny(Breaks, start) + 1;
                var dash = yaml.IndexOf('-', line);
                if (dash < 0 || dash >= start || !string.IsNullOrWhiteSpace(yaml[line..dash]))
                    return null;

                // The mark of where a name ends can be on the line after it. Its last letter is on its own line.
                var end = yaml.IndexOfAny(Breaks, (int)Math.Clamp(last.End.Index - 1, start, yaml.Length - 1));
                at = end < 0 ? yaml.Length : end + (yaml[end] == '\r' && end + 1 < yaml.Length && yaml[end + 1] == '\n' ? 2 : 1);
                added = end < 0 ? $"{newLine}{yaml[line..dash]}- {name}" : $"{yaml[line..dash]}- {name}{newLine}";
            }
            else
            {
                return null;
            }

            var with = yaml.Insert(at, added);

            // YAML has more ways to write a list than these lines know: a comment after the last name, a mark that ends the text.
            // So the text is read back, and given only if it has the layers it had and this one after them.
            // The line is the one YAML counts the new name at, whatever the line breaks of the text.
            try
            {
                return Documents(with).ToList() is [YamlMappingNode again]
                    && again.Children.TryGetValue(Layers, out var now) && now is YamlSequenceNode { Children: [.., var written] }
                    && Names(now).SequenceEqual(Names(layers).Append(layer))
                    ? (with, written.Start.Line)
                    : null;
            }
            catch (RuleFileException)
            {
                return null;
            }
        }

        private static readonly char[] Breaks = ['\n', '\r'];

        private static IEnumerable<string?> Names(YamlNode? list) =>
            list is YamlSequenceNode { Children: var names } ? names.Select(name => (name as YamlScalarNode)?.Value) : [];

        // A name YAML reads as it is written, in a list of either kind: letters, numbers, spaces and a few signs,
        // from a letter or a number to something that is no space, and no number or word YAML has a meaning for.
        // Any other goes between double quotes, written as JSON writes a text, which YAML reads the same.
        private static string Written(string name) =>
            name.Length > 0 && char.IsLetterOrDigit(name[0]) && !char.IsWhiteSpace(name[^1])
                && name.All(letter => char.IsLetterOrDigit(letter) || " '+()_./-".Contains(letter))
                && !double.TryParse(name, NumberStyles.Any, CultureInfo.InvariantCulture, out _)
                && !new[] { "true", "false", "null" }.Contains(name, StringComparer.OrdinalIgnoreCase)
                ? name
                : $"\"{System.Text.Json.JsonEncodedText.Encode(name, System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping)}\"";
    }

    /// <summary>Reads the character kept in a file. A mistake names the file, without its folder.</summary>
    public static Character Load(string file, Rulebook rules) =>
        new Reader(rules, Path.GetFileName(file)).Read(File.ReadAllText(file));

    // The picks of each choice, by the layer that asks and then by the name of the choice.
    // Each copy of a layer that stacks answers its own: with more than one copy, the layer has a list
    // with an entry for each, {} for one not answered yet. With one copy, its entry goes without the list.
    // ponytail: only the choices the character's layers ask now are written; the answers of a layer that its choice
    // let go are not, though Character keeps them for when it is picked again. Let Character list every answer it keeps
    // if a game needs those saved.
    private static OrderedDictionary<string, object> PicksByLayer(Character character)
    {
        var byLayer = new OrderedDictionary<string, object>();

        foreach (var asking in character.Choices.GroupBy(choice => choice.Source))
        {
            var copies = asking.GroupBy(choice => choice.Copy).Select(copy => PicksOf(character, copy)).ToList();
            if (copies.All(copy => copy.Count == 0))
                continue;

            byLayer[asking.Key] = copies is [var only] ? Written(only) : copies.Select(Written).ToList();
        }

        return byLayer;
    }

    // The names picked for each choice one copy of a layer asks, but for the choices with no answer.
    private static OrderedDictionary<string, List<string>> PicksOf(Character character, IEnumerable<Choice> choices) =>
        new(choices.DistinctBy(choice => choice.Name)
            .Select(choice => KeyValuePair.Create(choice.Name, character.Picks(choice).Select(pick => pick.Name).ToList()))
            .Where(answer => answer.Value.Count > 0));

    // One pick is written as a name, more as a list.
    private static OrderedDictionary<string, object> Written(OrderedDictionary<string, List<string>> picks) =>
        new(picks.Select(answer => KeyValuePair.Create(answer.Key, answer.Value is [var one] ? (object)one : answer.Value)));

    private class Reader : YamlFile
    {
        private readonly Rulebook _rules;

        public Reader(Rulebook rules, string file) : base(file)
        {
            _rules = rules;
        }

        public Character Read(string yaml)
        {
            var documents = Documents(yaml).ToList();
            if (documents.Count != 1)
                throw new RuleFileException(FileName, 1, "expected one character.");

            var file = Mapping(documents[0], Words);
            var character = new Character(Layer(Required(file, Base)));

            if (file.Children.TryGetValue(About, out var about))
                foreach (var (name, text) in Mapping(about).Children)
                    character.Describe(Text(name), Text(text));

            if (file.Children.TryGetValue(Values, out var values))
                foreach (var (value, amount) in Mapping(values).Children)
                    character.Set(Value(value), Number(amount));

            if (file.Children.TryGetValue(Layers, out var layers))
                foreach (var layer in Items(layers))
                    Add(character, layer);

            if (file.Children.TryGetValue(Picks, out var picks))
                Restore(character, Answers(picks));

            return character;
        }

        private List<Answer> Answers(YamlNode picks) =>
            Mapping(picks).Children
                .SelectMany(layer => Copies(layer.Value), (layer, copy) => (Source: Text(layer.Key), copy.Copy, copy.Answers))
                .SelectMany(
                    copy => Mapping(copy.Answers).Children,
                    (copy, choice) => new Answer(copy.Source, Text(choice.Key), copy.Copy, choice.Value))
                .ToList();

        // The answers of a layer: a list with an entry for each copy, or one entry for every copy,
        // so a file written before each copy had answers of its own reads as it did.
        private static IEnumerable<(int? Copy, YamlNode Answers)> Copies(YamlNode answers) =>
            answers is YamlSequenceNode copies
                ? copies.Children.Select((copy, number) => ((int?)number, copy))
                : [(null, answers)];

        // A picked layer can ask a choice of its own, so an answer waits until its question is on the character.
        // An answer with no copy stays after it is used: a copy that another answer brings later takes it too.
        private void Restore(Character character, List<Answer> answers)
        {
            var answered = new HashSet<(string Source, string Name, int Copy)>();
            var unused = answers;

            while (true)
            {
                var questions = character.Choices.Where(question => !answered.Contains(KeyOf(question))).ToList();
                var ready = answers.Where(answer => questions.Any(answer.Answers)).ToList();
                if (ready.Count == 0)
                    break;

                foreach (var answer in ready)
                foreach (var question in questions.Where(answer.Answers))
                {
                    Restore(character, question, answer.Picks);
                    answered.Add(KeyOf(question));
                }

                unused = unused.Except(ready).ToList();
            }

            if (unused.Count > 0)
                throw Problem(unused[0].Picks, $"no layer of the character asks for {unused[0].Name} of {unused[0].AskedBy}.");
        }

        private static (string Source, string Name, int Copy) KeyOf(Choice question) =>
            (question.Source, question.Name, question.Copy);

        private void Add(Character character, YamlNode name)
        {
            try
            {
                character.Add(Layer(name));
            }
            catch (ArgumentException problem)
            {
                throw Problem(name, problem.Message);
            }
        }

        // A pick the choice does not offer now is kept, since a layer read later can add it, as a picked patron can.
        // One that no layer of the rules can add is a mistake.
        private void Restore(Character character, Choice choice, YamlNode picks)
        {
            var layers = Items(picks).Select(Layer).ToArray();

            var notOffered = layers.FirstOrDefault(layer => !_rules.CanOffer(choice, layer));
            if (notOffered != null)
                throw Problem(picks, $"{choice.AskedBy} does not offer '{notOffered.Name}' for {choice.Name}.");

            try
            {
                character.Restore(choice, layers);
            }
            catch (ArgumentException problem)
            {
                throw Problem(picks, problem.Message);
            }
        }

        private Layer Layer(YamlNode name) =>
            _rules.Find(Text(name)) ?? throw Problem(name, $"'{Text(name)}' is no layer.");

        // No formula of the rule files can read a value no layer gives, so the name is most likely a typo.
        // A value typed in for a rule written in C#, or only to be shown, needs its line in a layer too.
        private string Value(YamlNode name) =>
            _rules.Gives(Text(name)) ? Text(name) : throw Problem(name, $"no layer defines '{Text(name)}'.");

        private double Number(YamlNode node) =>
            double.TryParse(Text(node), NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            && double.IsFinite(number)
                ? number
                : throw Problem(node, "expected a number here.");

        // An answer for one copy of the layer that asks, or with no copy for every copy.
        private record Answer(string Source, string Name, int? Copy, YamlNode Picks)
        {
            public bool Answers(Choice choice) =>
                choice.Source == Source && choice.Name == Name && (Copy == null || Copy == choice.Copy);

            // As Choice.AskedBy names a copy.
            public string AskedBy => Copy is > 0 ? $"{Source} ({Copy + 1})" : Source;
        }
    }
}
