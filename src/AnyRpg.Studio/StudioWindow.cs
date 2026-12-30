using AnyRpg.Cli;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;

namespace AnyRpg.Studio;

/// <summary>
/// The window of the studio. Left, the characters, and under them the layers of the one picked, each with the place
/// it is written at, and what came with a layer folded under it. Middle, the sheet of the one picked, as the console prints it.
/// Right, the steps behind the value picked on the sheet, and the values those steps read: each leads to its own steps.
/// Under a step is the place it is written at, which a click opens in the editor when the window was given one.
/// An option of a choice still to make can be tried: under it is what the sheet would say with it picked, and no file is changed.
/// Under the three, once a file of a table is opened in it, the editor of the window: the text of that file, to change and to save.
/// The files are read again whenever one of them is saved: the window keeps what was picked, and marks what the save changed.
/// </summary>
internal class StudioWindow : Window
{
    private const string Usage =
        "Start the studio with a rulebook folder and the characters to show:\n" +
        "  anyrpg-studio <rulebook folder> <character file or folder ...>\n" +
        "Or open the two folders from here, with Open, above the characters.";

    // The sheet is lined up with spaces, as in a console: every letter has to be as wide as the next.
    private static readonly FontFamily Console = new("Cascadia Mono,Consolas,Menlo,DejaVu Sans Mono,monospace");

    private static readonly IBrush Wrong = new SolidColorBrush(Color.Parse("#E5484D"));

    // What the last save changed: a tint under the text, so the text reads as well on a light window as on a dark one.
    private static readonly IBrush Marked = new SolidColorBrush(Color.Parse("#40F5A524"));

    // An option that is tried, and what it would change: a tint of their own, so they are taken
    // neither for what the last save changed nor for what the files say.
    private static readonly IBrush TriedTint = new SolidColorBrush(Color.Parse("#558E4EC6"));

    // A grey that shows on a light window and on a dark one.
    private static readonly IBrush Edge = new SolidColorBrush(Color.Parse("#30808080"));

    // The rulebook folder, then the characters. None when the window was started without them, until it opens two folders.
    private string[] _paths;

    // The folders the window is on, above the characters, next to the button that opens others.
    private readonly TextBlock _folders = new()
    {
        Name = "Folders",
        FontSize = 12,
        Opacity = 0.7,
        TextTrimming = TextTrimming.PrefixCharacterEllipsis,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
    };

    /// <summary>
    /// Asks the person for a folder, under a title, and gives its path, or nothing when they give none.
    /// It is the window of the system that picks a folder. A test answers in its place.
    /// </summary>
    internal Func<string, Task<string?>> PickFolder { get; set; }

    // Opens a file at a line in the editor. Without it, the place of a step is text.
    private readonly Action<string, long>? _open;

    // Why there is no editor, when one was asked for.
    private readonly string? _noEditor;
    private readonly Dictionary<string, FileSystemWatcher> _watchers = [];

    // The paths the window follows now, for a test to look at.
    internal IEnumerable<string> Followed => _watchers.Keys;
    private IReadOnlyList<string> _unfollowed = [];
    private bool _closed;

    // An editor saves a file in several steps, and a search and replace saves many files: they are read once, after a pause.
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(250);
    private int _saves;

    private readonly Border _mistakes = new()
    {
        Background = new SolidColorBrush(Color.Parse("#33E5484D")),
        Padding = new Thickness(16, 10),
        IsVisible = false,
        Child = new StackPanel
        {
            Children =
            {
                new StackPanel { Name = "Places" },
                new SelectableTextBlock { Name = "Mistakes", FontFamily = Console, TextWrapping = TextWrapping.Wrap },
            },
        },
    };

    // Finds by name, from anywhere in the window with Ctrl K: under it, the characters and the values that have what is typed.
    private readonly TextBox _search = new() { Name = "Search", PlaceholderText = "Find, or try a layer (Ctrl K)", Margin = new Thickness(8, 8, 8, 4) };
    private readonly ListBox _found = new() { Name = "Found", FontFamily = Console, Background = Brushes.Transparent, MaxHeight = 240, IsVisible = false };

    private readonly ListBox _party = new() { Name = "Party" };
    private readonly StackPanel _layers = new() { Name = "Layers", Margin = new Thickness(12, 0, 12, 12) };
    private readonly StackPanel _sheet = new() { Name = "Sheet", Margin = new Thickness(16, 4, 16, 16) };
    private readonly TextBox _find = new() { Name = "Find", PlaceholderText = "Find a value", Margin = new Thickness(0, 0, 0, 4) };
    private readonly ListBox _values = new() { Name = "Values", FontFamily = Console, Background = Brushes.Transparent };
    private readonly StackPanel _choices = new() { Name = "Choices" };

    // The layers tried on the sheet picked, at its top.
    private readonly StackPanel _added = new() { Name = "Tried" };
    private readonly StackPanel _why = new() { Name = "Why", Margin = new Thickness(16, 4, 16, 16) };

    private IReadOnlyList<Member> _members = [];
    private int _reading;
    private int _shown;

    // What is picked is kept by name, so it stays picked when the files are read again and from one character to the next.
    private string? _value;

    // The layers that show what came with them, kept the same way, by the name the steps of a value give a layer.
    // The copies of a layer go by one name, so they fold and unfold together.
    private readonly HashSet<string> _unfolded = [];

    // The option that is tried, if one is: its choice, as a character file tells it from the others, and its layer.
    // Kept by name too, so it stays tried when the files are read again and on the next character who has it to choose.
    private readonly List<Tried> _tried = [];

    // Of what is tried, what the character picked can take, in that order: an option its sheet still offers, and a layer its rules have.
    // And what its sheet would say with all of it together: the title of the box and its lines.
    // Worked out when the character or what is tried changes, and shown under the last of them.
    private List<Tried> _taken = [];
    private (string Title, string Lines) _would;

    // The folder of the table, when the folder the window was given is one: the window writes there, and nowhere else.
    // The layers tried that a click on Give would write in the file of the character picked: none for a character the window does not write.
    // And what the last click wrote in which file, each with its line, or why it wrote nothing, with no line: said until the next thing is tried.
    private (string Folder, string Book)? _table;
    private IReadOnlyList<AnyRpg.Core.Layer> _gives = [];
    // What the last click that wrote says, under the layers tried on the sheet of one character: each line with the file and the line it opens.
    private (string For, IReadOnlyList<(string Says, string File, long Line)> Lines) _given = ("", []);
    // The one layer tried that a new layer can be written like, and the name typed for the new one.
    private AnyRpg.Core.Layer? _like;
    private string _named = "";
    // The raise in the making under a step of the book, if there is one, and what is on show of it under that step.
    private Raising? _raising;
    private List<Control> _raised = [];
    // Whether the last reading found a mistake that left the sheets as they were before.
    private bool _unread;
    private bool _filling;

    // The editor of the window, under the three panes and as wide as the window: a line of a rule file is long.
    // It has the text of one file of the table, as it is typed, and what the file had when it was opened or last saved.
    // It takes no room until a file is opened: the rows of the window are the panes, the edge to drag, and the editor.
    // With a file it has the height the person dragged it to, and with only something to say it is as high as that.
    private Edited? _editing;
    private readonly Grid _whole = new() { RowDefinitions = new RowDefinitions("*,Auto,Auto") };
    private GridLength _height = new(0.6, GridUnitType.Star);
    private readonly GridSplitter _over = new() { Height = 5, Background = Edge, ResizeDirection = GridResizeDirection.Rows, IsVisible = false };
    private readonly DockPanel _drawer = new() { Name = "EditorPane", IsVisible = false };
    private readonly TextBox _editor = new() { Name = "Editor", AcceptsReturn = true, FontFamily = Console, TextWrapping = TextWrapping.NoWrap, IsVisible = false };
    private readonly TextBlock _editorFile = new() { Name = "EditorFile", FontWeight = FontWeight.SemiBold, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
    private readonly TextBlock _editorLine = new() { Name = "EditorLine", Opacity = 0.7, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
    private readonly SelectableTextBlock _editorSays = new() { Name = "EditorSays", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12, 0, 12, 6), IsVisible = false };
    private readonly Button _save = new() { Name = "EditorSave", Content = "Save" };
    private readonly Button _discard = new() { Name = "EditorDiscard", Content = "Discard", Margin = new Thickness(6, 0, 0, 0) };
    private readonly Button _out = new() { Name = "EditorOut", Content = "Open in your editor", Margin = new Thickness(6, 0, 0, 0) };
    private readonly Button _shut = new() { Name = "EditorClose", Content = "Close", Margin = new Thickness(6, 0, 0, 0) };

    // The files of the table the editor opens, above the characters: a file that no place on show names is opened from here.
    private readonly ComboBox _files = new()
    {
        Name = "EditFile",
        PlaceholderText = "Edit a file of the table",
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
        Margin = new Thickness(8, 8, 8, 0),
        IsVisible = false,
    };
    private bool _listing;

    public StudioWindow(string[] paths, Action<string, long>? open = null, string? noEditor = null)
    {
        _paths = paths.Length < 2 || paths.Any(string.IsNullOrWhiteSpace) ? [] : paths;
        PickFolder = async title =>
            (await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title })).FirstOrDefault()?.TryGetLocalPath();
        _open = open;
        _noEditor = noEditor;
        Title = "AnyRpg Studio";
        Width = 1280;
        Height = 800;

        AutomationProperties.SetName(_search, "Find a character or a value, or a layer to try");
        AutomationProperties.SetName(_found, "Found");
        AutomationProperties.SetName(_party, "Characters");
        AutomationProperties.SetName(_find, "Find a value");
        AutomationProperties.SetName(_values, "Values");

        // A row that is being emptied, when the files are read again, is built once more with no character.
        _party.ItemTemplate = new FuncDataTemplate<Member>((member, _) => member == null ? null : new StackPanel
        {
            Children =
            {
                new TextBlock { Text = member.Name, FontWeight = FontWeight.SemiBold },
                member.Character is { } character
                    ? new TextBlock { Text = string.Join(", ", character.About.Values), Opacity = 0.7, TextTrimming = TextTrimming.CharacterEllipsis, IsVisible = character.About.Count > 0 }
                    : new TextBlock { Text = "has a mistake", Foreground = Wrong },
                new Border
                {
                    Background = Marked,
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(6, 0),
                    Margin = new Thickness(0, 3, 0, 0),
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
                    IsVisible = member.Changed != null,
                    Child = new TextBlock { Text = "changed", FontSize = 12 },
                },
            },
        });
        _party.Styles.Add(Rows(new Thickness(12, 6)));

        // A row of a console is as high as its text.
        _values.Styles.Add(Rows(new Thickness(8, 2)));
        _values.ItemTemplate = new FuncDataTemplate<Row>((row, _) =>
            row == null ? null : new TextBlock { Text = row.Line, Background = row.Changed ? Marked : null });

        _found.Styles.Add(Rows(new Thickness(8, 2)));
        _search.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty)
                ShowFound();
        };
        _found.SelectionChanged += (_, _) => Go(_found.SelectedItem as Hit);
        _search.KeyDown += (_, pressed) =>
        {
            if (pressed.Key == Key.Enter)
                Go(_found.Items.OfType<Hit>().FirstOrDefault());
            else if (pressed.Key == Key.Escape)
                _search.Text = "";
        };
        // Before the control that has the keyboard sees the keys, so the box is reached from any of them.
        AddHandler(KeyDownEvent, (_, pressed) =>
        {
            if (pressed.Key != Key.K || pressed.KeyModifiers != KeyModifiers.Control)
                return;

            _search.Focus();
            _search.SelectAll();
            pressed.Handled = true;
        }, RoutingStrategies.Tunnel);

        _party.SelectionChanged += (_, _) => ShowSheet();
        // The property and not the TextChanged of the box, which comes a moment after the text.
        _find.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty)
                ShowValues();
        };
        _values.SelectionChanged += (_, _) =>
        {
            if (_filling)
                return;

            _value = (_values.SelectedItem as Row)?.Value;
            ShowWhy();
        };

        // The characters and the layers share the height: a party can be longer than the window is high.
        var left = new Grid { RowDefinitions = new RowDefinitions("*,Auto,*") };
        var other = new Button { Name = "Open", Content = "Open", Margin = new Thickness(8, 0, 0, 0) };
        AutomationProperties.SetName(other, "Open a rulebook folder and a folder of characters");
        ToolTip.SetTip(other, "Open a rulebook folder, then a folder of characters");
        other.Click += async (_, _) => await OpenFolders();
        var folders = new DockPanel { Margin = new Thickness(8, 8, 8, 0), Children = { other, _folders } };
        DockPanel.SetDock(other, Dock.Right);
        DockPanel.SetDock(folders, Dock.Top);
        DockPanel.SetDock(_files, Dock.Top);
        DockPanel.SetDock(_search, Dock.Top);
        DockPanel.SetDock(_found, Dock.Top);
        left.Children.Add(new DockPanel { Children = { folders, _files, _search, _found, _party } });
        Below(left, 1, new GridSplitter { Height = 5, Background = Edge, ResizeDirection = GridResizeDirection.Rows });
        Below(left, 2, new ScrollViewer { Content = _layers });

        var panes = new Grid { ColumnDefinitions = new ColumnDefinitions("300,Auto,*,Auto,460") };
        Place(panes, 0, left);
        Place(panes, 1, new GridSplitter { Width = 5, Background = Edge });
        Place(panes, 2, new ScrollViewer { Content = _sheet });
        Place(panes, 3, new GridSplitter { Width = 5, Background = Edge });
        Place(panes, 4, new ScrollViewer { Content = _why });

        Below(_whole, 0, panes);
        Below(_whole, 1, _over);
        Below(_whole, 2, MakeEditor());

        DockPanel.SetDock(_mistakes, Dock.Top);
        Content = new DockPanel { Children = { _mistakes, _whole } };

        // What is typed and not saved is not let go of with the window: it is saved or discarded first.
        Closing += (_, closing) =>
        {
            if (!Unsaved)
                return;

            closing.Cancel = true;
            Say($"{NotSaved()} Then close the window.", wrong: true);
        };
        Closed += (_, _) =>
        {
            _closed = true;
            foreach (var watcher in _watchers.Values)
                watcher.Dispose();
        };
        ShowFolders();

        if (_paths.Length == 0)
        {
            Show(new Party([], [new(Usage)]));
            return;
        }

        _ = Read();
    }

    private void ShowFolders()
    {
        _folders.Text = _paths.Length == 0 ? "No folder is open." : string.Join("\n", _paths);
        ToolTip.SetTip(_folders, _folders.Text);
    }

    /// <summary>
    /// Asks for a rulebook folder, then for a folder of characters, and shows them in place of those the window had.
    /// Nothing changes when one of the two is not given. The value picked and what was tried were of the other rules, and are let go.
    /// ponytail: one folder of characters. For more than one, or for single files, start the studio with them.
    /// </summary>
    internal async Task OpenFolders()
    {
        // What is typed in the editor is of the folders the window is on: it is saved or discarded before others are opened.
        if (Unsaved)
        {
            Say(NotSaved(), wrong: true);
            return;
        }

        if (await PickFolder("The folder of the rule files") is not { } rules || await PickFolder("The folder of the characters") is not { } characters)
            return;

        // Typed while the folders were asked for, it is not let go of either.
        if (Unsaved)
        {
            Say(NotSaved(), wrong: true);
            return;
        }

        _editing = null;
        Say("");

        foreach (var watcher in _watchers.Values)
            watcher.Dispose();

        _watchers.Clear();
        _paths = [rules, characters];
        ShowFolders();

        // A reading of the folders it had, still on its way, is not shown over these.
        _shown = ++_reading;
        _tried.Clear();
        _given = ("", []);
        _named = "";
        _raising = null;
        _value = null;
        _members = [];
        _party.ItemsSource = _members;

        await Read();
    }

    /// <summary>
    /// Reads the files again and shows them. Two readings can end in either order:
    /// the one that started earlier is not shown over the one that started later.
    /// </summary>
    internal async Task Read()
    {
        if (_closed)
            return;

        // Followed before they are read: a save made while they are read is read too.
        // Each time, since what is to follow changes: a folder is made where there was none, and a table names another book.
        Follow();

        var reading = ++_reading;
        Party party;

        try
        {
            party = await Task.Run(() => Party.Load(_paths[0], _paths[1..]));
        }
        // A fault of the program, and no mistake of a file. Nothing waits for a reading, so it is said here or nowhere.
        catch (Exception fault)
        {
            party = new([], [new($"The files could not be read. {fault.GetType()}: {fault.Message}")]);
        }

        if (_closed || reading < _shown)
            return;

        _shown = reading;
        Show(party);
        ReadEdited();
    }

    // While the rules have a mistake no sheet can be worked out, so the sheets stay as they were read before it.
    private void Show(Party party)
    {
        // A mistake that names its file and its line is a link when there is an editor: a click opens the file there.
        var places = _open == null ? [] : party.Mistakes.Where(mistake => mistake.File != null).ToList();
        var links = (StackPanel)((StackPanel)_mistakes.Child!).Children[0];
        links.Children.Clear();
        links.Children.AddRange(places.Select(mistake => Link(mistake.Text, mistake.File!, mistake.Line, new Thickness(0, 0, 0, 6), AsTheWindow)));

        var kept = party.Mistakes.Count > 0 && _members.Count > 0 ? ["", "The sheets are as they were before."] : Array.Empty<string>();
        string[] said =
        [
            string.Join("\n", party.Mistakes.Except(places).Select(mistake => mistake.Text).Concat(kept)).Trim('\n'),
            string.Join("\n", _unfollowed),
            _noEditor ?? "",
        ];
        var text = (SelectableTextBlock)((StackPanel)_mistakes.Child!).Children[1];
        text.Text = string.Join("\n\n", said.Where(part => part != ""));
        text.IsVisible = text.Text != "";
        _mistakes.IsVisible = places.Count > 0 || text.IsVisible;

        _unread = party.Mistakes.Count > 0;

        if (_unread)
            return;

        var picked = (_party.SelectedItem as Member)?.File;
        _members = party.After(_members).Members;
        _party.ItemsSource = _members;
        _party.SelectedItem = _members.FirstOrDefault(member => member.File == picked) ?? _members.FirstOrDefault();

        // What a raise would change was worked out from the files as they were: it is worked out again, and said as it is now.
        if (_raising is { Would: not null } raising)
        {
            Ask(raising);
            ShowWhy();
        }
    }

    private void ShowSheet()
    {
        _sheet.Children.Clear();
        WorkOutWhatIsTried();
        ShowLayers();
        ShowTried();
        ShowChoices();

        // The values to find are those of the character picked.
        ShowFound();

        if (_party.SelectedItem is not Member member)
        {
            ShowWhy();
            return;
        }

        if (member.Mistake is { } mistake)
            _sheet.Children.Add(_open != null && mistake.File != null
                ? Link(mistake.Text, mistake.File, mistake.Line, new Thickness(0, 0, 0, 6), said => said.Foreground = Wrong)
                : Text(mistake.Text, Wrong));

        if (member.Changed is { } changed)
        {
            var lines = Text(string.Join("\n", changed.Lines));
            lines.Name = "Changed";
            _sheet.Children.Add(Heading("Changed by the last save"));
            _sheet.Children.Add(new Border { Background = Marked, CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 8), Child = lines });
        }

        _sheet.Children.Add(_added);

        foreach (var (title, lines) in member.Sheet.Where(part => part.Lines.Count > 0))
        {
            _sheet.Children.Add(Heading(title));

            if (title == Program.Values)
                _sheet.Children.AddRange([_find, _values]);
            else if (title == Program.Choices)
                _sheet.Children.Add(_choices);
            else if (member.Written.GetValueOrDefault(title) is { } things && things.Any(thing => thing.At != null))
                ShowThings(lines, things);
            else
                _sheet.Children.Add(Text(string.Join("\n", lines)));
        }

        ShowValues();
    }

    // The layers of the character picked, as the sheet is worked out from them, each with the place it is written at under it.
    // What came with a layer is folded under it: a character of a big rulebook has tens of layers, most of them brought.
    // A click on the layer unfolds them, further in.
    // ponytail: unfolded, each layer that came with it is a row. Put the picks of one choice in one row,
    // like the spells of a level, if a layer unfolds to too many.
    private void ShowLayers(int? clicked = null)
    {
        _layers.Children.Clear();

        if (_party.SelectedItem is not Member { Layers.Count: > 0 } member)
            return;

        _layers.Children.Add(Heading("Layers"));

        // How far in the folded layer is whose things are passed over.
        var folded = int.MaxValue;

        foreach (var (layer, row) in member.Layers.Select((layer, row) => (layer, row)))
        {
            if (layer.Depth > folded)
                continue;

            var open = _unfolded.Contains(layer.Source);
            folded = layer.With > 0 && !open ? layer.Depth : int.MaxValue;

            _layers.Children.Add(layer.With == 0 ? Text(layer.Row(open)) : Fold(layer, open, row, row == clicked));

            if (layer.At != null)
                _layers.Children.Add(Written(layer.At, layer.Depth + 1));
        }

    }

    // The layers tried on the sheet picked, at the top of it: no file lists them. A click takes one away, as on an option that is tried.
    // They are on the side of the sheet and not with its layers, which is narrow: the box under them has the lines of a diff.
    private void ShowTried()
    {
        _added.Children.Clear();
        var layers = _taken.Where(thing => thing.Of == null).ToList();

        if (layers.Count > 0)
            _added.Children.Add(Heading("Tried on this sheet"));

        foreach (var thing in layers)
        {
            var row = Line($"  {thing.Name}", $"{thing.Name}, tried", "Take away what it would change", false, () => Try(thing));
            row.Background = TriedTint;
            _added.Children.Add(row);

            if (thing == _taken[^1])
                _added.Children.Add(WhatIf());
        }

        // What the last click on Give wrote, a link to its line when there is an editor, or why it wrote nothing.
        if (_party.SelectedItem is Member picked && picked.File == _given.For)
            _added.Children.AddRange(_given.Lines.Select(given => Said(given, new Thickness(0, 6, 0, 0))));
    }

    // What a click that writes said: a link to the line it wrote when there is an editor, text when there is none,
    // and why it wrote nothing, which has no line, as a mistake is said.
    private Control Said((string Says, string File, long Line) line, Thickness margin)
    {
        Control said = line.Line == 0 ? Text(line.Says, Wrong)
            : _open == null ? Text(line.Says)
            : Link(line.Says, line.File, line.Line, default, AsTheWindow);
        said.Margin = margin;

        return said;
    }

    /// <summary>
    /// Writes the layers tried at the end of the layers of the character picked, in its file, and reads the files again.
    /// It is one of the four things the window writes, and only in the folder of a table: the book is not the table's to change,
    /// nor is a character kept elsewhere, or reached through a link. A file saved since the window read it is not written,
    /// nor is one that would not say with the lines what the box showed. A pick tried with the layers is not written, and stays tried.
    /// </summary>
    internal async Task Give()
    {
        // What there is to give is worked out again, with the file of the table as it is now. The button was drawn
        // with the sheet, and a save is read a moment after it is made: the folder can be a table no more.
        _table = Table();
        WorkOutWhatIsTried();

        if (_party.SelectedItem is not Member member || _gives.Count == 0)
        {
            ShowTried();
            ShowChoices();
            return;
        }

        var names = _gives.Select(layer => layer.Name).ToList();
        IReadOnlyList<long> lines = [];
        string? refused;

        try
        {
            // Held from the reading to the writing, and shared with no program: the text that is checked is the text
            // that is written over, and a save made meanwhile is refused to the program that makes it, not lost.
            // ponytail: Windows holds the file for every program. Unix does for those that ask, and an editor may not:
            // one that swaps the file for a new one in that moment keeps its save, and the layer is not in it.
            using var file = new FileStream(member.File, FileMode.Open, FileAccess.ReadWrite, FileShare.None, bufferSize: 0);
            var was = new byte[file.Length];
            file.ReadExactly(was);

            // The mark of UTF-8 a file can start with stays as it is, and all after it is UTF-8, or the file is not written:
            // the window read a letter that is not as a sign for no letter, and would write that sign. So with a file in UTF-16.
            var (mark, text) = Letters(was);

            (var with, lines, refused) = Typed(member.File) is { } typed ? ("", [], typed)
                : text == member.Text ? member.WithLayers(_gives)
                : ("", [], $"{member.Name} was saved since the window read it. Give {(names.Count == 1 ? "it" : "them")} again.");

            if (refused == null)
                Write(file, was, [.. was[..mark], .. Utf8.GetBytes(with)]);
        }
        catch (System.Text.DecoderFallbackException)
        {
            refused = $"{member.Name} is not written as UTF-8, and a letter of it would be lost. " +
                $"Save the file as UTF-8, then give {(names.Count == 1 ? "it" : "them")} again.";
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            refused = problem.Message;
        }

        _given = (member.File, refused != null
            ? [($"Nothing is written: {refused}", member.File, 0L)]
            : [.. names.Zip(lines, (name, line) => ($"{name} is in {member.Name}, line {line}.", member.File, line))]);

        if (refused == null)
            _tried.RemoveAll(thing => thing.Of == null && names.Contains(thing.Name));

        // Shown now, as the file may have a mistake of its own by the time it is read again, and then no sheet is shown anew.
        WorkOutWhatIsTried();
        ShowTried();
        ShowChoices();
        Dispatcher.UIThread.Post(_added.BringIntoView, DispatcherPriority.Loaded);

        await Read();
    }

    /// <summary>
    /// Writes a new layer like the one layer tried, under a name, and tries it in place of that one: the text the rule file
    /// has for the other, with the new name, in a file of its own in the rules of the table, named after the layer.
    /// No file that is there is written, and the book is not: the layer is the table's from then on, to change in its file.
    /// The table is read with the text before any of it is on the disk, and a text it does not read with is not written.
    /// The file is there whole, or it is not there.
    /// </summary>
    internal async Task Like(string named)
    {
        // As for a layer that is given: the button was drawn with the sheet, and the folder can be a table no more.
        _table = Table();
        WorkOutWhatIsTried();

        var name = named.Trim();

        if (_party.SelectedItem is not Member { Book: { } rules } member || _like is not { } like || _table is not var (table, book) || name == "")
        {
            ShowTried();
            ShowChoices();
            return;
        }

        var file = NamedAfter(name);
        var path = Path.Combine(table, Rules.Rulebook.RulesOfATable, file);
        var line = 0L;
        string? refused = null;

        try
        {
            var source = Source(like);
            // The file is named as the book names it, or as the rules of the table do: its path from the folder that is read for rules.
            var from = Outside(book, source) ? Path.Combine(table, Rules.Rulebook.RulesOfATable) : book;

            if (file == ".yml")
                refused = "a file is named after its layer, and this name has no letter and no number.";
            else if (rules.Layers.Any(layer => layer.Name == name))
                refused = $"the rules have a layer named {name}.";
            else if (ThroughALink(table, path))
                refused = "the rules of the table are reached through a link.";
            else if (File.Exists(path))
                refused = $"{file} is there already in the rules of the table. Type another name.";
            else if (Rules.Rulebook.LayerLike(Letters(File.ReadAllBytes(source)).Text, like.Name, name,
                $"Copied from {like.Name} in {Path.GetRelativePath(from, source).Replace(Path.DirectorySeparatorChar, '/')}.") is not var (text, at))
                refused = $"{like.Name} is not written in a way the window copies. Copy it in its file.";
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);

                // The table is read with the text while the text is on no disk: the rules are told of the file, and are given its text.
                // So the table never has a file it does not read with, whatever was saved in its folder since the window read it.
                // ponytail: the table is read on the thread of the window, which stands still meanwhile. Read it on another if a book ever takes long.
                if (Rules.Rulebook.Mistakes(table, asked => asked == path ? text : File.ReadAllText(asked), [path]) is [var mistake, ..])
                {
                    refused = $"the table does not read with it. {mistake.Message}";
                }
                else
                {
                    MakeWhole(path, text);
                    line = at;
                }
            }
        }
        catch (System.Text.DecoderFallbackException)
        {
            refused = $"the file of {like.Name} is not written as UTF-8, and a letter of it would be lost.";
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or Core.MistakeException or ArgumentException)
        {
            refused = problem.Message;
        }

        _given = (member.File, refused != null
            ? [($"Nothing is written: {refused}", path, 0L)]
            : [($"{name} is in {Rules.Rulebook.RulesOfATable}/{file}, line {line}.", path, line)]);

        if (refused == null)
        {
            // In place of the other, and once: a layer of this name can have been tried before its file was deleted.
            _tried.Remove(new Tried(name));
            _tried[_tried.IndexOf(new Tried(like.Name))] = new Tried(name);
            _named = "";
        }

        // Shown now, as for a layer that is given. The new layer is tried once the files are read again: the rules that are read have it.
        WorkOutWhatIsTried();
        ShowTried();
        ShowChoices();
        Dispatcher.UIThread.Post(_added.BringIntoView, DispatcherPriority.Loaded);

        await Read();
    }

    // The file that writes a layer, whole: the rules name it from the folder the window was given.
    private string Source(AnyRpg.Core.Layer layer) => Path.GetFullPath(Path.Combine(_paths[0], layer.At!.File));

    // The file a layer of the table is kept in, named after a layer. Tower Shield is tower-shield.yml:
    // the letters and the numbers of the name, small, with a dash where it has anything else.
    private static string NamedAfter(string name) =>
        string.Join('-', new string([.. name.Select(letter => char.IsLetterOrDigit(letter) ? char.ToLowerInvariant(letter) : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)) + ".yml";

    // Makes a new file with a text. It is written whole under a name no program asks for, which is not the name of a rule file,
    // and then given its name: the system gives the name only when no file has it. So the file is there whole or not at all,
    // one that another program makes of that name meanwhile is not written over, and what is taken away
    // when a write fails is the draft, which is the window's alone.
    // ponytail: the folder is looked at, and then the file is made in it. A program that swaps the folder for a link
    // in between has the file made where the link leads. Ask the system where the file is, once it is made,
    // if a table is ever kept where a program that is not trusted writes.
    private static void MakeWhole(string path, string text)
    {
        var draft = $"{path}.{Guid.NewGuid():N}";

        try
        {
            using (var whole = new FileStream(draft, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                whole.Write(Utf8.GetBytes(text));

            File.Move(draft, path);
        }
        finally
        {
            File.Delete(draft);
        }
    }

    // Tries a thing, or takes it away when it is tried: the layers tried and the choices are shown again, as the box is under the last thing tried.
    // The option clicked is given the keyboard back. A layer is tried from the box of Ctrl K, wherever the sheet is scrolled to: it is brought in view.
    private void Try(Tried thing, int? option = null)
    {
        if (!_tried.Remove(thing))
            _tried.Add(thing);

        _given = ("", []);
        WorkOutWhatIsTried();
        ShowTried();
        ShowChoices(option);

        if (thing.Of == null && _taken.Contains(thing))
            Dispatcher.UIThread.Post(_added.BringIntoView, DispatcherPriority.Loaded);
    }

    // What the sheet of the character picked would say with all that is tried and that it can take, in the words of the diff of the console,
    // or why they cannot be tried. A character whose file has a mistake has no sheet to try anything on.
    // ponytail: worked out on the thread of the window, each time the character or what is tried changes.
    // A sheet of a big rulebook takes a few hundredths of a second. Work it out as the files are read, off that thread, if one takes longer.
    private void WorkOutWhatIsTried()
    {
        _taken = [];
        _gives = [];
        _like = null;

        if (_party.SelectedItem is not Member { Character: not null, Book: { } rules } member)
            return;

        var options = member.ToChoose
            .SelectMany(asked => asked.Lines.Where(line => line.Option != null).Select(line => (asked.Choice, Option: line.Option!)))
            .DistinctBy(offered => KeyOf(offered.Choice, offered.Option))
            .ToDictionary(offered => KeyOf(offered.Choice, offered.Option));
        var picks = new List<(AnyRpg.Core.Choice, AnyRpg.Core.Layer)>();
        var layers = new List<AnyRpg.Core.Layer>();

        foreach (var thing in _tried)
        {
            if (thing.Of != null && options.TryGetValue(thing, out var offered))
                picks.Add(offered);
            else if (thing.Of == null && rules.Layers.FirstOrDefault(layer => layer.Name == thing.Name) is { } layer)
                layers.Add(layer);
            else
                continue;

            _taken.Add(thing);
        }

        if (_taken.Count == 0)
            return;

        var names = _taken.Select(thing => thing.Name).ToList();
        var all = names.Count == 1 ? names[0] : $"{string.Join(", ", names.SkipLast(1))} and {names[^1]}";
        var (lines, refused) = member.IfTried(picks, layers);

        // The title says that it would be, or that it cannot: the box is not to be taken for the sheet,
        // and what cannot be tried is not said by a colour, as on the tint red reads badly.
        _would = refused != null ? ($"{all} cannot be {(layers.Count == 0 ? "picked" : "tried")}", refused)
            : ($"What {all} would change", lines.Count == 0 ? "Nothing on this sheet." : string.Join("\n", lines));

        if (_table is not var (table, book))
            return;

        if (refused == null && !Outside(table, member.File) && !ThroughALink(table, member.File))
            _gives = layers;

        // A new layer is written like one layer, so that "this one" is no guess, and like one a file writes whole:
        // a level is written inside its class, and a part inside its layer. It goes in the rules of the table, which no link leads out of,
        // and which are no folder of the book: a table can name the rules of its own as its book, and the book is not written.
        var own = Path.Combine(table, Rules.Rulebook.RulesOfATable);

        if (layers is [{ At: not null } only] && Outside(book, own) && !ThroughALink(table, own) && Whole(only, book, own))
            _like = only;
    }

    // A layer the window can write a new one like. Its file is one the table reads now: the rules the window has
    // can be of a book the table plays no more. And that file writes it whole, in letters the window can copy: it is read as it is now.
    // ponytail: read each time what is tried is worked out, on the thread of the window. It is one rule file.
    private bool Whole(AnyRpg.Core.Layer layer, string book, string own)
    {
        try
        {
            var source = Source(layer);

            return (!Outside(book, source) || !Outside(own, source))
                && Rules.Rulebook.LayerLike(Letters(File.ReadAllBytes(source)).Text, layer.Name, layer.Name) != null;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or Core.MistakeException
            or System.Text.DecoderFallbackException or ArgumentException)
        {
            return false;
        }
    }

    private static Tried KeyOf(AnyRpg.Core.Choice choice, AnyRpg.Core.Layer option) => new(option.Name, (choice.Source, choice.Name, choice.Copy));

    // A layer that something came with: a click unfolds what came with it, and the next folds it again.
    // The layer clicked is the one of that row, as a copy of the layer goes by the same name.
    private Button Fold(Laid layer, bool open, int row, bool clicked) =>
        Line(layer.Row(open), $"{layer.Name}, {layer.With} with it, {(open ? "unfolded" : "folded")}",
            open ? "Fold what came with it" : "Show what came with it", clicked, () =>
            {
                if (!_unfolded.Remove(layer.Source))
                    _unfolded.Add(layer.Source);

                ShowLayers(row);
            });

    // A line of the console that a click does something with: it reads as its text, and takes the keyboard as a button does.
    // Its list is made again at each click, so the line clicked is given the keyboard back.
    private static Button Line(string says, string name, string tip, bool clicked, Action click)
    {
        var line = new Button
        {
            Content = says,
            FontFamily = Console,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
        };
        AutomationProperties.SetName(line, name);
        ToolTip.SetTip(line, tip);
        line.Click += (_, _) => click();

        if (clicked)
            line.AttachedToVisualTree += (_, _) => line.Focus();

        return line;
    }

    // The choices still to make, as the console prints them, each with its place under its lines.
    // An option is a line to click: it is tried, and the next click on it takes that away.
    // A click on another option tries that one with it: what the sheet would say with all that is tried is under the last one tried.
    // A layer on offer in two ways of a choice is one option, tried on both its lines: the line clicked is the one of that row.
    private void ShowChoices(int? clicked = null)
    {
        _choices.Children.Clear();

        if (_party.SelectedItem is not Member { ToChoose.Count: > 0 } member)
            return;

        _choices.Children.Add(new TextBlock
        {
            Text = "A click on an option shows what it would change. No file is changed.",
            Opacity = 0.7,
            Margin = new Thickness(0, 0, 0, 6),
            TextWrapping = TextWrapping.Wrap,
        });
        var row = 0;

        foreach (var (choice, lines) in member.ToChoose)
        {
            foreach (var (line, option) in lines)
            {
                if (option == null)
                {
                    _choices.Children.Add(Text(line));
                    continue;
                }

                var mine = row++;
                var key = KeyOf(choice, option);
                var tried = _taken.Contains(key);
                var button = Line(line, $"{option.Name}, for {choice.Name} of {choice.AskedBy}, {(tried ? "tried" : "not tried")}",
                    tried ? "Take away what it would change" : "Show what it would change", mine == clicked, () => Try(key, mine));
                _choices.Children.Add(button);

                if (!tried)
                    continue;

                button.Background = TriedTint;

                if (key == _taken[^1])
                    _choices.Children.Add(WhatIf());
            }

            if (choice.At != null)
                _choices.Children.Add(Written(choice.At));
        }
    }

    // The box of what is tried, as it was worked out: its title, its lines, and a last line that says no file has it.
    // Under them, for a character of a table, the button that writes the layers tried in its file.
    private Border WhatIf()
    {
        var box = new Border
        {
            Name = "WhatIf",
            Background = TriedTint,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(10, 8),
            Margin = new Thickness(16, 2, 0, 6),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = _would.Title,
                        FontWeight = FontWeight.SemiBold,
                        Margin = new Thickness(0, 0, 0, 4),
                        TextWrapping = TextWrapping.Wrap,
                    },
                    Text(_would.Lines),
                    new TextBlock { Text = "No file is changed.", Opacity = 0.7, FontSize = 12, Margin = new Thickness(0, 4, 0, 0) },
                },
            },
        };

        if (_gives.Count > 0 && _party.SelectedItem is Member member)
        {
            var names = _gives.Select(layer => layer.Name).ToList();
            var all = names.Count == 1 ? names[0] : $"{string.Join(", ", names.SkipLast(1))} and {names[^1]}";
            var give = new Button { Name = "Give", Content = $"Give {(names.Count == 1 ? "it" : "them")} to {member.Name}", Margin = new Thickness(0, 8, 0, 0) };
            ToolTip.SetTip(give, $"Writes the line{(names.Count == 1 ? "" : "s")} of {all} under layers in {Path.GetFullPath(member.File)}");
            give.Click += async (_, _) => await Give();
            ((StackPanel)box.Child!).Children.Add(give);
        }

        if (_like is not { } like || _table is not var (table, _))
            return box;

        // The name of the new layer, then the button that writes it. The name is kept: a save that is read draws the box again.
        // A file is named after it, so it is no longer than the name of a file can be on any system, with room to spare.
        var name = new TextBox { Name = "LikeName", Text = _named, PlaceholderText = "Name of the new layer", Width = 200, MaxLength = 100 };
        var make = new Button { Name = "Like", Content = $"New layer like {like.Name}", IsEnabled = _named.Trim() != "", Margin = new Thickness(6, 0, 0, 0) };
        AutomationProperties.SetName(name, $"Name of the new layer like {like.Name}");
        ToolTip.SetTip(make, $"Writes {like.Name} under the name typed, in a file of its own in {Path.Combine(table, Rules.Rulebook.RulesOfATable)}");
        name.PropertyChanged += (_, change) =>
        {
            if (change.Property != TextBox.TextProperty)
                return;

            _named = name.Text ?? "";
            make.IsEnabled = _named.Trim() != "";
        };
        name.KeyDown += async (_, pressed) =>
        {
            if (pressed.Key == Key.Enter && make.IsEnabled)
                await Like(_named);
        };
        make.Click += async (_, _) => await Like(_named);
        ((StackPanel)box.Child!).Children.Add(new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), Children = { name, make } });

        return box;
    }

    // What the box of Ctrl K finds: the characters whose name, or what their file says about them, has what is typed,
    // then the values of the sheet of the character picked whose name has it. Small and capital letters are one.
    // ponytail: every character and every value is asked at each letter typed. A party is tens of files, and a sheet hundreds of values.
    private void ShowFound()
    {
        var typed = _search.Text ?? "";
        bool Has(string name) => name.Contains(typed, StringComparison.OrdinalIgnoreCase);

        List<Hit> hits = typed == "" ? [] :
        [
            .. _members
                .Where(member => Has(member.Name) || (member.Character?.About.Values.Any(Has) ?? false))
                .Select(member => new Hit("character", member.Name, () => _party.SelectedItem = member)),
            .. ((_party.SelectedItem as Member)?.Character?.Sheet.Values ?? []).Where(Has).Select(value => new Hit("value", value, () => Pick(value))),
            // A layer found is one to try on that sheet. One that is tried already stays tried.
            .. (_party.SelectedItem is Member { Character: not null, Book: { } rules } ? rules.Layers : []).Select(layer => layer.Name).Where(Has)
                .Select(layer => new Hit("try layer", layer, () =>
                {
                    if (!_tried.Contains(new Tried(layer)))
                        Try(new Tried(layer));
                })),
        ];

        _found.ItemsSource = hits;
        _found.IsVisible = hits.Count > 0;
    }

    // Goes to what a row found is of, as a click on the thing itself would, and empties the box: the row is found no more.
    private void Go(Hit? hit)
    {
        if (hit == null)
            return;

        _search.Text = "";
        hit.Go();
    }

    // A feature or a check, each with the place it is written at under its lines, as a step has it.
    private void ShowThings(IReadOnlyList<string> lines, IReadOnlyList<(int Lines, AnyRpg.Core.Place? At)> things)
    {
        var from = 0;

        foreach (var (count, at) in things)
        {
            _sheet.Children.Add(Text(string.Join("\n", lines.Skip(from).Take(count))));
            from += count;

            if (at != null)
                _sheet.Children.Add(Written(at));
        }
    }

    // The lines of the values, each with the name of its value, less those the find box leaves out.
    // A value the last save changed says what it was, as the diff of the console does.
    private void ShowValues()
    {
        var member = _party.SelectedItem as Member;
        var lines = member?.Sheet.FirstOrDefault(part => part.Title == Program.Values).Lines ?? [];
        var changed = member?.Changed?.Was;
        var rows = (member?.Character?.Sheet.Values ?? [])
            .Zip(lines, (value, line) => changed != null && changed.TryGetValue(value, out var was)
                ? new Row(value, $"{line}, {(was == null ? "new" : $"was {was}")}", true)
                : new Row(value, line))
            .Where(row => row.Value.Contains(_find.Text ?? "", StringComparison.OrdinalIgnoreCase))
            .ToList();

        _filling = true;
        _values.ItemsSource = rows;
        _values.SelectedItem = rows.FirstOrDefault(row => row.Value == _value);
        _filling = false;

        ShowWhy();
    }

    private void ShowWhy()
    {
        _why.Children.Clear();
        _raised = [];

        // A character with a mistake has no sheet to pick from.
        if ((_party.SelectedItem as Member)?.Character is not { } character)
            return;

        if (_value == null || !character.Sheet.Defines(_value))
        {
            _why.Children.Add(new TextBlock { Text = "Pick a value of the sheet to see its steps.", Opacity = 0.7, Margin = new Thickness(0, 12, 0, 0), TextWrapping = TextWrapping.Wrap });
            return;
        }

        var member = (Member)_party.SelectedItem;
        var (title, lines) = member.Steps(_value);
        _why.Children.Add(new SelectableTextBlock { Text = title, FontSize = 22, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 8) });
        var steps = character.Sheet.Explain(_value);
        var (marks, gone) = member.Stepped(_value);
        // What the table can raise of these steps, and the layers of the table that can bring a raise to this character.
        var written = member.LinesOf(_value);
        var bringers = Bringers(member);
        var at = 0;

        // Under each step, what the last save did to it, the line that gave it with what the line did not read,
        // and the file and the line it is written at.
        // A step no rule file writes has neither, like what the player enters, which is in the character file.
        foreach (var (((line, step), mark), (formula, notRead)) in lines.Zip(steps).Zip(marks).Zip(member.Formulas(_value)))
        {
            _why.Children.Add(Step(line, mark));

            if (mark != null)
                _why.Children.Add(Under(mark));

            if (formula != null)
                _why.Children.Add(new SelectableTextBlock
                {
                    Name = "Formula",
                    Text = notRead.Count == 0 ? formula : $"{formula}\ndid not read {string.Join(", ", notRead)}",
                    FontFamily = Console,
                    FontSize = 12,
                    Margin = new Thickness(16, 0, 0, 0),
                    TextWrapping = TextWrapping.Wrap,
                });

            if (step.At != null)
                _why.Children.Add(Written(step.At));

            if (bringers.Count > 0 && Raisable(member, step, written[at]))
                _why.Children.AddRange(RaiseUnder(member, _value, step, bringers));

            at++;
        }

        // A step the save took away is no step of the value now: it is said after them.
        foreach (var step in gone)
        {
            _why.Children.Add(Step(step, "gone"));
            _why.Children.Add(Under("gone"));
        }

        var reads = steps.SelectMany(step => step.Reads).Distinct().ToList();
        if (reads.Count == 0)
            return;

        // Each value a step read has steps of its own: a click goes to them.
        _why.Children.Add(Heading("Reads"));
        var links = new WrapPanel();
        foreach (var read in reads)
        {
            var link = new Button { Content = read, Margin = new Thickness(0, 0, 6, 6) };
            link.Click += (_, _) => Pick(read);
            links.Children.Add(link);
        }

        _why.Children.Add(links);
    }

    // A step the table can raise: one the book wrote as an at_least with no condition, in a layer of its own.
    // There a second number cannot count twice: of the two, the higher wins. An add would stack. A line with an if would be raised
    // whether or not the if holds. And a part is no layer for the raise to wait for.
    private bool Raisable(Member member, AnyRpg.Core.Step step, Rules.FormulaRule? line) =>
        _table is var (_, book)
        && step is { Operation: AnyRpg.Core.Operation.AtLeast, At: { } at }
        && line is { Condition: null, Reached: null, Round: null }
        && !Outside(book, Path.GetFullPath(Path.Combine(_paths[0], at.File)))
        && member.Book!.Layers.Any(layer => layer.Name == step.Source);

    // The layers of the table that can bring a raise to a character: those its file lists that a rule file of the table writes whole,
    // in letters the window can write back. One that came with another is not listed, like the layer of a raise made before:
    // it is on the character as long as the other is. None in a rulebook that is no table, at a table whose book is the rules of its own,
    // or whose rules are reached through a link: the window writes in the rules of a table, and in no book.
    // ponytail: their files are read each time the steps are shown, on the thread of the window. They are the rule files of one table.
    private IReadOnlyList<AnyRpg.Core.Layer> Bringers(Member member)
    {
        if (_table is not var (table, book) || member.Book is not { } rules)
            return [];

        var own = Path.Combine(table, Rules.Rulebook.RulesOfATable);

        if (!Outside(book, own) || ThroughALink(table, own))
            return [];

        bool Brings(AnyRpg.Core.Layer layer)
        {
            try
            {
                var source = Source(layer);

                return !Outside(own, source) && Outside(book, source)
                    && Rules.Rulebook.LayerBringing(Letters(File.ReadAllBytes(source)).Text, layer.Name, layer.Name) != null;
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or Core.MistakeException
                or System.Text.DecoderFallbackException or ArgumentException)
            {
                return false;
            }
        }

        return [.. member.Layers.Where(laid => laid.Depth == 0).Select(laid => laid.Name).Distinct()
            .Select(name => rules.Layers.FirstOrDefault(layer => layer.Name == name && layer.At != null))
            .OfType<AnyRpg.Core.Layer>()
            .Where(Brings)];
    }

    // The number typed, when it is one, and raises what the step says.
    private static double? Higher(string? typed, AnyRpg.Core.Step step) =>
        double.TryParse(typed?.Trim(), System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) && number > step.Amount
            ? number
            : null;

    // Under a step the table can raise: the number, the layer of the table that would bring the raise, to pick when the character
    // has more than one, and the button. Then what the first click worked out, with the button that writes it, and what the last click said.
    private List<Control> RaiseUnder(Member member, string value, AnyRpg.Core.Step step, IReadOnlyList<AnyRpg.Core.Layer> bringers)
    {
        // A step is told by its layer and by where it is written: a file can write two layers on one line, as levels between braces.
        var mine = _raising is { } raising && raising.File == member.File && raising.Value == value
            && raising.Source == step.Source && raising.At == step.At ? raising : null;
        var names = bringers.Select(layer => layer.Name).ToList();
        var to = new TextBox
        {
            Name = "RaiseTo",
            Text = mine?.To ?? "",
            PlaceholderText = $"More than {step.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
            Width = 130,
        };
        var by = new ComboBox
        {
            Name = "RaisedBy",
            ItemsSource = names,
            // The one most of the party has is the likeliest to be the house rules of the table, until another is picked.
            SelectedItem = mine?.By is { } picked && names.Contains(picked)
                ? picked
                : names.MaxBy(name => _members.Count(other => other.Layers.Any(laid => laid.Name == name))),
            IsVisible = names.Count > 1,
            Margin = new Thickness(6, 0, 0, 0),
        };
        var raise = new Button { Name = "Raise", Content = "Raise it at this table", IsEnabled = Higher(to.Text, step) != null, Margin = new Thickness(6, 0, 0, 0) };
        AutomationProperties.SetName(to, $"What {value} is at least with {step.Source}, at this table");
        AutomationProperties.SetName(by, "The layer of the table that brings the raise");
        ToolTip.SetTip(by, "The layer of the table that brings the raise: who has it gets the raise");
        ToolTip.SetTip(raise, $"Writes a layer that raises what {step.Source} says, in a file of its own in the rules of the table");

        var under = new List<Control>();

        if (mine?.Would != null)
        {
            under.Add(new SelectableTextBlock { Name = "WouldRaise", Text = mine.Would, FontFamily = Console, FontSize = 12, Margin = new Thickness(16, 0, 0, 4), TextWrapping = TextWrapping.Wrap });
            var write = new Button { Name = "WriteRaise", Content = "Write it", Margin = new Thickness(16, 0, 0, 6) };
            ToolTip.SetTip(write, "Writes the file named above, and its name in the file of the layer that brings it");
            write.Click += async (_, _) => await WriteRaise();
            under.Add(write);
        }

        under.AddRange((mine?.Said ?? []).Select(said => Said(said, new Thickness(16, 0, 0, 6))));

        if (mine != null)
            _raised = under;

        // What is typed is kept with the step it is typed under. What was worked out was of another number, of another layer
        // to bring it, or of another step: it is said no more, under whichever step it was.
        void Keep()
        {
            _raising = new Raising(member.File, value, step.Source, step.At!) { To = to.Text ?? "", By = by.SelectedItem as string };
            raise.IsEnabled = Higher(to.Text, step) != null;

            foreach (var said in _raised)
                _why.Children.Remove(said);

            _raised = [];
        }

        void Ask()
        {
            if (!raise.IsEnabled)
                return;

            Keep();
            WouldRaise();
        }

        // As it is typed: the event of the box for a text that changed comes a moment later.
        to.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty)
                Keep();
        };
        by.SelectionChanged += (_, _) => Keep();
        raise.Click += (_, _) => Ask();
        to.KeyDown += (_, pressed) =>
        {
            if (pressed.Key == Key.Enter)
                Ask();
        };

        return [new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Margin = new Thickness(16, 0, 0, 6), Children = { to, by, raise } }, .. under];
    }

    // What the raise in the making is asked on, as the window has it now: the character on show, the step of the book and its line,
    // the number, and the layer of the table that brings. None when one of them is no more, or the number raises nothing.
    private Asking? Asked()
    {
        if (_raising is not { } raising || _table is not var (table, book)
            || _party.SelectedItem is not Member { Character: { } character } member || member.File != raising.File
            || !character.Sheet.Defines(raising.Value)
            || Bringers(member).FirstOrDefault(layer => layer.Name == raising.By) is not { } by)
            return null;

        var (step, line) = character.Sheet.Explain(raising.Value).Zip(member.LinesOf(raising.Value))
            .FirstOrDefault(asked => asked.First.Source == raising.Source && asked.First.At == raising.At && Raisable(member, asked.First, asked.Second));

        return step != null && Higher(raising.To, step) is { } to ? new(member, raising.Value, step, line!, to, by, table, book) : null;
    }

    // What a raise would write, and why not when it would not: a layer in a file of its own, named after the layer of the book,
    // and its name after what the layer of the table brings, in the file of that one. The table is read with the two texts
    // while neither is on the disk: the rules are told of the new file, and are given both texts. So what is written is what the table reads.
    // The bytes are those of the file of the layer that brings, when the caller holds it.
    // ponytail: the table is read on the thread of the window, which stands still meanwhile. Read it on another if a book ever takes long.
    private (Raised? Would, string? Refused) WorkOut(Asking asked, byte[]? held = null)
    {
        var (member, value, step, line, to, by, table, book) = asked;
        var name = $"{step.Source} at this table";
        var file = NamedAfter(step.Source);
        var path = Path.Combine(table, Rules.Rulebook.RulesOfATable, file);
        var byPath = Source(by);

        try
        {
            if (file == ".yml")
                return (null, "a file is named after the layer it raises, and this name has no letter and no number.");

            // A layer of that name is the raise made before, when the character has it: its number is in its file, to change.
            // One the character does not have is brought by nothing it has, as when a raise was cut short after its file was made.
            if (member.Book!.Layers.Any(layer => layer.Name == name))
                return (null, member.Layers.Any(laid => laid.Name == name)
                    ? $"{name} raises it already. Change the number in its file."
                    : $"the rules have a layer named {name}, and {member.Name} does not have it. Write that name after what {by.Name} brings, in its file.");

            if (ThroughALink(table, path) || ThroughALink(table, byPath))
                return (null, "the rules of the table are reached through a link.");

            if (File.Exists(path))
                return (null, $"{file} is there already in the rules of the table.");

            // The book says what it said, and where: the number of the table is under it in the steps, and this is in the file.
            var from = Path.GetRelativePath(book, Path.GetFullPath(Path.Combine(_paths[0], step.At!.File))).Replace(Path.DirectorySeparatorChar, '/');

            if (Rules.Rulebook.LayerRaising(name, step.Source, value, to, $"Raised at this table: {step.Source} says {line.Amount} in {from}.") is not var (text, at))
                return (null, $"{step.Source} is not a name the window writes a rule for. Write the rule in a file.");

            var (mark, letters) = Letters(held ?? File.ReadAllBytes(byPath));

            if (Rules.Rulebook.LayerBringing(letters, by.Name, name) is not var (byText, byAt))
                return (null, $"{by.Name} is written in a way the window adds no layer to. Write {name} after what it brings, in its file.");

            var with = Rules.Rulebook.Load(table,
                read => read == path ? text : Rules.Rulebook.SameFile(read, byPath) ? byText : File.ReadAllText(read), [path]);

            return (new Raised(name, file, path, text, at, byPath, mark, byText, byAt, with), null);
        }
        catch (System.Text.DecoderFallbackException)
        {
            return (null, $"the file of {by.Name} is not written as UTF-8, and a letter of it would be lost.");
        }
        catch (Core.MistakeException mistake)
        {
            return (null, $"the table does not read with it. {mistake.Message}");
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return (null, problem.Message);
        }
    }

    // What each sheet of the party would say with a raise, as anyrpg diff prints it, under what would be written.
    // A character that would not read with it is why not: no click leaves a character that does not read.
    private (string? Says, string? Refused) WouldSay(Raised would, AnyRpg.Core.Layer by)
    {
        // One that does not read as it is has no sheet to say a change of, so the raise is not said whole: it waits.
        if (_members.FirstOrDefault(member => member.Character == null) is { } broken)
            return (null, $"{broken.Name} does not read as it is, so what it would say with the raise is not known. Mend it first.");

        var sheets = _members.Select(member => (member.Name, If: member.IfRules(would.With))).ToList();

        if (sheets.FirstOrDefault(sheet => sheet.If.Refused != null) is { Name: { } unread, If.Refused: var why })
            return (null, $"{unread} would not read with it. {why}");

        var changed = sheets.Where(sheet => sheet.If.Lines.Count > 0).ToList();
        string[] others = changed.Count == 0 ? ["No sheet of the party changes."] : changed.Count < sheets.Count ? ["No other sheet of the party changes."] : [];

        return (string.Join("\n",
        [
            $"{would.Name} would be in {Rules.Rulebook.RulesOfATable}/{would.File}, and {by.Name} would bring it.",
            .. changed.SelectMany(sheet => sheet.If.Lines.Select(line => $"  {line}").Prepend(sheet.Name)),
            .. others,
        ]), null);
    }

    // What a raise would write now, with what is said of it under its step, or why it would not be written.
    private (Raised? Would, string? Says, string? Refused) Now(Asking asked, byte[]? held = null)
    {
        var (would, refused) = WorkOut(asked, held);
        string? says = null;

        if (would != null)
            (says, refused) = WouldSay(would, asked.By);

        return refused == null ? (would, says, null) : (null, null, refused);
    }

    // Works out the raise in the making from the files as they are, and keeps what is to say of it under its step.
    private void Ask(Raising raising)
    {
        (raising.Would, raising.Said) = (null, []);

        if (Asked() is not { } asked)
            return;

        var (_, says, refused) = Now(asked);
        raising.Would = says;

        if (refused != null)
            raising.Said = [($"Nothing is written: {refused}", "", 0L)];
    }

    /// <summary>
    /// Works out the raise in the making, and says it under its step: what would be written, and what each sheet of the party
    /// would say with it. Nothing is written: that is for the next click, on the button that is there once this is said.
    /// </summary>
    internal void WouldRaise()
    {
        if (_raising is not { } raising)
            return;

        Ask(raising);
        ShowWhy();
    }

    /// <summary>
    /// Writes the raise that was said: a layer in a file of its own in the rules of the table, with one part that waits for
    /// the layer of the book and says the value is at least the number, and the name of that layer after what a layer of the table
    /// brings, in the file of that one. Then the files are read again. It is one of the four things the window writes,
    /// and only in the rules of a table: the book is not written, and neither is a character.
    /// The files are read again first, the characters with them, and all is worked out again from them, with the file of the layer
    /// that brings held from the reading to the writing, as a character file is held when a layer is given: what was saved in it
    /// since the first click stays. And only what was said is written: when a file saved since has the raise change
    /// something else, that is said in its place, and it is for the next click to write.
    /// </summary>
    internal async Task WriteRaise()
    {
        // Only what was said is written: the button is there once the first click worked out what the raise would change.
        if (_raising is not { Would: { } shown } raising)
        {
            ShowWhy();
            return;
        }

        // What the party says is taken from the files as they are at this click, and not as the window last read them:
        // a character saved a moment ago, which the window has not read yet, is one the raise may change too.
        // ponytail: a file saved between this reading and the writing, a moment later, is not seen. To rule that out,
        // hold every file of the table and of the party for that moment, as the one that is written is.
        await Read();
        _table = Table();

        // A number typed meanwhile is another raise, and it has not been said.
        if (!ReferenceEquals(_raising, raising))
            return;

        IReadOnlyList<(string Says, string File, long Line)> said;
        string? still = null;

        if (_unread)
        {
            said = [("Nothing is written: the files do not read as they are, and what the raise would change is not known.", "", 0L)];
        }
        else if (Asked() is not { } asked)
        {
            said = [("Nothing is written: a file was saved since, and this is no more what was asked. Ask again.", "", 0L)];
        }
        else if (Typed(Source(asked.By)) is { } typed)
        {
            said = [($"Nothing is written: {typed}", "", 0L)];
        }
        else
        {
            try
            {
                Raised? written = null;
                byte[] now = [];

                using (var file = new FileStream(Source(asked.By), FileMode.Open, FileAccess.ReadWrite, FileShare.None, bufferSize: 0))
                {
                    var was = new byte[file.Length];
                    file.ReadExactly(was);

                    var (would, says, refused) = Now(asked, was);

                    if (would == null)
                    {
                        said = [($"Nothing is written: {refused}", "", 0L)];
                    }
                    else if (says != shown)
                    {
                        still = says;
                        said = [("Nothing is written yet: a file was saved since, and this is what the raise would change now.", "", 0L)];
                    }
                    else
                    {
                        now = [.. was[..would.Mark], .. Utf8.GetBytes(would.ByText)];
                        said = WriteBoth(would.Path, would.Text, file, was, now) is { } failed ? [(failed, "", 0L)] : [];
                        written = said.Count == 0 ? would : null;
                    }
                }

                if (written != null)
                {
                    // Let go of, the file is read under its name. Where a program can put another file under the name of one
                    // that is held, as an editor on Unix that saves by swapping, the name is in the file that was held
                    // and not in the one the rules read: that is said, and not that the layer is brought.
                    said = Holds(written.ByPath, now)
                        ?
                        [
                            ($"{written.Name} is in {Rules.Rulebook.RulesOfATable}/{written.File}, line {written.Line}.", written.Path, written.Line),
                            ($"{asked.By.Name} brings it: {Path.GetRelativePath(asked.Table, written.ByPath).Replace(Path.DirectorySeparatorChar, '/')}, line {written.ByLine}.",
                                written.ByPath, written.ByLine),
                        ]
                        : [($"{written.File} is written, and {asked.By.Name} does not bring {written.Name}: another program saved the file of {asked.By.Name} in that moment. Write that name after what it brings, in its file.", "", 0L)];
                    raising.To = "";
                }
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                said = [($"Nothing is written: {problem.Message}", "", 0L)];
            }
        }

        (raising.Would, raising.Said) = (still, said);
        ShowWhy();

        await Read();

        // The reading worked the raise out again, from the sheets as they are now: what the click said stays with it.
        if (still != null && ReferenceEquals(_raising, raising) && raising.Would != null)
        {
            raising.Said = said;
            ShowWhy();
        }
    }

    /// <summary>
    /// Makes the file of a new layer, and writes the text of the file held, which brings the layer: both, or neither.
    /// The new file first: a layer that nothing brings yet changes no sheet, and a name of a layer that is not there
    /// would be a mistake of the table. When the second write fails, the file made a moment before by this very call
    /// is taken away: nothing brings its layer, and it would stand in the way of the next try.
    /// Gives what to say when it is not both: that nothing is written, or which file is left when it cannot be taken away.
    /// A new file that cannot be made is thrown on, and nothing is written.
    /// </summary>
    internal static string? WriteBoth(string path, string text, Stream held, byte[] was, byte[] now)
    {
        MakeWhole(path, text);

        try
        {
            Write(held, was, now);

            return null;
        }
        catch (IOException failed)
        {
            try
            {
                File.Delete(path);

                return $"Nothing is written: {failed.Message}";
            }
            catch (Exception kept) when (kept is IOException or UnauthorizedAccessException)
            {
                return $"{Path.GetFileName(path)} is written, and nothing brings its layer: {failed.Message} Delete the file, or write the name of its layer after what a layer of the table brings.";
            }
        }
    }

    // Whether the file under a name has these bytes. One that cannot be read now is not said to be another.
    private static bool Holds(string path, byte[] bytes)
    {
        try
        {
            return File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    // The editor of the window, as it is laid out: the file and the line the cursor is on, the buttons, what the last click said, and the text.
    private DockPanel MakeEditor()
    {
        AutomationProperties.SetName(_files, "Edit a file of the table");
        AutomationProperties.SetName(_editor, "The text of the file");
        ToolTip.SetTip(_files, "Opens a file of the table in the editor of the window");
        ToolTip.SetTip(_save, "Writes the text over the file (Ctrl S)");
        ToolTip.SetTip(_discard, "Lets go of what you typed, and shows the file as it is saved");
        ToolTip.SetTip(_out, "Opens the file in the editor of the machine, at this line");
        // A line of a rule file is not wrapped: how far in it starts says what it belongs to.
        ScrollViewer.SetHorizontalScrollBarVisibility(_editor, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(_editor, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);

        _files.SelectionChanged += (_, _) =>
        {
            if (!_listing && _files.SelectedItem is string file)
                Edit(Path.Combine(_paths[0], file));
        };
        // The property and not the TextChanged of the box, which comes a moment after the text.
        _editor.PropertyChanged += (_, change) =>
        {
            // What the last click said was of the text before this letter.
            if (change.Property == TextBox.TextProperty)
                Say("");
            else if (change.Property == TextBox.CaretIndexProperty)
                ShowEdited();
        };
        // Before the box sees the keys. Tab is two spaces: YAML takes no tab to start a line further in. And Ctrl S saves.
        // ponytail: Ctrl on every system, as Ctrl K is. Ask the system for its own key if the studio is ever used on a Mac.
        _editor.AddHandler(KeyDownEvent, async (_, pressed) =>
        {
            if (pressed.Key == Key.Tab && pressed.KeyModifiers == KeyModifiers.None)
            {
                pressed.Handled = true;
                _editor.SelectedText = "  ";
            }
            else if (pressed.Key == Key.S && pressed.KeyModifiers == KeyModifiers.Control)
            {
                pressed.Handled = true;
                await SaveEdit();
            }
        }, RoutingStrategies.Tunnel);
        _save.Click += async (_, _) => await SaveEdit();
        _discard.Click += (_, _) => DiscardEdit();
        _shut.Click += (_, _) => CloseEdit();
        _out.Click += (_, _) =>
        {
            if (_editing is not { } open)
                return;

            try
            {
                _open!(open.Path, Line());
            }
            catch (Exception fault)
            {
                Say($"The editor did not start. {fault.Message}", wrong: true);
            }
        };

        var buttons = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Children = { _save, _discard, _out, _shut } };
        var bar = new DockPanel { Margin = new Thickness(12, 6), Children = { buttons, _editorFile, _editorLine } };
        DockPanel.SetDock(buttons, Dock.Right);
        DockPanel.SetDock(_editorFile, Dock.Left);
        DockPanel.SetDock(bar, Dock.Top);
        DockPanel.SetDock(_editorSays, Dock.Top);
        _drawer.Children.AddRange([bar, _editorSays, _editor]);

        return _drawer;
    }

    // Whether the text of the editor is not what its file had when it was opened or last saved.
    private bool Unsaved => _editing is { } open && (_editor.Text ?? "") != open.Text;

    // A file as the window names it: its path from the first folder it was given, which is the folder of the table.
    private string Named(string path) =>
        Path.GetRelativePath(Path.GetFullPath(_paths[0]), Path.GetFullPath(path)).Replace(Path.DirectorySeparatorChar, '/');

    private string NotSaved() => $"{Named(_editing!.Path)} is not saved. Save it, or discard what you typed.";

    // Why a click writes nothing in a file while the editor has text of that file that is not saved: none when it has not.
    // What is typed is not in the file yet, and a line written under it would stand in the way of saving it.
    private string? Typed(string path) =>
        Unsaved && Rules.Rulebook.SameFile(_editing!.Path, path)
            ? $"{Named(path)} has text in the editor that is not saved. Save it, or discard what you typed."
            : null;

    // The line the cursor of the editor is on, counted from 1 as a mistake counts it. A line ends as Windows, Unix or an old Mac
    // ends it, which YAML reads too, and the two signs of Windows are one end.
    private long Line()
    {
        var before = (_editor.Text ?? "").AsSpan(0, Math.Clamp(_editor.CaretIndex, 0, (_editor.Text ?? "").Length));

        return 1 + before.Count('\n') + before.Count('\r') - before.Count("\r\n");
    }

    // A file the window edits: one in the folder of a table, that is not of its book, and that no link leads to.
    // The book is not the table's to change, and what is written through a link is written where the link leads.
    private bool Editable(string path) =>
        _table is var (table, book) && !Outside(table, path) && Outside(book, path) && !ThroughALink(table, path);

    // The files of the table the editor opens, as the window names them: the rule files of its own, then its characters.
    // ponytail: the folder of its rules is listed at each reading, on the thread of the window. They are the rules of one table.
    private List<string> Files()
    {
        if (_table is not var (table, _))
            return [];

        try
        {
            var own = Path.Combine(table, Rules.Rulebook.RulesOfATable);
            string[] endings = [".yml", ".yaml"];
            var rules = Directory.Exists(own)
                ? Directory.EnumerateFiles(own, "*", SearchOption.AllDirectories)
                    .Where(file => endings.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                    .Order(StringComparer.Ordinal)
                : Enumerable.Empty<string>();

            return [.. rules.Concat(_members.Select(member => Path.GetFullPath(member.File))).Where(Editable).Select(Named).Distinct()];
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    // Says something of the last click on the editor under its buttons, in the colour of a mistake when it is why not, or says it no more.
    private void Say(string says, bool wrong = false)
    {
        _editorSays.Text = says;
        _editorSays.IsVisible = says != "";

        if (wrong)
            _editorSays.Foreground = Wrong;
        else
            _editorSays.ClearValue(TextBlock.ForegroundProperty);

        ShowEdited();
    }

    // The editor as it is now: on show when a file is open or there is something to say, with the name of the file,
    // whether what is typed is saved, the line of the cursor, and the buttons that have something to do.
    private void ShowEdited()
    {
        var file = _editing != null;

        // The room a file has is kept from one file to the next, as the person dragged it.
        if (file != _editor.IsVisible)
        {
            var room = _whole.RowDefinitions[2];

            if (!file)
                _height = room.Height;

            room.Height = file ? _height : GridLength.Auto;
        }

        _drawer.IsVisible = file || _editorSays.IsVisible;
        _over.IsVisible = _editor.IsVisible = file;
        _editorFile.Text = _editing is { } open ? $"{Named(open.Path)}{(Unsaved ? ", not saved" : "")}" : "";
        _editorLine.Text = _editing == null ? "" : $"line {Line()}";
        _save.IsVisible = _discard.IsVisible = _editing != null;
        _save.IsEnabled = _discard.IsEnabled = Unsaved;
        _out.IsVisible = _open != null && _editing != null;

        _listing = true;
        _files.SelectedItem = _editing == null ? null : _files.Items.OfType<string>().FirstOrDefault(file => file == Named(_editing.Path));
        _listing = false;
    }

    // A file as the editor takes it, with its bytes, or why it does not take it.
    private (Edited? File, string? Refused) Taken(string path)
    {
        try
        {
            if (!Editable(path))
                return (null, $"{Named(path)} is not a file of a table that the window writes in.");

            var bytes = File.ReadAllBytes(path);
            var (mark, text) = Letters(bytes);

            return (new(path, bytes, mark, text), null);
        }
        catch (System.Text.DecoderFallbackException)
        {
            return (null, $"{Named(path)} is not written as UTF-8, and a letter of it would be lost. Save the file as UTF-8 to edit it here.");
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return (null, problem.Message);
        }
    }

    // Puts a file in the editor. What was typed in the file before is not this one's to undo, or Ctrl Z would put
    // the text of the other file in this one. The box forgets it on its own only when the text set is another,
    // and two files can say the same: turned off, undo is emptied.
    // A line that is typed ends as the lines of the file do: as Windows, Unix or an old Mac ends them.
    private void Take(Edited taken)
    {
        _editing = taken;
        _editor.IsUndoEnabled = false;
        _editor.Text = taken.Text;
        _editor.IsUndoEnabled = true;
        _editor.NewLine = taken.Text.Contains("\r\n") ? "\r\n" : taken.Text.Contains('\n') || !taken.Text.Contains('\r') ? "\n" : "\r";
        _editor.SelectionStart = _editor.SelectionEnd = _editor.CaretIndex = 0;
    }

    /// <summary>
    /// Opens a file of the table in the editor of the window, with the cursor on a line when one is given.
    /// Only a file in the folder of a table: not one of its book, and not one a link leads to. And only as UTF-8.
    /// A file that is open with text that is not saved stays open: it is saved or discarded first.
    /// </summary>
    internal void Edit(string path, long line = 0)
    {
        path = Path.GetFullPath(path);
        // As for a layer that is given: the link was drawn with the sheet, and the folder can be a table no more.
        _table = Table();

        if (_editing is not { } open || !Rules.Rulebook.SameFile(open.Path, path))
        {
            if (Unsaved)
            {
                Say(NotSaved(), wrong: true);
                return;
            }

            var (taken, refused) = Taken(path);

            if (taken == null)
            {
                Say(refused!, wrong: true);
                return;
            }

            Take(taken);
        }

        Say("");
        _editor.Focus();

        if (line < 1)
            return;

        // The start of the line: after as many ends of line as there are lines before it. A line the file no longer has is its last.
        var text = (_editor.Text ?? "").AsSpan();
        var at = 0;

        for (var before = 1; before < line && text[at..].IndexOfAny('\n', '\r') is >= 0 and var end; before++)
            at += end + (text[(at + end)..].StartsWith("\r\n") ? 2 : 1);

        _editor.SelectionStart = _editor.SelectionEnd = _editor.CaretIndex = at;
        // Once the text is laid out: it was only just put in the box.
        Dispatcher.UIThread.Post(() =>
        {
            if (Line() - 1 is var row && row < _editor.GetLineCount())
                _editor.ScrollToLine((int)row);
        }, DispatcherPriority.Loaded);
    }

    /// <summary>
    /// Writes the text of the editor over the file it was opened from, and reads the files again.
    /// It is one of the four things the window writes, and only in the folder of a table: not in its book, and not through a link.
    /// The text is written as it is typed, mistake or not: it is the person's, and a mistake is said at the top of the window,
    /// as when another editor saves one. The mark of UTF-8 the file starts with stays as it is. The file is held from the reading
    /// to the writing, as a character file is when a layer is given, and one that another program saved since it was opened here
    /// is not written over: what is typed stays in the box.
    /// </summary>
    internal async Task SaveEdit()
    {
        if (_editing is not { } open)
            return;

        // The folder can be a table no more, as for a layer that is given.
        _table = Table();
        var text = _editor.Text ?? "";
        string? refused = null;

        try
        {
            if (!Editable(open.Path))
            {
                refused = $"{Named(open.Path)} is no more a file of a table that the window writes in.";
            }
            else
            {
                byte[]? now = null;

                using (var file = new FileStream(open.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None, bufferSize: 0))
                {
                    var was = new byte[file.Length];
                    file.ReadExactly(was);

                    // ponytail: no button writes over what the other program saved. The text is copied, discarded and pasted.
                    // Add one that does if a table is ever edited from two programs at once.
                    if (!was.AsSpan().SequenceEqual(open.Bytes))
                    {
                        refused = SavedElsewhere(open);
                    }
                    else
                    {
                        now = [.. was[..open.Mark], .. Utf8.GetBytes(text)];
                        Write(file, was, now);
                    }
                }

                // Let go of, the file is read under its name, as after a raise. Where a program can put another file under the name
                // of one that is held, as an editor on Unix that saves by swapping, the text is in the file that was held and not
                // in the one under the name: it is not saved then, and it stays typed, or the next reading would take it away.
                if (now != null)
                {
                    if (File.ReadAllBytes(open.Path).AsSpan().SequenceEqual(now))
                        _editing = open with { Bytes = now, Text = text };
                    else
                        refused = SavedElsewhere(open);
                }
            }
        }
        // Half of a letter that takes two, as a paste can leave: UTF-8 has no bytes for it.
        catch (System.Text.EncoderFallbackException)
        {
            refused = "the text has half a letter in it, which no file can keep. Take it out.";
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            refused = problem.Message;
        }

        Say(refused == null ? "Saved." : $"Nothing is written: {refused}", refused != null);

        await Read();

        // The text is the person's, and it is in the file: what the rules make of it is said where every mistake is.
        // Unless something else was said meanwhile, or a letter typed.
        if (_editorSays.Text != "Saved.")
            return;

        if (_unread)
            Say("Saved. The files do not read as they are: the mistake is at the top of the window.");
        // A mistake of one character is not at the top: the others are read, and it is where the sheet of that one would be.
        else if (_members.FirstOrDefault(member => Rules.Rulebook.SameFile(member.File, open.Path)) is { Mistake: not null } member)
            Say($"Saved. {member.Name} has a mistake: it is where its sheet would be.");
    }

    private string SavedElsewhere(Edited open) =>
        $"{Named(open.Path)} was saved by another program since it was opened here. Discard what you typed to see what it says now.";

    /// <summary>
    /// Lets go of what was typed in the editor, and shows the file as it is saved now.
    /// A file that cannot be read any more is let go of too: the editor is on no file.
    /// </summary>
    internal void DiscardEdit()
    {
        if (_editing is not { } open)
            return;

        var (taken, refused) = Taken(open.Path);

        if (taken != null)
            Take(taken);
        else
            _editing = null;

        Say(refused ?? "", wrong: true);
    }

    /// <summary>Takes the editor off the window. With text that is not saved it stays: the text is saved or discarded first.</summary>
    internal void CloseEdit()
    {
        if (Unsaved)
        {
            Say(NotSaved(), wrong: true);
            return;
        }

        _editing = null;
        Say("");
    }

    // After each reading: the files of the table to edit, as they are now, and the file in the editor, read again.
    // One that another program saved takes the place of the text, as the sheets follow a save. Unless something is typed
    // that is not saved: that stays, it is not written over what was saved, and the editor says so.
    // A file that is gone is let go of, when nothing typed would go with it.
    private void ReadEdited()
    {
        _listing = true;
        _files.ItemsSource = Files();
        _files.IsVisible = _files.ItemCount > 0;
        _listing = false;
        // The file that is open is the one picked in the list, which was just filled again.
        ShowEdited();

        if (_editing is { } open)
        {
            try
            {
                if (File.ReadAllBytes(open.Path).AsSpan().SequenceEqual(open.Bytes))
                    return;

                if (Unsaved)
                {
                    // Said once: when the last click on Save said it, with that nothing is written, that stays.
                    if (!(_editorSays.Text ?? "").Contains(SavedElsewhere(open), StringComparison.Ordinal))
                        Say(SavedElsewhere(open), wrong: true);

                    return;
                }

                // The cursor stays where it was, as far as the text goes.
                var cursor = _editor.CaretIndex;
                DiscardEdit();
                _editor.CaretIndex = Math.Min(cursor, (_editor.Text ?? "").Length);
            }
            catch (Exception problem) when (problem is FileNotFoundException or DirectoryNotFoundException)
            {
                if (Unsaved)
                {
                    Say($"{Named(open.Path)} is gone, and what you typed is not saved. Copy it, then discard it.", wrong: true);
                    return;
                }

                _editing = null;
                Say($"{Named(open.Path)} is gone.");
            }
            // Held by another program for a moment: the next reading has it.
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    // A step, tinted as the rows of the values are when the last save changed it.
    private static SelectableTextBlock Step(string line, string? mark)
    {
        var step = Text(line);
        step.Background = mark == null ? null : Marked;

        return step;
    }

    // What the save did to the step above it.
    private static SelectableTextBlock Under(string mark) =>
        new() { Text = mark, FontFamily = Console, FontSize = 12, Margin = new Thickness(16, 0, 0, 2) };

    // The place of a step, or of a thing of the sheet: a link that opens it when there is an editor to open it in,
    // and text to read or copy when there is none.
    // The rulebook names a file from its folder.
    // The place of what is further in is further in with it: two letters of the console are about 16 wide.
    // Next to the place of what a file of the table writes, a link opens that file in the editor of the window, at the line:
    // the place itself opens the editor of the machine, as the place of a file of the book does.
    private Control Written(AnyRpg.Core.Place at, int depth = 0)
    {
        var margin = new Thickness(16 + 16 * depth, 0, 0, 6);
        // A file of the book of a table is named from the folder of the table, with the way out of it first: an editor is given the file itself.
        var file = Path.GetFullPath(Path.Combine(_paths[0], at.File));
        Control place = _open == null
            ? new SelectableTextBlock { Text = $"{at}", FontFamily = Console, FontSize = 12, Opacity = 0.7, Margin = margin, TextWrapping = TextWrapping.Wrap }
            : Link($"{at}", file, at.Line, margin, said => said.FontSize = 12);

        if (!Editable(file))
            return place;

        var edit = new HyperlinkButton
        {
            Name = "EditHere",
            Content = new TextBlock { Text = "Edit here", FontSize = 12, TextDecorations = TextDecorations.Underline },
            Padding = new Thickness(0),
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
        };
        AutomationProperties.SetName(edit, $"Edit {at} here");
        ToolTip.SetTip(edit, "Open in the editor of the window");
        edit.Click += (_, _) => Edit(file, at.Line);

        // The link first, at the right: the place has the room that is left, and wraps in it when it is long.
        place.Margin = default;
        DockPanel.SetDock(edit, Dock.Right);

        return new DockPanel { Name = "Place", Margin = margin, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Children = { edit, place } };
    }

    // The colour of the text of the window, light or dark as the window is, and still so when the look changes.
    private void AsTheWindow(TextBlock said) => said.Bind(TextBlock.ForegroundProperty, this.GetObservable(ForegroundProperty));

    // A text that opens a file at a line in the editor when it is clicked. There is an editor wherever one is made.
    // It is underlined, and blue as a link is unless its look says otherwise: on the tint of the mistakes blue reads badly,
    // so a mistake keeps the colour it has as text.
    private HyperlinkButton Link(string text, string file, long line, Thickness margin, Action<TextBlock> look)
    {
        var said = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, TextDecorations = TextDecorations.Underline };
        look(said);

        var link = new HyperlinkButton { Content = said, FontFamily = Console, Padding = new Thickness(0), Margin = margin };
        AutomationProperties.SetName(link, text);
        ToolTip.SetTip(link, "Open in the editor");
        var failed = false;

        link.Click += (_, _) =>
        {
            try
            {
                _open!(Path.GetFullPath(file), line);
            }
            // An editor that does not start is said under what was clicked, once.
            catch (Exception fault)
            {
                if (!failed && link.Parent is Panel around)
                    around.Children.Insert(around.Children.IndexOf(link) + 1, Text($"The editor did not start. {fault.Message}", Wrong));

                failed = true;
            }
        };

        return link;
    }

    // Picks a value by its name, whatever the find box hides.
    private void Pick(string value)
    {
        _value = value;

        if (string.IsNullOrEmpty(_find.Text))
            ShowValues();
        else
            _find.Text = "";

        if (_values.SelectedItem is { } row)
            _values.ScrollIntoView(row);
    }

    // Watches the rulebook folder and each character file or folder, so a save shows without a click.
    // Called again before each reading: a folder made after the window opened is watched as a folder from then on,
    // and so is the book of a table, from when its file names it.
    private void Follow()
    {
        var unfollowed = new List<string>();
        // The book of a table is followed when it is outside the folder the window was given, as the file of the table names it,
        // a rulebook or not: a book that is made later, or that cannot be read for now, is read when it can be.
        var table = Table();
        _table = table;
        var followed = _paths.Concat(table is var (given, book) && Outside(given, book) ? [book] : Array.Empty<string>()).ToList();

        // A book the table names no more is let go.
        foreach (var gone in _watchers.Keys.Except(followed).ToList())
        {
            _watchers[gone].Dispose();
            _watchers.Remove(gone);
        }

        foreach (var path in followed)
        {
            var whole = Directory.Exists(path);
            if (_watchers.TryGetValue(path, out var was) && was.IncludeSubdirectories == whole)
                continue;

            was?.Dispose();
            _watchers.Remove(path);
            FileSystemWatcher? watcher = null;

            try
            {
                // A file is watched through its folder: an editor often saves by writing a new file over the old one.
                // So is a path with nothing at it, until a file or a folder is made there.
                var place = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
                var folder = whole ? place : Path.GetDirectoryName(place);
                if (!Directory.Exists(folder))
                    continue;

                watcher = whole
                    ? new FileSystemWatcher(folder) { IncludeSubdirectories = true }
                    : new FileSystemWatcher(folder, Path.GetFileName(place));

                watcher.Changed += (_, _) => Saved();
                watcher.Created += (_, _) => Saved();
                watcher.Deleted += (_, _) => Saved();
                watcher.Renamed += (_, _) => Saved();
                // So many files changed at once that the watcher lost count, as when git changes branch: all is read again.
                watcher.Error += (_, _) => Saved();
                watcher.EnableRaisingEvents = true;
                _watchers[path] = watcher;
            }
            // A system can refuse one more folder to watch. The window opens all the same, and says what it does not follow.
            catch (Exception problem) when (problem is IOException or ArgumentException or UnauthorizedAccessException)
            {
                watcher?.Dispose();
                unfollowed.Add($"Changes to '{path}' are not followed: {problem.Message}");
            }
        }

        _unfollowed = unfollowed;
    }

    // The folder the window was given, when it is the folder of a table, and the book its file names.
    // None for a table whose file has a mistake. The file is in the folder given, so mending it is seen.
    // ponytail: the file of the table is read here once more, on the thread of the window. It is one line.
    private (string Folder, string Book)? Table()
    {
        try
        {
            if (_paths.Length == 0)
                return null;

            var given = Path.GetFullPath(_paths[0]);

            return Rules.Rulebook.BookOf(given) is { } book ? (given, book) : null;
        }
        catch (Exception problem) when (problem is Core.MistakeException or IOException or ArgumentException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // UTF-8 that refuses what is not: a letter of another encoding is not read as a sign for no letter.
    private static readonly System.Text.UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    // The text of a file from its bytes, and how many of them are the mark of UTF-8 a file can start with, which is no letter.
    // All after the mark is UTF-8, or it is no text for the window to write: so with a file in UTF-16.
    private static (int Mark, string Text) Letters(byte[] file)
    {
        var mark = file.AsSpan().StartsWith(System.Text.Encoding.UTF8.Preamble) ? System.Text.Encoding.UTF8.Preamble.Length : 0;

        return (mark, Utf8.GetString(file, mark, file.Length - mark));
    }

    /// <summary>
    /// Writes a text over the one a file has, in place: the file keeps who may read it, and every name the system has for it.
    /// A write that fails, as on a disk that is full, leaves the text it had. That text takes no more room than the file has,
    /// so it is put back, and the failure is thrown on.
    /// ponytail: a power cut in the middle of the write can leave part of each text. To rule that out, write the new text
    /// next to the file and swap the two. The swap cannot be made of a file that is held, so it gives up holding it.
    /// </summary>
    internal static void Write(Stream file, byte[] was, byte[] now)
    {
        try
        {
            file.Position = 0;
            file.Write(now);
            file.SetLength(now.Length);
            file.Flush();
        }
        catch (IOException)
        {
            file.Position = 0;
            file.Write(was);
            file.SetLength(was.Length);
            file.Flush();
            throw;
        }
    }

    // A link under the folder of a table can lead out of it, and what is written through it is written there.
    // So a file that is a link, or that is in a folder that is one, is not the table's to write. One that cannot be asked is taken for one.
    private static bool ThroughALink(string table, string file)
    {
        try
        {
            for (var place = Path.GetFullPath(file); place.Length > table.Length; place = Path.GetDirectoryName(place)!)
            {
                if ((Directory.Exists(place) ? (FileSystemInfo)new DirectoryInfo(place) : new FileInfo(place)).LinkTarget != null)
                    return true;
            }

            return false;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static bool Outside(string folder, string path) =>
        Path.GetRelativePath(folder, Path.GetFullPath(path)) is var from
        && (Path.IsPathRooted(from) || from.Split(Path.DirectorySeparatorChar)[0] == "..");

    // Called from a thread of the watcher: the pause is counted on the thread of the window.
    private void Saved() => Dispatcher.UIThread.Post(async () =>
    {
        var save = ++_saves;
        await Task.Delay(Pause);

        if (save == _saves)
            await Read();
    });

    private static void Place(Grid grid, int column, Control control)
    {
        Grid.SetColumn(control, column);
        grid.Children.Add(control);
    }

    private static void Below(Grid grid, int row, Control control)
    {
        Grid.SetRow(control, row);
        grid.Children.Add(control);
    }

    // The rows of a list, closer together than the look of the system puts them.
    private static Style Rows(Thickness padding) => new(row => row.OfType<ListBoxItem>())
    {
        Setters = { new Setter(PaddingProperty, padding), new Setter(MinHeightProperty, 0.0) },
    };

    private static TextBlock Heading(string title) =>
        new() { Text = title, FontWeight = FontWeight.SemiBold, Opacity = 0.7, Margin = new Thickness(0, 16, 0, 6) };

    // Text of the console: lined up, and it can be selected and copied.
    private static SelectableTextBlock Text(string text, IBrush? colour = null)
    {
        var block = new SelectableTextBlock { Text = text, FontFamily = Console, TextWrapping = TextWrapping.Wrap };
        if (colour != null)
            block.Foreground = colour;

        return block;
    }

    /// <summary>
    /// A thing tried on the sheet picked: a layer of the rulebook, by its name, or an option of a choice still to make,
    /// by its name and by the choice it is of. Kept by name, as the value picked is: the files are read again, and it is tried again.
    /// </summary>
    private record Tried(string Name, (string Source, string Choice, int Copy)? Of = null);

    // A raise in the making under a step of the book: the character and the value it is asked on, the layer of the step
    // and where the step is written.
    // With them, the number typed and the layer of the table picked to bring it, what the first click worked out, which is said
    // under the step until a file or what it was worked out from changes, and what the last click wrote, or why it wrote nothing.
    private sealed record Raising(string File, string Value, string Source, AnyRpg.Core.Place At)
    {
        public string To { get; set; } = "";
        public string? By { get; init; }
        public string? Would { get; set; }
        public IReadOnlyList<(string Says, string File, long Line)> Said { get; set; } = [];
    }

    // What a raise is asked on: the character, the value, the step of the book and its line, the number,
    // the layer of the table that brings, and the folders of the table and of its book.
    private sealed record Asking(
        Member Member, string Value, AnyRpg.Core.Step Step, Rules.FormulaRule Line, double To, AnyRpg.Core.Layer By, string Table, string Book);

    // What a raise would write: the layer, the file of its own with its text and the line of its number, and the file of the layer
    // that brings it, with the mark it starts with, its text with one more name and the line of that name.
    // And the rules the table would have with the two.
    private sealed record Raised(
        string Name, string File, string Path, string Text, long Line, string ByPath, int Mark, string ByText, long ByLine, Rules.Rulebook With);

    // A file in the editor of the window: its path, and what it had when it was opened or last saved from here.
    // Its bytes, to tell a save by another program, how many of them are the mark of UTF-8 a file can start with, and its text.
    private sealed record Edited(string Path, byte[] Bytes, int Mark, string Text);

    /// <summary>A row the box of Ctrl K found: what kind of thing it is, its name, and what picking the row does.</summary>
    private record Hit(string Kind, string Name, Action Go)
    {
        // The kinds are lined up as the console lines up a column: the longest is "character".
        public override string ToString() => $"{Kind,-9}  {Name}";
    }

    /// <summary>A line of the values, the value it is of, and whether the last save changed it.</summary>
    private record Row(string Value, string Line, bool Changed = false)
    {
        public override string ToString() => Line;
    }
}
