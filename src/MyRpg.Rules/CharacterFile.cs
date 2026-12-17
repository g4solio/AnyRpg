using System.Globalization;
using MyRpg.Core;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.EventEmitters;

namespace MyRpg.Rules;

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

    /// <summary>Reads the character kept in a file. A mistake names the file, without its folder.</summary>
    public static Character Load(string file, Rulebook rules) =>
        new Reader(rules, Path.GetFileName(file)).Read(File.ReadAllText(file));

    // The picks of each choice, by the layer that asks and then by the name of the choice.
    // ponytail: only the choices the character's layers ask now are written; an answer kept for a layer
    // that was taken off is not. Let Character list every answer it keeps if a game needs those saved.
    private static OrderedDictionary<string, OrderedDictionary<string, object>> PicksByLayer(Character character)
    {
        var byLayer = new OrderedDictionary<string, OrderedDictionary<string, object>>();

        foreach (var choice in character.Choices)
        {
            var picks = character.Picks(choice).Select(pick => pick.Name).ToList();
            if (picks.Count == 0)
                continue;

            if (!byLayer.ContainsKey(choice.Source))
                byLayer[choice.Source] = new OrderedDictionary<string, object>();

            byLayer[choice.Source][choice.Name] = picks.Count == 1 ? picks[0] : picks;
        }

        return byLayer;
    }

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
                .SelectMany(
                    layer => Mapping(layer.Value).Children,
                    (layer, choice) => new Answer(Text(layer.Key), Text(choice.Key), choice.Value))
                .ToList();

        // A picked layer can ask a choice of its own, so an answer waits until its question is on the character.
        private void Restore(Character character, List<Answer> waiting)
        {
            while (waiting.Count > 0)
            {
                var questions = character.Choices.ToList();
                var ready = waiting.Where(answer => questions.Any(answer.Answers)).ToList();

                if (ready.Count == 0)
                    throw Problem(
                        waiting[0].Picks,
                        $"no layer of the character asks for {waiting[0].Name} of {waiting[0].Source}.");

                foreach (var answer in ready)
                    Restore(character, questions.First(answer.Answers), answer.Picks);

                waiting = waiting.Except(ready).ToList();
            }
        }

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
                throw Problem(picks, $"{choice.Source} does not offer '{notOffered.Name}' for {choice.Name}.");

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

        private record Answer(string Source, string Name, YamlNode Picks)
        {
            public bool Answers(Choice choice) => choice.Source == Source && choice.Name == Name;
        }
    }
}
