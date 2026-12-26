using AnyRpg.Core;

namespace AnyRpg.Rules;

/// <summary>Every layer found in a folder of rule files, by name.</summary>
public class Rulebook
{
    // A YAML file is named either way.
    private static readonly string[] RuleFiles = [".yml", ".yaml"];

    // Windows and macOS tell no capital from a small letter in a path, and Path.GetRelativePath reads a path as they do.
    // ponytail: asked of the system, and not of the disk. Ask the disk if one of another kind is ever in use.
    private static readonly StringComparer Paths =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    // What a mistake names as its file when the rules were not read from one.
    internal const string NoFile = "rules";

    // A folder with this file, named either way, is the folder of a table. The rules of its own are in this folder of it.
    private const string TableFileName = "table";
    /// <summary>The folder of the rules of its own that the folder of a table has, next to the file of the table.</summary>
    public const string RulesOfATable = "rules";

    private readonly Dictionary<string, Layer> _layers = new();
    private readonly HashSet<string> _values;

    // Where each value starts: every line that starts it, of any layer.
    private readonly ILookup<string, Place> _starts;

    // Every layer that can add to a group: the layers, and their parts.
    private readonly List<Layer> _adding;

    // The mistakes found so far, when they are listed and not thrown.
    private readonly List<RuleFileException>? _mistakes;

    // With a list, a mistake does not end the reading: it joins the list, and what is read is of no use as rules.
    private Rulebook(IReadOnlyList<RuleFile> files, List<RuleFileException>? mistakes = null)
    {
        _mistakes = mistakes;

        // When two layers have one name, the mistake says where both are written: the other can be in any file,
        // and the name of a level or of a part is written nowhere whole, so searching for it may not find it.
        var written = new Dictionary<string, string>();

        foreach (var file in files)
        foreach (var (layer, line) in file.Layers)
        {
            Within(file, () =>
            {
                if (layer.Name == Character.Player)
                    throw new RuleFileException(file.FileName, line,
                        $"'{Character.Player}' is the name of what the player types in, so no layer can have it.");
            });

            // A part is on the sheet under a name of its own, "Knight with Squire", which no layer can have either.
            // Each name is kept whatever its file said before, so a later file that writes it again still says so.
            foreach (var name in layer.Parts.Values.Select(part => part.Name).Prepend(layer.Name))
            {
                if (!written.TryAdd(name, $"{file.FileName}, line {line}"))
                    Within(file, () => throw new RuleFileException(file.FileName, line,
                        $"two layers are named '{name}'; the other is at {written[name]}."));
            }

            // When the mistakes are listed, the first layer of a name stays, so the files that name it have no mistake.
            _layers.TryAdd(layer.Name, layer);
        }

        _values = files.SelectMany(file => file.Values).ToHashSet();
        _starts = files.SelectMany(file => file.Started).ToLookup(start => start.Value, start => start.At);
        _adding = _layers.Values.SelectMany(layer => layer.Parts.Values.Prepend(layer))
            .Where(layer => layer.AddsTo.Count > 0).ToList();

        RefuseUnknownNames(files);
        Bring(files);
        RefuseUnknownValues(files);
    }

    /// <summary>
    /// Reads every .yml and .yaml file of the folder and of its subfolders, in the order of their paths from the folder,
    /// so a choice offers its layers in the same order on every machine.
    /// <para>
    /// The folder of a table is read as the book it names and then the rules of its own: see <see cref="Folders"/>.
    /// A file is named by its path from the folder given, a file of the book too: <c>../../rules/dnd5e/races/dwarf.yml</c>.
    /// So the name of a file, joined to the folder given, is the file.
    /// </para>
    /// </summary>
    /// <param name="folder">The folder of the rules, or the folder of a table.</param>
    /// <param name="read">
    /// Gives the text of a file from its whole path, for a program that has a newer text than the disk,
    /// like an editor with a file not saved yet. Without it the files are read from the disk.
    /// </param>
    /// <param name="unsaved">
    /// The whole paths of rule files that are on no disk yet, to read with the others: <paramref name="read"/> gives their text.
    /// For a program that is about to make a file, and reads the rules with it first.
    /// </param>
    /// <exception cref="ArgumentException">
    /// A file of <paramref name="unsaved"/> would not be read: it does not end in <c>.yml</c> or <c>.yaml</c>,
    /// or it is in none of the folders the rules are read from. The rules would be said to read with it, and they would not have it.
    /// </exception>
    public static Rulebook Load(string folder, Func<string, string>? read = null, IEnumerable<string>? unsaved = null) =>
        new(Texts(Path.GetFullPath(folder), Folders(folder, read), read, unsaved).Select(file => new RuleFile(file.Text, file.Name)).ToList());

    /// <summary>
    /// The mistakes of the rule files of a folder: the first of each file that has one, in the order of the files.
    /// None when <see cref="Load"/> reads the folder. Load stops at the first mistake of all,
    /// so three files with a typo take three runs; here they take one.
    /// <para>
    /// A file that cannot be read gives no layer and no value, so each file that names one of them
    /// would have a mistake that is none. So what the files share, the names of layers, groups and values,
    /// is checked only once each file can be read alone.
    /// </para>
    /// </summary>
    /// <param name="folder">The folder of the rules.</param>
    /// <param name="read">Gives the text of a file from its whole path, as for <see cref="Load"/>.</param>
    /// <param name="unsaved">The files that are on no disk yet, as for <see cref="Load"/>, which says the one it refuses.</param>
    public static IReadOnlyList<RuleFileException> Mistakes(string folder, Func<string, string>? read = null, IEnumerable<string>? unsaved = null)
    {
        var mistakes = new List<RuleFileException>();
        var files = new List<RuleFile>();
        IReadOnlyList<string> folders;

        try
        {
            folders = Folders(folder, read);
        }
        // The file of a table that names no book leaves no rule file to look at.
        catch (RuleFileException mistake)
        {
            return [mistake];
        }

        foreach (var (text, name) in Texts(Path.GetFullPath(folder), folders, read, unsaved))
        {
            try
            {
                files.Add(new RuleFile(text, name));
            }
            catch (RuleFileException mistake)
            {
                mistakes.Add(mistake);
            }
        }

        if (mistakes.Count > 0)
            return mistakes;

        // Read for its mistakes only.
        _ = new Rulebook(files, mistakes);

        // They were found check by check: here they are put in the order of the files.
        return files.SelectMany(file => mistakes.Where(mistake => mistake.FileName == file.FileName)).ToList();
    }

    /// <summary>
    /// The folders whose rule files are the rules of a folder, each by its whole path: the folder itself,
    /// or, for the folder of a table, the book the table plays and then the rules of its own.
    /// <para>
    /// A table is a folder with a file <c>table.yml</c> that names its book: <c>book: ../../rules/dnd5e</c>,
    /// the path of a rulebook folder from the folder of the table. The rules of its own are the rule files of its folder
    /// <c>rules</c>, when it has one. Nothing else in the folder of a table is read as rules, so its characters can be kept there.
    /// </para>
    /// <para>A program that follows the files of a rulebook follows these folders: the book of a table is outside the folder given.</para>
    /// </summary>
    /// <param name="folder">The folder of the rules, or the folder of a table.</param>
    /// <param name="read">Gives the text of a file from its whole path, as for <see cref="Load"/>.</param>
    /// <exception cref="RuleFileException">The file of the table has a mistake, or names a book that cannot be its book.</exception>
    public static IReadOnlyList<string> Folders(string folder, Func<string, string>? read = null)
    {
        // "C:" alone is the current folder of drive C, as Windows reads it. Walked as given,
        // the files of its subfolders would be named from C:\, so the folder is made whole first.
        var whole = Path.GetFullPath(folder);

        if (Named(whole, read) is not (var table, var book))
            return [whole];

        RuleFileException Refused(string why) => new(table.FileName, table.Line, why);

        if (!Directory.Exists(book))
            throw Refused($"there is no folder '{book}': '{TableFile.Book}' is the path of the rulebook folder, from the folder of the table.");

        // ponytail: a table plays a book, and not another table. Read the book of the book if tables are ever stacked.
        if (TableFileOf(book) != null)
            throw Refused($"'{table.Named}' is the folder of a table, not of a rulebook: name the book that table plays.");

        // A rulebook folder reads every file under it as rules: the file of the table and its characters would be rules of the book.
        if (Under(book, whole))
            throw Refused("this table is inside its book: keep the folder of a table out of the rulebook folder.");

        var own = Path.Combine(whole, RulesOfATable);

        return Directory.Exists(own) ? [book, own] : [book];
    }

    /// <summary>
    /// The folder the file of a table names as its book, by its whole path, whether or not a rulebook can be read there.
    /// None for a folder that is no table.
    /// <para>
    /// A program that follows the files of a table follows this folder, and not only the <see cref="Folders"/> that are read:
    /// a book that is made later, or mended, is then seen when it is.
    /// </para>
    /// </summary>
    /// <param name="folder">The folder of the rules, or the folder of a table.</param>
    /// <param name="read">Gives the text of a file from its whole path, as for <see cref="Load"/>.</param>
    /// <exception cref="RuleFileException">The file of the table has a mistake, and names no folder.</exception>
    public static string? BookOf(string folder, Func<string, string>? read = null) => Named(Path.GetFullPath(folder), read)?.Book;

    // The file of a table and the folder it names, for the folder of a table.
    private static (TableFile Table, string Book)? Named(string whole, Func<string, string>? read)
    {
        if (TableFileOf(whole) is not { } file)
            return null;

        var table = new TableFile((read ?? File.ReadAllText)(file), Path.GetFileName(file));

        try
        {
            return (table, Path.GetFullPath(table.Named, whole));
        }
        // Between quotes YAML reads a null character, and no path holds one.
        catch (ArgumentException)
        {
            throw new RuleFileException(table.FileName, table.Line,
                $"this cannot be the path of a folder: '{TableFile.Book}' is the path of the rulebook folder, from the folder of the table.");
        }
    }

    private static string? TableFileOf(string folder) =>
        RuleFiles.Select(ending => Path.Combine(folder, TableFileName + ending)).FirstOrDefault(File.Exists);

    // A path that is the folder, or is in it.
    private static bool Under(string folder, string path) =>
        Path.GetRelativePath(folder, Path.GetFullPath(path)) is var from && !Path.IsPathRooted(from) && from.Split(Path.DirectorySeparatorChar)[0] != "..";

    // The text of each rule file of the folders, with the name a mistake gives it: its path from the folder that was given.
    // The folders are read one after the other, so the book of a table comes before the rules of the table.
    // The files are those of the disk, and those listed that are on no disk yet, each with the files of the folder it is in.
    private static IEnumerable<(string Text, string Name)> Texts(
        string given, IReadOnlyList<string> folders, Func<string, string>? read, IEnumerable<string>? unsaved)
    {
        var listed = (unsaved ?? []).ToList();

        if (listed.FirstOrDefault(file => !IsRuleFile(file) || !folders.Any(folder => Under(folder, file))) is { } stray)
            throw new ArgumentException(
                $"'{stray}' would not be read with the rules: a rule file ends in .yml or .yaml, and is in one of the folders the rules are read from.",
                nameof(unsaved));

        return folders.SelectMany(folder => listed.Where(file => Under(folder, file))
                .Concat(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Where(IsRuleFile))
                // A file that is listed is kept, and the same file of the disk is not: it is asked for as the program spelled it.
                .Distinct(Paths)
                .OrderBy(file => NameOf(file, given), StringComparer.Ordinal))
            // A book that is the folder of the table's own rules is read once, however the file of the table spells it.
            .Distinct(Paths)
            .Select(file => ((read ?? File.ReadAllText)(file), NameOf(file, given)));
    }

    // Runs a check of one file. When the mistakes are listed, the first of a file is kept and the file is checked no further:
    // what it would say next may only follow from the first.
    private void Within(RuleFile file, Action check)
    {
        if (_mistakes?.Any(mistake => mistake.FileName == file.FileName) == true)
            return;

        try
        {
            check();
        }
        catch (RuleFileException mistake) when (_mistakes != null)
        {
            _mistakes.Add(mistake);
        }
    }

    private static bool IsRuleFile(string file) =>
        RuleFiles.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);

    // What a mistake names as the file: its path from the folder, with a / between folders on every machine,
    // so a message reads the same everywhere.
    private static string NameOf(string file, string folder) =>
        Path.GetRelativePath(folder, file).Replace(Path.DirectorySeparatorChar, '/');

    /// <summary>Reads rules that are not in a file.</summary>
    public static Rulebook Parse(string yaml) => new([new RuleFile(yaml, NoFile)]);

    /// <summary>
    /// The text of a new layer that says what a layer of a rule file says, under another name, for a tool that makes
    /// a layer from a close one. It is what the file writes from the first word of the layer to the next layer,
    /// the comments inside it too, with the new name where the name was. The comments above the layer are not in it.
    /// With the text, the line of it the name is at.
    /// <para>
    /// The text is read back before it is given: but for the name, it says what the layer says.
    /// So none is given for a layer the file does not write whole, like a level or a part,
    /// nor for one written in a way that the new name cannot be put in.
    /// </para>
    /// </summary>
    /// <param name="yaml">The text of the rule file that writes the layer.</param>
    /// <param name="layer">The name of the layer to write like.</param>
    /// <param name="name">The name of the new layer.</param>
    /// <param name="note">A line to say above the layer, as a comment: where it was copied from.</param>
    /// <exception cref="RuleFileException">The text cannot be read. The mistake names the file <c>rules</c>.</exception>
    public static (string Text, long Line)? LayerLike(string yaml, string layer, string name, string? note = null) =>
        new LayerText().Of(yaml, layer, name, note);

    /// <summary>
    /// The text of a new layer that raises a value for a character that has another layer, for a tool that writes
    /// the house rule of a table: one part that waits for that layer, with one line that says the value is at least the amount.
    /// With the text, the line of it the value is at.
    /// <para>
    /// It raises and does not lower: of all that say <c>at_least</c> of a value, the highest wins, so what the other layer
    /// says stays written, and loses. A character gets the part once it has both layers, this one and the one it waits for.
    /// The text is read back before it is given: none is given for a name of spaces, a number with no end,
    /// or a note that would say more than a comment.
    /// </para>
    /// </summary>
    /// <param name="name">The name of the new layer.</param>
    /// <param name="layer">The name of the layer the part waits for: the one that gives the value now.</param>
    /// <param name="value">The value to raise.</param>
    /// <param name="atLeast">What the value is at least, for a character with both layers.</param>
    /// <param name="note">A line to say above the layer, as a comment: what the other layer says.</param>
    public static (string Text, long Line)? LayerRaising(string name, string layer, string value, double atLeast, string? note = null) =>
        new LayerText().Raising(name, layer, value, atLeast, note);

    /// <summary>
    /// The text of a rule file where a layer brings one more layer, and the line the name of that one is written at.
    /// It is what a person would have typed: no other letter of the text changes, so its comments and its spacing stay.
    /// A layer that brings none gets <c>brings: [name]</c> on a line of its own under the line of its name.
    /// One that brings some gets the name after the last of them, and one name with no list goes between brackets with it.
    /// <para>
    /// The text is read back before it is given: every other layer of it says what it said, and so does this one,
    /// but for those it brings. So none is given for a layer the text does not write whole, like a level or a part,
    /// nor where one name cannot be added: a file between braces, a list that has something else than names.
    /// It is read with no rules: whether there is such a layer to bring is for <see cref="Load"/> to say, of the text this gives.
    /// </para>
    /// </summary>
    /// <param name="yaml">The text of the rule file that writes the layer.</param>
    /// <param name="layer">The name of the layer that brings.</param>
    /// <param name="brought">The name of the layer it brings from now on.</param>
    /// <exception cref="RuleFileException">The text cannot be read. The mistake names the file <c>rules</c>.</exception>
    public static (string Text, long Line)? LayerBringing(string yaml, string layer, string brought) =>
        new LayerText().Bringing(yaml, layer, brought);

    /// <summary>
    /// Whether two paths are one file to the rules, however each is spelled: with <c>..</c> in it, or from another folder,
    /// and with other capitals where the system reads small and capital letters of a path as one.
    /// For a <c>read</c> given to <see cref="Load"/> that has a newer text of one file: it tells that file as the rules do.
    /// </summary>
    public static bool SameFile(string one, string other) => Paths.Equals(Path.GetFullPath(one), Path.GetFullPath(other));

    /// <summary>The layers a choice offers, in any of its ways, each once.</summary>
    public IEnumerable<Layer> Options(Choice choice) => _layers.Values.Where(choice.Allows);

    /// <summary>The layers one way of a choice offers.</summary>
    public IEnumerable<Layer> Options(Way way) => _layers.Values.Where(way.Allows);

    // Whether the choice offers the layer to some character: with what any layer of the rules adds to its groups.
    // A saved answer is refused only when no character could have picked it.
    internal bool CanOffer(Choice choice, Layer layer) => choice.Widened(_adding).Allows(layer);

    public Layer Layer(string name) =>
        Find(name) ?? throw new KeyNotFoundException($"No layer named '{name}'.");

    /// <summary>
    /// Every layer of the rules, in no order: those <see cref="Layer(string)"/> answers. Each level is one, under a name of its own.
    /// A part is not: it is under the layer that writes it, in <see cref="Core.Layer.Parts"/>.
    /// For a program that looks for a layer by something else than its name, like the line it is written at.
    /// </summary>
    public IEnumerable<Layer> Layers => _layers.Values;

    /// <summary>
    /// Where the rules start a value: the place of every bare formula and of every <c>at_least</c> that is for it,
    /// and of every <c>counts</c> that names it, whichever layer writes it. Each place once, in no order.
    /// A line that adds to the value, caps or multiplies it starts nothing, and a name that is no value has no place.
    /// </summary>
    public IEnumerable<Place> Starts(string value) => _starts[value].Distinct();

    // For a reader that says itself where an unknown name is written.
    internal Layer? Find(string name) => _layers.GetValueOrDefault(name);

    // For a reader that refuses a value no layer gives, as a formula of the rules is refused.
    internal bool Gives(string value) => _values.Contains(value);

    // A layer can name layers of another file, so this waits until every file is read.
    private void RefuseUnknownNames(IReadOnlyList<RuleFile> files)
    {
        var layers = _layers.Keys.ToHashSet();
        var layersAndGroups = _layers.Values.SelectMany(layer => layer.Groups.Prepend(layer.Name))
            .Concat(files.SelectMany(file => file.GroupsAddedTo))
            .ToHashSet();

        // A group is offered when a choice names it, or when it is added to a group that is offered, and so on:
        // a chain of adds_to that ends in a choice. A group added only to itself, or two added only
        // to each other, are offered by no choice.
        var offered = Way.Widened(files.SelectMany(file => file.Offered), _adding).ToHashSet();

        foreach (var file in files)
            Within(file, () => file.RefuseUnknownNames(layers, layersAndGroups, offered));
    }

    // A layer can bring a layer of another file, so this waits until every file is read too.
    // A loop can go through many files, so it is looked for once every layer has what it brings.
    private void Bring(IReadOnlyList<RuleFile> files)
    {
        foreach (var file in files)
            file.Bring(_layers);

        foreach (var file in files)
            Within(file, () => file.RefuseLayersThatBringThemselves(_layers));
    }

    // A formula can read a value another file gives, and a line can change a value another file starts,
    // so this waits until every file is read too.
    // What the player types in does not count: a value has to start in a layer of the rules.
    private void RefuseUnknownValues(IReadOnlyList<RuleFile> files)
    {
        foreach (var file in files)
            Within(file, () => file.RefuseLevelsThatFollowNoValue(_values));

        foreach (var file in files)
        {
            Within(file, () =>
            {
                foreach (var formula in file.Formulas)
                    formula.RefuseReadsOutside(_values);
            });
        }

        var started = _starts.Select(start => start.Key).ToHashSet();
        foreach (var file in files)
            Within(file, () => file.RefuseValuesNothingStarts(started));
    }
}
