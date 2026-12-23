using AnyRpg.Studio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace AnyRpg.Tests;

/// <summary>
/// The studio: what it reads of a rulebook and its characters, and what its window shows of them.
/// The window is opened with no screen, and picked through as a person would pick through it.
/// </summary>
public class StudioTests
{
    private static HeadlessUnitTestSession _screen = null!;
    private DirectoryInfo _folder = null!;

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    [OneTimeSetUp]
    public void OpenScreen() => _screen = HeadlessUnitTestSession.StartNew(typeof(StudioTests));

    [OneTimeTearDown]
    public void CloseScreen() => _screen.Dispose();

    [SetUp]
    public void MakeFolder()
    {
        _folder = Directory.CreateTempSubdirectory("anyrpg-tests");

        Write("rules/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3");
        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 1 }\nfeatures:\n  Hard Head: Keeps the rain off.");
        Write("party/ada.yml", "base: Base\nabout:\n  Name: Ada\nvalues:\n  Grit: 2\nlayers: [Helmet]");
        Write("party/bo.yml", "base: Base\nabout:\n  Name: Bo\nvalues:\n  Grit: 1");
    }

    [TearDown]
    public void RemoveFolder() => _folder.Delete(recursive: true);

    [Test]
    public void PartyHasTheSheetOfEachCharacterAsTheConsolePrintsIt()
    {
        var party = Party.Load(In("rules"), [In("party")]);

        party.Mistakes.Should().BeEmpty();
        party.Members.Select(member => member.Name).Should().Equal("ada.yml", "bo.yml");
        party.Members[0].Sheet.Should().BeEquivalentTo(new (string, string[])[]
        {
            ("About", ["Name  Ada"]),
            ("Values", ["Grit   2", "Armor  13", "Pace   3"]),
            ("Features", ["Hard Head (Helmet)", "  Keeps the rain off."]),
            ("Still to choose", []),
            ("Checks that fail", []),
        });
        party.Members[0].Steps("Armor").Should().BeEquivalentTo(("Armor 13", new[] { "Base    add 12  reads Grit", "Helmet  add 1" }));
    }

    [Test]
    public void PartyOfTheRepositoryHasNoMistake()
    {
        var folder = TestContext.CurrentContext.TestDirectory;
        var party = Party.Load(Path.Combine(folder, "rules", "dnd5e"), [Path.Combine(folder, "characters", "dnd5e")]);

        party.Mistakes.Should().BeEmpty();
        party.Members.Select(member => member.Name).Should().StartWith(["cleric.yml", "fighter.yml"]);
        party.Members.Should().OnlyContain(member => member.Mistake == null);
    }

    // As the check of the console: the first mistake of each rule file, and no character.
    [Test]
    public void MistakeOfTheRulesLeavesNoCharacter()
    {
        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { ad: 1 }");
        Write("rules/visor.yml", "name: Visor\ncounts: Level");

        var party = Party.Load(In("rules"), [In("party")]);

        party.Members.Should().BeEmpty();
        party.Mistakes.Should().Equal(
            "helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.",
            "visor.yml, line 2: 'counts' goes only next to 'levels'.");
    }

    [Test]
    public void CharacterFileWithAMistakeSaysItAndTheOthersAreRead()
    {
        Write("party/bo.yml", "base: Base\nlayers: [Helmt]");

        var party = Party.Load(In("rules"), [In("party")]);

        party.Mistakes.Should().BeEmpty();
        party.Members.Select(member => member.Mistake).Should().Equal(null, "bo.yml, line 2: 'Helmt' is no layer.");
        party.Members[1].Character.Should().BeNull();
    }

    [Test]
    public void PathThatIsNotThereSaysSo()
    {
        Party.Load(In("rules"), [In("nobody")]).Mistakes.Should().Equal($"There is no file or folder '{In("nobody")}'.");
        Party.Load(In("no-rules"), [In("party")]).Mistakes.Should().ContainSingle().Which.Should().Contain(In("no-rules"));
    }

    [Test]
    public void WindowShowsThePartyTheSheetOfTheOnePickedAndTheStepsOfAValue() => OnScreen(async window =>
    {
        await window.Read();

        var party = Get<ListBox>(window, "Party");
        party.Items.Cast<Member>().Select(member => member.Name).Should().Equal("ada.yml", "bo.yml");
        // The first character is picked when the window opens.
        party.SelectedIndex.Should().Be(0);
        Lines(window, "Sheet").Should().Equal("About", "Name  Ada", "Values", "Features", "Hard Head (Helmet)\n  Keeps the rain off.");
        Rows(window).Should().Equal("Grit   2", "Armor  13", "Pace   3");
        Lines(window, "Why").Should().Equal("Pick a value of the sheet to see its steps.");

        Get<ListBox>(window, "Values").SelectedIndex = 1;

        // Under each step, the file and the line it is written at.
        Lines(window, "Why").Should().Equal(
            "Armor 13", "Base    add 12  reads Grit", "base.yml, line 4", "Helmet  add 1", "helmet.yml, line 3", "Reads");
        Reads(window).Select(read => read.Content).Should().Equal("Grit");

        // The value a step read leads to its own steps.
        Reads(window).Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Get<ListBox>(window, "Values").SelectedIndex.Should().Be(0);
        // What the player enters is written in no rule file.
        Lines(window, "Why").Should().Equal("Grit 2", "Base    add 0", "base.yml, line 3", "Player  add 2");

        // The value stays picked from one character to the next.
        party.SelectedIndex = 1;

        Rows(window).Should().Equal("Grit   1", "Armor  11", "Pace   3");
        Lines(window, "Why").Should().Equal("Grit 1", "Base    add 0", "base.yml, line 3", "Player  add 1");
    });

    [Test]
    public void FindBoxLeavesOutTheValuesItDoesNotName() => OnScreen(async window =>
    {
        await window.Read();
        Get<ListBox>(window, "Values").SelectedIndex = 1;

        Get<TextBox>(window, "Find").Text = "p";

        Rows(window).Should().Equal("Pace   3");
        // The steps of the value picked stay, and a value a step read is picked whatever the box hides.
        Lines(window, "Why")[0].Should().Be("Armor 13");

        Reads(window).Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Get<TextBox>(window, "Find").Text.Should().BeEmpty();
        Rows(window).Should().Equal("Grit   2", "Armor  13", "Pace   3");
        Get<ListBox>(window, "Values").SelectedIndex.Should().Be(0);
    });

    // A line that moves in its file changes no number, and the place under its step still follows it.
    [Test]
    public void PlaceOfAStepFollowsALineThatMovesInItsFile() => OnScreen(async window =>
    {
        await window.Read();
        Get<ListBox>(window, "Values").SelectedIndex = 1;

        Write("rules/helmet.yml", "# A helmet.\nname: Helmet\nsheet:\n  Armor: { add: 1 }\nfeatures:\n  Hard Head: Keeps the rain off.");

        await Until(() => Lines(window, "Why").Contains("helmet.yml, line 4"));
        Changed(window).Should().BeNull("no sheet says anything else");
    });

    [Test]
    public void WindowFollowsAFileThatIsSaved() => OnScreen(async window =>
    {
        await window.Read();
        Get<ListBox>(window, "Values").SelectedIndex = 1;

        // Nothing is clicked: the window is told by the folder.
        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 4 }");

        await Until(() => Rows(window).Contains("Armor  16, was 13"));
        // What was picked stays picked.
        Lines(window, "Why").Should().Equal(
            "Armor 16", "Base    add 12  reads Grit", "base.yml, line 4", "Helmet  add 4", "helmet.yml, line 3", "Reads");

        Write("party/cy.yml", "base: Base\nabout:\n  Name: Cy");

        await Until(() => Get<ListBox>(window, "Party").ItemCount == 3);
        Get<ListBox>(window, "Party").SelectedIndex.Should().Be(0);
    });

    [Test]
    public void WindowKeepsTheSheetsWhileTheRulesHaveAMistake() => OnScreen(async window =>
    {
        await window.Read();
        Get<SelectableTextBlock>(window, "Mistakes").IsEffectivelyVisible.Should().BeFalse();

        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { ad: 4 }");
        await window.Read();

        Get<SelectableTextBlock>(window, "Mistakes").IsEffectivelyVisible.Should().BeTrue();
        Get<SelectableTextBlock>(window, "Mistakes").Text.Should().Be(
            "helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.\n\n" +
            "The sheets are as they were before.");
        Rows(window).Should().Equal("Grit   2", "Armor  13", "Pace   3");

        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 4 }");
        await window.Read();

        Get<SelectableTextBlock>(window, "Mistakes").IsEffectivelyVisible.Should().BeFalse();
        Rows(window).Should().Equal("Grit   2", "Armor  16, was 13", "Pace   3");
    });

    [Test]
    public void CharacterWithAMistakeShowsItWhereItsSheetWouldBe() => OnScreen(async window =>
    {
        Write("party/ada.yml", "base: Base\nlayers: [Helmt]");
        await window.Read();

        Lines(window, "Sheet").Should().Equal("ada.yml, line 2: 'Helmt' is no layer.");
        Lines(window, "Why").Should().BeEmpty();

        Get<ListBox>(window, "Party").SelectedIndex = 1;

        Rows(window).Should().Equal("Grit   1", "Armor  11", "Pace   3");
    });

    // The helmet of the test, as a save leaves it: with what it adds to the armor, and what its feature says.
    private void SaveHelmet(string armor, string keepsOff = "rain") =>
        Write("rules/helmet.yml", $"name: Helmet\nsheet:\n  Armor: {{ {armor} }}\nfeatures:\n  Hard Head: Keeps the {keepsOff} off.");

    // What `anyrpg diff` prints of a character, between the files before a save and after it.
    [Test]
    public void PartyAfterASaveSaysWhatChangedOnEachSheetAsTheDiffOfTheConsoleDoes()
    {
        var before = Party.Load(In("rules"), [In("party")]);
        SaveHelmet("add: 4", keepsOff: "hail");

        var after = Party.Load(In("rules"), [In("party")]).After(before.Members);

        // Bo wears no helmet.
        after.Members.Select(member => member.ToString()).Should().Equal("ada.yml, changed", "bo.yml");
        after.Members[0].Changed!.Lines.Should().Equal("Values", "  Armor  16, was 13", "Features", "  Hard Head (Helmet)  changed");
        after.Members[0].Changed!.Was.Should().Equal(new Dictionary<string, string?> { ["Armor"] = "13" });
        after.Members[1].Changed.Should().BeNull();
    }

    [Test]
    public void SaveThatChangesNoSheetLeavesTheMarksAndTheNextThatDoesTakesTheirPlace()
    {
        Party Saved(Party before) => Party.Load(In("rules"), [In("party")]).After(before.Members);

        var opened = Party.Load(In("rules"), [In("party")]);
        SaveHelmet("add: 4");
        var first = Saved(opened);

        Write("rules/base.yml", "# A note.\nname: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3");
        var second = Saved(first);

        second.Members.Select(member => member.ToString()).Should().Equal("ada.yml, changed", "bo.yml");
        second.Members[0].Changed!.Lines.Should().Equal("Values", "  Armor  16, was 13");

        // Bo is saved: the mark of Ada goes, though her sheet is as the save of the helmet left it.
        Write("party/bo.yml", "base: Base\nabout:\n  Name: Bo the Bold\nvalues:\n  Grit: 3");
        var third = Saved(second);

        third.Members.Select(member => member.ToString()).Should().Equal("ada.yml", "bo.yml, changed");
        third.Members[1].Changed!.Lines.Should().Equal("About", "  Name  Bo the Bold, was Bo", "Values", "  Grit   3, was 1", "  Armor  13, was 11");
    }

    // A file with a mistake says its mistake and has no mark. The save that mends it is compared with its last sheet:
    // a file is often read half written, and that must not lose what the save changed.
    [Test]
    public void CharacterThatHadAMistakeIsComparedWithItsSheetBeforeTheMistake()
    {
        var opened = Party.Load(In("rules"), [In("party")]);
        Write("party/bo.yml", "base: Base\nlayers: [Helmt]");
        var broken = Party.Load(In("rules"), [In("party")]).After(opened.Members);
        Write("party/bo.yml", "base: Base\nabout:\n  Name: Bo\nvalues:\n  Grit: 3");
        var mended = Party.Load(In("rules"), [In("party")]).After(broken.Members);

        broken.Members[1].Should().Match<Member>(bo => bo.Mistake != null && bo.Changed == null);
        mended.Members[1].Changed!.Lines.Should().Equal("Values", "  Grit   3, was 1", "  Armor  13, was 11");
    }

    // A file read half written has a mistake for a moment. The mark it had is not on show meanwhile, and is not lost.
    [Test]
    public void MarkOfACharacterComesBackWhenItsFileIsMendedAsItWas()
    {
        Party Saved(Party before) => Party.Load(In("rules"), [In("party")]).After(before.Members);
        const string ada = "base: Base\nabout:\n  Name: Ada\nvalues:\n  Grit: 2\nlayers: [Helmet]";

        var opened = Party.Load(In("rules"), [In("party")]);
        SaveHelmet("add: 4");
        var marked = Saved(opened);

        Write("party/ada.yml", "base: Base\nlayers: [Helmt]");
        var broken = Saved(marked);
        Write("party/ada.yml", ada);
        var mended = Saved(broken);

        broken.Members[0].Should().Match<Member>(member => member.Mistake != null && member.Changed == null);
        mended.Members[0].Changed!.Lines.Should().Equal("Values", "  Armor  16, was 13");

        // A save that changes a sheet while the file is broken takes the place of every mark, the hidden one too.
        Write("party/ada.yml", "base: Base\nlayers: [Helmt]");
        broken = Saved(mended);
        Write("party/bo.yml", "base: Base\nabout:\n  Name: Bo\nvalues:\n  Grit: 3");
        var other = Saved(broken);
        Write("party/ada.yml", ada);
        mended = Saved(other);

        mended.Members.Select(member => member.ToString()).Should().Equal("ada.yml", "bo.yml, changed");
    }

    // The sheet prints no space at the end of a text, so a save that only adds one changes no sheet.
    [Test]
    public void SaveThatChangesNothingTheSheetPrintsLeavesTheMarks()
    {
        var opened = Party.Load(In("rules"), [In("party")]);
        SaveHelmet("add: 4");
        var marked = Party.Load(In("rules"), [In("party")]).After(opened.Members);

        Write("party/bo.yml", "base: Base\nabout:\n  Name: \"Bo \"\nvalues:\n  Grit: 1");
        var after = Party.Load(In("rules"), [In("party")]).After(marked.Members);

        after.Members.Select(member => member.ToString()).Should().Equal("ada.yml, changed", "bo.yml");
    }

    // An answer that does not fit is on the sheet with its picks, and a save of the character file can change them alone.
    [Test]
    public void PicksOfAnAnswerThatDoesNotFitAreComparedToo()
    {
        Write("rules/guide.yml", "name: Guide\nchoose:\n  Role:\n    pick: 2\n    from: Role\n---\nname: Scout\ngroups: Role\n---\nname: Envoy\ngroups: Role");
        Write("guides/cy.yml", "base: Base\nlayers: [Guide]\npicks:\n  Guide:\n    Role: [Scout]");
        var before = Party.Load(In("rules"), [In("guides")]);
        before.Members[0].Sheet.Single(part => part.Title == "Still to choose").Lines[0].Should().Be("Role, for Guide (now: Scout): pick 2 of");

        Write("guides/cy.yml", "base: Base\nlayers: [Guide]\npicks:\n  Guide:\n    Role: [Envoy]");
        var after = Party.Load(In("rules"), [In("guides")]).After(before.Members);

        after.Members[0].Sheet.Single(part => part.Title == "Still to choose").Lines[0].Should().Be("Role, for Guide (now: Envoy): pick 2 of");
        after.Members[0].Changed!.Lines.Should().Equal("Still to choose", "  Role, for Guide  changed");
    }

    // A fact about a character can run for lines: such a change says that it changed, and not the two texts.
    [Test]
    public void FactOfSeveralLinesSaysOnlyThatItChanged()
    {
        var before = Party.Load(In("rules"), [In("party")]);
        Write("party/bo.yml", "base: Base\nabout:\n  Name: Bo\n  Past: |\n    A smith.\n    Then a guard.\nvalues:\n  Grit: 1");

        var after = Party.Load(In("rules"), [In("party")]).After(before.Members);
        Write("party/bo.yml", "base: Base\nabout:\n  Name: Bo\n  Past: |\n    A smith.\n    Then a thief.\nvalues:\n  Grit: 1");
        var again = Party.Load(In("rules"), [In("party")]).After(after.Members);

        after.Members[1].Changed!.Lines.Should().Equal("About", "  Past  new");
        again.Members[1].Changed!.Lines.Should().Equal("About", "  Past  changed");
    }

    [Test]
    public void ValueThatIsNewSaysSoOnItsRowAndOneThatIsGoneIsNamedAtTheTop() => OnScreen(async window =>
    {
        await window.Read();

        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 1 }\n  Shine: 5");
        await window.Read();

        Changed(window).Should().Be("Values\n  Shine  new, 5\nFeatures\n  Hard Head (Helmet)  gone");
        Rows(window).Should().Equal("Grit   2", "Armor  13", "Pace   3", "Shine  5, new");

        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 1 }");
        await window.Read();

        Changed(window).Should().Be("Values\n  Shine  gone, was 5");
        Rows(window).Should().Equal("Grit   2", "Armor  13", "Pace   3");
    });

    [Test]
    public void WindowMarksTheCharactersAndTheValuesASaveChanged() => OnScreen(async window =>
    {
        await window.Read();

        var party = Get<ListBox>(window, "Party");
        Changed(window).Should().BeNull("nothing is marked when the window opens");
        Get<ListBox>(window, "Values").SelectedIndex = 1;

        SaveHelmet("add: 4");
        await window.Read();

        party.Items.Select(member => member!.ToString()).Should().Equal("ada.yml, changed", "bo.yml");
        Changed(window).Should().Be("Values\n  Armor  16, was 13");
        Rows(window).Should().Equal("Grit   2", "Armor  16, was 13", "Pace   3");
        Lines(window, "Why")[0].Should().Be("Armor 16", "the value picked stays picked, though its row says more than before");

        // Bo, whom the save did not touch.
        party.SelectedIndex = 1;
        Changed(window).Should().BeNull();
        Rows(window).Should().Equal("Grit   1", "Armor  11", "Pace   3");
    });

    // While the rules have a mistake the sheets stay as they were, so they are what the next sheets are compared with.
    [Test]
    public void SaveThatMendsAMistakeIsComparedWithTheSheetsBeforeTheMistake() => OnScreen(async window =>
    {
        await window.Read();

        SaveHelmet("ad: 4");
        await window.Read();
        Changed(window).Should().BeNull();

        SaveHelmet("add: 4");
        await window.Read();

        Get<SelectableTextBlock>(window, "Mistakes").IsEffectivelyVisible.Should().BeFalse();
        Rows(window).Should().Equal("Grit   2", "Armor  16, was 13", "Pace   3");
    });

    // Two files can have one name: a file named alone goes by its name without its folder, and so does one of another folder.
    [Test]
    public void CharacterPickedStaysPickedNextToAnotherOfItsName() => OnScreen(async window =>
    {
        await window.Read();

        var party = Get<ListBox>(window, "Party");
        party.Items.Cast<Member>().Select(member => member.Name).Should().Equal("ada.yml", "bo.yml", "ada.yml");
        party.SelectedIndex = 2;
        Rows(window).Should().Equal("Grit   5", "Armor  15", "Pace   3");

        await window.Read();

        party.SelectedIndex.Should().Be(2);
        Rows(window).Should().Equal("Grit   5", "Armor  15", "Pace   3");
    }, "party", Written("other/ada.yml", "base: Base\nvalues:\n  Grit: 5"));

    [Test]
    public void FolderMadeAfterTheWindowOpenedIsFollowed() => OnScreen(async window =>
    {
        await window.Read();
        Get<SelectableTextBlock>(window, "Mistakes").Text.Should().Be($"There is no file or folder '{In("later")}'.");

        Write("later/cy.yml", "base: Base\nvalues:\n  Grit: 3");

        await Until(() => Get<ListBox>(window, "Party").ItemCount == 1);
        Rows(window).Should().Equal("Grit   3", "Armor  13", "Pace   3");

        // The folder is there now, so a save deep in it is followed, as in a folder the window was started with.
        Write("later/deep/dy.yml", "base: Base\nvalues:\n  Grit: 1");

        var party = Get<ListBox>(window, "Party");
        await Until(() => party.ItemCount == 2);
        party.SelectedItem = party.Items.Cast<Member>().Single(member => member.Name.EndsWith("dy.yml"));
        Rows(window).Should().Equal("Grit   1", "Armor  11", "Pace   3");

        Write("later/deep/dy.yml", "base: Base\nvalues:\n  Grit: 4");

        await Until(() => Rows(window).Contains("Grit   4, was 1"));
    }, "later");

    // No path of a person has a null character in it. It stands here for what a system can refuse:
    // one more folder to watch, or a read that fails in a way no mistake of a file does.
    [Test]
    public void WindowOpensAndSaysSoWhenAPathCannotBeWatchedOrRead() => _screen.Dispatch(async () =>
    {
        var window = new StudioWindow([In("rules\0"), In("party")]);
        window.Show();
        await window.Read();

        var said = Get<SelectableTextBlock>(window, "Mistakes").Text;
        said.Should().Contain("System.ArgumentException", "a fault of the reading is said, with what it is");
        said.Should().Contain("are not followed: ", "a path that cannot be watched is said");
        Get<SelectableTextBlock>(window, "Mistakes").IsEffectivelyVisible.Should().BeTrue();

        window.Close();
        return true;
    }, CancellationToken.None).GetAwaiter().GetResult();

    [Test]
    public void WindowStartedWithoutItsPathsSaysHowToStartIt() => _screen.Dispatch(() =>
    {
        var window = new StudioWindow([In("rules")]);
        window.Show();

        Get<SelectableTextBlock>(window, "Mistakes").Text.Should().Be(
            "Start the studio with a rulebook folder and the characters to show:\n" +
            "  anyrpg-studio <rulebook folder> <character file or folder ...>");
        Get<ListBox>(window, "Party").ItemCount.Should().Be(0);

        window.Close();
    }, CancellationToken.None).GetAwaiter().GetResult();

    // Opens the window on the rules of the test and on its party, or on the characters named,
    // on the thread of the screen, and closes it after.
    private void OnScreen(Func<StudioWindow, Task> look, params string[] characters) => _screen.Dispatch(async () =>
    {
        var window = new StudioWindow([In("rules"), .. characters.DefaultIfEmpty("party").Select(In)]);
        window.Show();

        try
        {
            await look(window);
        }
        finally
        {
            window.Close();
        }

        return true;
    }, CancellationToken.None).GetAwaiter().GetResult();

    // A save reaches the window by itself, a moment later: a machine that is busy gets ten seconds.
    private static async Task Until(Func<bool> shown)
    {
        for (var waited = 0; !shown() && waited < 200; waited++)
            await Task.Delay(50);

        shown().Should().BeTrue("the window follows a save");
    }

    private static T Get<T>(StudioWindow window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().First(control => control.Name == name);

    // The texts of a pane, from the top. The rows of the values are a list of their own: see Rows.
    private static List<string?> Lines(StudioWindow window, string pane) =>
        Get<StackPanel>(window, pane).Children.OfType<TextBlock>().Select(text => text.Text).ToList();

    private static List<string> Rows(StudioWindow window) =>
        Get<ListBox>(window, "Values").Items.Select(row => row!.ToString()!).ToList();

    // What the top of the sheet says the last save changed, or nothing when it says nothing.
    private static string? Changed(StudioWindow window) =>
        window.GetLogicalDescendants().OfType<SelectableTextBlock>().FirstOrDefault(text => text.Name == "Changed")?.Text;

    private static List<Button> Reads(StudioWindow window) =>
        Get<StackPanel>(window, "Why").Children.OfType<WrapPanel>().SelectMany(links => links.Children.OfType<Button>()).ToList();

    private string In(string path) => Path.Combine(_folder.FullName, path);

    private void Write(string file, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(In(file))!);
        File.WriteAllText(In(file), text);
    }

    // Writes a file before the window opens, and gives its name back as a path to open the window on.
    private string Written(string file, string text)
    {
        Write(file, text);
        return file;
    }
}
