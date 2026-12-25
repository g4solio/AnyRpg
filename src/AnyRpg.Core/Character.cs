using System.Globalization;

namespace AnyRpg.Core;

/// <summary>
/// What the player decided: the numbers they entered, the layers they picked and the choices they made.
/// Nothing else is kept; the sheet is always worked out again from these.
/// What the player wrote about the character, like its name, is kept too, and no rule reads it.
/// </summary>
public class Character
{
    /// <summary>The name of the layer that holds the numbers the player typed in, as the steps of a value show it.</summary>
    public const string Player = "Player";

    // What waits for a layer when the parts are left out: nothing.
    // A new one each time, since it keeps which layers have had their parts.
    private static Parts NoParts => new(Array.Empty<Layer>().ToLookup(part => part.Name), []);

    private readonly OrderedDictionary<string, string> _about = new();
    private readonly OrderedDictionary<string, double> _entered = new();
    private readonly List<Layer> _layers = new();
    private readonly Dictionary<(string Source, string Name, int Copy), IReadOnlyList<Layer>> _picks = new();
    private Sheet? _sheet;

    /// <summary>A character with nothing but the base layer, which says where every value starts.</summary>
    public Character(Layer baseLayer)
    {
        BaseLayer = baseLayer;
    }

    /// <summary>The layer that says where every value starts.</summary>
    public Layer BaseLayer { get; }

    /// <summary>The texts the player wrote about the character, in the order each one was first written.</summary>
    public IReadOnlyDictionary<string, string> About => _about;

    /// <summary>The numbers the player typed in, in the order each one was first typed.</summary>
    public IReadOnlyDictionary<string, double> Entered => _entered;

    /// <summary>The layers the character got with <see cref="Add"/>, in that order.</summary>
    public IReadOnlyList<Layer> Layers => _layers;

    public Sheet Sheet => _sheet ??= SheetEngine.Settle(Stack());

    /// <summary>
    /// Every choice the layers ask for, made or not: each copy of a layer that stacks asks its own, with its <see cref="Choice.Copy"/>.
    /// A group a choice offers holds too what the layers of the character add to it, but for the layers its own answer brought in:
    /// a pick cannot put itself on offer. They are worked out when this is read, so a later answer does not change them.
    /// </summary>
    public IEnumerable<Choice> Choices
    {
        get
        {
            var stack = Stack();
            return ChoicesIn(stack)
                .Select(choice => choice.Widened(StackWithout(choice, stack)))
                .ToList();
        }
    }

    /// <summary>
    /// The choices the player has to answer: those not made yet, and those whose answer no longer fits,
    /// because it fits none of the ways of the choice as they ask now, or the character has one of its layers twice.
    /// The picks of an answer that no longer fits stay on the sheet until the player answers again.
    /// They are worked out when this is read, so a mistake in the rules shows here, not while they are walked.
    /// </summary>
    public IEnumerable<Choice> OpenChoices => Choices.Where(choice => !AnswerFits(choice)).ToList();

    /// <summary>How many layers a way of the choice asks for now. It can follow the sheet, like one more for each level.</summary>
    public int PicksAsked(Choice choice, Way way)
    {
        var reader = new SheetReader(Sheet);
        var count = 0.0;

        try
        {
            count = way.Pick(reader);
        }
        // As for a rule: a failure after reading a value nothing defines is reported as that read, just below.
        catch (Exception) when (reader.UndefinedReads(choice.AskedBy, choice.Name).Any())
        {
        }

        var undefinedReads = reader.UndefinedReads(choice.AskedBy, choice.Name).ToList();
        if (undefinedReads.Count > 0)
            throw new UndefinedValueException(undefinedReads) { At = choice.At };

        // Rounding and a lowest count are rules of a game, so the rule file says them, with floor or max.
        if (!double.IsInteger(count) || count < 0)
        {
            // An endless count is written as the sheet writes it.
            var howMany = count switch
            {
                double.PositiveInfinity => "unlimited",
                double.NegativeInfinity => "-unlimited",
                _ => count.ToString(CultureInfo.InvariantCulture),
            };

            throw new MistakeException(
                $"{choice.AskedBy} asks for {howMany} {choice.Name}: " +
                "the number of picks must be a whole number, starting from 0.") { At = choice.At };
        }

        return (int)count;
    }

    /// <summary>
    /// A text the player writes about the character, like its name. It is kept and shown, and no rule reads it:
    /// the sheet stays as it is. An empty text takes the text away, and a text of only spaces is empty.
    /// </summary>
    public void Describe(string name, string text)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A text needs a name.");

        if (string.IsNullOrWhiteSpace(text))
        {
            _about.Remove(name);
            return;
        }

        // A file gives the lines of a text back ending the same way on every machine, so they are kept that way.
        _about[name] = text.ReplaceLineEndings("\n");
    }

    /// <summary>A number the player types in, like an ability score.</summary>
    public void Set(string value, double amount)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A value needs a name.");

        if (!double.IsFinite(amount))
            throw new ArgumentException($"'{value}' needs a finite number.");

        _entered[value] = amount;
        _sheet = null;
    }

    /// <summary>
    /// A race, a class level, a feat, an item, in the order the character got them.
    /// A layer the character has already is refused, unless it stacks.
    /// One that came with another layer is taken: the character has it once all the same.
    /// </summary>
    public void Add(Layer layer)
    {
        RefuseSecondCopy(layer);

        _layers.Add(layer);
        _sheet = null;
    }

    /// <summary>
    /// Takes off a layer the character got with <see cref="Add"/>: an armor put down, an effect that ended.
    /// The answers that no layer asks once it is off go with it, as a character file does not keep them either:
    /// added again, the layer asks its choices again. An answer that another layer still asks stays.
    /// </summary>
    public void Remove(Layer layer)
    {
        var last = _layers.FindLastIndex(added => added.Name == layer.Name);
        if (last < 0)
            throw new ArgumentException($"'{layer.Name}' was not added to the character, so it cannot be taken off.");

        // Only what the layer takes away: an answer that no layer asked before stays as it was.
        var asked = AsWritten.Select(KeyOf).ToList();
        _layers.RemoveAt(last);
        _sheet = null;

        var stillAsked = AsWritten.Select(KeyOf).ToHashSet();
        foreach (var gone in asked.Where(key => !stillAsked.Contains(key)))
            _picks.Remove(gone);
    }

    /// <summary>
    /// Answers a choice. The answer fits one of its ways: as many layers as that way asks for now, all on offer there.
    /// The picked layers join the character right after the layer that asked. Choosing again replaces the earlier answer.
    /// </summary>
    public void Choose(Choice choice, params Layer[] picks)
    {
        var asked = Asked(choice);
        RefuseLayerNotOffered(asked, picks);
        RefuseAnswerItCanNeverTake(asked, picks);
        RefuseAnswerThatDoesNotFit(asked, picks);
        Keep(asked, picks);
    }

    /// <summary>
    /// Puts back an answer the player gave before, as a saved character holds it.
    /// Unlike <see cref="Choose"/>, it takes an answer that no longer fits the character as it is now,
    /// with another number of picks, picks of two ways, a layer the character has already,
    /// or a layer the choice does not offer now, since the layer that added it is gone or not back yet:
    /// <see cref="OpenChoices"/> says so.
    /// </summary>
    public void Restore(Choice choice, params Layer[] picks)
    {
        var asked = Asked(choice);
        RefuseAnswerItCanNeverTake(asked, picks);
        Keep(asked, picks);
    }

    /// <summary>The layers picked for the choice so far.</summary>
    public IEnumerable<Layer> Picks(Choice choice) => _picks.GetValueOrDefault(KeyOf(choice), []);

    /// <summary>
    /// Whether the layer can be picked for the choice without the character having it twice, as <see cref="Choose"/> asks it.
    /// A layer that stacks always can. Any other can when the character does not have it already: added, brought by one of its layers,
    /// or picked for another choice. A pick of this choice can be picked again. Whether the choice offers the layer is not asked here.
    /// </summary>
    public bool CanPick(Choice choice, Layer layer) =>
        layer.Stacks || (!Added(layer) && Bringer(layer) == null && ChoiceHolding(layer, apartFrom: choice) == null);

    // The question that counts is the one the character's layers ask, not the copy the caller holds.
    private Choice Asked(Choice choice) =>
        Choices.FirstOrDefault(other => KeyOf(other) == KeyOf(choice))
        ?? throw new ArgumentException($"No layer of the character asks for {choice.Name} of {choice.AskedBy}.");

    // The choices the layers ask as the rule files write them, without what the layers add to their groups.
    // Where what a choice offers does not count, these spare the work: widening an answered choice lays the character out again.
    private IEnumerable<Choice> AsWritten => ChoicesIn(Stack());

    // The choices of the layers, each with the copy of its layer that asks it.
    private static List<Choice> ChoicesIn(IReadOnlyList<Layer> stack)
    {
        var copies = new Dictionary<string, int>();
        return stack.SelectMany(layer => ChoicesOf(layer, CopyOf(layer, copies))).ToList();
    }

    private static IEnumerable<Choice> ChoicesOf(Layer layer, int copy) => layer.Choices.Select(choice => choice with { Copy = copy });

    // Which copy of a layer that stacks this is, as the layers are counted in the order of the stack.
    // ponytail: a layer that does not stack is copy 0 even when it is on the character twice, and both copies
    // share its answers, as a layer brought twice or picked twice from a saved file. Count them too if a rule needs it.
    // ponytail: a copy is known by its place alone, as a character file lists them. When an earlier copy goes,
    // the later ones move up and answer as the copies they replace did. Key the answers by where each copy
    // comes from if a rulebook takes copies off and needs their answers to stay.
    private static int CopyOf(Layer layer, Dictionary<string, int> copies)
    {
        if (!layer.Stacks)
            return 0;

        var copy = copies.GetValueOrDefault(layer.Name);
        copies[layer.Name] = copy + 1;
        return copy;
    }

    // What Choose refuses and Restore takes: an answer that does not fit the character as it is now.
    // AnswerFits asks the same of an answer the character already keeps.
    // ponytail: the answer is judged on the character as it is, with the earlier answer in place,
    // but for what the choice offers, which leaves its answer out (see Choices):
    // a pick that changes the count of its own choice opens the choice again, and the choices of the layers
    // the answer replaces still hold their picks. Judge it with the new answer in place if a rule needs that.
    private void RefuseAnswerThatDoesNotFit(Choice asked, Layer[] picks)
    {
        if (!FitsAWay(asked, picks))
            throw new ArgumentException(DoesNotFit(asked, picks));

        foreach (var pick in picks)
            RefuseSecondCopy(pick, answering: asked);
    }

    // The one rule of an answer: it fits a way when it holds as many layers as the way asks for now, all on offer there.
    // Every way is counted, so a mistake in the rules shows whichever way the answer takes.
    private bool FitsAWay(Choice choice, IReadOnlyCollection<Layer> picks) =>
        choice.Ways.Where(way => PicksAsked(choice, way) == picks.Count).ToList().Any(way => picks.All(way.Allows));

    // With one way the message gives the number: every pick is on offer by then.
    // With more it names the ways as the rule file writes them, and what was picked.
    private string DoesNotFit(Choice asked, Layer[] picks)
    {
        if (asked.Ways is [var only])
            return $"{asked.AskedBy} asks for {PicksAsked(asked, only)} {asked.Name}, not {picks.Length}.";

        var written = AsWritten.First(choice => KeyOf(choice) == KeyOf(asked));
        var ways = written.Ways.Select(way => $"{PicksAsked(asked, way)} of {Names(way.From)}");
        return $"For {asked.Name}, {asked.AskedBy} asks for {string.Join(" or ", ways)}, not {InWords(picks)}.";
    }

    // "Tent", "[Gear, Rope]": the names of one way in brackets, as a rule file writes them,
    // so they read apart from the next way.
    private static string Names(IReadOnlyList<string> from) =>
        from is [var one] ? one : $"[{string.Join(", ", from)}]";

    // "an empty answer", "Tough", "Tough and Quick", "Tough, Quick and Strength Drill".
    private static string InWords(Layer[] picks) => picks.Length switch
    {
        0 => "an empty answer",
        1 => picks[0].Name,
        _ => $"{string.Join(", ", picks[..^1].Select(pick => pick.Name))} and {picks[^1].Name}",
    };

    // A layer that does not stack is on the character once, however it got there:
    // as its base layer, added by the player, or picked for one of the choices its layers ask.
    // One that came with another layer is not picked either: the choice has other layers to offer.
    // It can still be added, since Stack lays it out once: a saved character loads whatever the order of its layers.
    private void RefuseSecondCopy(Layer layer, Choice? answering = null)
    {
        if (layer.Stacks)
            return;

        if (Added(layer))
            throw new ArgumentException($"'{layer.Name}' is already on the character, and it does not stack.");

        var holder = ChoiceHolding(layer, apartFrom: answering);
        if (holder != null)
            throw new ArgumentException($"'{layer.Name}' is already picked for {holder.Name} of {holder.AskedBy}.");

        if (answering != null && Bringer(layer) is { } bringer)
            throw new ArgumentException($"'{layer.Name}' already comes with {bringer.Name}.");
    }

    // What Choose refuses first, so what does not fit a way is only ever a count or a mix.
    // Restore takes it: what a choice offers can grow with the layers of the character. See docs/rule-files.md, "Choices".
    private static void RefuseLayerNotOffered(Choice asked, Layer[] picks)
    {
        var notOffered = picks.FirstOrDefault(pick => !asked.Allows(pick));
        if (notOffered != null)
            throw new ArgumentException($"{asked.AskedBy} does not offer '{notOffered.Name}' for {asked.Name}.");
    }

    // What Choose and Restore both refuse: an answer the choice can never take. See docs/rule-files.md, "Choices".
    private void RefuseAnswerItCanNeverTake(Choice asked, Layer[] picks)
    {
        // A layer that stacks can be picked as many times as the choice has picks; any other only once.
        var moreThanOnce = picks.Where(pick => !pick.Stacks).GroupBy(pick => pick.Name)
            .FirstOrDefault(same => same.Count() > 1);
        if (moreThanOnce != null)
            throw new ArgumentException(
                $"'{moreThanOnce.Key}' can be picked only once for {asked.Name} of {asked.AskedBy}.");

        var loop = picks.FirstOrDefault(pick => LeadsTo(pick, asked.Source, []));
        if (loop != null)
            throw new ArgumentException(
                $"{asked.AskedBy} cannot pick '{loop.Name}' for {asked.Name}: it leads back to {asked.Source}.");
    }

    private void Keep(Choice asked, Layer[] picks)
    {
        _picks[KeyOf(asked)] = picks.ToList();
        _sheet = null;
    }

    // The layers of the character as they would be without the answer to the choice: those Choose sees
    // when the choice is answered a first time. A choice that has no answer has brought nothing in.
    // The layers and the other answers are enough: what a choice offers reads no number.
    private IReadOnlyList<Layer> StackWithout(Choice choice, IReadOnlyList<Layer> stack)
    {
        if (!_picks.ContainsKey(KeyOf(choice)))
            return stack;

        var unanswered = new Character(BaseLayer);
        unanswered._layers.AddRange(_layers);
        foreach (var (key, picks) in _picks.Where(answer => answer.Key != KeyOf(choice)))
            unanswered._picks.Add(key, picks);

        return unanswered.Stack();
    }

    /// <summary>
    /// Every layer the character has, in the order the sheet is worked out from: the base layer, the numbers the player
    /// typed in, then each layer of <see cref="Layers"/>. Right after a layer comes what came with it, which says so
    /// with <see cref="Layer.CameWith"/>: the layers it brings and those picked for its choices. Then the parts that waited for it.
    /// It is worked out when this is asked, like the sheet: docs/rule-files.md, "The sheet is worked out from the layers".
    /// </summary>
    public IReadOnlyList<Layer> Stack()
    {
        // The base layer, the numbers typed in, then the layers as the character got them.
        var layers = new[] { BaseLayer, EnteredByPlayer() }.Concat(_layers).ToList();

        // Laid out a first time without the parts, to find them: a part can wait for a layer that comes before its own.
        var apartFromParts = LaidOut(layers, NoParts);
        var stack = apartFromParts;
        var waiting = new List<KeyValuePair<string, Layer>>();

        // A layer that came with a part can have parts of its own, found only once that part is laid out.
        // So the layers are laid out again until no more parts are found, each new part after those found before.
        // This ends, as no layer leads back to itself through a part: the rules refuse one that brings it back,
        // and the character a pick that does (see LeadsTo).
        while (true)
        {
            var found = stack.SelectMany(layer => layer.Parts).ToList();
            foreach (var part in waiting)
                found.Remove(part);

            if (found.Count == 0)
                return stack;

            waiting.AddRange(found);

            // A part brings no layer the character has apart from the parts. That layer keeps its place, its own parts
            // and what waits for it, wherever the part comes.
            stack = LaidOut(layers, new Parts(
                waiting.ToLookup(part => part.Key, part => part.Value),
                Had: apartFromParts.Select(layer => layer.Name).ToHashSet()));
        }
    }

    // The parts that wait for each layer, and the layers no part brings again:
    // those the character has apart from the parts, then every one a part brought on the way.
    private sealed record Parts(ILookup<string, Layer> Waiting, HashSet<string> Had)
    {
        // The layers whose parts have joined already.
        private readonly HashSet<string> _joined = [];

        // A part joins after the first copy of the layer it waits for. A layer that stacks can come again,
        // and the part is no more often on the character than the layer that holds it.
        //   Purse, Coin, Coin  ==>  Purse, Coin, Purse with Coin, Coin
        public IEnumerable<Layer> JoiningAfter(Layer layer) => _joined.Add(layer.Name) ? Waiting[layer.Name] : [];
    }

    private List<Layer> LaidOut(IReadOnlyList<Layer> layers, Parts parts)
    {
        // The layers no layer brings again: those the player added, then every one a layer brought on the way.
        var had = layers.Select(layer => layer.Name).ToHashSet();
        var copies = new Dictionary<string, int>();

        return layers.SelectMany(layer => WithWhatFollows(layer, parts, had, copies)).ToList();
    }

    // A layer, then what comes with it, then the parts that wait for it, each with what comes with it in turn.
    // The layers are met in the order of the stack, so the copies of a layer are counted as ChoicesIn counts them.
    // This ends because no answer is kept that leads back to the layer that asked.
    private IEnumerable<Layer> WithWhatFollows(Layer layer, Parts parts, HashSet<string> had, Dictionary<string, int> copies)
    {
        var copy = CopyOf(layer, copies);

        return
        [
            layer,
            .. ComingWith(layer, copy, had).SelectMany(next => WithWhatFollows(next, parts, had, copies)),
            .. parts.JoiningAfter(layer).SelectMany(part => WithWhatFollows(part, parts, parts.Had, copies)),
        ];
    }

    // What comes with a layer: the layers it brings, then the layers picked for the choices of this copy of it.
    // A brought layer that does not stack comes once: with the first layer of the stack that brings it,
    // and not at all when the character had it. So this is asked in the order of the stack, once for each layer.
    private IEnumerable<Layer> ComingWith(Layer layer, int copy, HashSet<string> had) =>
        layer.Brings.Where(brought => brought.Stacks || had.Add(brought.Name))
            .Concat(ChoicesOf(layer, copy).SelectMany(Picks))
            .Select(next => next with { CameWith = layer.Source });

    // A layer already looked at is not followed again: many layers can bring the same one.
    // Every copy of a layer counts: what any of them picked comes with the layer.
    // Its parts count too, joined or not: each copy of a layer has its parts, so a part that leads back
    // to its own layer would join once more each time the stack is laid out.
    private bool LeadsTo(Layer layer, string name, HashSet<string> seen) =>
        layer.Name == name
        || (seen.Add(layer.Name)
            && layer.Brings.Concat(layer.Parts.Values).Concat(PicksOfEveryCopy(layer)).Any(next => LeadsTo(next, name, seen)));

    private IEnumerable<Layer> PicksOfEveryCopy(Layer layer) =>
        _picks.Where(answer => layer.Choices.Any(choice => (choice.Source, choice.Name) == (answer.Key.Source, answer.Key.Name)))
            .SelectMany(answer => answer.Value);

    // Add and Choose stop a second copy of a layer that does not stack, but a saved character can hold one.
    // So can a layer picked again after its choice let it go: its own answers were kept, and one can come back
    // holding a layer that was added, or picked for another choice, in the meantime.
    // And a layer the player adds can bring a layer that an answer holds.
    private bool AnswerFits(Choice choice)
    {
        var picks = Picks(choice).ToList();
        return FitsAWay(choice, picks) && picks.All(pick => CanPick(choice, pick));
    }

    // The base layer and the layers the player added: not the picks.
    private bool Added(Layer layer) => _layers.Prepend(BaseLayer).Any(added => added.Name == layer.Name);

    // The layer of the character that brings this one, when one does.
    private Layer? Bringer(Layer layer) =>
        Stack().FirstOrDefault(bringer => bringer.Brings.Any(brought => brought.Name == layer.Name));

    // One of the choices the character's layers ask that already holds the layer.
    // What a choice holds does not hang on what it offers, so the choices are taken as written.
    private Choice? ChoiceHolding(Layer layer, Choice? apartFrom) =>
        AsWritten.FirstOrDefault(other =>
            (apartFrom == null || KeyOf(other) != KeyOf(apartFrom))
            && Picks(other).Any(held => held.Name == layer.Name));

    private static (string Source, string Name, int Copy) KeyOf(Choice choice) => (choice.Source, choice.Name, choice.Copy);

    private Layer EnteredByPlayer() =>
        new(Player, _entered.Select(entry => new ConstantRule(entry.Key, entry.Value)).ToList());
}
