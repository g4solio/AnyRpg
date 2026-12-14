using System.Globalization;

namespace MyRpg.Core;

/// <summary>
/// What the player decided: the numbers they entered, the layers they picked and the choices they made.
/// Nothing else is kept; the sheet is always worked out again from these.
/// What the player wrote about the character, like its name, is kept too, and no rule reads it.
/// </summary>
public class Character
{
    /// <summary>The name of the layer that holds the numbers the player typed in, as the steps of a value show it.</summary>
    public const string Player = "Player";

    private readonly OrderedDictionary<string, string> _about = new();
    private readonly OrderedDictionary<string, double> _entered = new();
    private readonly List<Layer> _layers = new();
    private readonly Dictionary<(string Source, string Name), IReadOnlyList<Layer>> _picks = new();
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

    public Sheet Sheet => _sheet ??= SheetEngine.Settle(Stack().ToList());

    /// <summary>Every choice the layers ask for, made or not.</summary>
    public IEnumerable<Choice> Choices => Stack().SelectMany(layer => layer.Choices);

    /// <summary>
    /// The choices the player has to answer: those not made yet, and those whose answer no longer fits,
    /// because the choice asks for another number of picks now, or the character has one of its layers twice.
    /// The picks of an answer that no longer fits stay on the sheet until the player answers again.
    /// They are worked out when this is read, so a mistake in the rules shows here, not while they are walked.
    /// </summary>
    public IEnumerable<Choice> OpenChoices => Choices.Where(choice => !AnswerFits(choice)).ToList();

    /// <summary>How many layers the choice asks for now. It can follow the sheet, like one more for each level.</summary>
    public int PicksAsked(Choice choice)
    {
        var reader = new SheetReader(Sheet);
        var count = 0.0;

        try
        {
            count = choice.Pick(reader);
        }
        // As for a rule: a failure after reading a value nothing defines is reported as that read, just below.
        catch (Exception) when (reader.UndefinedReads(choice.Source, choice.Name).Any())
        {
        }

        var undefinedReads = reader.UndefinedReads(choice.Source, choice.Name).ToList();
        if (undefinedReads.Count > 0)
            throw new UndefinedValueException(undefinedReads);

        // Rounding and a lowest count are rules of a game, so the rule file says them, with floor or max.
        if (!double.IsInteger(count) || count < 0)
            throw new MistakeException(
                $"{choice.Source} asks for {count.ToString(CultureInfo.InvariantCulture)} {choice.Name}: " +
                "the number of picks must be a whole number, starting from 0.");

        return (int)count;
    }

    /// <summary>
    /// A text the player writes about the character, like its name. It is kept and shown, and no rule reads it:
    /// the sheet stays as it is. An empty text takes the text away, and a text of only spaces is empty.
    /// </summary>
    public void Describe(string name, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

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
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        if (!double.IsFinite(amount))
            throw new ArgumentException($"'{value}' needs a finite number.");

        _entered[value] = amount;
        _sheet = null;
    }

    /// <summary>
    /// A race, a class level, a feat, an item, in the order the character got them.
    /// A layer the character has already is refused, unless it stacks.
    /// </summary>
    public void Add(Layer layer)
    {
        RefuseSecondCopy(layer);

        _layers.Add(layer);
        _sheet = null;
    }

    /// <summary>
    /// Takes off a layer the character got with <see cref="Add"/>: an armor put down, an effect that ended.
    /// The answers to its choices are kept, and count again if the layer comes back.
    /// </summary>
    public void Remove(Layer layer)
    {
        var last = _layers.FindLastIndex(added => added.Name == layer.Name);
        if (last < 0)
            throw new ArgumentException($"The character has no '{layer.Name}' to take off.");

        _layers.RemoveAt(last);
        _sheet = null;
    }

    /// <summary>
    /// Answers a choice. The picked layers join the character right after the layer that asked.
    /// Choosing again replaces the earlier answer.
    /// </summary>
    public void Choose(Choice choice, params Layer[] picks)
    {
        var asked = Asked(choice);
        RefuseAnswerThatDoesNotFit(asked, picks);
        Keep(asked, picks);
    }

    /// <summary>
    /// Puts back an answer the player gave before, as a saved character holds it.
    /// Unlike <see cref="Choose"/>, it takes an answer that no longer fits the character as it is now,
    /// with another number of picks or a layer the character has already: <see cref="OpenChoices"/> says so.
    /// </summary>
    public void Restore(Choice choice, params Layer[] picks) => Keep(Asked(choice), picks);

    /// <summary>The layers picked for the choice so far.</summary>
    public IEnumerable<Layer> Picks(Choice choice) => _picks.GetValueOrDefault(KeyOf(choice), []);

    // The question that counts is the one the character's layers ask, not the copy the caller holds.
    private Choice Asked(Choice choice) =>
        Choices.FirstOrDefault(other => KeyOf(other) == KeyOf(choice))
        ?? throw new ArgumentException($"No layer of the character asks for {choice.Name} of {choice.Source}.");

    // What Choose refuses and Restore takes: an answer that does not fit the character as it is now.
    // AnswerFits asks the same of an answer the character already keeps.
    // ponytail: the answer is judged on the character as it is, with the earlier answer in place:
    // a pick that changes the count of its own choice opens the choice again, and the choices of the layers
    // the answer replaces still hold their picks. Judge it with the new answer in place if a rule needs that.
    private void RefuseAnswerThatDoesNotFit(Choice asked, Layer[] picks)
    {
        var count = PicksAsked(asked);
        if (picks.Length != count)
            throw new ArgumentException($"{asked.Source} asks for {count} {asked.Name}, not {picks.Length}.");

        foreach (var pick in picks)
            RefuseSecondCopy(pick, answering: asked);
    }

    // A layer that does not stack is on the character once, however it got there:
    // as its base layer, added by the player, or picked for one of the choices its layers ask.
    private void RefuseSecondCopy(Layer layer, Choice? answering = null)
    {
        if (layer.Stacks)
            return;

        if (Added(layer))
            throw new ArgumentException($"'{layer.Name}' is already on the character, and it does not stack.");

        var holder = ChoiceHolding(layer, apartFrom: answering);
        if (holder != null)
            throw new ArgumentException($"'{layer.Name}' is already picked for {holder.Name} of {holder.Source}.");
    }

    // Keeps the answer, unless it is one the choice can never take. See docs/rule-files.md, "Choices".
    private void Keep(Choice asked, Layer[] picks)
    {
        var notOffered = picks.FirstOrDefault(pick => !asked.Allows(pick));
        if (notOffered != null)
            throw new ArgumentException($"{asked.Source} does not offer '{notOffered.Name}' for {asked.Name}.");

        // A layer that stacks can be picked as many times as the choice has picks; any other only once.
        var moreThanOnce = picks.Where(pick => !pick.Stacks).GroupBy(pick => pick.Name)
            .FirstOrDefault(same => same.Count() > 1);
        if (moreThanOnce != null)
            throw new ArgumentException(
                $"'{moreThanOnce.Key}' can be picked only once for {asked.Name} of {asked.Source}.");

        var loop = picks.FirstOrDefault(pick => LeadsTo(pick, asked.Source));
        if (loop != null)
            throw new ArgumentException(
                $"{asked.Source} cannot pick '{loop.Name}' for {asked.Name}: it leads back to {asked.Source}.");

        _picks[KeyOf(asked)] = picks.ToList();
        _sheet = null;
    }

    // The order of docs/rule-files.md, "The sheet is worked out from the layers".
    private IEnumerable<Layer> Stack()
    {
        // The base layer, the numbers typed in, then the layers as the character got them.
        var layers = new[] { BaseLayer, EnteredByPlayer() }.Concat(_layers).ToList();
        var waiting = layers.SelectMany(WithPicks).SelectMany(layer => layer.Parts)
            .ToLookup(part => part.Key, part => part.Value);

        return layers.SelectMany(layer => WithPicksAndParts(layer, waiting));
    }

    // A layer, then what was picked for it, then the parts that wait for it, with what was picked for their own choices.
    // ponytail: a part waits for a layer the player added or picked, not for another part
    // nor for a layer picked inside a part. Lay the parts out again until nothing joins if a rule needs that.
    private IEnumerable<Layer> WithPicksAndParts(Layer layer, ILookup<string, Layer> waiting) =>
    [
        layer,
        .. PicksOf(layer).SelectMany(pick => WithPicksAndParts(pick, waiting)),
        .. waiting[layer.Name].SelectMany(WithPicks),
    ];

    // This ends because no answer is kept that leads back to the layer that asked.
    private IEnumerable<Layer> WithPicks(Layer layer) => [layer, .. PicksOf(layer).SelectMany(WithPicks)];

    private IEnumerable<Layer> PicksOf(Layer asker) =>
        asker.Choices.SelectMany(Picks).Select(pick => pick with { AskedBy = asker.Source });

    private bool LeadsTo(Layer layer, string name) =>
        layer.Name == name || layer.Choices.SelectMany(Picks).Any(pick => LeadsTo(pick, name));

    // Add and Choose stop a second copy of a layer that does not stack, but answers are kept for a layer
    // taken off: one can come back holding a layer that was added, or picked for another choice, in the meantime.
    private bool AnswerFits(Choice choice)
    {
        var picks = Picks(choice).ToList();
        return picks.Count == PicksAsked(choice)
            && picks.All(pick => pick.Stacks || (!Added(pick) && ChoiceHolding(pick, apartFrom: choice) == null));
    }

    // The base layer and the layers the player added: not the picks.
    private bool Added(Layer layer) => _layers.Prepend(BaseLayer).Any(added => added.Name == layer.Name);

    // One of the choices the character's layers ask that already holds the layer.
    private Choice? ChoiceHolding(Layer layer, Choice? apartFrom) =>
        Choices.FirstOrDefault(other =>
            (apartFrom == null || KeyOf(other) != KeyOf(apartFrom))
            && Picks(other).Any(held => held.Name == layer.Name));

    private static (string Source, string Name) KeyOf(Choice choice) => (choice.Source, choice.Name);

    private Layer EnteredByPlayer() =>
        new(Player, _entered.Select(entry => new ConstantRule(entry.Key, entry.Value)).ToList());
}
