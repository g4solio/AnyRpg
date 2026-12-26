using AnyRpg.Cli;
using AnyRpg.Core;
// The steps of each value of a sheet, as the console prints them: the layer of each step, and what it does.
using StepsOfValues = System.Collections.Generic.IReadOnlyDictionary<string, System.Collections.Generic.IReadOnlyList<(string Source, string What)>>;

namespace AnyRpg.Studio;

/// <summary>
/// The characters the studio shows, read with the rules as the check of the console reads them.
/// A mistake of the rules, or a folder that cannot be opened, leaves no character: the mistakes are all there is.
/// </summary>
internal record Party(IReadOnlyList<Member> Members, IReadOnlyList<Mistake> Mistakes)
{
    public static Party Load(string rules, IReadOnlyList<string> characters)
    {
        try
        {
            var missing = new StringWriter();
            if (!Program.AreThere(characters, missing))
                return new([], [new(missing.ToString().Trim())]);

            // A rule file is named from the folder of the rules, and a file of the book of a table with the way out of the table first:
            // the place to go to is the file itself.
            if (Program.RulesOf(rules, out var mistakes) is not { } book)
                return new([], [.. mistakes.Select(mistake => new Mistake(mistake.Message, Path.GetFullPath(Path.Combine(rules, mistake.FileName)), mistake.Line))]);

            return new([.. characters.SelectMany(Program.CharacterFiles).Select(file => Member.Read(file.File, file.Name, book, rules))], []);
        }
        // What the console answers with its message is answered here the same way.
        catch (Exception problem) when (problem is MistakeException or IOException or UnauthorizedAccessException)
        {
            return new([], [new(problem.Message)]);
        }
    }

    /// <summary>
    /// The party with what the save changed: each character whose sheet says something else than before is marked with it.
    /// A save that changes no sheet leaves the marks of the save before it, so saving a note takes nothing away.
    /// A character file with a mistake keeps what its sheet last said and the steps it had, for the save that mends it
    /// to be compared with, and the mark it had, which it shows again when it is mended as it was.
    /// </summary>
    public Party After(IReadOnlyList<Member> before)
    {
        // ponytail: each character looks for itself among those before. A party is tens of files, not thousands.
        Member? Before(Member member) => before.FirstOrDefault(was => was.File == member.File);

        var marked = Members.Select(member => member.Character == null
            ? member with { Said = Before(member)?.Said ?? [], Explained = Before(member)?.Explained ?? member.Explained }
            : member with { Kept = Change.Between(Before(member), member) }).ToList();

        if (marked.All(member => member.Kept == null))
            marked = [.. marked.Select(member => member with { Kept = Before(member)?.Kept })];

        return this with { Members = marked };
    }
}

/// <summary>
/// A mistake as the check of the console prints it, and the file and the line it is written at when it names them:
/// a place to go to. A file or a folder that is not there is a mistake with no place.
/// </summary>
internal record Mistake(string Text, string? File = null, long Line = 0);

/// <summary>
/// What a save changed on a sheet: the lines <c>anyrpg diff</c> prints of it,
/// and each value that is new or another number, with the number it was, if it was there.
/// </summary>
internal record Change(IReadOnlyList<string> Lines, IReadOnlyDictionary<string, string?> Was)
{
    /// <summary>
    /// The steps before the save, of each value whose steps are not the same after it.
    /// ponytail: a later save that moves a step and changes nothing the sheet says is no change, as it is none to the marks.
    /// The steps marked before are then compared with those before the marked save, and a value only that save moved says nothing.
    /// Compare the steps on their own if that ever misleads.
    /// </summary>
    public StepsOfValues Stepped { get; init; } = new Dictionary<string, IReadOnlyList<(string, string)>>();

    // A file that is new has nothing before it to be compared with.
    public static Change? Between(Member? was, Member now)
    {
        if (was == null || was.Said.Count == 0)
            return null;

        // As the console prints them: no line ends with the spaces that line up a column.
        var parts = was.Said.Zip(now.Said).ToList();
        var lines = parts.SelectMany(part => Program.Changes(part.First, part.Second)).Select(line => line.TrimEnd()).ToList();

        if (lines.Count == 0)
            return null;

        // A value that is new had no step before.
        IReadOnlyList<(string, string)> Before(string value) => was.Explained.GetValueOrDefault(value) ?? [];

        return new(lines, parts
            .Where(part => part.Second.Title == Program.Values)
            .SelectMany(part => Program.Changed(part.First, part.Second))
            .ToDictionary(value => value.Name, value => value.Was.FirstOrDefault()))
        {
            Stepped = now.Explained
                .Where(value => !value.Value.SequenceEqual(Before(value.Key)))
                .ToDictionary(value => value.Key, value => Before(value.Key)),
        };
    }
}

/// <summary>
/// A layer of a character, as the window lists it: how far in it is, its name, the name the steps of a value give it,
/// where a rule file writes it, and how many layers came with it. A layer that came with another, brought or picked,
/// is one step further in than that one, and so is a part that waited for it. What came with those counts too.
/// </summary>
internal record Laid(int Depth, string Name, string Source, Place? At, int With)
{
    /// <summary>
    /// What the list says of the layer: its name, two letters further in for each step, as the console puts
    /// what belongs to a line under it. Before it, a <c>+</c> when it folds what came with it, with how many they are,
    /// and a <c>-</c> when it shows them.
    /// </summary>
    public string Row(bool unfolded) =>
        new string(' ', 2 * Depth) + (With == 0 ? $"  {Name}" : unfolded ? $"- {Name}" : $"+ {Name}  {With} with it");
}

/// <summary>
/// One character file, under the name the check gives it: its sheet as the console prints it, title by title,
/// or the first mistake of the file. The lines under <see cref="Program.Values"/> are of one value each,
/// in the order of the sheet. Two files can go by one name, so it is the file that tells a character from another.
/// </summary>
internal record Member(
    string File,
    string Name,
    Character? Character,
    IReadOnlyList<(string Title, IReadOnlyList<string> Lines)> Sheet,
    IReadOnlyList<Program.Part> Said,
    Mistake? Mistake)
{
    /// <summary>What the last save changed on the sheet, or nothing. A file with a mistake shows its mistake, and no mark.</summary>
    public Change? Changed => Character == null ? null : Kept;

    /// <summary>The mark, kept while a mistake of the file hides it.</summary>
    public Change? Kept { get; init; }

    /// <summary>Under each title of the sheet, its things: how many of the lines each takes, and where a rule file writes it.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<(int Lines, Place? At)>> Written { get; init; } =
        new Dictionary<string, IReadOnlyList<(int, Place?)>>();

    /// <summary>The layers the character has, in the order its sheet is worked out from.</summary>
    public IReadOnlyList<Laid> Layers { get; init; } = [];

    /// <summary>The steps of each value of the sheet. A file with a mistake keeps those it had, as it keeps what its sheet said.</summary>
    public StepsOfValues Explained { get; init; } = new Dictionary<string, IReadOnlyList<(string, string)>>();

    /// <summary>
    /// The choices still to make, each with its lines as the sheet lists them.
    /// With a line that is an option comes the layer it offers.
    /// </summary>
    public IReadOnlyList<(Choice Choice, IReadOnlyList<(string Line, Layer? Option)> Lines)> ToChoose { get; init; } = [];

    /// <summary>The text the character was read from. A copy of the character is read from it, with <see cref="Book"/>.</summary>
    public string Text { get; init; } = "";

    /// <summary>The rules the character was read with.</summary>
    public Rules.Rulebook? Book { get; init; }

    public static Member Read(string file, string name, Rules.Rulebook rules, string folder)
    {
        // The file is read once, and its text is kept: what an option would change is asked later,
        // of the character on show, whatever was saved meanwhile.
        var text = new Lazy<string>(() => System.IO.File.ReadAllText(file));

        return Program.Read(() => text.Value, name, rules, character => Of(file, name, character, rules, Program.SheetOf(character, rules)) with { Text = text.Value }) switch
        {
            ({ } member, _, _, _) => member,
            // A mistake with a line is in the character file itself, or in a rule file, which the rulebook names from its folder.
            (_, var mistake, var line, var rule) => new(file, name, null, [], [],
                new Mistake(mistake!, line == null ? null : rule == null ? file : Path.GetFullPath(Path.Combine(folder, rule)), line ?? 0)),
        };
    }

    private static Member Of(string file, string name, Character character, Rules.Rulebook rules, List<Program.Section> sheet) =>
        new(
            file,
            name,
            character,
            [.. sheet.Select(Printed)],
            // The file itself can be what was saved, so what it alone says is compared too.
            Program.Said(character, rules, file: true),
            null)
        {
            Written = sheet.ToDictionary(part => part.Title, part => part.Things),
            Layers = BuiltFrom(character),
            Explained = character.Sheet.Values.ToDictionary(
                value => value,
                value => (IReadOnlyList<(string, string)>)[.. character.Sheet.Explain(value).Select(Program.Cells).Select(cells => (cells[0], cells[1]))]),
            ToChoose = [.. character.OpenChoices.Select(choice => (choice, (IReadOnlyList<(string, Layer?)>)[.. Program.Lines(choice, character, rules)]))],
            Book = rules,
        };

    /// <summary>
    /// What the sheet would say differently with one more pick for a choice still to make: see <see cref="IfTried"/>.
    /// </summary>
    public (IReadOnlyList<string> Lines, string? Refused) IfPicked(Choice choice, Layer option) => IfTried([(choice, option)], []);

    /// <summary>
    /// The text of the file with these layers written at the end of its layers, and the line each is written at,
    /// or why the text is not to be written. It is the text only when the file would then say what <see cref="IfTried"/> says
    /// of the layers: what the window showed is what the file gets. Nothing is written here.
    /// </summary>
    public (string Text, IReadOnlyList<long> Lines, string? Refused) WithLayers(IReadOnlyList<Layer> layers)
    {
        try
        {
            var text = Text;
            var lines = new List<long>();
            var tried = Rules.CharacterFile.Read(Text, Book!);

            foreach (var layer in layers)
            {
                if (Rules.CharacterFile.WithLayer(text, layer.Name) is not var (with, line))
                    return ("", [], $"the layers of {Name} are written in a way the window adds no line to. Write the line in the file.");

                text = with;
                lines.Add(line);
                tried.Add(layer);
            }

            // A layer written is not always a layer tried: an answer the file gives every copy of a layer is the new copy's too.
            var written = this with { Said = Program.Said(Rules.CharacterFile.Read(text, Book!), Book!, file: true) };

            return Change.Between(this with { Said = Program.Said(tried, Book!, file: true) }, written) == null
                ? (text, lines, null)
                : ("", [], $"in the file, {string.Join(", ", layers.Select(layer => layer.Name))} would change the sheet another way than the box says. " +
                    $"Write the line in {Name} to see how.");
        }
        // What the file would have a mistake with: the mistake, as the check of the console says it.
        catch (Exception refused) when (refused is ArgumentException or MistakeException)
        {
            return ("", [], refused.Message);
        }
    }

    /// <summary>
    /// What the sheet would say differently with all of these together, as <c>anyrpg diff</c> prints it:
    /// one more pick each for choices still to make, and layers added, like one more level or an item.
    /// They go to one copy of the character, read from the text this one was read from: neither this character nor its file
    /// is touched. A layer is added after all the file gives the character, its layers and its picks. A choice the layer asks
    /// is still to make, also for one more copy of a layer the character has: the copy does not take the answer the file gives the first.
    /// A pick joins the picks its choice has, as a character file would keep it, so a choice that asks for more
    /// is still to make. One the copy refuses says why and there are no lines, and so does one that leaves no sheet to work out.
    /// ponytail: the choices are those of this character. An option of a choice that a layer tried would ask is not tried with it.
    /// ponytail: a pick finds its choice on the copy as a character file does, by the layer that asks, its name and the number
    /// of its copy. A layer tried that puts one more copy of the asking layer before the one clicked takes its number, and its pick.
    /// Pick before the layers are added if a rulebook ever brings a copy that way.
    /// </summary>
    public (IReadOnlyList<string> Lines, string? Refused) IfTried(IReadOnlyList<(Choice Choice, Layer Option)> picks, IReadOnlyList<Layer> layers)
    {
        try
        {
            var copy = Rules.CharacterFile.Read(Text, Book!);

            foreach (var layer in layers)
                copy.Add(layer);

            // The picks of one choice are one answer, and an answer is put back whole.
            foreach (var answer in picks.GroupBy(pick => pick.Choice, pick => pick.Option))
                copy.Restore(answer.Key, [.. copy.Picks(answer.Key), .. answer]);

            return (Change.Between(this, this with { Said = Program.Said(copy, Book!, file: true) })?.Lines ?? [], null);
        }
        // A layer the character has, a layer picked twice, or a pick that leads back to the layer that asks,
        // and a mistake the sheet would have.
        catch (Exception refused) when (refused is ArgumentException or MistakeException)
        {
            return ([], refused.Message);
        }
    }

    // The stack goes layer by layer: a layer, what came with it, then the parts that waited for it, each with its own in turn.
    // So a layer is one step further in than the one it came with, and a part than the layer it waited for,
    // and both come after that one: how far in it is has been said by then.
    private static IReadOnlyList<Laid> BuiltFrom(Character character)
    {
        var stack = character.Stack();

        // A layer keeps its parts by the name of the layer each one waits for. A part says no layer it came with.
        var awaited = new Dictionary<string, string>();
        foreach (var (name, part) in stack.SelectMany(layer => layer.Parts))
            awaited.TryAdd(part.Name, name);

        // What came with a layer names it as the steps do. A part joins after the first copy of the layer it waits for.
        var bySource = new Dictionary<string, int>();
        var firstByName = new Dictionary<string, int>();

        var layers = stack.Select(layer =>
        {
            var depth = layer.CameWith != null ? bySource.GetValueOrDefault(layer.CameWith, -1) + 1
                : awaited.TryGetValue(layer.Name, out var waitedFor) ? firstByName.GetValueOrDefault(waitedFor, -1) + 1
                : 0;

            bySource[layer.Source] = depth;
            firstByName.TryAdd(layer.Name, depth);

            return new Laid(depth, layer.Name, layer.Source, layer.At, 0);
        }).ToList();

        // What came with a layer is all that follows it further in, up to the next layer that is not.
        // ponytail: each layer counts those after it. A character has tens of layers, not thousands.
        return [.. layers.Select((layer, index) =>
            layer with { With = layers.Skip(index + 1).TakeWhile(next => next.Depth > layer.Depth).Count() })];
    }

    // What a screen reader says of the row of the character.
    public override string ToString() => Changed == null ? Name : $"{Name}, changed";

    /// <summary>The value picked, with what it comes to, and under it the steps that make it, as the console prints them.</summary>
    public (string Title, IReadOnlyList<string> Lines) Steps(string value) => Printed(Program.StepsOf(Character!.Sheet, value));

    /// <summary>
    /// For each step of a value, in their order: the line of the rule file that gave it, as a mistake words a line,
    /// and the values that line names and the step did not read. A formula reads only the branch it takes,
    /// so those are of a branch it did not take: the other side of an if(), or what follows an "or" that held already.
    /// A step no line of a sheet gave says none: what the player enters, and a level that counts.
    /// </summary>
    public IReadOnlyList<(string? Line, IReadOnlyList<string> NotRead)> Formulas(string value) =>
        [.. LinesOf(value).Zip(Character!.Sheet.Explain(value), (line, step) => line == null
            ? ((string?)null, (IReadOnlyList<string>)[])
            : ($"{line}", [.. line.Names.Except(step.Reads)]))];

    /// <summary>For each step of a value, in their order: the line of the rule file that gave it, or none, as for <see cref="Formulas"/>.</summary>
    public IReadOnlyList<Rules.FormulaRule?> LinesOf(string value)
    {
        // A line is told by its layer and by where it is written: a file can write two layers on one line, as levels between braces.
        var lines = Character!.Stack()
            .SelectMany(layer => layer.Rules.OfType<Rules.FormulaRule>(), (layer, line) => (layer.Source, Line: line))
            .Where(written => written.Line.Value == value && written.Line.At != null)
            .ToLookup(written => (written.Source, written.Line.At!), written => written.Line);

        return [.. Character.Sheet.Explain(value).Select(step => step.At == null ? null : lines[(step.Source, step.At)].FirstOrDefault())];
    }

    /// <summary>
    /// What the sheet would say differently if the rules were others, as <c>anyrpg diff</c> prints it: the character is read
    /// again from the text this one was read from, with those rules. Neither this character nor its file is touched.
    /// One the rules would not read says why, and there are no lines.
    /// </summary>
    public (IReadOnlyList<string> Lines, string? Refused) IfRules(Rules.Rulebook rules)
    {
        try
        {
            var copy = Rules.CharacterFile.Read(Text, rules);

            return (Change.Between(this, this with { Said = Program.Said(copy, rules, file: true) })?.Lines ?? [], null);
        }
        catch (Exception refused) when (refused is ArgumentException or MistakeException)
        {
            return ([], refused.Message);
        }
    }

    /// <summary>
    /// What the last save did to the steps of a value: for each step, in their order, <c>new</c>, what it was, or nothing.
    /// After them, the steps that are gone.
    /// </summary>
    public (IReadOnlyList<string?> Marks, IReadOnlyList<string> Gone) Stepped(string value)
    {
        var now = Explained[value];

        if (Changed?.Stepped.GetValueOrDefault(value) is not { } before)
            return ([.. now.Select(_ => (string?)null)], []);

        // A step is told from the others by its layer. Of a layer the character has twice, the first step is the first.
        var left = before.ToList();
        var marks = now.Select(step =>
        {
            var index = left.FindIndex(was => was.Source == step.Source);
            if (index < 0)
                return "new";

            var was = left[index];
            left.RemoveAt(index);

            return was.What == step.What ? null : $"was {was.What}";
        }).ToList();

        // Lined up under the steps that are there, as the console lines up its columns.
        var width = now.Select(step => step.Source.Length).DefaultIfEmpty().Max();

        return (marks, [.. left.Select(step => $"{step.Source.PadRight(width)}  {step.What}")]);
    }

    // As the console prints them: no line ends with the spaces that line up a column.
    private static (string, IReadOnlyList<string>) Printed(Program.Section part) =>
        (part.Title, [.. part.Lines.Select(line => line.TrimEnd())]);
}
