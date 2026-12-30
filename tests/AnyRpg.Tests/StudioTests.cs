using AnyRpg.Studio;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Place = AnyRpg.Core.Place;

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

    // The layers of a character, in the order its sheet is worked out from. What the player enters is written in no rule file.
    [Test]
    public void PartyHasTheLayersOfEachCharacterWithWhereEachIsWritten()
    {
        var party = Party.Load(In("rules"), [In("party")]);

        party.Members[0].Layers.Should().Equal(
            new Laid(0, "Base", "Base", new("base.yml", 1), 0),
            new Laid(0, "Player", "Player", null, 0),
            new Laid(0, "Helmet", "Helmet", new("helmet.yml", 1), 0));
        party.Members[1].Layers.Select(layer => layer.Name).Should().Equal("Base", "Player");
    }

    // A layer that came with another is one step further in than that one, however it came: brought, or picked for a choice.
    // A layer says how many came with it, and those that came with them count too.
    [Test]
    public void LayerThatCameWithAnotherIsFurtherInThanThatOne()
    {
        Write("rules/guide.yml", "name: Guide\nbrings: [Map]\nchoose:\n  Role:\n    pick: 1\n    from: [Scout]\n---\nname: Scout\nbrings: [Map, Spyglass]\n---\nname: Map\n---\nname: Spyglass");
        Write("party/ada.yml", "base: Base\nlayers: [Guide, Helmet]\npicks:\n  Guide:\n    Role: Scout");

        Party.Load(In("rules"), [In("party")]).Members[0].Layers.Should().Equal(
            new Laid(0, "Base", "Base", new("base.yml", 1), 0),
            new Laid(0, "Player", "Player", null, 0),
            new Laid(0, "Guide", "Guide", new("guide.yml", 1), 3),
            new Laid(1, "Map", "Guide: Map", new("guide.yml", 11), 0),
            new Laid(1, "Scout", "Guide: Scout", new("guide.yml", 8), 1),
            new Laid(2, "Spyglass", "Guide: Scout: Spyglass", new("guide.yml", 13), 0),
            new Laid(0, "Helmet", "Helmet", new("helmet.yml", 1), 0));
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
    // Each has the file and the line to go to.
    [Test]
    public void MistakeOfTheRulesLeavesNoCharacter()
    {
        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { ad: 1 }");
        Write("rules/visor.yml", "name: Visor\ncounts: Level");

        var party = Party.Load(In("rules"), [In("party")]);

        party.Members.Should().BeEmpty();
        party.Mistakes.Should().Equal(
            new Mistake("helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.", Path.Combine(In("rules"), "helmet.yml"), 3),
            new Mistake("visor.yml, line 2: 'counts' goes only next to 'levels'.", Path.Combine(In("rules"), "visor.yml"), 2));
    }

    [Test]
    public void CharacterFileWithAMistakeSaysItAndTheOthersAreRead()
    {
        Write("party/bo.yml", "base: Base\nlayers: [Helmt]");

        var party = Party.Load(In("rules"), [In("party")]);

        party.Mistakes.Should().BeEmpty();
        party.Members.Select(member => member.Mistake).Should().Equal(
            null, new Mistake("bo.yml, line 2: 'Helmt' is no layer.", Path.Combine(In("party"), "bo.yml"), 2));
        party.Members[1].Character.Should().BeNull();
    }

    [Test]
    public void PathThatIsNotThereSaysSo()
    {
        // A path that is not there is no place to go to.
        Party.Load(In("rules"), [In("nobody")]).Mistakes.Should().Equal(new Mistake($"There is no file or folder '{In("nobody")}'."));
        Party.Load(In("no-rules"), [In("party")]).Mistakes.Should().ContainSingle()
            .Which.Should().Match<Mistake>(mistake => mistake.Text.Contains(In("no-rules")) && mistake.File == null);
    }

    [Test]
    public void WindowShowsThePartyTheSheetOfTheOnePickedAndTheStepsOfAValue() => OnScreen(async window =>
    {
        await window.Read();

        var party = Get<ListBox>(window, "Party");
        party.Items.Cast<Member>().Select(member => member.Name).Should().Equal("ada.yml", "bo.yml");
        // The first character is picked when the window opens.
        party.SelectedIndex.Should().Be(0);
        // Under a feature, the file and the line it is written at.
        Lines(window, "Sheet").Should().Equal(
            "About", "Name  Ada", "Values", "Features", "Hard Head (Helmet)\n  Keeps the rain off.", "helmet.yml, line 5");
        Rows(window).Should().Equal("Grit   2", "Armor  13", "Pace   3");
        Lines(window, "Why").Should().Equal("Pick a value of the sheet to see its steps.");
        // Under the characters, the layers of the one picked, each with the file and the line it is written at.
        Lines(window, "Layers").Should().Equal("Layers", "  Base", "base.yml, line 1", "  Player", "  Helmet", "helmet.yml, line 1");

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

    // Ctrl K goes to the box that finds by name: what is typed lists the characters and the values that have it in their name.
    // A character is found by what its file says about it too. A row picked does what a click on the thing does, and the box is emptied.
    [Test]
    public void CtrlKFindsACharacterOrAValueByName() => OnScreen(async window =>
    {
        await window.Read();
        var search = Get<TextBox>(window, "Search");
        Found(window).Should().BeEmpty("nothing is typed yet");

        window.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.Control);
        window.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.Control);
        search.IsFocused.Should().BeTrue();

        // Bo, by the name its file gives it, and Ada's armour by the name of the value.
        search.Text = "BO";
        Found(window).Should().Equal("character  bo.yml");
        Get<ListBox>(window, "Found").SelectedIndex = 0;

        ((Member)Get<ListBox>(window, "Party").SelectedItem!).Name.Should().Be("bo.yml");
        search.Text.Should().BeEmpty();
        Found(window).Should().BeEmpty();

        search.Text = "ar";
        Found(window).Should().Equal("value      Armor");
        Get<ListBox>(window, "Found").SelectedIndex = 0;

        Lines(window, "Why")[0].Should().Be("Armor 11");
        Get<ListBox>(window, "Values").SelectedIndex.Should().Be(1);
    });

    // A row is picked with the mouse as a person does: the list is emptied while it still handles the press.
    [Test]
    public void RowFoundIsPickedWithTheMouse() => OnScreen(async window =>
    {
        await window.Read();
        Get<TextBox>(window, "Search").Text = "bo";
        window.UpdateLayout();

        var row = Get<ListBox>(window, "Found").ContainerFromIndex(0)!;
        var middle = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), window)!.Value;
        window.MouseDown(middle, MouseButton.Left);
        window.MouseUp(middle, MouseButton.Left);

        ((Member)Get<ListBox>(window, "Party").SelectedItem!).Name.Should().Be("bo.yml");
        Found(window).Should().BeEmpty();
    });

    // Enter in the box picks the first row found, and Escape empties the box.
    [Test]
    public void FirstRowFoundIsPickedFromTheKeyboard() => OnScreen(async window =>
    {
        await window.Read();
        var search = Get<TextBox>(window, "Search");
        search.Focus();

        // "a" is in ada.yml, in Ada, in Armor, in Pace and in Base: the characters come first, then the values, then the layers to try.
        search.Text = "a";
        Found(window).Should().Equal("character  ada.yml", "value      Armor", "value      Pace", "try layer  Base");

        search.Text = "pac";
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Lines(window, "Why")[0].Should().Be("Pace 3");

        search.Text = "nothing has this";
        Found(window).Should().BeEmpty();
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        search.Text.Should().BeEmpty();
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
        // What was picked stays picked, and the step the save changed says what it was.
        Lines(window, "Why").Should().Equal(
            "Armor 16", "Base    add 12  reads Grit", "base.yml, line 4", "Helmet  add 4", "was add 1", "helmet.yml, line 3", "Reads");
        Get<StackPanel>(window, "Why").Children.OfType<TextBlock>().Where(text => text.Background != null).Select(text => text.Text)
            .Should().Equal(["Helmet  add 4"], "the step that changed is tinted, as the row of its value is");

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
        // No sheet was worked out, so there are no layers to say.
        Lines(window, "Layers").Should().BeEmpty();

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
        // And so are its steps.
        mended.Members[1].Stepped("Grit").Marks.Should().Equal(null, "was add 1");
    }

    [Test]
    public void StepsOfAValueSayWhichOfThemASaveChangedAndWhichIsNew()
    {
        var before = Party.Load(In("rules"), [In("party")]).Members;
        SaveHelmet("add: 4");
        Write("party/bo.yml", "base: Base\nabout:\n  Name: Bo\nvalues:\n  Grit: 1\nlayers: [Helmet]");
        var after = Party.Load(In("rules"), [In("party")]).After(before).Members;

        // Ada had the helmet, and Bo gets it with this save.
        after[0].Stepped("Armor").Should().BeEquivalentTo((new[] { null, "was add 1" }, Array.Empty<string>()));
        after[1].Stepped("Armor").Should().BeEquivalentTo((new[] { null, "new" }, Array.Empty<string>()));
        // The steps of a value that are as they were say nothing.
        after[0].Stepped("Grit").Should().BeEquivalentTo((new string?[] { null, null }, Array.Empty<string>()));
    }

    // The cloak armours by the grit of who wears it, or by their pace when they have little grit. Ada has grit, and Bo little.
    // Under a step is the line that gave it, as a mistake words a line, and the values the line names and the step did not read:
    // those are of the branch its formula did not take.
    [Test]
    public void StepSaysItsLineAndTheValuesTheLineNamesAndDidNotRead()
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Armor: { add: 'if(Grit > 1, Grit, Pace)', if: Grit > 0 or Pace > 5 }");
        Write("party/ada.yml", "base: Base\nvalues:\n  Grit: 2\nlayers: [Helmet, Cloak]");
        Write("party/bo.yml", "base: Base\nvalues:\n  Grit: 1\nlayers: [Cloak]");

        var party = Party.Load(In("rules"), [In("party")]).Members;
        IEnumerable<(string?, string)> Formulas(Member member, string value) =>
            member.Formulas(value).Select(step => (step.Line, string.Join(", ", step.NotRead)));

        Formulas(party[0], "Armor").Should().Equal(
            ("Armor: add 10 + Grit", ""),
            ("Armor: add 1", ""),
            ("Armor: add if(Grit > 1, Grit, Pace) if Grit > 0 or Pace > 5", "Pace"));
        Formulas(party[1], "Armor").Last().Should().Be(("Armor: add if(Grit > 1, Grit, Pace) if Grit > 0 or Pace > 5", ""));

        // What the player enters is written in no rule file: its step says no line.
        Formulas(party[0], "Grit").Should().Equal(("Grit: add 0", ""), (null, ""));
    }

    // Two levels of the scout are written on one line of their file, each with a line of the pace.
    // A step is told by its layer too: each says the line of its own level.
    [Test]
    public void LinesWrittenOnOneLineOfAFileAreEachOfTheirOwnStep()
    {
        Write("rules/scout.yml", "name: Scout\nlevels: {1: {sheet: {Pace: {add: 1}}}, 2: {sheet: {Pace: {add: 2}}}}");
        Write("party/ada.yml", "base: Base\nlayers: [Scout 1, Scout 2]");

        var party = Party.Load(In("rules"), [In("party")]);

        party.Mistakes.Should().BeEmpty();
        party.Members[0].Formulas("Pace").Select(step => step.Line).Should().Equal("Pace: add 3", "Pace: add 1", "Pace: add 2");
    }

    [Test]
    public void WindowSaysUnderAStepTheLineThatGaveItAndWhatItDidNotRead() => OnScreen(async window =>
    {
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Armor: { add: 'if(Grit > 1, Grit, Pace)', if: Grit > 0 or Pace > 5 }");
        Write("party/ada.yml", "base: Base\nvalues:\n  Grit: 2\nlayers: [Cloak]");
        await window.Read();
        Get<ListBox>(window, "Values").SelectedIndex = 1;

        // Each under its step, before the place of the step.
        var why = Get<StackPanel>(window, "Why").Children.OfType<TextBlock>().Select(text => text.Text).ToList();
        why.Should().ContainInConsecutiveOrder("Base   add 12  reads Grit", "Armor: add 10 + Grit", "base.yml, line 4");
        Formulas(window).Should().Equal(
            "Armor: add 10 + Grit",
            "Armor: add if(Grit > 1, Grit, Pace) if Grit > 0 or Pace > 5\ndid not read Pace");
    });

    [Test]
    public void StepThatASaveTookAwayIsSaidAfterTheSteps()
    {
        var before = Party.Load(In("rules"), [In("party")]).Members;
        Write("party/ada.yml", "base: Base\nabout:\n  Name: Ada\nvalues:\n  Grit: 2");
        var ada = Party.Load(In("rules"), [In("party")]).After(before).Members[0];

        ada.Stepped("Armor").Should().BeEquivalentTo((new string?[] { null }, new[] { "Helmet  add 1" }));
    }

    [Test]
    public void WindowSaysTheStepASaveTookAwayAfterTheStepsOfTheValue() => OnScreen(async window =>
    {
        await window.Read();
        Get<ListBox>(window, "Values").SelectedIndex = 1;

        // Ada takes the helmet off.
        Write("party/ada.yml", "base: Base\nabout:\n  Name: Ada\nvalues:\n  Grit: 2");

        await Until(() => Rows(window).Contains("Armor  12, was 13"));
        Lines(window, "Why").Should().Equal("Armor 12", "Base  add 12  reads Grit", "base.yml, line 4", "Helmet  add 1", "gone", "Reads");
    });

    // Armor reads Grit: its own rule is as it was, and its step still comes to another number.
    [Test]
    public void StepThatReadsAValueTheSaveChangedSaysWhatItWas()
    {
        var before = Party.Load(In("rules"), [In("party")]).Members;
        Write("party/ada.yml", "base: Base\nabout:\n  Name: Ada\nvalues:\n  Grit: 3\nlayers: [Helmet]");
        var ada = Party.Load(In("rules"), [In("party")]).After(before).Members[0];

        ada.Stepped("Armor").Marks.Should().Equal("was add 12", null);
        ada.Stepped("Grit").Marks.Should().Equal(null, "was add 2");
    }

    // A character the last save did not change has no step to mark.
    [Test]
    public void StepsOfACharacterTheSaveDidNotChangeSayNothing()
    {
        var before = Party.Load(In("rules"), [In("party")]).Members;
        SaveHelmet("add: 4");
        var bo = Party.Load(In("rules"), [In("party")]).After(before).Members[1];

        bo.Changed.Should().BeNull();
        bo.Stepped("Armor").Should().BeEquivalentTo((new string?[] { null }, Array.Empty<string>()));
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

    // A table is a folder with a table.yml that names its book: what docs/rule-files.md says in "The folder of a table".
    [Test]
    public void PartyOfATableIsReadWithItsBookAndTheRulesOfItsOwn()
    {
        WriteTable();

        var party = Party.Load(In("friday"), [In("friday/party")]);

        party.Mistakes.Should().BeEmpty();
        party.Members.Single().Steps("Armor").Should().BeEquivalentTo(
            ("Armor 13", new[] { "Base       add 10  reads Grit", "Helmet     add 1", "Gauntlets  add 2" }));

        Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { ad: 1 }");

        // A mistake of the book is said from the folder of the table, and its place is the file of the book.
        var mistake = Party.Load(In("friday"), [In("friday/party")]).Mistakes.Single();
        mistake.Text.Should().StartWith("../rules/helmet.yml, line 3: unknown key 'ad'");
        mistake.File.Should().Be(Path.GetFullPath(In("rules/helmet.yml")), "an editor is given the file, and not the way to it from the table");
    }

    // The book of a table is a folder outside the one the window is started with.
    [Test]
    public void WindowFollowsTheBookOfATable()
    {
        WriteTable();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Rows(window).Should().Equal("Grit   0", "Armor  13", "Pace   3");

            Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 4 }");

            await Until(() => Rows(window).Contains("Armor  16, was 13"));

            // The table names another book: that one is followed from then on.
            Write("shelf/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 20 + Grit\n  Pace: 3\n---\nname: Helmet");
            Write("friday/table.yml", "book: ../shelf");

            await Until(() => Rows(window).Contains("Armor  22, was 16"));

            Write("shelf/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 30 + Grit\n  Pace: 3\n---\nname: Helmet");

            await Until(() => Rows(window).Contains("Armor  32, was 22"));
        });
    }

    // A save made while the files are read is read too. So the book a table has just named is followed before it is read.
    [Test]
    public void BookATableNamesIsFollowedBeforeItIsRead()
    {
        WriteTable();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            window.Followed.Should().NotContain(Path.GetFullPath(In("shelf")));

            Write("shelf/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 20 + Grit\n  Pace: 3\n---\nname: Helmet");
            Write("friday/table.yml", "book: ../shelf");

            // The reading is on its way: nothing of it is shown yet.
            var reading = window.Read();

            window.Followed.Should().Contain(Path.GetFullPath(In("shelf")));
            await reading;
        });
    }

    // A book that cannot be read is followed all the same: it is read again when it is mended.
    [Test]
    public void BookThatCannotBeReadIsStillFollowed()
    {
        WriteTable();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();

            var mistakes = Get<SelectableTextBlock>(window, "Mistakes");
            mistakes.IsEffectivelyVisible.Should().BeFalse();

            // The file of a table, left in the book: the engine reads no book that is the folder of a table.
            Write("rules/table.yml", "book: ../shelf");

            await Until(() => mistakes.Text?.Contains("'../rules' is the folder of a table") == true);

            File.Delete(In("rules/table.yml"));

            await Until(() => !mistakes.IsEffectivelyVisible);
        });
    }

    // The book a table names can be made after the window opened, as a folder of characters can.
    [Test]
    public void BookOfATableMadeAfterTheWindowOpenedIsFollowed()
    {
        WriteTable();
        Write("friday/table.yml", "book: ../later");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<SelectableTextBlock>(window, "Mistakes").Text.Should().StartWith("table.yml, line 1: there is no folder");
            window.Followed.Should().Contain(Path.GetFullPath(In("later")), "the place of the book is watched until a folder is made there");

            Write("later/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 20 + Grit\n  Pace: 3\n---\nname: Helmet");

            await Until(() => Get<ListBox>(window, "Party").ItemCount == 1);
            Rows(window).Should().Equal("Grit   0", "Armor  22", "Pace   3");

            // The folder is there now, so a save in it is followed.
            Write("later/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 30 + Grit\n  Pace: 3\n---\nname: Helmet");

            await Until(() => Rows(window).Contains("Armor  32, was 22"));
        });
    }

    // The studio writes in the folder of a table, and nowhere else. A layer tried on a character of the table is given with one line.
    [Test]
    public void LayerTriedIsGivenToACharacterOfATable()
    {
        WriteTable();
        Write("friday/party/dee.yml", "# Dee, of the Friday table.\nbase: Base\nlayers:\n  - Helmet  # her own\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Rows(window).Should().Equal("Grit   1", "Armor  12", "Pace   3");
            Gives(window).Should().BeEmpty("nothing is tried");

            Try(window, "Gauntlets");

            WhatIfs(window).Should().Equal("What Gauntlets would change\nValues\n  Armor  14, was 12\nNo file is changed.");
            Gives(window).Select(give => give.Content).Should().Equal("Give it to dee.yml");
            ToolTip.GetTip(Gives(window)[0]).Should().Be($"Writes the line of Gauntlets under layers in {Path.GetFullPath(In("friday/party/dee.yml"))}");

            Gives(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(() => Rows(window).Contains("Armor  14, was 12"));

            File.ReadAllText(In("friday/party/dee.yml")).Should().Be(
                "# Dee, of the Friday table.\nbase: Base\nlayers:\n  - Helmet  # her own\n  - Gauntlets\nvalues:\n  Grit: 1\n");

            // It is tried no more: her file has it, her sheet says what the save changed, and the window says where the line is.
            Tried(window).Should().BeEmpty();
            WhatIfs(window).Should().BeEmpty();
            Gives(window).Should().BeEmpty();
            Lines(window, "Tried").Should().Equal("Gauntlets is in dee.yml, line 5.");
            Lines(window, "Layers").Should().Contain("  Gauntlets");

            // The next thing tried takes the line away.
            Try(window, "Helmet");
            Lines(window, "Tried").Should().Equal("Tried on this sheet");
        });
    }

    [Test]
    public void LayersTriedTogetherAreGivenTogetherAndAnOptionTriedWithThemIsNot()
    {
        WriteTable();
        WriteTools();
        WriteScout();
        Write("friday/party/eve.yml", "base: Base\nlayers: [Guide]\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");
            Try(window, "Scout 1");
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Single().Should().StartWith("What Gauntlets, Scout 1 and Boots would change\n");
            Gives(window).Select(give => give.Content).Should().Equal("Give them to eve.yml");
            ToolTip.GetTip(Gives(window)[0]).Should().Be(
                $"Writes the lines of Gauntlets and Scout 1 under layers in {Path.GetFullPath(In("friday/party/eve.yml"))}");

            await window.Give();

            File.ReadAllText(In("friday/party/eve.yml")).Should().Be("base: Base\nlayers: [Guide, Gauntlets, Scout 1]\n");
            Lines(window, "Tried").Should().Equal("Gauntlets is in eve.yml, line 2.", "Scout 1 is in eve.yml, line 2.");

            // The boots are a pick, which the window does not write: they are still tried.
            Tried(window).Should().BeEmpty();
            WhatIfs(window).Single().Should().StartWith("What Boots would change\n");
            File.ReadAllText(In("friday/party/eve.yml")).Should().NotContain("Boots");
        });
    }

    // The book is not the table's to write, and neither is a character kept outside the folder of the table.
    [Test]
    public void NothingIsGivenInARulebookThatIsNoTable() => OnScreen(async window =>
    {
        await window.Read();
        Get<ListBox>(window, "Party").SelectedIndex = 1;
        Try(window, "Helmet");

        WhatIfs(window).Should().Equal("What Helmet would change\nValues\n  Armor  12, was 11\nFeatures\n  Hard Head (Helmet)  new\nNo file is changed.");
        Gives(window).Should().BeEmpty();

        await window.Give();

        File.ReadAllText(In("party/bo.yml")).Should().Be("base: Base\nabout:\n  Name: Bo\nvalues:\n  Grit: 1");
        Tried(window).Should().ContainSingle();
    });

    [Test]
    public void NothingIsGivenToACharacterKeptOutsideTheFolderOfTheTable()
    {
        WriteTable();

        Look(() => new StudioWindow([In("friday"), In("party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");

            WhatIfs(window).Should().Equal("What Gauntlets would change\nValues\n  Armor  13, was 11\nNo file is changed.");
            Gives(window).Should().BeEmpty();

            await window.Give();

            File.ReadAllText(In("party/bo.yml")).Should().Be("base: Base\nabout:\n  Name: Bo\nvalues:\n  Grit: 1");
        });
    }

    // The window writes on the text it showed. A file saved since is read again first, and nothing is written meanwhile.
    [Test]
    public void LayerIsNotGivenToAFileSavedSinceItWasRead()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nlayers:\n  - Helmet\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");

            Write("friday/party/dee.yml", "base: Base\nlayers:\n  - Helmet\nvalues:\n  Grit: 2\n");
            await window.Give();

            File.ReadAllText(In("friday/party/dee.yml")).Should().Be("base: Base\nlayers:\n  - Helmet\nvalues:\n  Grit: 2\n");
            Lines(window, "Tried").Should().Equal("Tried on this sheet", "Nothing is written: dee.yml was saved since the window read it. Give it again.");
        });
    }

    // Layers written in a way one line cannot be added to are left alone, and the window says so.
    [Test]
    public void LayerIsNotGivenToAFileWhoseLayersAreWrittenAnotherWay()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nlayers: Helmet\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");
            await window.Give();

            File.ReadAllText(In("friday/party/dee.yml")).Should().Be("base: Base\nlayers: Helmet\n");
            Lines(window, "Tried").Should().Equal("Tried on this sheet",
                "Nothing is written: the layers of dee.yml are written in a way the window adds no line to. Write the line in the file.");
            Tried(window).Should().ContainSingle();
        });
    }

    // The button is drawn when the sheet is. A folder that is a table no more by the click gets nothing written,
    // whether or not the window has read the files again by then: a save is read a moment after it is made.
    [TestCase(true)]
    [TestCase(false)]
    public void LayerIsNotGivenOnceTheFolderIsNoTable(bool readAgain)
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nlayers:\n  - Helmet\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");

            // A mistake in the file of the table: the sheets stay as they were, and so does the box.
            Write("friday/table.yml", "book: [");
            if (readAgain)
                await window.Read();

            Gives(window).Should().ContainSingle();

            await window.Give();

            File.ReadAllText(In("friday/party/dee.yml")).Should().Be("base: Base\nlayers:\n  - Helmet\n");
            Gives(window).Should().BeEmpty();
            Tried(window).Should().ContainSingle();
        });
    }

    // An answer a file gives with no list is for every copy of the layer. One more copy written in the file would take it,
    // and the copy that is tried does not: the box did not show that, so the line is not written.
    [Test]
    public void LayerTheFileWouldAnswerAnotherWayThanTheBoxShowedIsNotGiven()
    {
        WriteTable();
        Write("rules/boon.yml", "name: Boon\nstacks: true\nchoose:\n  Gift:\n    pick: 1\n    from: [Mighty, Swift]\n" +
            "---\nname: Mighty\nstacks: true\nsheet:\n  Grit: { add: 1 }\n---\nname: Swift\nsheet:\n  Pace: { add: 1 }");
        Write("friday/party/dee.yml", "base: Base\nlayers: [Boon]\npicks:\n  Boon:\n    Gift: Mighty\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Boon");

            WhatIfs(window).Should().Equal("What Boon would change\nStill to choose\n  Gift, for Boon (2)  new\nNo file is changed.");
            await window.Give();

            File.ReadAllText(In("friday/party/dee.yml")).Should().Be("base: Base\nlayers: [Boon]\npicks:\n  Boon:\n    Gift: Mighty\n");
            Lines(window, "Tried").Should().Equal("Tried on this sheet",
                "Nothing is written: in the file, Boon would change the sheet another way than the box says. Write the line in dee.yml to see how.");
            Tried(window).Should().ContainSingle();
        });
    }

    // The file is written as it was: its line endings, and the mark of its encoding when it has one.
    [Test]
    public void FileALayerIsGivenInKeepsItsLineEndingsAndTheMarkOfItsEncoding()
    {
        WriteTable();
        File.WriteAllText(In("friday/party/dee.yml"), "base: Base\r\nlayers:\r\n  - Helmet\r\n", new System.Text.UTF8Encoding(true));

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");
            await window.Give();

            File.ReadAllBytes(In("friday/party/dee.yml")).Should().Equal(
                [0xEF, 0xBB, 0xBF, .. "base: Base\r\nlayers:\r\n  - Helmet\r\n  - Gauntlets\r\n"u8]);
        });
    }

    // A comment saved by an old editor, in the letters of Windows: the file reads, and written again its letter would be lost.
    // So would it after the mark of UTF-8. And a file in UTF-16 reads too, and is not what the window writes.
    [TestCase("windows")]
    [TestCase("windows, after the mark of UTF-8")]
    [TestCase("UTF-16")]
    public void LayerIsNotGivenToAFileWhoseLettersAreNotUtf8(string written)
    {
        WriteTable();
        byte[] windows = [.. "# forte "u8, 0xE8, .. "\nbase: Base\nlayers:\n  - Helmet\n"u8];
        byte[] text = written switch
        {
            "windows" => windows,
            "UTF-16" => [.. System.Text.Encoding.Unicode.GetPreamble(), .. System.Text.Encoding.Unicode.GetBytes("base: Base\nlayers:\n  - Helmet\n")],
            _ => [0xEF, 0xBB, 0xBF, .. windows],
        };
        File.WriteAllBytes(In("friday/party/dee.yml"), text);

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");
            await window.Give();

            File.ReadAllBytes(In("friday/party/dee.yml")).Should().Equal(text);
            Lines(window, "Tried").Should().Equal("Tried on this sheet",
                "Nothing is written: dee.yml is not written as UTF-8, and a letter of it would be lost. Save the file as UTF-8, then give it again.");
        });
    }

    // The file is held from the reading to the writing: a program that has it open to write is not written over.
    [Test]
    public void LayerIsNotGivenToAFileAnotherProgramHasOpen()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nlayers:\n  - Helmet\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");

            using (File.Open(In("friday/party/dee.yml"), FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                await window.Give();

            await window.Read();

            File.ReadAllText(In("friday/party/dee.yml")).Should().Be("base: Base\nlayers:\n  - Helmet\n");
            Lines(window, "Tried").Should().HaveCount(2).And.Contain(line => line!.StartsWith("Nothing is written: "));
            Tried(window).Should().ContainSingle();
        });
    }

    // A write that fails half way, as on a disk that is full, leaves the file as it was: the text it had is put back.
    [Test]
    public void FileIsAsItWasAfterAWriteThatFailsHalfWay()
    {
        // The line goes in the middle of the file: half a write leaves the lines after it cut, and some of them twice.
        var was = "base: Base\nlayers:\n  - Helmet\nvalues:\n  Grit: 1\n  Pace: 4\n"u8.ToArray();
        var now = "base: Base\nlayers:\n  - Helmet\n  - Gauntlets\nvalues:\n  Grit: 1\n  Pace: 4\n"u8.ToArray();
        var disk = new FullDisk(was);

        var writing = () => StudioWindow.Write(disk, was, now);

        writing.Should().Throw<IOException>().WithMessage("There is not enough space on the disk.");
        disk.ToArray().Should().Equal(was);

        // And one that does not fail has the new text, and no letter of the old after it.
        var whole = new MemoryStream();
        whole.Write("a text that is longer than the new one, as no file the window writes is"u8);
        StudioWindow.Write(whole, was, now);
        whole.ToArray().Should().Equal(now);
    }

    // A disk that takes half of the first thing written, and has room for all that is written after.
    private sealed class FullDisk : MemoryStream
    {
        private bool _full = true;

        public FullDisk(byte[] has) => base.Write(has, 0, has.Length);

        // What is written as a span comes here too: a stream that is not the one of the library writes it through this.
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (!_full)
            {
                base.Write(buffer, offset, count);
                return;
            }

            _full = false;
            base.Write(buffer, offset, count / 2 + 8);
            throw new IOException("There is not enough space on the disk.");
        }
    }

    // A link under the folder of a table can lead out of it, and what is written through it is written there.
    // A character reached through one is not the table's to write: the folder of its file is a link, or the file is.
    [TestCase(true)]
    [TestCase(false)]
    public void NothingIsGivenToACharacterReachedThroughALinkInTheFolderOfTheTable(bool folder)
    {
        WriteTable();

        try
        {
            if (!folder)
                File.CreateSymbolicLink(In("friday/party/bo.yml"), In("party/bo.yml"));
            else
                LinkFolder("friday/linked", "party");
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            Assert.Ignore($"This system lets the tests make no link: {refused.Message}");
        }

        try
        {
            Look(() => new StudioWindow([In("friday"), In(folder ? "friday/linked" : "friday/party")]), async window =>
            {
                await window.Read();
                var party = Get<ListBox>(window, "Party");
                party.SelectedItem = party.Items.Single(member => ((Member)member!).Name == "bo.yml");
                Try(window, "Gauntlets");

                WhatIfs(window).Should().Equal("What Gauntlets would change\nValues\n  Armor  13, was 11\nNo file is changed.");
                Gives(window).Should().BeEmpty();

                await window.Give();

                File.ReadAllText(In("party/bo.yml")).Should().Be("base: Base\nabout:\n  Name: Bo\nvalues:\n  Grit: 1");
            });
        }
        finally
        {
            // The link to the folder is taken away here, and not the folder it leads to:
            // the folder of the test is not deleted whole while it has such a link of Windows in it.
            if (folder && OperatingSystem.IsWindows() && Directory.Exists(In("friday/linked")))
                Directory.Delete(In("friday/linked"));
        }

        Directory.GetFiles(In("party")).Should().HaveCount(2, "the link is taken away, and the folder it led to is whole");
    }

    [Test]
    public void LayerIsNotGivenToAFileThatIsGone()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nlayers:\n  - Helmet\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");

            File.Delete(In("friday/party/dee.yml"));
            await window.Give();

            File.Exists(In("friday/party/dee.yml")).Should().BeFalse();
        });
    }

    // With an editor, the line that says where a layer is written opens the file there.
    [Test]
    public void LineOfALayerGivenOpensItsFileAtItsLineInTheEditor()
    {
        var opened = new List<(string File, long Line)>();
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nlayers:\n  - Helmet\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")], (file, line) => opened.Add((file, line)), null), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");
            await window.Give();

            var written = Get<StackPanel>(window, "Tried").Children.OfType<HyperlinkButton>().Single();
            Said(written).Should().Be("Gauntlets is in dee.yml, line 4.");

            written.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });

        opened.Should().Equal((Path.GetFullPath(In("friday/party/dee.yml")), 4L));
    }

    // A link to a folder: of the kind Windows lets every program make there, a symbolic one elsewhere.
    private void LinkFolder(string link, string to)
    {
        if (OperatingSystem.IsWindows())
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", In(link).Replace('/', '\\'), In(to).Replace('/', '\\')])
                { CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })!.WaitForExit();
        else
            Directory.CreateSymbolicLink(In(link), In(to));
    }

    private static List<Button> Likes(StudioWindow window) =>
        window.GetLogicalDescendants().OfType<Button>().Where(button => button.Name == "Like").ToList();

    // A new layer is made from a close one: the one layer tried, under the name typed, in a file of its own in the rules of the table.
    [Test]
    public void LayerLikeTheOneTriedIsWrittenInAFileOfItsOwnInTheRulesOfTheTable()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Likes(window).Should().BeEmpty("nothing is tried");

            Try(window, "Helmet");

            Likes(window).Select(like => like.Content).Should().Equal("New layer like Helmet");
            Likes(window)[0].IsEnabled.Should().BeFalse("it has no name yet");
            ToolTip.GetTip(Likes(window)[0]).Should().Be(
                $"Writes Helmet under the name typed, in a file of its own in {Path.GetFullPath(In("friday/rules"))}");

            Get<TextBox>(window, "LikeName").Text = " Great Helm ";
            Likes(window)[0].IsEnabled.Should().BeTrue();

            // A save read meanwhile draws the box again, and the name is still typed.
            await window.Read();
            Get<TextBox>(window, "LikeName").Text.Should().Be(" Great Helm ");

            Likes(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(() => WhatIfs(window).Any(box => box.StartsWith("What Great Helm would change")));

            File.ReadAllText(In("friday/rules/great-helm.yml")).Should().Be(
                "# Copied from Helmet in helmet.yml.\nname: Great Helm\nsheet:\n  Armor: { add: 1 }\nfeatures:\n  Hard Head: Keeps the rain off.\n");

            // It is tried in place of the other, and the window says where it is. No name is typed for the next one.
            WhatIfs(window).Should().Equal(
                "What Great Helm would change\nValues\n  Armor  12, was 11\nFeatures\n  Hard Head (Great Helm)  new\nNo file is changed.");
            Tried(window).Should().ContainSingle();
            Lines(window, "Tried").Should().Equal("Tried on this sheet", "Great Helm is in rules/great-helm.yml, line 2.");
            Get<TextBox>(window, "LikeName").Text.Should().BeNullOrEmpty();
            Gives(window).Select(give => give.Content).Should().Equal("Give it to dee.yml");

            // The file is there whole, and nothing else is: what it was written under before it had its name is gone.
            Directory.GetFiles(In("friday/rules")).Select(Path.GetFileName).Should().BeEquivalentTo("gauntlets.yml", "great-helm.yml");

            // The book is as it was, and so is the character: the layer is given to nobody.
            Directory.GetFiles(In("rules")).Should().HaveCount(2);
            File.ReadAllText(In("rules/helmet.yml")).Should().Be("name: Helmet\nsheet:\n  Armor: { add: 1 }\nfeatures:\n  Hard Head: Keeps the rain off.");
            File.ReadAllText(In("friday/party/dee.yml")).Should().Be("base: Base\nvalues:\n  Grit: 1\n");
        });
    }

    // Enter in the name is a click on the button. A layer of the table's own rules is copied like one of the book.
    [Test]
    public void EnterInTheNameMakesTheLayer()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Gauntlets");

            var name = Get<TextBox>(window, "LikeName");
            name.Text = "War Gloves";
            name.Focus();
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            await Until(() => WhatIfs(window).Any(box => box.StartsWith("What War Gloves would change")));

            File.ReadAllText(In("friday/rules/war-gloves.yml")).Should().Be(
                "# Copied from Gauntlets in gauntlets.yml.\nname: War Gloves\nsheet:\n  Armor: { add: 2 }\n");
        });
    }

    // A table that has no rules of its own yet gets the folder for them with its first layer.
    [Test]
    public void FirstLayerOfATableMakesTheFolderOfItsRules()
    {
        Write("friday/table.yml", "book: ../rules");
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Try(window, "Helmet");
            Get<TextBox>(window, "LikeName").MaxLength.Should().Be(100, "a file is named after the layer");

            await window.Like("Great Helm");

            Directory.GetFiles(In("friday/rules")).Select(Path.GetFileName).Should().Equal("great-helm.yml");
            WhatIfs(window).Single().Should().StartWith("What Great Helm would change");
        });
    }

    // The book is not the table's to write: a window on a rulebook that is no table makes no layer.
    [Test]
    public void NoLayerIsMadeInARulebookThatIsNoTable() => OnScreen(async window =>
    {
        await window.Read();
        Get<ListBox>(window, "Party").SelectedIndex = 1;
        Try(window, "Helmet");

        WhatIfs(window).Should().ContainSingle();
        Likes(window).Should().BeEmpty();

        await window.Like("Great Helm");

        Directory.GetFiles(In("rules"), "*", SearchOption.AllDirectories).Should().HaveCount(2);
    });

    // "This one" is one layer that a file writes whole. A level is written inside its class, and with two layers tried the window would guess.
    [Test]
    public void NoLayerIsMadeLikeALevelNorWithTwoLayersTried()
    {
        WriteTable();
        WriteScout();
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;

            Try(window, "Scout 1");
            WhatIfs(window).Should().ContainSingle();
            Likes(window).Should().BeEmpty("a level is not written whole");
            await window.Like("Ranger 1");

            Tried(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Try(window, "Helmet");
            Likes(window).Should().ContainSingle();

            Try(window, "Gauntlets");
            Likes(window).Should().BeEmpty("with two tried, the window would guess which");
            await window.Like("Great Helm");

            Directory.GetFiles(In("friday/rules")).Should().HaveCount(1);
        });
    }

    [TestCase("Helmet", "the rules have a layer named Helmet.")]
    [TestCase("Gauntlets", "the rules have a layer named Gauntlets.")]
    [TestCase("+ - +", "a file is named after its layer, and this name has no letter and no number.")]
    [TestCase("Iron-Hat!", "iron-hat.yml is there already in the rules of the table. Type another name.")]
    public void NoLayerIsMadeUnderANameThatIsTakenOrThatNamesNoFile(string name, string why)
    {
        WriteTable();
        Write("friday/rules/iron-hat.yml", "# No layer of that name.\nname: Cap");
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Helmet");
            Get<TextBox>(window, "LikeName").Text = name;

            await window.Like(name);

            Lines(window, "Tried").Should().Equal("Tried on this sheet", $"Nothing is written: {why}");
            Directory.GetFiles(In("friday/rules")).Should().HaveCount(2);
            File.ReadAllText(In("friday/rules/iron-hat.yml")).Should().Be("# No layer of that name.\nname: Cap");

            // The helmet is still tried, and the name is still typed, to change.
            WhatIfs(window).Single().Should().StartWith("What Helmet would change");
            Get<TextBox>(window, "LikeName").Text.Should().Be(name);
        });
    }

    // A click never leaves a table that does not read: the table is read with the text before the text is on the disk.
    [Test]
    public void NoLayerIsWrittenThatTheTableDoesNotReadWith()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Helmet");

            // A file of the table saved since the window read it, with a layer of the name typed: the rules the window has do not have it.
            Write("friday/rules/other.yml", "name: Great Helm");

            await window.Like("Great Helm");

            Directory.GetFiles(In("friday/rules")).Select(Path.GetFileName).Should().BeEquivalentTo("gauntlets.yml", "other.yml");
            Lines(window, "Tried").Should().Contain(line =>
                line!.StartsWith("Nothing is written: the table does not read with it. ")
                && line.Contains("two layers are named 'Great Helm'; the other is at rules/great-helm.yml, line 2."));
        });
    }

    // A table can name the rules of its own as its book. A file made there would be a file of the book, and the book is not written.
    [Test]
    public void NoLayerIsMadeAtATableWhoseBookIsTheRulesOfItsOwn()
    {
        Write("solo/table.yml", "book: rules");
        Write("solo/rules/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3");
        Write("solo/rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 1 }");
        Write("solo/party/dee.yml", "base: Base\n");

        Look(() => new StudioWindow([In("solo"), In("solo/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Try(window, "Helmet");

            WhatIfs(window).Should().ContainSingle();
            Gives(window).Should().ContainSingle("a character of the table is still the table's to write");
            Likes(window).Should().BeEmpty();

            await window.Like("Great Helm");

            Directory.GetFiles(In("solo/rules")).Should().HaveCount(2);
        });
    }

    // The rules the window has can be of a book the table plays no more: its file names another since the window read it.
    // A layer of that book is not copied into the table.
    [Test]
    public void NoLayerIsMadeLikeOneOfABookTheTablePlaysNoMore()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");
        Write("other/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Helmet");
            Likes(window).Should().ContainSingle();

            Write("friday/table.yml", "book: ../other");

            await window.Like("Great Helm");

            Directory.GetFiles(In("friday/rules")).Select(Path.GetFileName).Should().Equal("gauntlets.yml");
        });
    }

    // The new layer of the page of the studio, made with the click the page tells of, at the Friday table of the repository:
    // the file the page shows is the file the click writes, and changed as the page changes it, the box says what the page says.
    [Test]
    public void LayerMadeOnThePageOfTheStudioIsWrittenAsThePageSays()
    {
        var page = File.ReadAllText(Path.Combine(DocsTests.Repository, "docs", "the-studio.md")).ReplaceLineEndings("\n");
        var friday = Path.Combine(DocsTests.Repository, "tables", "friday");

        // A copy of the table, which plays the book of the repository. Between single quotes YAML reads a path as it is,
        // but for a single quote, which is written twice.
        foreach (var file in Directory.GetFiles(friday, "*.yml", SearchOption.AllDirectories))
            Write($"docs/{Path.GetRelativePath(friday, file).Replace('\\', '/')}", File.ReadAllText(file));
        Write("docs/table.yml", $"book: '{Path.Combine(DocsTests.Repository, "rules", "dnd5e").Replace("'", "''")}'");

        Look(() => new StudioWindow([In("docs"), In("docs/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Try(window, "Shield");

            await window.Like("Tower Shield");

            var made = In("docs/rules/tower-shield.yml");
            var text = File.ReadAllText(made);
            page.Should().Contain($"`tables/friday/rules/tower-shield.yml`:\n\n```yaml\n{text.ReplaceLineEndings("\n")}```");
            Lines(window, "Tried").Should().Contain("Tower Shield is in rules/tower-shield.yml, line 2.");
            page.Should().Contain("`Tower Shield is in rules/tower-shield.yml, line 2.`");

            text.Should().Contain("AC: { add: 2 }");
            File.WriteAllText(made, text.Replace("AC: { add: 2 }", "AC: { add: 3 }"));
            await window.Read();

            WhatIfs(window).Single().Split('\n').Should().Contain(said => said.TrimStart().StartsWith("AC ") && said.EndsWith(" 20, was 17"));
            page.Should().Contain("the box now says 20 for Borin's `AC`, where his sheet says 17.");
        });
    }

    // A letter that is not UTF-8 would be copied as a sign for no letter: such a file is not copied from.
    [Test]
    public void NoLayerIsMadeLikeOneWhoseFileIsNotUtf8()
    {
        WriteTable();
        File.WriteAllBytes(In("rules/helmet.yml"), [.. "# caf"u8, 0xE9, .. "\nname: Helmet\nsheet:\n  Armor: { add: 1 }"u8]);
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Helmet");

            WhatIfs(window).Should().ContainSingle();
            Likes(window).Should().BeEmpty();

            await window.Like("Great Helm");

            Directory.GetFiles(In("friday/rules")).Should().HaveCount(1);
        });
    }

    // The rules of a table reached through a link are not the table's to write: what is written through it is written where it leads.
    [Test]
    public void NoLayerIsMadeInRulesOfATableReachedThroughALink()
    {
        Write("friday/table.yml", "book: ../rules");
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");
        Write("elsewhere/gauntlets.yml", "name: Gauntlets\nsheet:\n  Armor: { add: 2 }");

        try
        {
            LinkFolder("friday/rules", "elsewhere");
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            Assert.Ignore($"This system lets the tests make no link: {refused.Message}");
        }

        try
        {
            Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
            {
                await window.Read();
                Get<ListBox>(window, "Party").SelectedIndex = 0;
                Try(window, "Helmet");

                WhatIfs(window).Should().ContainSingle();
                Likes(window).Should().BeEmpty();

                await window.Like("Great Helm");

                Directory.GetFiles(In("elsewhere")).Should().HaveCount(1);
            });
        }
        finally
        {
            // The link is taken away here, and not the folder it leads to, as in the test of a character reached through one.
            if (OperatingSystem.IsWindows() && Directory.Exists(In("friday/rules")))
                Directory.Delete(In("friday/rules"));
        }

        Directory.GetFiles(In("elsewhere")).Should().HaveCount(1, "the link is taken away, and the folder it led to is whole");
    }

    [Test]
    public void LineOfALayerMadeOpensItsFileAtItsLineInTheEditor()
    {
        var opened = new List<(string File, long Line)>();
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nvalues:\n  Grit: 1\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")], (file, line) => opened.Add((file, line)), null), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            Try(window, "Helmet");
            await window.Like("Great Helm");

            var written = Get<StackPanel>(window, "Tried").Children.OfType<HyperlinkButton>().Single();
            Said(written).Should().Be("Great Helm is in rules/great-helm.yml, line 2.");

            written.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });

        opened.Should().Equal((Path.GetFullPath(In("friday/rules/great-helm.yml")), 2L));
    }

    // The buttons that give what is tried to the character picked.
    private static List<Button> Gives(StudioWindow window) =>
        window.GetLogicalDescendants().OfType<Button>().Where(button => button.Name == "Give").ToList();

    // A number of the book is raised at the table: under the step of the book that says at least 16, a number and a button.
    // The first click writes nothing and says what each sheet of the party would say. The second writes a layer in a file
    // of its own, named after the layer of the book, and its name after what a layer of the table brings.
    [Test]
    public void NumberOfTheBookIsRaisedAtTheTableInAFileOfItsOwnThatALayerOfTheTableBrings()
    {
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");

            // The button waits for a number that raises: the book says 16.
            var raise = Raises(window).Should().ContainSingle().Subject;
            raise.Content.Should().Be("Raise it at this table");
            raise.IsEnabled.Should().BeFalse();
            Get<TextBox>(window, "RaiseTo").Text = "16";
            raise.IsEnabled.Should().BeFalse();
            Get<TextBox>(window, "RaiseTo").Text = "a lot";
            raise.IsEnabled.Should().BeFalse();
            Get<TextBox>(window, "RaiseTo").Text = "17";
            raise.IsEnabled.Should().BeTrue();
            // One layer of the table is on the character: there is nothing to pick.
            Get<ComboBox>(window, "RaisedBy").IsVisible.Should().BeFalse();

            Click(raise);

            Get<TextBlock>(window, "WouldRaise").Text.Should().Be(
                "Mail at this table would be in rules/mail.yml, and Friday Table would bring it.\n" +
                "cy.yml\n  Values\n    Guard  17, was 16\n" +
                "No other sheet of the party changes.");
            File.Exists(In("friday/rules/mail.yml")).Should().BeFalse();
            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().NotContain("brings");
            Get<TextBox>(window, "RaiseTo").Text.Should().Be("17");

            Get<Button>(window, "WriteRaise").Content.Should().Be("Write it");
            await window.WriteRaise();

            File.ReadAllText(In("friday/rules/mail.yml")).Should().Be(
                "# Raised at this table: Mail says 16 in mail.yml.\nname: Mail at this table\nwith:\n  Mail:\n    sheet:\n      Guard: { at_least: 17 }\n");
            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().Be(
                "# The house rules of Friday.\nname: Friday Table\nbrings: [Mail at this table]\nabout:\n  Kind: house\n");
            Lines(window, "Why").Should().Contain("Mail at this table is in rules/mail.yml, line 6.")
                .And.Contain("Friday Table brings it: rules/house-rules.yml, line 3.");
            Directory.GetFiles(In("friday/rules")).Select(Path.GetFileName).Should().BeEquivalentTo("house-rules.yml", "mail.yml");

            // The sheet is read again with it: both numbers are steps, and the one of the table wins.
            Rows(window).Should().Contain("Guard  17, was 16");
            Lines(window, "Why").Should().Contain(line => line!.StartsWith("Mail at this table with Mail") && line.EndsWith("at least 17"));
            window.GetLogicalDescendants().OfType<TextBlock>().Should().NotContain(text => text.Name == "WouldRaise");
            Get<TextBox>(window, "RaiseTo").Text.Should().BeEmpty();
            // The layer that was written came with the house rules: it is no layer the character lists, and none to bring the next raise.
            Get<ComboBox>(window, "RaisedBy").Items.Should().Equal("Friday Table");

            // The book is as it was, and so are the characters.
            Directory.GetFiles(In("rules")).Should().HaveCount(3);
            File.ReadAllText(In("rules/mail.yml")).Should().Be("name: Mail\nsheet:\n  Guard: { at_least: 16 }\n");
            File.ReadAllText(In("friday/party/cy.yml")).Should().Be("base: Base\nabout:\n  Name: Cy\nlayers: [Mail, Friday Table]");

            // A second raise of the same layer is for the file to say: the number is there to change.
            Get<TextBox>(window, "RaiseTo").Text = "18";
            Click(Raises(window).Single());

            Lines(window, "Why").Should().Contain("Nothing is written: Mail at this table raises it already. Change the number in its file.");
            window.GetLogicalDescendants().OfType<Button>().Should().NotContain(button => button.Name == "WriteRaise");
        });
    }

    // Enter in the number is the first click.
    [Test]
    public void EnterInTheNumberSaysWhatTheRaiseWouldChange()
    {
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");

            // Only what was said is written: with a number typed and nothing said yet, nothing is.
            Get<TextBox>(window, "RaiseTo").Text = "18.5";
            await window.WriteRaise();

            Directory.GetFiles(In("friday/rules")).Should().ContainSingle();

            var to = Get<TextBox>(window, "RaiseTo");
            to.Text.Should().Be("18.5");
            to.Focus();
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

            Get<TextBlock>(window, "WouldRaise").Text.Should().Contain("    Guard  18.5, was 16\n");
            File.Exists(In("friday/rules/mail.yml")).Should().BeFalse();

            // Another number typed takes away what was said of the first.
            Get<TextBox>(window, "RaiseTo").Text = "19";

            window.GetLogicalDescendants().OfType<TextBlock>().Should().NotContain(text => text.Name == "WouldRaise");
            window.GetLogicalDescendants().OfType<Button>().Should().NotContain(button => button.Name == "WriteRaise");
        });
    }

    // Every character of the party that would say something else is said, and a character on show that the raise changes
    // nothing for says so too: one with the layer of the book and no layer of the table that brings.
    [Test]
    public void RaiseSaysWhatEachSheetOfThePartyWouldSay()
    {
        WriteMail();
        Write("friday/party/eli.yml", "base: Base\nlayers: [Friday Table, Mail, Helmet]\n");
        Write("friday/party/fay.yml", "base: Base\nlayers: [Mail]\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 2;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "20";
            Click(Raises(window).Single());

            Get<TextBlock>(window, "WouldRaise").Text.Should().Be(
                "Mail at this table would be in rules/mail.yml, and Friday Table would bring it.\n" +
                "cy.yml\n  Values\n    Guard  20, was 16\n" +
                "eli.yml\n  Values\n    Guard  20, was 16\n" +
                "No other sheet of the party changes.");

            // Fay has the mail of the book and no layer of the table: nothing brings her the raise, so nothing is offered on her sheet.
            Get<ListBox>(window, "Party").SelectedIndex = 3;
            Pick(window, "Guard");

            Raises(window).Should().BeEmpty();
        });
    }

    // With two layers of the table on the character, one is picked to bring the raise: the one most of the party has, until another is picked.
    [Test]
    public void LayerOfTheTableThatBringsTheRaiseIsPickedWhenTheCharacterHasTwo()
    {
        WriteMail();
        Write("friday/rules/gauntlets.yml", "name: Gauntlets\nsheet:\n  Armor: { add: 2 }\n");
        Write("friday/party/cy.yml", "base: Base\nabout:\n  Name: Cy\nlayers: [Mail, Gauntlets, Friday Table]");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");

            var by = Get<ComboBox>(window, "RaisedBy");
            by.IsVisible.Should().BeTrue();
            by.Items.Should().Equal("Gauntlets", "Friday Table");
            by.SelectedItem.Should().Be("Friday Table");

            by.SelectedItem = "Gauntlets";
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());

            // Dee has the house rules and no gauntlets, and no mail either way.
            Get<TextBlock>(window, "WouldRaise").Text.Should().StartWith(
                "Mail at this table would be in rules/mail.yml, and Gauntlets would bring it.\ncy.yml\n");
            Get<ComboBox>(window, "RaisedBy").SelectedItem.Should().Be("Gauntlets");

            await window.WriteRaise();

            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().Be("name: Gauntlets\nbrings: [Mail at this table]\nsheet:\n  Armor: { add: 2 }\n");
            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().NotContain("brings");
            Lines(window, "Why").Should().Contain("Gauntlets brings it: rules/gauntlets.yml, line 2.");
        });
    }

    // The button is under a number the book wrote as an at_least, with no if: there a second number cannot count twice,
    // and the higher of the two wins. An add would stack, and a step of the table is the table's to change in its file.
    [Test]
    public void RaiseIsOfferedOnlyUnderAnAtLeastTheBookWroteWithNoCondition()
    {
        WriteMail();
        Write("rules/cloak.yml", "name: Cloak\nsheet:\n  Guard: { at_least: 12, if: Grit > 0 }\n---\n" +
            "name: Squire\nlevels:\n  1:\n    sheet:\n      Guard: { at_least: 11 }\n---\n" +
            "name: Buckler\nwith:\n  Mail:\n    sheet:\n      Guard: { at_least: 13 }\n");
        Write("friday/rules/house-rules.yml", "name: Friday Table\nsheet:\n  Guard: { at_least: 14 }\n");
        Write("friday/party/cy.yml", "base: Base\nvalues:\n  Grit: 1\nlayers: [Mail, Cloak, Squire 1, Buckler, Helmet, Friday Table]");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");

            // Of the five steps, two are the book's to raise: the mail, and the first level of the squire, which is a layer.
            Lines(window, "Why").Where(line => line!.Contains("at least")).Should().HaveCount(5);
            Raises(window).Select(ToolTip.GetTip).Should().Equal(
                "Writes a layer that raises what Mail says, in a file of its own in the rules of the table",
                "Writes a layer that raises what Squire 1 says, in a file of its own in the rules of the table");

            // A bare formula and an add are no at_least.
            Pick(window, "Armor");

            Lines(window, "Why").Should().Contain(line => line!.StartsWith("Helmet"));
            Raises(window).Should().BeEmpty();
        });
    }

    // Started on a rulebook that is no table, the window writes nothing, and offers no raise.
    [Test]
    public void NoRaiseIsOfferedInARulebookThatIsNoTable()
    {
        Write("rules/mail.yml", "name: Mail\nsheet:\n  Guard: { at_least: 16 }\n");
        Write("party/ada.yml", "base: Base\nlayers: [Mail]");

        OnScreen(async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");

            Lines(window, "Why").Should().Contain(line => line!.StartsWith("Mail"));
            Raises(window).Should().BeEmpty();

            await window.WriteRaise();

            Directory.GetFiles(In("rules")).Should().HaveCount(3);
        });
    }

    // What is refused is said, and nothing is written: a file of that name that is there, and a layer of that name in the rules.
    [TestCase("friday/rules/mail.yml", "name: Chain Shirt\n", "mail.yml is there already in the rules of the table.")]
    [TestCase("friday/rules/other.yml", "name: Mail at this table\n",
        "the rules have a layer named Mail at this table, and cy.yml does not have it. Write that name after what Friday Table brings, in its file.")]
    public void NoRaiseIsWrittenThatIsRefused(string file, string text, string refused)
    {
        WriteMail();
        Write(file, text);

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";

            var before = Directory.GetFiles(In("friday/rules")).ToDictionary(rule => rule, File.ReadAllText);
            Click(Raises(window).Single());

            Lines(window, "Why").Should().Contain($"Nothing is written: {refused}");
            window.GetLogicalDescendants().OfType<Button>().Should().NotContain(button => button.Name == "WriteRaise");

            await window.WriteRaise();

            Directory.GetFiles(In("friday/rules")).ToDictionary(rule => rule, File.ReadAllText).Should().Equal(before);
        });
    }

    // A layer of the table brings a raise when one name can be added to those it brings. One that brings in a way
    // the window adds no name to is no layer to bring it, at the click as when the steps are shown: the row is gone, and nothing is written.
    [Test]
    public void NoRaiseIsBroughtByALayerWrittenInAWayOneNameIsNotAddedTo()
    {
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";

            // Saved since the window showed the steps.
            Write("friday/rules/house-rules.yml", "name: Friday Table\nbrings:\n  - [Helmet]\n");
            Click(Raises(window).Single());

            Raises(window).Should().BeEmpty();

            await window.WriteRaise();

            Directory.GetFiles(In("friday/rules")).Should().ContainSingle();
            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().Be("name: Friday Table\nbrings:\n  - [Helmet]\n");
        });
    }

    // The rule files are read again at the second click. One saved between the two clicks with a layer of the name the window
    // writes is in the way, as it would have been at the first: nothing is written, and the layer of the table brings nothing more.
    [Test]
    public void NoRaiseIsWrittenOverALayerOfItsNameSavedSinceItWasSaid()
    {
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());
            Write("friday/rules/other.yml", "name: Mail at this table\n");

            await window.WriteRaise();

            Directory.GetFiles(In("friday/rules")).Select(Path.GetFileName).Should().BeEquivalentTo("house-rules.yml", "other.yml");
            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().NotContain("brings");
            Lines(window, "Why").Should().Contain(
                "Nothing is written: the rules have a layer named Mail at this table, and cy.yml does not have it. Write that name after what Friday Table brings, in its file.");
        });
    }

    // And one saved with a mistake leaves the window with the sheets as they were before, which are not those of the files:
    // what the raise would change is not known, and nothing is written.
    [Test]
    public void NoRaiseIsWrittenWhileTheFilesDoNotRead()
    {
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());
            Write("friday/rules/other.yml", "name: Friday Table\n");

            await window.WriteRaise();

            Directory.GetFiles(In("friday/rules")).Select(Path.GetFileName).Should().BeEquivalentTo("house-rules.yml", "other.yml");
            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().NotContain("brings");
            Lines(window, "Why").Should().Contain("Nothing is written: the files do not read as they are, and what the raise would change is not known.");
        });
    }

    // The file of the layer that brings is written as a person would have typed in it: what was saved in it between the two clicks stays,
    // and a file another program has open is not written, nor is the file of the raise then.
    [Test]
    public void RaiseKeepsWhatWasSavedInTheFileOfTheLayerThatBringsAndLeavesAFileThatIsHeld()
    {
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());

            using (new FileStream(In("friday/rules/house-rules.yml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                await window.WriteRaise();

                File.Exists(In("friday/rules/mail.yml")).Should().BeFalse();
                Lines(window, "Why").Should().Contain(line => line!.StartsWith("Nothing is written: "));
            }

            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());
            // Saved since the click, and not read by the window yet. It changes the sheets, and nothing of what the raise does to them:
            // the window reads it at the click, and the raise is what was said.
            Write("friday/rules/house-rules.yml",
                "# The house rules of Friday.\n# Since the spring.\nname: Friday Table\nabout:\n  Kind: house\nsheet:\n  Grit: { add: 1 }\n");

            await window.WriteRaise();

            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().Be(
                "# The house rules of Friday.\n# Since the spring.\nname: Friday Table\nbrings: [Mail at this table]\nabout:\n  Kind: house\nsheet:\n  Grit: { add: 1 }\n");
            File.Exists(In("friday/rules/mail.yml")).Should().BeTrue();
            Rows(window).Should().Contain("Guard  17, was 16");
        });
    }

    // Only what was said is written. The files are read again at the second click, the characters with them:
    // one saved since the first click, which the window has not read yet, has the raise change a sheet that was not said.
    // Nothing is written, the raise is said as it is now, and the next click writes it.
    [Test]
    public void NoRaiseIsWrittenThatIsNotWhatWasSaid()
    {
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());

            Get<TextBlock>(window, "WouldRaise").Text.Should().NotContain("dee.yml");

            // Dee puts the mail on, and the window has not read it yet.
            Write("friday/party/dee.yml", "base: Base\nlayers: [Mail, Friday Table]\n");

            await window.WriteRaise();

            Directory.GetFiles(In("friday/rules")).Should().ContainSingle();
            Lines(window, "Why").Should().Contain("Nothing is written yet: a file was saved since, and this is what the raise would change now.");
            Get<TextBlock>(window, "WouldRaise").Text.Should().Be(
                "Mail at this table would be in rules/mail.yml, and Friday Table would bring it.\ncy.yml\n  Values\n    Guard  17, was 16\ndee.yml\n  Values\n    Guard  17, was 16");

            await window.WriteRaise();

            File.Exists(In("friday/rules/mail.yml")).Should().BeTrue();
            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().Contain("brings: [Mail at this table]");
        });
    }

    // A character that does not read as it is has no sheet to say a change of: the raise waits for it to be mended.
    [Test]
    public void NoRaiseIsWrittenWhileACharacterOfThePartyDoesNotRead()
    {
        WriteMail();
        Write("friday/party/dee.yml", "base: Missing\n");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());

            Lines(window, "Why").Should().Contain(
                "Nothing is written: dee.yml does not read as it is, so what it would say with the raise is not known. Mend it first.");
            window.GetLogicalDescendants().OfType<Button>().Should().NotContain(button => button.Name == "WriteRaise");

            await window.WriteRaise();

            Directory.GetFiles(In("friday/rules")).Should().ContainSingle();
        });
    }

    // What a raise would change is said under one step at a time: a number typed under another step takes it away,
    // with the button that would have written it.
    [Test]
    public void RaiseSaidUnderOneStepIsGoneWhenANumberIsTypedUnderAnother()
    {
        WriteMail();
        Write("rules/squire.yml", "name: Squire\nlevels:\n  1:\n    sheet:\n      Guard: { at_least: 11 }\n");
        Write("friday/party/cy.yml", "base: Base\nlayers: [Mail, Squire 1, Friday Table]");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");

            List<TextBox> Numbers() => [.. window.GetLogicalDescendants().OfType<TextBox>().Where(box => box.Name == "RaiseTo")];
            Numbers().Should().HaveCount(2);
            Numbers()[0].Text = "17";
            Click(Raises(window)[0]);

            Get<TextBlock>(window, "WouldRaise").Text.Should().StartWith("Mail at this table would be in rules/mail.yml");

            Numbers()[1].Text = "12";

            window.GetLogicalDescendants().OfType<TextBlock>().Should().NotContain(text => text.Name == "WouldRaise");
            window.GetLogicalDescendants().OfType<Button>().Should().NotContain(button => button.Name == "WriteRaise");
        });
    }

    // A file can write two levels on one line, between braces: their steps are written at one place, and are told by their layers.
    // The raise is of the level the number is typed under.
    [Test]
    public void RaiseIsOfTheLevelItIsTypedUnderWhenTwoLevelsAreWrittenOnOneLine()
    {
        WriteMail();
        Write("rules/scout.yml", "name: Scout\nlevels: {1: {sheet: {Guard: {at_least: 11}}}, 2: {sheet: {Guard: {at_least: 12}}}}\n");
        Write("friday/party/cy.yml", "base: Base\nlayers: [Scout 1, Scout 2, Friday Table]");

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");

            List<TextBox> Numbers() => [.. window.GetLogicalDescendants().OfType<TextBox>().Where(box => box.Name == "RaiseTo")];
            Numbers().Should().HaveCount(2);
            Numbers()[1].Text = "13";
            Click(Raises(window)[1]);

            Get<TextBlock>(window, "WouldRaise").Text.Should().StartWith("Scout 2 at this table would be in rules/scout-2.yml, and Friday Table would bring it.");
            Numbers().Select(number => number.Text).Should().Equal("", "13");
        });
    }

    // The file of the new layer and the name in the file that brings it are written both, or neither. When the second
    // write fails, as on a disk that is full, the file made a moment before is taken away: nothing brings its layer,
    // and it would stand in the way of the next try.
    [Test]
    public void LayerOfARaiseIsTakenAwayWhenTheNameThatBringsItIsNotWritten()
    {
        var was = "name: Friday Table\nabout:\n  Kind: house\n"u8.ToArray();
        var now = "name: Friday Table\nbrings: [Mail at this table]\nabout:\n  Kind: house\n"u8.ToArray();
        Write("friday/rules/house-rules.yml", "name: Friday Table\nabout:\n  Kind: house\n");
        var disk = new FullDisk(was);

        StudioWindow.WriteBoth(In("friday/rules/mail.yml"), "name: Mail at this table\n", disk, was, now)
            .Should().Be("Nothing is written: There is not enough space on the disk.");

        Directory.GetFiles(In("friday/rules")).Should().ContainSingle();
        disk.ToArray().Should().Equal(was);

        // And with room for both, both are written.
        var whole = new MemoryStream();
        whole.Write(was);

        StudioWindow.WriteBoth(In("friday/rules/mail.yml"), "name: Mail at this table\n", whole, was, now).Should().BeNull();

        File.ReadAllText(In("friday/rules/mail.yml")).Should().Be("name: Mail at this table\n");
        whole.ToArray().Should().Equal(now);
    }

    // What a raise would change is said from the files as they are: a save the window reads has it worked out again.
    [Test]
    public void RaiseThatIsSaidIsSaidAgainAsItIsAfterASave()
    {
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());

            Get<TextBlock>(window, "WouldRaise").Text.Should().NotContain("dee.yml");

            Write("friday/party/dee.yml", "base: Base\nlayers: [Mail, Friday Table]\n");
            await window.Read();

            Get<TextBlock>(window, "WouldRaise").Text.Should().Be(
                "Mail at this table would be in rules/mail.yml, and Friday Table would bring it.\ncy.yml\n  Values\n    Guard  17, was 16\ndee.yml\n  Values\n    Guard  17, was 16");
            Get<TextBox>(window, "RaiseTo").Text.Should().Be("17");

            await window.WriteRaise();

            File.Exists(In("friday/rules/mail.yml")).Should().BeTrue();
        });
    }

    // A letter that is not UTF-8 would be written back as a sign for no letter: such a file is not written.
    [Test]
    public void NoRaiseIsBroughtByALayerWhoseFileIsNotUtf8()
    {
        WriteMail();
        File.WriteAllBytes(In("friday/rules/house-rules.yml"), [.. "name: Friday Table\nabout:\n  Kind: caf"u8, 0xE9, (byte)'\n']);

        Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");

            Raises(window).Should().BeEmpty();

            await window.WriteRaise();

            Directory.GetFiles(In("friday/rules")).Should().ContainSingle();
        });
    }

    // What a link leads out of the table is not the table's to write: with the rules of the table a link, no raise is offered.
    [Test]
    public void NoRaiseIsOfferedInRulesOfATableReachedThroughALink()
    {
        WriteMail();
        Directory.Move(In("friday/rules"), In("elsewhere"));

        try
        {
            LinkFolder("friday/rules", "elsewhere");
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            Assert.Ignore($"This system lets the tests make no link: {refused.Message}");
        }

        try
        {
            Look(() => new StudioWindow([In("friday"), In("friday/party")]), async window =>
            {
                await window.Read();
                Get<ListBox>(window, "Party").SelectedIndex = 0;
                Pick(window, "Guard");

                Lines(window, "Why").Should().Contain(line => line!.StartsWith("Mail"));
                Raises(window).Should().BeEmpty();
            });
        }
        finally
        {
            Directory.Delete(In("friday/rules"));
        }
    }

    // With an editor, the two lines the raise wrote open their files there.
    [Test]
    public void LinesOfARaiseOpenTheirFilesAtTheirLinesInTheEditor()
    {
        var opened = new List<(string File, long Line)>();
        WriteMail();

        Look(() => new StudioWindow([In("friday"), In("friday/party")], (file, line) => opened.Add((file, line)), null), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());
            await window.WriteRaise();

            var written = Places(window).Where(link => Said(link)!.Contains(" is in ") || Said(link)!.Contains(" brings it")).ToList();
            written.Select(Said).Should().Equal(
                "Mail at this table is in rules/mail.yml, line 6.", "Friday Table brings it: rules/house-rules.yml, line 3.");

            written.ForEach(Click);
        });

        opened.Should().Equal((Path.GetFullPath(In("friday/rules/mail.yml")), 6L), (Path.GetFullPath(In("friday/rules/house-rules.yml")), 3L));
    }

    // The raise of the page of the studio, made with the two clicks the page tells of, at the Friday table of the repository:
    // what the page shows is what the window says and writes.
    [Test]
    public void RaiseOnThePageOfTheStudioIsSaidAndWrittenAsThePageSays()
    {
        var page = File.ReadAllText(Path.Combine(DocsTests.Repository, "docs", "the-studio.md")).ReplaceLineEndings("\n");
        var friday = Path.Combine(DocsTests.Repository, "tables", "friday");

        // A copy of the table, which plays the book of the repository. Between single quotes YAML reads a path as it is,
        // but for a single quote, which is written twice.
        foreach (var file in Directory.GetFiles(friday, "*.yml", SearchOption.AllDirectories))
            Write($"docs/{Path.GetRelativePath(friday, file).Replace('\\', '/')}", File.ReadAllText(file));
        Write("docs/table.yml", $"book: '{Path.Combine(DocsTests.Repository, "rules", "dnd5e").Replace("'", "''")}'");

        Look(() => new StudioWindow([In("docs"), In("docs/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "ArmorBase");

            var raise = Raises(window).Single(button => $"{ToolTip.GetTip(button)}".Contains(" what Chain Mail says"));
            ((StackPanel)raise.Parent!).Children.OfType<TextBox>().Single().Text = "17";
            Click(raise);

            page.Should().Contain($"```\n{Get<TextBlock>(window, "WouldRaise").Text}\n```");

            await window.WriteRaise();

            var made = File.ReadAllText(In("docs/rules/chain-mail.yml")).ReplaceLineEndings("\n");
            page.Should().Contain($"`tables/friday/rules/chain-mail.yml`:\n\n```yaml\n{made}```");

            // The page shows the file of the house rules down to the line after the new one.
            var brought = File.ReadAllText(In("docs/rules/house-rules.yml")).ReplaceLineEndings("\n").Split('\n');
            brought[..3].Should().EndWith("brings: [Chain Mail at this table]");
            page.Should().Contain($"```yaml\n{string.Join("\n", brought[..5])}\n```");

            foreach (var said in new[] { "Chain Mail at this table is in rules/chain-mail.yml, line 6.", "Friday Table brings it: rules/house-rules.yml, line 3." })
            {
                Lines(window, "Why").Should().Contain(said);
                page.Should().Contain($"`{said}`");
            }

            Rows(window).Should().Contain(row => row.StartsWith("ArmorBase ") && row.EndsWith(" 17, was 16"));

            // And a second raise of the chain mail is for the file to say.
            raise = Raises(window).Single(button => $"{ToolTip.GetTip(button)}".Contains(" what Chain Mail says"));
            ((StackPanel)raise.Parent!).Children.OfType<TextBox>().Single().Text = "18";
            Click(raise);

            var already = "Nothing is written: Chain Mail at this table raises it already. Change the number in its file.";
            Lines(window, "Why").Should().Contain(already);
            page.Should().Contain($"`{already}`");

            Pick(window, "AC");
            Rows(window).Should().Contain(row => row.StartsWith("AC ") && row.EndsWith(" 18, was 17"));
        });
    }

    private static List<Button> Raises(StudioWindow window) =>
        window.GetLogicalDescendants().OfType<Button>().Where(button => button.Name == "Raise").ToList();

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    // Picks a value of the sheet on show by its name: its steps are shown.
    private static void Pick(StudioWindow window, string value)
    {
        var values = Get<ListBox>(window, "Values");
        values.SelectedItem = values.Items.Single(row => $"{row}".StartsWith($"{value} "));
    }

    // The table of Friday with a number of the book to raise: the mail of the book guards at least 16.
    // Cy wears it, and Cy and Dee have the layer of the house rules of the table.
    private void WriteMail()
    {
        Write("rules/mail.yml", "name: Mail\nsheet:\n  Guard: { at_least: 16 }\n");
        Write("friday/table.yml", "book: ../rules");
        Write("friday/rules/house-rules.yml", "# The house rules of Friday.\nname: Friday Table\nabout:\n  Kind: house\n");
        Write("friday/party/cy.yml", "base: Base\nabout:\n  Name: Cy\nlayers: [Mail, Friday Table]");
        Write("friday/party/dee.yml", "base: Base\nlayers: [Friday Table]\n");
    }

    // The folder friday is a table that plays the rules of the folder, with a rule and a character of its own.
    private void WriteTable()
    {
        Write("friday/table.yml", "book: ../rules");
        Write("friday/rules/gauntlets.yml", "name: Gauntlets\nsheet:\n  Armor: { add: 2 }");
        Write("friday/party/cy.yml", "base: Base\nabout:\n  Name: Cy\nlayers: [Helmet, Gauntlets]");
    }

    private const string Gauntlets = "name: Gauntlets\nsheet:\n  Armor: { add: 2 }";

    // The window on the table of Friday and its party.
    private void AtFriday(Func<StudioWindow, Task> look, Action<string, long>? open = null) =>
        Look(() => new StudioWindow([In("friday"), In("friday/party")], open), look);

    // The links that open a file of the table in the editor of the window, in a pane.
    private static List<HyperlinkButton> EditHeres(StudioWindow window, string pane) =>
        Get<StackPanel>(window, pane).GetLogicalDescendants().OfType<HyperlinkButton>().Where(link => link.Name == "EditHere").ToList();

    private static string? EditorSays(StudioWindow window) => Get<TextBlock>(window, "EditorSays").Text;

    // The editor of the window: a file of the table is opened from the list above the characters, changed, and saved.
    [Test]
    public void FileOfTheTableIsOpenedInTheEditorOfTheWindowAndSavedFromIt()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            var files = Get<ComboBox>(window, "EditFile");
            var editor = Get<TextBox>(window, "Editor");

            // The rule files of the table, then its characters: no file of the book, and not the file of the table.
            files.IsEffectivelyVisible.Should().BeTrue();
            files.Items.Select(file => $"{file}").Should().Equal("rules/gauntlets.yml", "party/cy.yml");
            editor.IsEffectivelyVisible.Should().BeFalse("no file is opened yet");

            files.SelectedItem = "rules/gauntlets.yml";

            editor.IsEffectivelyVisible.Should().BeTrue();
            editor.Text.Should().Be(Gauntlets);
            Get<TextBlock>(window, "EditorFile").Text.Should().Be("rules/gauntlets.yml");
            Get<Button>(window, "EditorSave").IsEnabled.Should().BeFalse("nothing is typed");
            Get<Button>(window, "EditorOut").IsEffectivelyVisible.Should().BeFalse("the window was given no editor of the machine");

            editor.Text = "name: Gauntlets\nsheet:\n  Armor: { add: 3 }";

            Get<TextBlock>(window, "EditorFile").Text.Should().Be("rules/gauntlets.yml, not saved");
            Get<Button>(window, "EditorSave").IsEnabled.Should().BeTrue();
            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().Be(Gauntlets, "nothing is written until it is saved");

            Click(Get<Button>(window, "EditorSave"));
            await Until(() => Rows(window).Contains("Armor  14, was 13"));

            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().Be("name: Gauntlets\nsheet:\n  Armor: { add: 3 }");
            Get<TextBlock>(window, "EditorFile").Text.Should().Be("rules/gauntlets.yml");
            EditorSays(window).Should().Be("Saved.");
            Get<Button>(window, "EditorSave").IsEnabled.Should().BeFalse();

            // The file of a character of the table is opened the same way, in place of the other.
            files.SelectedItem = "party/cy.yml";
            editor.Text.Should().StartWith("base: Base\n");
            EditorSays(window).Should().BeEmpty();

            Click(Get<Button>(window, "EditorClose"));
            editor.IsEffectivelyVisible.Should().BeFalse();
            files.SelectedItem.Should().BeNull();
        });
    }

    // Next to the place of what a file of the table writes, a link opens that file in the editor of the window, at the line.
    // The place itself still opens the editor of the machine, and what the book writes has no such link.
    [Test]
    public void EditHereNextToAPlaceOpensTheFileOfTheTableAtItsLineInTheEditorOfTheWindow()
    {
        var opened = new List<(string File, long Line)>();
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            Pick(window, "Armor");

            // Three steps, of the base and of the helmet of the book, and of the gauntlets of the table: one link.
            Places(window).Select(Said).Should().Equal("../rules/base.yml, line 4", "../rules/helmet.yml, line 3", "rules/gauntlets.yml, line 3");
            var here = EditHeres(window, "Why").Single();
            AutomationProperties.GetName(here).Should().Be("Edit rules/gauntlets.yml, line 3 here");

            Click(here);

            var editor = Get<TextBox>(window, "Editor");
            editor.Text.Should().Be(Gauntlets);
            editor.CaretIndex.Should().Be("name: Gauntlets\nsheet:\n".Length);
            editor.IsFocused.Should().BeTrue();
            Get<TextBlock>(window, "EditorLine").Text.Should().Be("line 3");
            Get<ComboBox>(window, "EditFile").SelectedItem.Should().Be("rules/gauntlets.yml");
            opened.Should().BeEmpty("the link opens the editor of the window");

            // The layer has its link too, to the line of its name: the file is open already, and only the cursor moves.
            Click(EditHeres(window, "Layers").Single());
            Get<TextBlock>(window, "EditorLine").Text.Should().Be("line 1");

            // The place opens the editor of the machine, as before. So does the button of the editor of the window, at the line of the cursor.
            Click(Places(window)[2]);
            editor.CaretIndex = Gauntlets.IndexOf("sheet", StringComparison.Ordinal);
            Click(Get<Button>(window, "EditorOut"));

            var file = Path.GetFullPath(In("friday/rules/gauntlets.yml"));
            opened.Should().Equal((file, 3L), (file, 2L));
        }, (file, line) => opened.Add((file, line)));
    }

    // A place that a file no longer has, as when lines were taken out of it since it was read, is its last line.
    [Test]
    public void LineTheFileNoLongerHasIsItsLastOneInTheEditor()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();

            window.Edit(In("friday/rules/gauntlets.yml"), 40);

            Get<TextBox>(window, "Editor").CaretIndex.Should().Be("name: Gauntlets\nsheet:\n".Length);
            Get<TextBlock>(window, "EditorLine").Text.Should().Be("line 3");
        });
    }

    // The book is not the table's to change, and a rulebook that is no table has no file the window writes in.
    [Test]
    public void NoFileOfTheBookNorOfARulebookThatIsNoTableIsEdited()
    {
        WriteTable();

        OnScreen(async window =>
        {
            await window.Read();
            Pick(window, "Armor");

            Get<ComboBox>(window, "EditFile").IsEffectivelyVisible.Should().BeFalse();
            window.GetLogicalDescendants().OfType<HyperlinkButton>().Should().NotContain(link => link.Name == "EditHere");

            window.Edit(In("rules/helmet.yml"));

            Get<TextBox>(window, "Editor").IsEffectivelyVisible.Should().BeFalse();
            EditorSays(window).Should().Be("helmet.yml is not a file of a table that the window writes in.");

            // What it said goes with the editor.
            Click(Get<Button>(window, "EditorClose"));
            Get<TextBlock>(window, "EditorSays").IsEffectivelyVisible.Should().BeFalse();
        });

        Look(() => new StudioWindow([In("friday"), In("friday/party"), In("party")]), async window =>
        {
            await window.Read();

            // The characters kept outside the folder of the table are not listed.
            Get<ComboBox>(window, "EditFile").Items.Select(file => $"{file}").Should().Equal("rules/gauntlets.yml", "party/cy.yml");

            window.Edit(In("rules/helmet.yml"));
            EditorSays(window).Should().Be("../rules/helmet.yml is not a file of a table that the window writes in.");

            window.Edit(In("party/ada.yml"));
            EditorSays(window).Should().Be("../party/ada.yml is not a file of a table that the window writes in.");
            Get<TextBox>(window, "Editor").IsEffectivelyVisible.Should().BeFalse();
        });
    }

    // What is typed and not saved is not let go of: not for another file, not when the editor or the window is closed,
    // and not for other folders. It is saved or discarded first.
    [Test]
    public void TextThatIsNotSavedIsNotLetGoOf()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            var files = Get<ComboBox>(window, "EditFile");
            var editor = Get<TextBox>(window, "Editor");
            files.SelectedItem = "rules/gauntlets.yml";
            editor.Text = "name: Gauntlets\n# typed";
            const string notSaved = "rules/gauntlets.yml is not saved. Save it, or discard what you typed.";

            files.SelectedItem = "party/cy.yml";

            EditorSays(window).Should().Be(notSaved);
            editor.Text.Should().Be("name: Gauntlets\n# typed");
            files.SelectedItem.Should().Be("rules/gauntlets.yml", "it is still the file that is open");

            // A letter typed takes away what the last click said.
            editor.Text = "name: Gauntlets\n# typed more";
            EditorSays(window).Should().BeEmpty();

            Click(Get<Button>(window, "EditorClose"));
            EditorSays(window).Should().Be(notSaved);
            editor.IsEffectivelyVisible.Should().BeTrue();

            var asked = 0;
            window.PickFolder = _ =>
            {
                asked++;
                return Task.FromResult<string?>(In("rules"));
            };
            await window.OpenFolders();
            asked.Should().Be(0, "no other folder is asked for");

            window.Close();
            window.IsVisible.Should().BeTrue("the window stays open");
            EditorSays(window).Should().Be($"{notSaved} Then close the window.");

            // Discarded, the text is that of the file again, and the editor lets go of it.
            Click(Get<Button>(window, "EditorDiscard"));
            editor.Text.Should().Be(Gauntlets);
            Get<TextBlock>(window, "EditorFile").Text.Should().Be("rules/gauntlets.yml");
            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().Be(Gauntlets);

            files.SelectedItem = "party/cy.yml";
            editor.Text.Should().StartWith("base: Base");
        });
    }

    // The editor follows a save by another program, as the sheets do. But what is typed is not let go of for it,
    // and is not written over it either.
    [Test]
    public void FileSavedByAnotherProgramIsReadAgainInTheEditorAndWhatIsTypedIsNotWrittenOverIt()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            var editor = Get<TextBox>(window, "Editor");
            window.Edit(In("friday/rules/gauntlets.yml"), 3);

            Write("friday/rules/gauntlets.yml", "name: Gauntlets\nsheet:\n  Armor: { add: 4 }");
            await window.Read();

            editor.Text.Should().Be("name: Gauntlets\nsheet:\n  Armor: { add: 4 }");
            Get<TextBlock>(window, "EditorFile").Text.Should().Be("rules/gauntlets.yml");
            Get<TextBlock>(window, "EditorLine").Text.Should().Be("line 3", "the cursor stays where it was");

            editor.Text = "name: Gauntlets\nsheet:\n  Armor: { add: 5 }";
            Write("friday/rules/gauntlets.yml", "name: Gauntlets\nsheet:\n  Armor: { add: 6 }");
            await window.Read();

            const string elsewhere =
                "rules/gauntlets.yml was saved by another program since it was opened here. Discard what you typed to see what it says now.";
            editor.Text.Should().EndWith("{ add: 5 }");
            EditorSays(window).Should().Be(elsewhere);

            await window.SaveEdit();

            EditorSays(window).Should().Be($"Nothing is written: {elsewhere}");
            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().EndWith("{ add: 6 }");
            editor.Text.Should().EndWith("{ add: 5 }", "what is typed is still there to copy");

            window.DiscardEdit();

            editor.Text.Should().EndWith("{ add: 6 }");
            EditorSays(window).Should().BeEmpty();

            // And a file that is deleted is let go of.
            File.Delete(In("friday/rules/gauntlets.yml"));
            await window.Read();

            editor.IsEffectivelyVisible.Should().BeFalse();
            EditorSays(window).Should().Be("rules/gauntlets.yml is gone.");
            Get<ComboBox>(window, "EditFile").Items.Select(file => $"{file}").Should().Equal("party/cy.yml");
        });
    }

    // A file keeps the ends of its lines and the mark it starts with. Tab is two spaces, and Ctrl S saves.
    [Test]
    public void SaveFromTheEditorKeepsTheLineEndingsAndTheMarkOfTheFile()
    {
        WriteTable();
        var text = Gauntlets.Replace("\n", "\r\n");
        var mark = System.Text.Encoding.UTF8.Preamble.ToArray();
        File.WriteAllBytes(In("friday/rules/gauntlets.yml"), [.. mark, .. System.Text.Encoding.UTF8.GetBytes(text)]);

        AtFriday(async window =>
        {
            await window.Read();
            var editor = Get<TextBox>(window, "Editor");
            window.Edit(In("friday/rules/gauntlets.yml"), 3);
            editor.Text.Should().Be(text, "the mark is no letter of the text");
            editor.CaretIndex.Should().Be("name: Gauntlets\r\nsheet:\r\n".Length, "the two signs that end a line of Windows are one end");
            Get<TextBlock>(window, "EditorLine").Text.Should().Be("line 3");

            editor.CaretIndex = text.Length;
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            window.KeyTextInput("# caf\u00e9");

            editor.IsFocused.Should().BeTrue("Tab does not leave the box");
            editor.Text.Should().Be(text + "\r\n  # caf\u00e9");
            Get<TextBlock>(window, "EditorLine").Text.Should().Be("line 4", "the two signs that end a line of Windows are one end");

            window.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.Control);
            window.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.Control);

            EditorSays(window).Should().Be("Saved.");
            File.ReadAllBytes(In("friday/rules/gauntlets.yml")).Should().Equal([.. mark, .. System.Text.Encoding.UTF8.GetBytes(text + "\r\n  # caf\u00e9")]);
        });
    }

    // A file can end its lines as an old Mac did, with the one sign that is not that of Unix. YAML reads it, and a place counts its lines:
    // the editor goes to the line the place says, and a line typed ends as the others do.
    [Test]
    public void FileThatEndsItsLinesAsAnOldMacDidIsOpenedAtItsLineAndKeepsItsLineEndings()
    {
        WriteTable();
        var text = Gauntlets.Replace("\n", "\r");
        File.WriteAllText(In("friday/rules/gauntlets.yml"), text);

        AtFriday(async window =>
        {
            await window.Read();
            Pick(window, "Armor");
            var editor = Get<TextBox>(window, "Editor");
            Lines(window, "Why").Should().Contain("rules/gauntlets.yml, line 3");

            Click(EditHeres(window, "Why").Single());

            editor.Text.Should().Be(text);
            editor.CaretIndex.Should().Be("name: Gauntlets\rsheet:\r".Length);
            Get<TextBlock>(window, "EditorLine").Text.Should().Be("line 3");

            editor.CaretIndex = text.Length;
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyTextInput("# typed");

            editor.Text.Should().Be(text + "\r# typed");
            Get<TextBlock>(window, "EditorLine").Text.Should().Be("line 4");

            await window.SaveEdit();

            EditorSays(window).Should().Be("Saved.");
            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().Be(text + "\r# typed");
        });
    }

    // The window read a letter that is not UTF-8 as a sign for no letter, and would write that sign over it.
    [Test]
    public void FileThatIsNotUtf8IsNotOpenedInTheEditor()
    {
        WriteTable();
        byte[] latin = [.. "name: Gauntlets\n# caf"u8, 0xE9, (byte)'\n'];
        File.WriteAllBytes(In("friday/rules/gauntlets.yml"), latin);

        AtFriday(async window =>
        {
            await window.Read();

            window.Edit(In("friday/rules/gauntlets.yml"));

            Get<TextBox>(window, "Editor").IsEffectivelyVisible.Should().BeFalse();
            EditorSays(window).Should().Be(
                "rules/gauntlets.yml is not written as UTF-8, and a letter of it would be lost. Save the file as UTF-8 to edit it here.");
            File.ReadAllBytes(In("friday/rules/gauntlets.yml")).Should().Equal(latin);
        });
    }

    // Ctrl Z in the second file would put the text of the first in it, for Save to write.
    [Test]
    public void WhatWasTypedInOneFileIsNotUndoneInTheNext()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            var editor = Get<TextBox>(window, "Editor");
            window.Edit(In("friday/rules/gauntlets.yml"));
            editor.CaretIndex = Gauntlets.Length;
            window.KeyTextInput(" # typed");
            editor.Text.Should().Be($"{Gauntlets} # typed");
            await window.SaveEdit();

            window.Edit(In("friday/party/cy.yml"));
            var cy = editor.Text;
            editor.CanUndo.Should().BeFalse();
            editor.Undo();

            editor.Text.Should().Be(cy);

            // What is typed in a file is undone in it.
            window.KeyTextInput("# typed");
            editor.Text.Should().NotBe(cy);
            editor.Undo();
            editor.Text.Should().Be(cy);

            // Nor is it undone in a file that says the same as the one before it:
            // the box forgets what was typed on its own only when the text it is given is another.
            editor.CaretIndex = cy!.Length;
            window.KeyTextInput(" # typed");
            await window.SaveEdit();
            var twin = editor.Text!;
            twin.Should().Be($"{cy} # typed");
            File.WriteAllText(In("friday/party/twin.yml"), twin);

            window.Edit(In("friday/party/twin.yml"));

            Get<TextBlock>(window, "EditorFile").Text.Should().Be("party/twin.yml");
            editor.CanUndo.Should().BeFalse();
            editor.Undo();
            editor.Text.Should().Be(twin);
        });
    }

    // The text is the person's: it is saved with a mistake in it, and the mistake is said, as when another editor saves one.
    [Test]
    public void TextWithAMistakeIsSavedFromTheEditorAndTheMistakeIsSaid()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            window.Edit(In("friday/rules/gauntlets.yml"));
            Get<TextBox>(window, "Editor").Text = "name: Gauntlets\nsheet:\n  Armor: { ad: 3 }";

            await window.SaveEdit();

            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().EndWith("{ ad: 3 }");
            EditorSays(window).Should().Be("Saved. The files do not read as they are: the mistake is at the top of the window.");
            Get<SelectableTextBlock>(window, "Mistakes").Text.Should().Contain("gauntlets.yml").And.EndWith("The sheets are as they were before.");
            Rows(window).Should().Contain("Armor  13");

            // Mended from the same box, the sheets follow.
            Get<TextBox>(window, "Editor").Text = "name: Gauntlets\nsheet:\n  Armor: { add: 3 }";
            await window.SaveEdit();

            EditorSays(window).Should().Be("Saved.");
            Rows(window).Should().Contain("Armor  14, was 13");

            // A mistake in the file of a character is not at the top: the rules read, and it is where the sheet of that one would be.
            window.Edit(In("friday/party/cy.yml"));
            var cy = Get<TextBox>(window, "Editor").Text;
            Get<TextBox>(window, "Editor").Text = "base: Base\nlayers: [No Such Layer]";
            await window.SaveEdit();

            File.ReadAllText(In("friday/party/cy.yml")).Should().EndWith("[No Such Layer]");
            EditorSays(window).Should().Be("Saved. cy.yml has a mistake: it is where its sheet would be.");

            Get<TextBox>(window, "Editor").Text = cy;
            await window.SaveEdit();

            EditorSays(window).Should().Be("Saved.");
        });
    }

    // As for a layer that is given: the folder can be a table no more by the time of the click.
    [Test]
    public void NothingIsSavedFromTheEditorOnceTheFolderIsNoTable()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            window.Edit(In("friday/rules/gauntlets.yml"));
            Get<TextBox>(window, "Editor").Text = "name: Gauntlets\n# typed";
            File.Delete(In("friday/table.yml"));

            await window.SaveEdit();

            EditorSays(window).Should().Be("Nothing is written: rules/gauntlets.yml is no more a file of a table that the window writes in.");
            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().Be(Gauntlets);
            Get<TextBox>(window, "Editor").Text.Should().Be("name: Gauntlets\n# typed", "what is typed is still there to copy");

            // Discarded, the editor is on no file: this one is not the table's to open.
            window.DiscardEdit();
            Get<TextBox>(window, "Editor").IsEffectivelyVisible.Should().BeFalse();
        });
    }

    // A file another program holds is not written, and what is typed stays.
    [Test]
    public void NothingIsSavedFromTheEditorInAFileAnotherProgramHasOpen()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            window.Edit(In("friday/rules/gauntlets.yml"));
            Get<TextBox>(window, "Editor").Text = "name: Gauntlets\n# typed";

            using (new FileStream(In("friday/rules/gauntlets.yml"), FileMode.Open, FileAccess.Read, FileShare.None))
                await window.SaveEdit();

            EditorSays(window).Should().StartWith("Nothing is written: ");
            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().Be(Gauntlets);
            Get<TextBlock>(window, "EditorFile").Text.Should().Be("rules/gauntlets.yml, not saved");

            // Let go of by the other program, it is saved.
            await window.SaveEdit();
            File.ReadAllText(In("friday/rules/gauntlets.yml")).Should().Be("name: Gauntlets\n# typed");
        });
    }

    // A click that writes in a file leaves it alone while the editor has text of it that is not saved:
    // what is typed is not in the file yet, and a line written under it would stand in the way of saving it.
    [Test]
    public void LayerIsNotGivenToAFileWithTextInTheEditorThatIsNotSaved()
    {
        WriteTable();
        Write("friday/party/dee.yml", "base: Base\nlayers: [Helmet]\n");

        AtFriday(async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;
            window.Edit(In("friday/party/dee.yml"));
            Get<TextBox>(window, "Editor").Text = "base: Base\nlayers: [Helmet]\n# typed\n";
            Try(window, "Gauntlets");

            await window.Give();

            Lines(window, "Tried").Should().Contain(
                "Nothing is written: party/dee.yml has text in the editor that is not saved. Save it, or discard what you typed.");
            File.ReadAllText(In("friday/party/dee.yml")).Should().Be("base: Base\nlayers: [Helmet]\n");

            // Saved, the layer is given under what was typed, and the editor follows the file.
            await window.SaveEdit();
            await window.Give();

            File.ReadAllText(In("friday/party/dee.yml")).Should().Be("base: Base\nlayers: [Helmet, Gauntlets]\n# typed\n");
            Get<TextBox>(window, "Editor").Text.Should().Be("base: Base\nlayers: [Helmet, Gauntlets]\n# typed\n");
        });
    }

    [Test]
    public void NoRaiseIsWrittenWhileTheFileOfTheLayerThatBringsHasTextThatIsNotSaved()
    {
        WriteMail();

        AtFriday(async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Guard");
            Get<TextBox>(window, "RaiseTo").Text = "17";
            Click(Raises(window).Single());
            window.Edit(In("friday/rules/house-rules.yml"));
            Get<TextBox>(window, "Editor").Text += "# typed\n";

            await window.WriteRaise();

            Lines(window, "Why").Should().Contain(
                "Nothing is written: rules/house-rules.yml has text in the editor that is not saved. Save it, or discard what you typed.");
            File.Exists(In("friday/rules/mail.yml")).Should().BeFalse();
            File.ReadAllText(In("friday/rules/house-rules.yml")).Should().NotContain("brings");

            window.DiscardEdit();
        });
    }

    // What is written through a link is written where the link leads, which can be the book.
    [Test]
    public void NoFileReachedThroughALinkIsEdited()
    {
        WriteTable();
        Directory.Move(In("friday/rules"), In("elsewhere"));

        try
        {
            LinkFolder("friday/rules", "elsewhere");
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            Assert.Ignore($"This system lets the tests make no link: {refused.Message}");
        }

        try
        {
            AtFriday(async window =>
            {
                await window.Read();
                Pick(window, "Armor");

                Lines(window, "Why").Should().Contain(line => line!.Contains("Gauntlets"));
                Get<ComboBox>(window, "EditFile").Items.Select(file => $"{file}").Should().Equal("party/cy.yml");
                window.GetLogicalDescendants().OfType<HyperlinkButton>().Should().NotContain(link => link.Name == "EditHere");

                window.Edit(In("friday/rules/gauntlets.yml"));
                EditorSays(window).Should().Be("rules/gauntlets.yml is not a file of a table that the window writes in.");
            });
        }
        finally
        {
            Directory.Delete(In("friday/rules"));
        }
    }

    // A table can name the rules of its own as its book, and the book is not written: its characters are still the table's.
    [Test]
    public void NoRuleFileIsEditedAtATableWhoseBookIsTheRulesOfItsOwn()
    {
        Write("solo/table.yml", "book: rules");
        Write("solo/rules/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3");
        Write("solo/party/dee.yml", "base: Base\n");

        Look(() => new StudioWindow([In("solo"), In("solo/party")]), async window =>
        {
            await window.Read();
            Pick(window, "Armor");

            Get<ComboBox>(window, "EditFile").Items.Select(file => $"{file}").Should().Equal("party/dee.yml");
            window.GetLogicalDescendants().OfType<HyperlinkButton>().Should().NotContain(link => link.Name == "EditHere");

            window.Edit(In("solo/rules/base.yml"));
            EditorSays(window).Should().Be("rules/base.yml is not a file of a table that the window writes in.");
        });
    }

    // Other folders are another table: the editor lets go of the file of the first, when nothing typed would go with it.
    [Test]
    public void EditorLetsGoOfItsFileWhenOtherFoldersAreOpened()
    {
        WriteTable();

        AtFriday(async window =>
        {
            await window.Read();
            window.Edit(In("friday/rules/gauntlets.yml"));
            window.PickFolder = title => Task.FromResult<string?>(In(title.Contains("rule") ? "rules" : "party"));

            await window.OpenFolders();

            Get<TextBox>(window, "Editor").IsEffectivelyVisible.Should().BeFalse();
            Get<ComboBox>(window, "EditFile").IsEffectivelyVisible.Should().BeFalse("the folder opened is no table");
        });
    }

    // The file edited on the page of the studio, at the Friday table of the repository, with the clicks the page tells of:
    // what the page shows and quotes is what the window says and writes.
    [Test]
    public void FileEditedOnThePageOfTheStudioIsSavedAsThePageSays()
    {
        var page = File.ReadAllText(Path.Combine(DocsTests.Repository, "docs", "the-studio.md")).ReplaceLineEndings("\n");
        var friday = Path.Combine(DocsTests.Repository, "tables", "friday");

        // The steps of the page, each with its line and its place, are those of the table of the repository, which is only read.
        var borin = Party.Load(friday, [Path.Combine(friday, "party")]).Members.Single();
        var (title, lines) = borin.Steps("Initiative");
        var steps = lines.Zip(borin.Formulas("Initiative"), borin.Character!.Sheet.Explain("Initiative"))
            .Select(step => $"  {step.First}\n    {step.Second.Line}\n    {step.Third.At}");
        page.Should().Contain($"{title}\n{string.Join("\n", steps)}   Edit here\n");

        // And the lines of the file the page shows in the editor, down to the one it changes.
        var shown = File.ReadAllLines(Path.Combine(friday, "rules", "gauntlets.yml")).Take(7).ToList();
        shown[^1].Should().Be("  Initiative: { add: 2 }");
        page.Should().Contain(string.Join("\n", shown.Select(line => $"| {line}".PadRight(99) + "|")));

        // A copy of the table, which plays the book of the repository, for the window to write in.
        foreach (var file in Directory.GetFiles(friday, "*.yml", SearchOption.AllDirectories))
            Write($"docs/{Path.GetRelativePath(friday, file).Replace('\\', '/')}", File.ReadAllText(file));
        Write("docs/table.yml", $"book: '{Path.Combine(DocsTests.Repository, "rules", "dnd5e").Replace("'", "''")}'");
        var gauntlets = File.ReadAllText(In("docs/rules/gauntlets.yml"));

        Look(() => new StudioWindow([In("docs"), In("docs/party")]), async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            Pick(window, "Initiative");
            var editor = Get<TextBox>(window, "Editor");
            void Quoted() => page.Should().Contain($"`{EditorSays(window)}`");

            Click(EditHeres(window, "Why").Single());

            page.Should().Contain($"| {Get<TextBlock>(window, "EditorFile").Text}   {Get<TextBlock>(window, "EditorLine").Text} ")
                .And.Contain("with the cursor on line 7");
            Get<ComboBox>(window, "EditFile").PlaceholderText.Should().Be("Edit a file of the table");
            page.Should().Contain("`Edit a file of the table`");
            new[] { "EditorSave", "EditorDiscard", "EditorOut", "EditorClose" }.Select(name => $"[ {Get<Button>(window, name).Content} ]")
                .Should().OnlyContain(button => page.Contains(button));

            editor.Text = editor.Text!.Replace("Initiative: { add: 2 }", "Initiative: { add: 3 }");
            page.Should().Contain($"`{Get<TextBlock>(window, "EditorFile").Text}`");

            await window.SaveEdit();

            EditorSays(window).Should().Be("Saved.");
            Quoted();
            Rows(window).Should().Contain(row => row.StartsWith("Initiative ") && row.EndsWith(" 4, was 3"));
            Lines(window, "Why").Should().Contain("was add 2");
            page.Should().Contain("Borin's `Initiative` is 4, his sheet says it was 3").And.Contain("`was add 2`");

            // What is typed is not let go of for another file.
            editor.Text += "# typed\n";
            window.Edit(In("docs/party/borin.yml"));
            EditorSays(window).Should().EndWith("discard what you typed.");
            Quoted();

            // Nor written over what another program saved.
            File.AppendAllText(In("docs/rules/gauntlets.yml"), "# saved elsewhere\n");
            await window.SaveEdit();
            EditorSays(window).Should().StartWith("Nothing is written: rules/gauntlets.yml was saved by another program");
            Quoted();
            window.DiscardEdit();

            // A mistake is saved, and said.
            editor.Text = editor.Text!.Replace("{ add: 3 }", "{ ad: 3 }");
            await window.SaveEdit();
            EditorSays(window).Should().StartWith("Saved. The files do not read");
            Quoted();
            editor.Text = gauntlets;
            await window.SaveEdit();

            // One in the file of a character is said too, and it is where the sheet of that one would be.
            window.Edit(In("docs/party/borin.yml"));
            var borins = editor.Text;
            editor.Text = "base: No Such Base\n";
            await window.SaveEdit();
            EditorSays(window).Should().StartWith("Saved. borin.yml has a mistake");
            Quoted();
            editor.Text = borins;
            await window.SaveEdit();
            EditorSays(window).Should().Be("Saved.");

            // A layer is not given to a file with text that is not saved.
            window.Edit(In("docs/party/borin.yml"));
            editor.Text += "# typed\n";
            Try(window, "Shield");
            await window.Give();
            var typed = Lines(window, "Tried").Single(line => line!.StartsWith("Nothing is written: "));
            typed.Should().Contain("has text in the editor");
            page.Should().Contain($"`{typed}`");
            window.DiscardEdit();

            // A file deleted while it is open, with text that is not saved and with none.
            window.Edit(In("docs/rules/gauntlets.yml"));
            editor.Text += "# typed\n";
            File.Delete(In("docs/rules/gauntlets.yml"));
            await window.Read();
            EditorSays(window).Should().Contain("is gone, and what you typed");
            Quoted();
            editor.Text.Should().EndWith("# typed\n");
            window.DiscardEdit();
            editor.IsEffectivelyVisible.Should().BeFalse();

            Write("docs/rules/gauntlets.yml", gauntlets);
            await window.Read();
            window.Edit(In("docs/rules/gauntlets.yml"));
            File.Delete(In("docs/rules/gauntlets.yml"));
            await window.Read();
            EditorSays(window).Should().EndWith("is gone.");
            Quoted();

            // A file that is not UTF-8.
            File.WriteAllBytes(In("docs/rules/gauntlets.yml"), [.. "name: Gauntlets of the Brawler\n# caf"u8, 0xE9, (byte)'\n']);
            await window.Read();
            window.Edit(In("docs/rules/gauntlets.yml"));
            EditorSays(window).Should().Contain("is not written as UTF-8");
            Quoted();

            // And a folder that is a table no more.
            Write("docs/rules/gauntlets.yml", gauntlets);
            await window.Read();
            window.Edit(In("docs/rules/gauntlets.yml"));
            editor.Text += "# typed\n";
            File.Delete(In("docs/table.yml"));
            await window.SaveEdit();
            EditorSays(window).Should().Contain("is no more a file of a table");
            Quoted();
            window.DiscardEdit();
        });
    }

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
            "  anyrpg-studio <rulebook folder> <character file or folder ...>\n" +
            "Or open the two folders from here, with Open, above the characters.");
        Get<ListBox>(window, "Party").ItemCount.Should().Be(0);
        Get<TextBlock>(window, "Folders").Text.Should().Be("No folder is open.");

        window.Close();
    }, CancellationToken.None).GetAwaiter().GetResult();

    // The window says the folders it is on, and its button opens two others in their place: it asks for the rules first.
    // A test answers for the person, who would pick each folder in a window of the system.
    [Test]
    public void OpenAsksForTheTwoFoldersAndShowsThemInPlaceOfThoseItHad() => OnScreen(async window =>
    {
        Write("other/rules/base.yml", "name: Base\nsheet:\n  Might: 5");
        Write("other/party/cy.yml", "base: Base\nabout:\n  Name: Cy");
        await window.Read();
        Get<TextBlock>(window, "Folders").Text.Should().Be($"{In("rules")}\n{In("party")}");
        Get<ListBox>(window, "Values").SelectedIndex = 1;
        var asked = new List<string>();
        window.PickFolder = title =>
        {
            asked.Add(title);
            return Task.FromResult<string?>(In(asked.Count == 1 ? "other/rules" : "other/party"));
        };

        Get<Button>(window, "Open").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        // Until they are read the window shows no sheet, and so no list of values.
        await Until(() => Get<ListBox>(window, "Party").ItemCount == 1);
        Rows(window).Should().Equal("Might  5");

        asked.Should().Equal("The folder of the rule files", "The folder of the characters");
        Get<ListBox>(window, "Party").Items.OfType<Member>().Select(member => member.Name).Should().Equal("cy.yml");
        Get<TextBlock>(window, "Folders").Text.Should().Be($"{In("other/rules")}\n{In("other/party")}");

        // Another party is no save: nothing is marked, and the value picked was of the other rules.
        Changed(window).Should().BeNull();
        Lines(window, "Why").Should().Equal("Pick a value of the sheet to see its steps.");

        // The folders it opened are the ones it follows.
        Write("other/rules/base.yml", "name: Base\nsheet:\n  Might: 6");
        await Until(() => Rows(window).Contains("Might  6, was 5"));
    });

    // A person who closes the window of the system without a folder changes nothing: not after the first, and not after the second.
    [Test]
    public void OpenThatIsGivenNoFolderLeavesTheWindowAsItIs() => OnScreen(async window =>
    {
        await window.Read();
        var asked = 0;

        window.PickFolder = _ => Task.FromResult<string?>(null);
        await window.OpenFolders();
        window.PickFolder = _ => Task.FromResult(++asked == 1 ? In("party") : null);
        await window.OpenFolders();

        asked.Should().Be(2, "the characters are asked for once the rules are given");
        Get<ListBox>(window, "Party").Items.OfType<Member>().Select(member => member.Name).Should().Equal("ada.yml", "bo.yml");
        Get<TextBlock>(window, "Folders").Text.Should().Be($"{In("rules")}\n{In("party")}");
    });

    [Test]
    public void WindowStartedWithoutItsPathsOpensThemFromItsButton() => Look(() => new StudioWindow([]), async window =>
    {
        window.PickFolder = title => Task.FromResult<string?>(In(title.Contains("rule") ? "rules" : "party"));

        await window.OpenFolders();

        Get<ListBox>(window, "Party").Items.OfType<Member>().Select(member => member.Name).Should().Equal("ada.yml", "bo.yml");
        Get<SelectableTextBlock>(window, "Mistakes").IsEffectivelyVisible.Should().BeFalse("how to start it is said no more");

        // And it follows them, as when it is started with them.
        Write("rules/base.yml", "name: Base\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 4");
        await Until(() => Rows(window).Contains("Pace   4, was 3"));
    });

    // The rules of the folder opened have a mistake: it is said, and the party of the folders before is not left on show.
    [Test]
    public void OpenOnRulesWithAMistakeSaysItAndShowsNoSheetOfTheFoldersBefore() => OnScreen(async window =>
    {
        Write("other/rules/base.yml", "name: Base\nsheet:\n  Might: { ad: 5 }");
        Write("other/party/cy.yml", "base: Base");
        await window.Read();
        window.PickFolder = title => Task.FromResult<string?>(In(title.Contains("rule") ? "other/rules" : "other/party"));

        await window.OpenFolders();

        Get<ListBox>(window, "Party").ItemCount.Should().Be(0);
        Get<SelectableTextBlock>(window, "Mistakes").Text.Should().Contain("base.yml, line 3").And.NotContain("as they were before");
    });

    [Test]
    public void ClickOnThePlaceOfAStepOpensItsFileAtItsLineInTheEditor()
    {
        var opened = new List<(string File, long Line)>();

        WithEditor((file, line) => opened.Add((file, line)), null, async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Values").SelectedIndex = 1;

            // The places are links now, and no longer among the texts.
            Lines(window, "Why").Should().Equal("Armor 13", "Base    add 12  reads Grit", "Helmet  add 1", "Reads");
            Places(window).Select(Said).Should().Equal("base.yml, line 4", "helmet.yml, line 3");

            Places(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });

        opened.Should().Equal((Path.GetFullPath(In("rules/helmet.yml")), 3));
    }

    // A part joins right after the layer it waited for, wherever that one is: among what the base layer brings, here.
    // So it is with that layer, one step further in, and what the base layer brings after it is still with the base layer.
    [Test]
    public void PartIsWithTheLayerItWaitedFor()
    {
        Write("rules/base.yml", "name: Base\nbrings: [Map, Rope]\nsheet:\n  Grit: 0\n  Armor: 10 + Grit\n  Pace: 3");
        Write("rules/oath.yml", "name: Oath\nwith:\n  Map:\n    brings: [Seal]\n---\nname: Map\n---\nname: Rope\n---\nname: Seal");
        Write("party/ada.yml", "base: Base\nlayers: [Oath]");

        Party.Load(In("rules"), [In("party")]).Members[0].Layers.Should().Equal(
            new Laid(0, "Base", "Base", new("base.yml", 1), 4),
            new Laid(1, "Map", "Base: Map", new("oath.yml", 6), 2),
            new Laid(2, "Oath with Map", "Oath with Map", new("oath.yml", 3), 1),
            new Laid(3, "Seal", "Oath with Map: Seal", new("oath.yml", 10), 0),
            new Laid(1, "Rope", "Base: Rope", new("oath.yml", 8), 0),
            new Laid(0, "Player", "Player", null, 0),
            new Laid(0, "Oath", "Oath", new("oath.yml", 1), 0));
    }

    // Two copies of a layer go by one name. The one that was clicked keeps the keyboard, and not the last of them.
    [Test]
    public void LayerThatWasClickedKeepsTheKeyboardNextToACopyOfIt() => OnScreen(async window =>
    {
        Write("rules/purse.yml", "name: Purse\nstacks: true\nbrings: [Coin]\n---\nname: Coin\nstacks: true");
        Write("party/ada.yml", "base: Base\nlayers: [Purse, Purse]");
        await window.Read();

        Layers(window).Where(row => row!.Contains("Purse")).Should().Equal("+ Purse  1 with it", "+ Purse  1 with it");

        Folds(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        // The copies unfold together, as they are told apart by nothing the list keeps.
        Layers(window).Where(row => row!.Contains("Purse")).Should().Equal("- Purse", "- Purse");
        Folds(window).Select(fold => fold.IsFocused).Should().Equal(true, false);
    });

    // The guide of the test asks for a role, and the scout picked for it brings a spyglass.
    private void WriteGuide()
    {
        Write("rules/guide.yml", "name: Guide\nchoose:\n  Role:\n    pick: 1\n    from: [Scout]\n---\nname: Scout\nbrings: [Spyglass]\n---\nname: Spyglass");
        Write("party/ada.yml", "base: Base\nlayers: [Guide]\npicks:\n  Guide:\n    Role: Scout");
        Write("party/bo.yml", "base: Base\nlayers: [Guide]\npicks:\n  Guide:\n    Role: Scout");
    }

    // What came with a layer is folded under it, and the layer says how many there are. A click on the layer unfolds them.
    [Test]
    public void ClickOnALayerUnfoldsWhatCameWithItAndTheNextFoldsItAgain() => OnScreen(async window =>
    {
        WriteGuide();
        await window.Read();

        Layers(window).Should().Equal("Layers", "  Base", "base.yml, line 1", "  Player", "+ Guide  2 with it", "guide.yml, line 1");

        Folds(window).Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        // The scout is further in, and still folds what came with it.
        Layers(window).Should().Equal(
            "Layers", "  Base", "base.yml, line 1", "  Player", "- Guide", "guide.yml, line 1", "  + Scout  1 with it", "guide.yml, line 7");

        Folds(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Layers(window).Should().EndWith(["  - Scout", "guide.yml, line 7", "      Spyglass", "guide.yml, line 10"]);

        // What is unfolded stays so on the next character, and after a save.
        Get<ListBox>(window, "Party").SelectedIndex = 1;

        Layers(window).Should().EndWith(["  - Scout", "guide.yml, line 7", "      Spyglass", "guide.yml, line 10"]);

        Write("rules/guide.yml", File.ReadAllText(In("rules/guide.yml")).Replace("name: Guide", "# The guide.\nname: Guide"));
        await Until(() => Layers(window).Contains("guide.yml, line 2"));

        Layers(window).Should().EndWith(["  - Scout", "guide.yml, line 8", "      Spyglass", "guide.yml, line 11"]);

        // Folding the guide folds all that came with it.
        Folds(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Layers(window).Should().Equal("Layers", "  Base", "base.yml, line 1", "  Player", "+ Guide  2 with it", "guide.yml, line 2");
    });

    [Test]
    public void ClickOnThePlaceOfALayerOpensItsFileAtItsLine()
    {
        var opened = new List<(string File, long Line)>();
        WriteGuide();

        WithEditor((file, line) => opened.Add((file, line)), null, async window =>
        {
            await window.Read();
            Folds(window).Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            var places = Get<StackPanel>(window, "Layers").Children.OfType<HyperlinkButton>().ToList();
            places.Select(Said).Should().Equal("base.yml, line 1", "guide.yml, line 1", "guide.yml, line 7");

            // The place of a layer further in is further in too.
            places[2].Margin.Left.Should().BeGreaterThan(places[1].Margin.Left);

            places[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });

        opened.Should().Equal((Path.GetFullPath(In("rules/guide.yml")), 7));
    }

    // A feature, a choice still open and a check that fails say where they are written, each under its own lines.
    [Test]
    public void ClickOnThePlaceOfAFeatureAChoiceOrACheckOpensItsFileAtItsLine()
    {
        var opened = new List<(string File, long Line)>();
        Write("rules/guide.yml", """
            name: Guide
            features:
              Sure Foot: Slips on nothing.
              Keen Eye: Sees far.
            checks:
              Grit is at most 1: Grit <= 1
            choose:
              Role:
                pick: 1
                from: [Scout, Envoy]
            ---
            name: Scout
            ---
            name: Envoy
            """);
        Write("party/ada.yml", "base: Base\nabout:\n  Name: Ada\nvalues:\n  Grit: 2\nlayers: [Guide]");

        WithEditor((file, line) => opened.Add((file, line)), null, async window =>
        {
            await window.Read();

            // The place of a choice is with its options, one list further in.
            var sheet = Get<StackPanel>(window, "Sheet").Children;
            var places = Get<StackPanel>(window, "Sheet").GetLogicalDescendants().OfType<HyperlinkButton>().ToList();
            places.Select(Said).Should().Equal("guide.yml, line 3", "guide.yml, line 4", "guide.yml, line 8", "guide.yml, line 6");

            // Each place is right under what it is the place of.
            var keenEye = sheet.OfType<TextBlock>().Single(text => text.Text!.StartsWith("Keen Eye"));
            sheet[sheet.IndexOf(keenEye) + 1].Should().BeSameAs(places[1]);

            foreach (var place in places.Skip(1))
                place.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });

        opened.Should().Equal(
            (Path.GetFullPath(In("rules/guide.yml")), 4), (Path.GetFullPath(In("rules/guide.yml")), 8), (Path.GetFullPath(In("rules/guide.yml")), 6));
    }

    [Test]
    public void ClickOnAMistakeOfTheRulesOpensItsFileAtItsLineInTheEditor()
    {
        var opened = new List<(string File, long Line)>();

        WithEditor((file, line) => opened.Add((file, line)), null, async window =>
        {
            await window.Read();
            Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { ad: 1 }");
            Write("rules/visor.yml", "name: Visor\ncounts: Level");
            await window.Read();

            // Each mistake is a link, and under them is what names no place.
            Mistakes(window).Select(Said).Should().Equal(
                "helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.",
                "visor.yml, line 2: 'counts' goes only next to 'levels'.");
            Get<SelectableTextBlock>(window, "Mistakes").Text.Should().Be("The sheets are as they were before.");

            Mistakes(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            // Mended, the links go with the mistakes.
            Write("rules/helmet.yml", "name: Helmet\nsheet:\n  Armor: { add: 1 }");
            Write("rules/visor.yml", "name: Visor");
            await window.Read();

            Mistakes(window).Should().BeEmpty();
            Get<SelectableTextBlock>(window, "Mistakes").IsEffectivelyVisible.Should().BeFalse();
        });

        opened.Should().Equal((Path.GetFullPath(In("rules/visor.yml")), 2));
    }

    [Test]
    public void ClickOnTheMistakeOfACharacterFileOpensThatFileAtItsLine()
    {
        var opened = new List<(string File, long Line)>();

        WithEditor((file, line) => opened.Add((file, line)), null, async window =>
        {
            Write("party/bo.yml", "base: Base\nlayers: [Helmt]");
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;

            var mistake = Get<StackPanel>(window, "Sheet").Children.OfType<HyperlinkButton>().Single();
            Said(mistake).Should().Be("bo.yml, line 2: 'Helmt' is no layer.");

            mistake.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });

        opened.Should().Equal((Path.GetFullPath(In("party/bo.yml")), 2));
    }

    // Bo rides a horse onto a ferry: the two round his pace two ways, which is found when his sheet is worked out.
    // His file is right: the click goes to the rule that rounds another way.
    [Test]
    public void ClickOnAMistakeOfTheSheetOpensTheRuleFileItBlamesAtItsLine()
    {
        var opened = new List<(string File, long Line)>();
        Write("rules/horse.yml", "name: Horse\nsheet:\n  Pace: { times: 0.5, round: down }");
        Write("rules/ferry.yml", "name: Ferry\nsheet:\n  Pace: { times: 1.5, round: up }");
        Write("party/bo.yml", "base: Base\nlayers: [Horse, Ferry]");

        WithEditor((file, line) => opened.Add((file, line)), null, async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;

            var mistake = Get<StackPanel>(window, "Sheet").Children.OfType<HyperlinkButton>().Single();
            Said(mistake).Should().Be("bo.yml: Horse rounds 'Pace' down and Ferry rounds it up: a value is rounded one way.");

            mistake.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });

        opened.Should().Equal((Path.GetFullPath(In("rules/ferry.yml")), 3));
    }

    // With no editor a mistake is text, as it was: the tests above this one read it so.
    [Test]
    public void MistakeThatNamesNoPlaceStaysTextWithAnEditor() =>
        WithEditor((_, _) => { }, null, async window =>
        {
            Directory.Delete(In("party"), recursive: true);
            await window.Read();

            Mistakes(window).Should().BeEmpty();
            Get<SelectableTextBlock>(window, "Mistakes").Text.Should().StartWith($"There is no file or folder '{In("party")}'.");
        });

    [Test]
    public void EditorThatDoesNotStartIsSaidUnderTheStepThatWasClicked() =>
        WithEditor((_, _) => throw new InvalidOperationException("No such program."), null, async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Values").SelectedIndex = 1;

            // Twice: it is said once.
            Places(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Places(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Lines(window, "Why").Should().Equal(
                "Armor 13", "Base    add 12  reads Grit", "The editor did not start. No such program.", "Helmet  add 1", "Reads");
        });

    [Test]
    public void WindowSaysWhyThereIsNoEditorWhenOneWasAskedFor() =>
        WithEditor(null, "ANYRPG_EDITOR is 'nosuch', and its program was not found.", async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Values").SelectedIndex = 1;

            Get<SelectableTextBlock>(window, "Mistakes").Text.Should().Be("ANYRPG_EDITOR is 'nosuch', and its program was not found.");
            Get<SelectableTextBlock>(window, "Mistakes").IsEffectivelyVisible.Should().BeTrue();
            // The places stay text, and the sheets are shown.
            Places(window).Should().BeEmpty();
            Lines(window, "Why").Should().Contain("helmet.yml, line 3");
        });

    // The guide of these tests asks for two tools, and Ada has picked what the test says: none, unless it says some.
    // Boots quicken the pace and bring a feature. A lamp gives grit, which the armor reads. A rope changes no number.
    private void WriteTools(string picked = "")
    {
        Write("rules/guide.yml", """
            name: Guide
            choose:
              Tools:
                pick: 2
                from: [Boots, Lamp, Rope]
            ---
            name: Boots
            sheet:
              Pace: { add: 1 }
            features:
              Sure Foot: Slips on nothing.
            ---
            name: Lamp
            sheet:
              Grit: { add: 1 }
            ---
            name: Rope
            """);
        Write("party/ada.yml", "base: Base\nabout:\n  Name: Ada\nlayers: [Guide]" + (picked == "" ? "" : $"\npicks:\n  Guide:\n    Tools: {picked}"));
    }

    // A class of two levels, each a layer a character has or not: the first makes it quicker by 1, the second by 2 more.
    private void WriteScout() =>
        Write("rules/scout.yml", "name: Scout\nlevels:\n  1:\n    sheet:\n      Pace: { add: 1 }\n  2:\n    sheet:\n      Pace: { add: 2 }");

    // The lines of a choice as the console prints them, and with each line that is an option, the layer it offers.
    [Test]
    public void PartyHasTheOptionsOfEachChoiceStillToMake()
    {
        WriteTools();

        var party = Party.Load(In("rules"), [In("party")]);

        var (tools, lines) = party.Members[0].ToChoose.Single();
        tools.Name.Should().Be("Tools");
        lines.Select(line => (line.Line, line.Option?.Name)).Should().Equal(
            ("Tools, for Guide: pick 2 of", null), ("  Boots", "Boots"), ("  Lamp", "Lamp"), ("  Rope", "Rope"));
        // Bo is no guide.
        party.Members[1].ToChoose.Should().BeEmpty();
    }

    // What `anyrpg diff` would print between the sheet and the sheet with one more pick.
    [Test]
    public void WhatAnOptionWouldChangeIsWorkedOutOnACopyAndTheCharacterStaysAsItWas()
    {
        WriteTools();
        var ada = Party.Load(In("rules"), [In("party")]).Members[0];
        var (tools, lines) = ada.ToChoose.Single();
        var boots = lines[1].Option!;

        ada.IfPicked(tools, boots).Should().BeEquivalentTo((
            new[] { "Values", "  Pace  4, was 3", "Features", "  Sure Foot (Boots)  new", "Still to choose", "  Tools, for Guide  changed" },
            (string?)null));

        ada.Character!.Picks(tools).Should().BeEmpty();
        ada.Character.Sheet["Pace"].Should().Be(3);

        // The copy is read from the text the character was read from, so it is the character on show with one more pick,
        // whatever was saved since: here her file is gone.
        File.Delete(In("party/ada.yml"));

        ada.IfPicked(tools, boots).Lines.Should().Contain("  Pace  4, was 3");
    }

    // Bo rides a horse, and the ferry rounds his pace the other way: with it picked there is no sheet to compare.
    [Test]
    public void OptionThatLeavesNoSheetToWorkOutSaysTheMistakeTheSheetWouldHave()
    {
        Write("rules/horse.yml", "name: Horse\nsheet:\n  Pace: { times: 0.5, round: down }");
        Write("rules/guide.yml", "name: Guide\nchoose:\n  Crossing:\n    pick: 1\n    from: [Ferry]\n---\nname: Ferry\nsheet:\n  Pace: { times: 1.5, round: up }");
        Write("party/bo.yml", "base: Base\nlayers: [Horse, Guide]");
        var bo = Party.Load(In("rules"), [In("party")]).Members[1];
        var (crossing, lines) = bo.ToChoose.Single();

        bo.IfPicked(crossing, lines[1].Option!).Should().BeEquivalentTo((
            Array.Empty<string>(), "Horse rounds 'Pace' down and Guide: Ferry rounds it up: a value is rounded one way."));
    }

    // The files of these tests are written before the window opens: it reads them as it opens,
    // and a file saved after that would be marked as changed.
    [Test]
    public void ClickOnAnOptionShowsUnderItWhatItWouldChangeAndTheNextClickTakesThatAway()
    {
        WriteTools();

        OnScreen(async window =>
        {
            await window.Read();

            // The choice is listed as the console prints it, and each option is a button with a name to say.
            Lines(window, "Choices").Should().Equal(
                "A click on an option shows what it would change. No file is changed.", "Tools, for Guide: pick 2 of", "guide.yml, line 3");
            Options(window).Select(option => option.Content).Should().Equal("  Boots", "  Lamp", "  Rope");
            Options(window).Select(AutomationProperties.GetName).Should().Equal(
                "Boots, for Tools of Guide, not tried", "Lamp, for Tools of Guide, not tried", "Rope, for Tools of Guide, not tried");
            WhatIfs(window).Should().BeEmpty();

            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            // In the words of the diff of the console: with the boots the pace would be 4, and it is 3.
            // The guide asks for two tools, so with one the choice is still to make.
            WhatIfs(window).Should().Equal(
                "What Boots would change\n" +
                "Values\n  Pace  4, was 3\nFeatures\n  Sure Foot (Boots)  new\nStill to choose\n  Tools, for Guide  changed\n" +
                "No file is changed.");

            // The box is right under the option, which says it is tried and keeps the keyboard.
            var choices = Get<StackPanel>(window, "Choices").Children;
            choices[choices.IndexOf(Options(window)[0]) + 1].Name.Should().Be("WhatIf");
            AutomationProperties.GetName(Options(window)[0]).Should().Be("Boots, for Tools of Guide, tried");
            Options(window).Select(option => option.IsFocused).Should().Equal(true, false, false);

            // All else in the window is what the files say, and the file is as it was.
            Rows(window).Should().Equal("Grit   0", "Armor  10", "Pace   3");
            Lines(window, "Sheet").Should().Equal("About", "Name  Ada", "Values", "Still to choose");
            Lines(window, "Layers").Should().Equal("Layers", "  Base", "base.yml, line 1", "  Player", "  Guide", "guide.yml, line 1");
            File.ReadAllText(In("party/ada.yml")).Should().Be("base: Base\nabout:\n  Name: Ada\nlayers: [Guide]");

            // The next click on the boots takes away what they would change, and the lamp is tried alone.
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WhatIfs(window).Should().BeEmpty();

            Options(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().Equal(
                "What Lamp would change\nValues\n  Grit   1, was 0\n  Armor  11, was 10\nStill to choose\n  Tools, for Guide  changed\nNo file is changed.");
            Options(window).Select(option => option.IsFocused).Should().Equal(false, true, false);

            Options(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().BeEmpty();
            Options(window).Select(AutomationProperties.GetName).Should().OnlyContain(name => name!.EndsWith(", not tried"));
        });
    }

    // An option is a button: Tab stops at it, and Enter does what a click does.
    [Test]
    public void OptionIsTriedAndTakenAwayFromTheKeyboard()
    {
        WriteTools();

        OnScreen(async window =>
        {
            await window.Read();
            Options(window).Should().OnlyContain(option => option.Focusable && option.IsTabStop);
            Options(window)[1].Focus();

            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

            WhatIfs(window).Single().Should().StartWith("What Lamp would change");
            Options(window)[1].IsFocused.Should().BeTrue("the next Enter is for the same option");

            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

            WhatIfs(window).Should().BeEmpty();
        });
    }

    // What is tried is kept by name, as the value picked is: the files are read again, and it is worked out again.
    [Test]
    public void OptionTriedStaysTriedAfterASaveAndIsWorkedOutFromTheFilesAsTheyAreNow()
    {
        WriteTools();

        OnScreen(async window =>
        {
            await window.Read();
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            // The boots get quicker. Ada does not wear them, so the save changes no sheet: only what they would change follows it.
            Write("rules/guide.yml", File.ReadAllText(In("rules/guide.yml")).Replace("Pace: { add: 1 }", "Pace: { add: 2 }"));

            await Until(() => WhatIfs(window).SingleOrDefault()?.Contains("Pace  5, was 3") == true);
            Changed(window).Should().BeNull("her sheet says what it said");

            // Ada writes her two tools in her file: the choice is made, and there is no option left to try.
            Write("party/ada.yml", "base: Base\nabout:\n  Name: Ada\nlayers: [Guide]\npicks:\n  Guide:\n    Tools: [Boots, Lamp]");

            await Until(() => Rows(window).Contains("Pace   5, was 3"));
            WhatIfs(window).Should().BeEmpty();
            Lines(window, "Sheet").Should().NotContain("Still to choose");
        });
    }

    [Test]
    public void OptionTriedStaysTriedOnTheNextCharacterWhoHasItToChoose()
    {
        WriteTools();
        Write("party/cy.yml", "base: Base\nvalues:\n  Grit: 2\nlayers: [Guide]");

        OnScreen(async window =>
        {
            await window.Read();
            Options(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            // Bo is no guide, and has nothing to choose.
            Get<ListBox>(window, "Party").SelectedIndex = 1;

            WhatIfs(window).Should().BeEmpty();

            // Cy is a guide with no tool yet: the lamp is tried on Cy's own sheet.
            Get<ListBox>(window, "Party").SelectedIndex = 2;

            WhatIfs(window).Should().Equal(
                "What Lamp would change\nValues\n  Grit   3, was 2\n  Armor  13, was 12\nStill to choose\n  Tools, for Guide  changed\nNo file is changed.");

            // And it is still tried on Ada, back on her sheet.
            Get<ListBox>(window, "Party").SelectedIndex = 0;

            WhatIfs(window).Single().Should().Contain("Grit   1, was 0");
        });
    }

    // The pick joins the picks the choice has, as one more line of the character file would: Ada has the boots already.
    [Test]
    public void OptionTriedJoinsThePicksTheChoiceHasAndOneItCannotTakeSaysWhy()
    {
        WriteTools(picked: "Boots");

        OnScreen(async window =>
        {
            await window.Read();

            Lines(window, "Choices")[1].Should().Be("Tools, for Guide (now: Boots): pick 2 of");

            // With the lamp she has her two tools, and nothing is left to choose.
            Options(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().Equal(
                "What Lamp would change\nValues\n  Grit   1, was 0\n  Armor  11, was 10\nStill to choose\n  Tools, for Guide  gone\nNo file is changed.");

            // The boots a second time are refused, in the words of the engine, and the title of the box says so.
            Options(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().Equal("Boots cannot be picked\n'Boots' can be picked only once for Tools of Guide.\nNo file is changed.");
        });
    }

    // Two tools tried together are both picked on the one copy: the guide asks for two, so with them the choice would be made.
    // A layer tried is added to the copy after all its file gives it: a level, an item.
    [Test]
    public void ThingsTriedTogetherAreWorkedOutOnOneCopy()
    {
        WriteTools();
        WriteScout();
        var ada = Party.Load(In("rules"), [In("party")]).Members[0];
        var (tools, lines) = ada.ToChoose.Single();
        var (boots, lamp) = (lines[1].Option!, lines[2].Option!);

        ada.IfTried([(tools, boots), (tools, lamp)], []).Should().BeEquivalentTo((
            new[]
            {
                "Values", "  Grit   1, was 0", "  Armor  11, was 10", "  Pace   4, was 3",
                "Features", "  Sure Foot (Boots)  new", "Still to choose", "  Tools, for Guide  gone",
            },
            (string?)null));

        // The first level of the scout, and the boots with it.
        ada.IfTried([], [ada.Book!.Layer("Scout 1")]).Should().BeEquivalentTo((new[] { "Values", "  Pace  4, was 3" }, (string?)null));
        ada.IfTried([(tools, boots)], [ada.Book!.Layer("Scout 1")]).Lines.Should().Contain("  Pace  5, was 3");

        // Ada and her file are as they were.
        ada.Character!.Sheet["Pace"].Should().Be(3);
        ada.IfPicked(tools, boots).Lines.Should().Contain("  Pace  4, was 3");
    }

    // Ada has one ward, and her file answers its rune once, as a file does for a layer the character has once.
    // A second ward that is tried is a copy with a rune of its own still to choose: it does not take the answer of the first.
    [Test]
    public void CopyOfALayerThatIsTriedHasItsChoicesStillToMake()
    {
        Write("rules/ward.yml", """
            name: Ward
            stacks: true
            choose:
              Rune:
                pick: 1
                from: [Fire, Frost]
            ---
            name: Fire
            sheet:
              Grit: { add: 1 }
            ---
            name: Frost
            """);
        Write("party/ada.yml", "base: Base\nlayers: [Ward]\npicks:\n  Ward:\n    Rune: Fire");
        var party = Party.Load(In("rules"), [In("party")]);
        party.Mistakes.Should().BeEmpty();
        var ada = party.Members[0];

        ada.IfTried([], [ada.Book!.Layer("Ward")]).Should().BeEquivalentTo((new[] { "Still to choose", "  Rune, for Ward (2)  new" }, (string?)null));
    }

    [Test]
    public void OptionsClickedOneAfterAnotherAreTriedTogetherAndTheBoxIsUnderTheLastOne()
    {
        WriteTools();

        OnScreen(async window =>
        {
            await window.Read();
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Options(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            // One box, for the two together, named in the order they were tried.
            WhatIfs(window).Should().Equal(
                "What Boots and Lamp would change\n" +
                "Values\n  Grit   1, was 0\n  Armor  11, was 10\n  Pace   4, was 3\nFeatures\n  Sure Foot (Boots)  new\nStill to choose\n  Tools, for Guide  gone\n" +
                "No file is changed.");
            var choices = Get<StackPanel>(window, "Choices").Children;
            choices[choices.IndexOf(Options(window)[1]) + 1].Name.Should().Be("WhatIf");
            Options(window).Select(AutomationProperties.GetName).Should().Equal(
                "Boots, for Tools of Guide, tried", "Lamp, for Tools of Guide, tried", "Rope, for Tools of Guide, not tried");

            // A third tool is one more than the guide asks for: the answer does not fit, and the choice would still be to make.
            Options(window)[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WhatIfs(window).Single().Should().StartWith("What Boots, Lamp and Rope would change\n").And.Contain("  Tools, for Guide  changed");

            // The rope and the lamp are taken away: the boots are still tried, and the box is back under them.
            Options(window)[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Options(window)[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Single().Should().StartWith("What Boots would change\n");
            choices = Get<StackPanel>(window, "Choices").Children;
            choices[choices.IndexOf(Options(window)[0]) + 1].Name.Should().Be("WhatIf");
            Options(window).Select(option => option.IsFocused).Should().Equal(false, true, false);
        });
    }

    // Ctrl K finds the layers of the rulebook too, each as a thing to try on the sheet picked: one more level, an item nobody has.
    [Test]
    public void LayerFoundIsTriedOnTheSheetPickedAndAClickOnItTakesItAway()
    {
        WriteScout();
        Write("party/bo.yml", "base: Base\nabout:\n  Name: Bo\nlayers: [Scout 1]");

        OnScreen(async window =>
        {
            await window.Read();
            Get<ListBox>(window, "Party").SelectedIndex = 1;

            Get<TextBox>(window, "Search").Text = "scout 2";
            Found(window).Should().Equal("try layer  Scout 2");
            Get<ListBox>(window, "Found").SelectedIndex = 0;

            // Bo is a scout of the first level, with a pace of 4: the second would make it 6.
            WhatIfs(window).Should().Equal("What Scout 2 would change\nValues\n  Pace  6, was 4\nNo file is changed.");

            // What is tried is listed at the top of his sheet, with the box under it. His layers are those of his file.
            Lines(window, "Tried").Should().Equal("Tried on this sheet");
            Tried(window).Select(row => row.Content).Should().Equal("  Scout 2");
            Tried(window).Select(AutomationProperties.GetName).Should().Equal("Scout 2, tried");
            var tried = Get<StackPanel>(window, "Tried").Children;
            tried[tried.IndexOf(Tried(window)[0]) + 1].Name.Should().Be("WhatIf");
            Get<StackPanel>(window, "Sheet").Children[0].Should().BeSameAs(Get<StackPanel>(window, "Tried"));
            Lines(window, "Layers").Should().Equal("Layers", "  Base", "base.yml, line 1", "  Player", "  Scout 1", "scout.yml, line 3");
            Rows(window).Should().Equal("Grit   0", "Armor  10", "Pace   4");
            File.ReadAllText(In("party/bo.yml")).Should().Be("base: Base\nabout:\n  Name: Bo\nlayers: [Scout 1]");

            // It stays tried on the next character, on her own sheet: Ada is no scout, and her pace is 3.
            Get<ListBox>(window, "Party").SelectedIndex = 0;
            WhatIfs(window).Should().Equal("What Scout 2 would change\nValues\n  Pace  5, was 3\nNo file is changed.");

            // A click on it takes it away, as on an option.
            Tried(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().BeEmpty();
            Get<StackPanel>(window, "Tried").Children.Should().BeEmpty();
        });
    }

    // A layer and an option are tried together too, and the box is under the last one tried.
    [Test]
    public void LayerAndOptionAreTriedTogether()
    {
        WriteTools();
        WriteScout();

        OnScreen(async window =>
        {
            await window.Read();
            Try(window, "Scout 1");
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().Equal(
                "What Scout 1 and Boots would change\nValues\n  Pace  5, was 3\nFeatures\n  Sure Foot (Boots)  new\nStill to choose\n  Tools, for Guide  changed\n" +
                "No file is changed.");
            var choices = Get<StackPanel>(window, "Choices").Children;
            choices[choices.IndexOf(Options(window)[0]) + 1].Name.Should().Be("WhatIf");

            // The boots are taken away: the box is under the level, which is still tried.
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().Equal("What Scout 1 would change\nValues\n  Pace  4, was 3\nNo file is changed.");
            var tried = Get<StackPanel>(window, "Tried").Children;
            tried[tried.IndexOf(Tried(window)[0]) + 1].Name.Should().Be("WhatIf");
        });
    }

    // A layer the character has already is refused as the engine refuses it, and one that changes no line of the sheet says so.
    [Test]
    public void LayerThatCannotBeAddedSaysWhyAndOneThatChangesNothingSaysSo()
    {
        Write("rules/rope.yml", "name: Rope");

        OnScreen(async window =>
        {
            await window.Read();
            Try(window, "Helmet");

            WhatIfs(window).Should().Equal("Helmet cannot be tried\n'Helmet' is already on the character, and it does not stack.\nNo file is changed.");

            Tried(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Try(window, "Rope");

            WhatIfs(window).Should().Equal("What Rope would change\nNothing on this sheet.\nNo file is changed.");

            // Found again, a layer that is tried is not tried twice.
            Try(window, "Rope");
            Tried(window).Should().ContainSingle();
        });
    }

    // What is tried is kept by name: a layer the rules no longer have is not tried, and it is tried again when they have it back.
    [Test]
    public void LayerTriedThatASaveTakesFromTheRulesIsNotTriedUntilItIsBack()
    {
        WriteScout();

        OnScreen(async window =>
        {
            await window.Read();
            Try(window, "Scout 1");
            var scout = File.ReadAllText(In("rules/scout.yml"));

            Write("rules/scout.yml", "name: Ranger");
            await Until(() => WhatIfs(window).Count == 0);
            Tried(window).Should().BeEmpty();

            Write("rules/scout.yml", scout);
            await Until(() => WhatIfs(window).Count == 1);
            Tried(window).Should().ContainSingle();
        });
    }

    // A choice of several ways lists the options of each, and a way after the first starts with "or".
    // The lamp is on offer in both ways of this one. It is one option all the same: tried from either line, and tried on both.
    [Test]
    public void OptionOfAnyWayOfAChoiceCanBeTried()
    {
        Write("rules/mule.yml", "name: Mule\nchoose:\n  Load:\n    - pick: 2\n      from: [Rope, Lamp]\n    - pick: 1\n      from: [Lamp, Tent]\n---\nname: Rope\n---\nname: Lamp\n---\nname: Tent\nsheet:\n  Pace: { add: -1 }");
        Write("party/ada.yml", "base: Base\nlayers: [Mule]");

        OnScreen(async window =>
        {
            await window.Read();

            Lines(window, "Choices").Skip(1).Should().Equal("Load, for Mule: pick 2 of", "or pick 1 of", "mule.yml, line 3");
            Options(window).Select(option => option.Content).Should().Equal("  Rope", "  Lamp", "  Lamp", "  Tent");

            // One tent is the whole of the second way, so the choice would be made. One rope is half of the first.
            Options(window)[3].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().Equal("What Tent would change\nValues\n  Pace  2, was 3\nStill to choose\n  Load, for Mule  gone\nNo file is changed.");

            Options(window)[3].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            WhatIfs(window).Should().Equal("What Rope would change\nStill to choose\n  Load, for Mule  changed\nNo file is changed.");

            // The lamp of the second way is the lamp of the first: both say what it would change, and the line clicked keeps the keyboard.
            Options(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Options(window)[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            const string lamp = "What Lamp would change\nStill to choose\n  Load, for Mule  gone\nNo file is changed.";
            WhatIfs(window).Should().Equal(lamp, lamp);
            Options(window).Select(option => option.IsFocused).Should().Equal(false, false, true, false);
        });
    }

    // Opens the window on the rules of the test and on its party, or on the characters named,
    // on the thread of the screen, and closes it after.
    private void OnScreen(Func<StudioWindow, Task> look, params string[] characters) =>
        Look(() => new StudioWindow([In("rules"), .. characters.DefaultIfEmpty("party").Select(In)]), look);

    // The same, with what the program gives the window of the editor it found: how to open a place, or why it cannot.
    private void WithEditor(Action<string, long>? open, string? noEditor, Func<StudioWindow, Task> look) =>
        Look(() => new StudioWindow([In("rules"), In("party")], open, noEditor), look);

    // The window is made on the thread of the screen, as every part of it has to be.
    private static void Look(Func<StudioWindow> make, Func<StudioWindow, Task> look) => _screen.Dispatch(async () =>
    {
        var window = make();
        window.Show();

        try
        {
            await look(window);
        }
        finally
        {
            // A test that stops half way can leave text in the editor that is not saved, and the window does not close over it.
            // Left open, it would follow the files after the screen of the tests is gone.
            window.DiscardEdit();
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
    // The line under a step that says its rule is left out, and has a list of its own too: see Formulas.
    private static List<string?> Lines(StudioWindow window, string pane) =>
        RowsOf(window, pane).OfType<TextBlock>().Where(text => text.Name != "Formula").Select(text => text.Text).ToList();

    // The rows of a pane, from the top. The place of what a file of the table writes is in a row with the link
    // that opens the file in the editor of the window: the row is its place, and the link is found by its name.
    private static IEnumerable<Control> RowsOf(StudioWindow window, string pane) =>
        Get<StackPanel>(window, pane).Children
            .Select(row => row is DockPanel { Name: "Place" } place ? place.Children.First(part => part.Name != "EditHere") : row);

    // Under the steps of the value picked, the lines of the rule files that gave them, each with what it did not read.
    private static List<string?> Formulas(StudioWindow window) =>
        Get<StackPanel>(window, "Why").Children.OfType<TextBlock>().Where(text => text.Name == "Formula").Select(text => text.Text).ToList();

    // What the list of the layers says, from the top: a layer that folds is a button, and the others and the places are texts.
    private static List<string?> Layers(StudioWindow window) =>
        RowsOf(window, "Layers")
            .Select(row => row is Button { Content: string says } ? says : (row as TextBlock)?.Text)
            .ToList();

    // The layers that fold or unfold what came with them.
    private static List<Button> Folds(StudioWindow window) =>
        Get<StackPanel>(window, "Layers").Children.OfType<Button>().Where(row => row is not HyperlinkButton).ToList();

    // The layers tried on the sheet picked, at its top: each is a button that takes it away.
    private static List<Button> Tried(StudioWindow window) => Get<StackPanel>(window, "Tried").Children.OfType<Button>().ToList();

    // Finds a layer by its whole name with the box of Ctrl K, and picks its row: the layer is tried on the sheet picked.
    private static void Try(StudioWindow window, string layer)
    {
        Get<TextBox>(window, "Search").Text = layer;
        var found = Get<ListBox>(window, "Found");
        found.SelectedItem = found.Items.Single(row => $"{row}" == $"try layer  {layer}");
    }

    // The options of the choices still to make: each is a button, and the place of a choice is a link or a text.
    private static List<Button> Options(StudioWindow window) =>
        Get<StackPanel>(window, "Choices").Children.OfType<Button>().Where(row => row is not HyperlinkButton).ToList();

    // What the box says of the things tried together, from its title down. It is under the last one tried: under each line of that option, when it is an option on offer in two ways.
    private static List<string> WhatIfs(StudioWindow window) =>
        window.GetLogicalDescendants().OfType<Border>().Where(box => box.Name == "WhatIf")
            .Select(box => string.Join("\n", ((StackPanel)box.Child!).Children.OfType<TextBlock>().Select(text => text.Text)))
            .ToList();

    // The places under the steps that a click opens.
    private static List<HyperlinkButton> Places(StudioWindow window) =>
        RowsOf(window, "Why").OfType<HyperlinkButton>().ToList();

    // The mistakes at the top of the window that a click opens.
    private static List<HyperlinkButton> Mistakes(StudioWindow window) =>
        Get<StackPanel>(window, "Places").Children.OfType<HyperlinkButton>().ToList();

    // What a link says.
    private static string? Said(HyperlinkButton link) => ((TextBlock)link.Content!).Text;

    // The rows the box of Ctrl K found, from the top.
    private static List<string?> Found(StudioWindow window) =>
        Get<ListBox>(window, "Found").Items.Select(row => row?.ToString()).ToList();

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
