using System.Diagnostics;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AnyRpg.Cli;

namespace AnyRpg.Tests;

/// <summary>
/// The printouts of README.md, docs/ and wiki/ are what the program prints today.
/// A printout sits under a comment that says how it was printed: <c>&lt;!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC --&gt;</c>.
/// Each test plays a page up to one printout, in a copy of the repository: it makes the changes the page made so far,
/// runs what the comment says, and compares what is printed with the page.
/// docs/writing-the-docs.md, "Keeping it true", says how a page and its steps here change together.
/// </summary>
// Each test works in a folder of its own, and the engine shares nothing between runs: the tests run at the same time.
[Parallelizable(ParallelScope.Children)]
public class DocsTests
{
    // The page of the rule files says where the editor goes from words of the D&D files, and no printout plays an editor.
    // A layer moved to another file, the value and the spell no longer called the same, or a value started elsewhere
    // would leave the page behind.
    [Test]
    public void WhereTheEditorGoesOnThePageOfTheRuleFilesIsWhereTheRulesAreWrittenToday()
    {
        var folder = Path.Combine(Repository, "rules", "dnd5e");
        var rules = Rules.Rulebook.Load(folder);
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "rule-files.md"));
        string Line(Place at) => File.ReadAllLines(Path.Combine(folder, at.File))[at.Line - 1].Trim();

        var mail = rules.Layer("Chain Mail").At!;
        File.ReadAllText(Path.Combine(Repository, "characters", "dnd5e", "fighter.yml")).Should().Contain("- Chain Mail");
        page.Should().Contain($"it opens `{mail.File}` at the line `{Line(mail)}`");

        var level = rules.Layer("Fighter 3").At!;
        page.Should().Contain($"`Fighter 3` to the `{Line(level)}` under `levels` in `{level.File}`");

        // A word the formula says, between quotes, which the page says goes nowhere.
        const string says = "{if(ClericSpellsPrepared == 1, 'spell', 'spells')}";
        File.ReadAllText(Path.Combine(folder, "classes", "cleric.yml")).Should().Contain(says);
        page.Should().Contain("the `'spell'` of").And.Contain($"`{says}` in `classes/cleric.yml` goes nowhere");

        // The value of the base layer is called as a spell is, which is what the page warns of.
        rules.Layer("Darkvision").At!.File.Should().StartWith("spells/");
        File.ReadAllText(Path.Combine(folder, "base.yml")).Should().Contain("\n  Darkvision: 0");
        page.Should().Contain("`Darkvision: 0` under `sheet` in `base.yml`");

        // A value goes to its first step on the sheet of a base layer alone, which is how the server asks.
        Sheet Alone(string layer) => new Character(rules.Layer(layer)).Sheet;
        Place Start(string layer, string value) => Alone(layer).Explain(value).Select(step => step.At).OfType<Place>().First();

        var strength = Start("Base", "Strength");
        File.ReadAllText(Path.Combine(Repository, "characters", "dnd5e", "fighter.yml")).Should().Contain("\nvalues:").And.Contain("\n  Strength: ");
        page.Should().Contain($"F12 opens `{strength.File}` at the line `{Line(strength)}`");

        var (hp, ofAMonster) = (Start("Base", "HP"), Start("Monster", "HP"));
        page.Should().Contain($"`{Line(hp)}` in `{hp.File}`, for a character, and the line of `{ofAMonster.File}`, for a monster");

        // No base layer starts the level of a class, or the speed of a swimmer: they go to the lines that start them.
        new[] { "ClericLevel", "SwimSpeed" }.Where(value => Alone("Base").Defines(value) || Alone("Monster").Defines(value)).Should().BeEmpty();
        File.ReadAllText(Path.Combine(folder, "classes", "cleric.yml")).Should().Contain("HP: 5 * ClericLevel").And.Contain("{ClericLevel} or lower");

        var counted = rules.Starts("ClericLevel").Should().ContainSingle().Subject;
        page.Should().Contain($"`ClericLevel` goes to `{Line(counted)}` in `{counted.File}`");
        rules.Starts("SwimSpeed").Select(place => place.File).Should().HaveCountGreaterThan(1).And.OnlyContain(file => file.StartsWith("monsters/"));
    }

    // The page of the rule files says who uses four names of the D&D files, and no printout plays an editor.
    // The language server is asked as an editor asks, on the files as they are today.
    [Test]
    public void WhoUsesANameOnThePageOfTheRuleFilesIsWhoTheServerListsToday()
    {
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "rule-files.md"));

        // The third level of the fighter as its file writes it: its number, and the first line under it.
        var third = System.Text.RegularExpressions.Regex.Match(
            File.ReadAllText(Path.Combine(Repository, "rules", "dnd5e", "classes", "fighter.yml")), @"(?<=\n  )3:\r?\n +requires: Fighter 2").Value;
        third.Should().NotBeEmpty();

        var uses = Uses(
            ("characters/dnd5e/fighter.yml", "Chain Mail"),
            ("characters/dnd5e/fighter.yml", "Fighter 3"),
            ("rules/dnd5e/base.yml", "HP"),
            ("rules/dnd5e/base.yml", "Darkvision"),
            ("rules/dnd5e/classes/fighter.yml", third));

        page.Should().Contain($"it lists the {uses[0].Count} lines that name the armor");
        uses[0].Should().Equal(
            ("rules/dnd5e/equipment/armor.yml", "name: Chain Mail"),
            ("rules/dnd5e/equipment/magic-items.yml", "- Chain Mail"),
            ("characters/dnd5e/cleric.yml", "- Chain Mail"),
            ("characters/dnd5e/fighter.yml", "- Chain Mail"));

        // The level is written at its number, and named by the fighter.
        page.Should().Contain("`Fighter 3` lists the `3:` of `classes/fighter.yml` with the lines that name the level");
        uses[1].Should().Contain(("rules/dnd5e/classes/fighter.yml", "3:")).And.Contain(("characters/dnd5e/fighter.yml", "- Fighter 3"));
        page.Should().Contain("Asked from that `3:`, the list is the same.");
        uses[4].Should().Equal(uses[1]);

        // The classes give hit points, the Hill Dwarf adds to them, and a text says them in braces.
        page.Should().Contain("`HP: 5 * ClericLevel` in `classes/cleric.yml`, the `HP: { add: Level }` of the Hill Dwarf, and the texts that say `{HP}`");
        uses[2].Should().Contain(("rules/dnd5e/classes/cleric.yml", "HP: 5 * ClericLevel")).And.Contain(("rules/dnd5e/races/dwarf.yml", "HP: { add: Level }"));
        uses[2].Should().Contain(use => use.Line.Contains("{HP}"));

        // The value and the spell are called the same: the lines of the value are listed, and the spell's own line is not.
        page.Should().Contain("`Darkvision` under `sheet` in `base.yml` lists the lines of the value");
        uses[3].Should().Contain(("rules/dnd5e/base.yml", "Darkvision: 0")).And.NotContain(use => use.Line == "name: Darkvision");
    }

    // The page of the rule files says what a rename changes and what it refuses, in the words of the server.
    // The language server is asked as an editor asks, on the files as they are today, and no file is changed.
    [Test]
    public void WhatARenameDoesOnThePageOfTheRuleFilesIsWhatTheServerAnswersToday()
    {
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "rule-files.md"));
        var answers = Asked("textDocument/rename",
            ("characters/dnd5e/fighter.yml", "Chain Mail", new JsonObject { ["newName"] = "Chainmail" }),
            ("rules/dnd5e/base.yml", "HP", new JsonObject { ["newName"] = "Hit Points" }),
            ("rules/dnd5e/base.yml", "HP", new JsonObject { ["newName"] = "AC" }),
            ("characters/dnd5e/fighter.yml", "Fighter 3", new JsonObject { ["newName"] = "Fighter Three" }),
            ("rules/dnd5e/classes/fighter.yml", "Fighter", new JsonObject { ["newName"] = "Warrior" }));

        // The four lines of the list of uses, each with the new name over the old.
        var changes = answers[0]["result"]!["changes"]!.AsObject();
        page.Should().Contain($"type `Chainmail`: the {changes.Sum(file => file.Value!.AsArray().Count)} lines of the list above say `Chainmail`");
        changes.Select(file => Path.GetRelativePath(Repository, new Uri(file.Key).LocalPath).Replace('\\', '/')).Should().Equal(
            "rules/dnd5e/equipment/armor.yml", "rules/dnd5e/equipment/magic-items.yml", "characters/dnd5e/cleric.yml", "characters/dnd5e/fighter.yml");
        changes.SelectMany(file => file.Value!.AsArray()).Should().OnlyContain(change => (string)change!["newText"]! == "Chainmail");

        page.Should().Contain($"`{answers[1]["error"]!["message"]}`").And.Contain("`Hit Points` for `HP` is refused");
        page.Should().Contain($"A name that is taken is refused: `{answers[2]["error"]!["message"]}`");

        // A level and a class: nothing to rename, and nothing refused.
        page.Should().Contain("A level is not renamed, and neither is a class. `Fighter 3`");
        answers.Skip(3).Should().OnlyContain(answer => answer["error"] == null && answer["result"] == null);
    }

    // The page of the rule files says what the editor shows at the mouse on four names of the D&D files.
    // The language server is asked as an editor asks, on the files as they are today.
    [Test]
    public void WhatTheMouseShowsOnThePageOfTheRuleFilesIsWhatTheServerShowsToday()
    {
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "rule-files.md"));
        var shown = Asked("textDocument/hover",
                ("characters/dnd5e/fighter.yml", "Chain Mail", []),
                ("characters/dnd5e/fighter.yml", "Fighter 3", []),
                ("characters/dnd5e/fighter.yml", "Strength", []),
                ("rules/dnd5e/classes/fighter.yml", "HP: 6 * FighterLevel", []),
                ("characters/dnd5e/fighter.yml", "layers", []))
            .Select(answer => ((string?)answer["result"]?["contents"]!["value"])?.Split('\n')).ToList();

        // Where the armor is written, and its lines as its file writes them.
        var armor = shown[0]![0];
        armor.Should().StartWith("`rules/dnd5e/equipment/armor.yml`, line ");
        page.Should().Contain($"the editor shows {armor}, and under it the armor as that file writes it");
        shown[0].Should().Contain("name: Chain Mail").And.Contain("groups: [Armor, Heavy Armor]");

        // The level, under its number.
        page.Should().Contain("`Fighter 3` as the `3:` of `classes/fighter.yml`");
        shown[1]![0].Should().StartWith("`rules/dnd5e/classes/fighter.yml`, line ");
        shown[1]![3].Should().Be("3:");

        // The steps of a value: in a character file on that sheet, and in a rule file on a sheet the line is a step of.
        page.Should().Contain($"`{shown[2]![0].Replace("`", "")}`, and under it his four steps");
        shown[2].Should().HaveCount(4 + 4, "a title, an empty line and the two lines around the steps");

        shown[3]![0].Should().StartWith("HP ").And.EndWith(", on the sheet of `characters/dnd5e/fighter.yml`");
        page.Should().Contain("`Fighter 1  add 24  reads FighterLevel`");
        shown[3].Should().Contain(step => System.Text.RegularExpressions.Regex.Replace(step, " {2,}", "  ") == "Fighter 1  add 24  reads FighterLevel");

        // A keyword names nothing.
        shown[4].Should().BeNull();
    }

    // Who the language server says uses each word: each use as its file, from the repository, and its line as it is written.
    private static List<List<(string File, string Line)>> Uses(params (string File, string Word)[] asked) =>
        [.. Asked("textDocument/references",
                [.. asked.Select(ask => (ask.File, ask.Word, new JsonObject { ["context"] = new JsonObject { ["includeDeclaration"] = true } }))])
            .Select(answer => answer["result"]!.AsArray()
                .Select(use => (File: new Uri((string)use!["uri"]!).LocalPath, Line: (int)use["range"]!["start"]!["line"]!))
                .Select(use => (Path.GetRelativePath(Repository, use.File).Replace('\\', '/'), File.ReadAllLines(use.File)[use.Line].Trim()))
                .ToList())];

    // What the language server answers to a question about each word, asked as an editor asks with the cursor one letter
    // into the first place the file writes the word, and with what else the question says. The answers are in the order asked.
    private static List<JsonObject> Asked(string what, params (string File, string Word, JsonObject With)[] asked)
    {
        var editor = new MemoryStream();

        LanguageServerTests.Say(editor, new JsonObject
        {
            ["id"] = "start",
            ["method"] = "initialize",
            ["params"] = new JsonObject { ["rootUri"] = new Uri(Repository).AbsoluteUri },
        });
        LanguageServerTests.Say(editor, new JsonObject { ["method"] = "initialized", ["params"] = new JsonObject() });

        foreach (var (number, (file, word, with)) in asked.Index())
        {
            var text = File.ReadAllText(Path.Combine(Repository, file));
            var before = text[..(text.IndexOf(word, StringComparison.Ordinal) + 1)];
            var says = new JsonObject
            {
                ["textDocument"] = new JsonObject { ["uri"] = new Uri(Path.Combine(Repository, file)).AbsoluteUri },
                ["position"] = new JsonObject { ["line"] = before.Count(end => end == '\n'), ["character"] = before.Length - before.LastIndexOf('\n') - 1 },
            };

            foreach (var (name, said) in with)
                says[name] = said?.DeepClone();

            LanguageServerTests.Say(editor, new JsonObject { ["id"] = number, ["method"] = what, ["params"] = says });
        }

        editor.Position = 0;
        var server = new MemoryStream();
        _ = new LanguageServer(["rules/dnd5e", "characters/dnd5e"], editor, server, TextWriter.Null, TimeSpan.Zero).Run();

        var heard = LanguageServerTests.Heard(server.ToArray()).ToList();

        return [.. asked.Select((_, number) => heard.Single(message => message["id"]?.ToString() == $"{number}"))];
    }

    // The picture of the studio's page has the file and the line of two steps, of a feature and of the layers,
    // and no printout plays a picture: a line added above one of them in its rule file moves it.
    [Test]
    public void PlacesOnThePageOfTheStudioAreWhereTheRulesAreWrittenToday()
    {
        var rules = Rules.Rulebook.Load(Path.Combine(Repository, "rules", "dnd5e"));
        var cleric = Rules.CharacterFile.Load(Path.Combine(Repository, "characters", "dnd5e", "cleric.yml"), rules);
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "the-studio.md"));

        foreach (var step in cleric.Sheet.Explain("AC"))
            page.Should().Contain($"{step.At}");

        page.Should().Contain($"{cleric.Sheet.Features.Single(feature => feature.Name == "Long Rest").At}");

        // The list of the layers on the page is the cleric's as the window opens with it, and under her race what a click unfolds.
        var layers = Studio.Party.Load(Path.Combine(Repository, "rules", "dnd5e"), [Path.Combine(Repository, "characters", "dnd5e", "cleric.yml")])
            .Members.Single().Layers;
        page.Should().Contain($"has {layers.Count} layers, and her list opens with {layers.Count(layer => layer.Depth == 0)} rows");

        foreach (var layer in layers.Where(layer => layer.Depth == 0 || (layer.Depth == 1 && layer.Source.StartsWith("Dwarf: "))))
        {
            page.Should().Contain(layer.Row(unfolded: false));

            if (layer.At != null)
                page.Should().Contain($"{layer.At}");
        }

        // What a click on her first level unfolds: one step further in, the parts that waited for it too.
        var first = layers.SkipWhile(layer => layer.Name != "Cleric 1").Skip(1).TakeWhile(layer => layer.Depth > 0)
            .Where(layer => layer.Depth == 1).ToList();
        page.Should().Contain(
            $"`Cleric 1` shows {first.Count} rows, and one of them, `Spell Slots`, still folds its {first.Single(layer => layer.Name == "Spell Slots").With} levels");

        var second = layers.Single(layer => layer.Name == "Cleric 2");
        layers.Should().Contain(layer => layer.Name == "Life Domain with Cleric 2" && layer.Depth == 1);
        page.Should().Contain($"`Life Domain with Cleric 2` is one of the {second.With} of `Cleric 2`");
    }

    // The page of the studio has the lines under the steps of two values, and the value one of them did not read.
    // No printout plays a click: a rule written another way changes them.
    [Test]
    public void LinesUnderTheStepsOnThePageOfTheStudioAreWhatTheRulesWriteToday()
    {
        var party = Studio.Party.Load(Path.Combine(Repository, "rules", "dnd5e"), [Path.Combine(Repository, "characters", "dnd5e")]).Members;
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "the-studio.md")).ReplaceLineEndings("\n");

        foreach (var (line, notRead) in party.Single(member => member.Name == "cleric.yml").Formulas("AC"))
        {
            page.Should().Contain($"|     {line} ");
            notRead.Should().BeEmpty();
        }

        // The rogue, as the page prints the steps of the value: the step, its line, what it did not read, and its place.
        var rogue = party.Single(member => member.Name == "rogue.yml");
        var (title, steps) = rogue.Steps("FinesseAttack");
        var (said, unread) = rogue.Formulas("FinesseAttack").Single();
        var at = rogue.Character!.Sheet.Explain("FinesseAttack").Single().At;

        unread.Should().NotBeEmpty("the page shows a branch a formula did not take");
        page.Should().Contain($"{title}\n  {steps.Single()}\n    {said}\n    did not read {string.Join(", ", unread)}\n    {at}\n");
    }

    // The page of the studio has what a skill would change on the sheet of the fighter, and no printout plays a click:
    // a rule that gives the skill something else changes it, and so does a skill added above it.
    [Test]
    public void WhatAnOptionWouldChangeOnThePageOfTheStudioIsWhatTheRulesGiveToday()
    {
        var borin = Studio.Party.Load(Path.Combine(Repository, "rules", "dnd5e"), [Path.Combine(Repository, "characters", "dnd5e", "fighter.yml")])
            .Members.Single();
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "the-studio.md")).ReplaceLineEndings("\n");

        // His one choice as the window lists it, down to the skill the page clicks, and its place.
        var (skills, lines) = borin.ToChoose.Single();
        var clicked = lines.Single(line => line.Option?.Name == "Athletics Proficiency");
        page.Should().Contain(string.Join("\n", lines.TakeWhile(line => line != clicked).Append(clicked).Select(line => line.Line)));
        page.Should().Contain($"{skills.At}");

        var (would, refused) = borin.IfPicked(skills, clicked.Option!);
        refused.Should().BeNull();

        foreach (var line in would)
            page.Should().Contain(line);

        // The two skills the page clicks one after the other, tried together: every line of their box.
        var second = lines.Single(line => line.Option?.Name == "Perception Proficiency").Option!;

        foreach (var line in borin.IfTried([(skills, clicked.Option!), (skills, second)], []).Lines)
            page.Should().Contain(line);

        // One more level, of which the page has the first lines of the box and the feature it gives. And what its bullets say.
        var rules = borin.Book!;
        var level = borin.IfTried([], [rules.Layer("Fighter 5")]).Lines;
        level.Take(6).Should().Equal(
            "Values", "  Level             5, was 4", "  XPForLevel        6500, was 2700", "  Proficiency       3, was 2",
            "  HP                54, was 44", "  Attacks           2, was 1");
        level.Should().Contain("  Extra Attack (Extra Attack)                 new");

        foreach (var line in level.Take(6).Append(level.Single(line => line.Contains("Extra Attack"))))
            page.Should().Contain(line);

        borin.IfTried([], [rules.Layer("Shield")]).Lines.Should().Contain(line => line.StartsWith("  AC ") && line.EndsWith(" 19, was 17"));
        page.Should().Contain("With a `Shield`, his `AC` would be 19.");
        borin.IfTried([], [rules.Layer("Fighter 6")]).Lines.Should().Contain("  Requires Fighter 5 (Fighter 6)  new")
            .And.Contain("  Ability Score Improvement, for Fighter 6  new");
        page.Should().Contain("`Requires Fighter 5 (Fighter 6)  new`");
        borin.IfTried([(skills, clicked.Option!)], [rules.Layer("Fighter 5")]).Lines
            .Should().Contain(line => line.StartsWith("  Athletics ") && line.EndsWith(" 7, was 4"));
        page.Should().Contain("with both, `Athletics` would be 7.");
    }

    // The page of the studio gives a shield to the Borin of the Friday table, and no printout plays a click:
    // a rule or a line of his file that changes moves what the box says, and the line the shield is written at.
    [Test]
    public void LayerGivenOnThePageOfTheStudioIsWrittenWhereThePageSays()
    {
        var table = Path.Combine(Repository, "tables", "friday");
        var borin = Studio.Party.Load(table, [Path.Combine(table, "party")]).Members.Single();
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "the-studio.md")).ReplaceLineEndings("\n");
        var shield = borin.Book!.Layer("Shield");

        // Every line of the box, in its order, between the title and the line that says no file is changed.
        var box = borin.IfTried([], [shield]).Lines.Select(line => $"  |   {line}".PadRight(56) + " |");
        page.Should().Contain($"What Shield would change                             |\n{string.Join("\n", box)}\n  | No file is changed.");

        var (text, lines, refused) = borin.WithLayers([shield]);
        refused.Should().BeNull();
        page.Should().Contain($"`Shield is in {borin.Name}, line {lines.Single()}.`");

        // The lines of his file on the page: the last two layers he had, and the shield under them.
        var line = (int)lines.Single();
        page.Should().Contain($"```yaml\n{string.Join("\n", text.ReplaceLineEndings("\n").Split('\n')[(line - 3)..line])}\n```");
    }

    // The new layer of the page of the studio: the file the page shows is the one a click writes,
    // and changed as the page changes it, it adds to Borin what the page says.
    [Test]
    public void LayerMadeOnThePageOfTheStudioIsWrittenAsThePageSays()
    {
        var page = File.ReadAllText(Path.Combine(Repository, "docs", "the-studio.md")).ReplaceLineEndings("\n");
        var book = Path.Combine(Repository, "rules", "dnd5e");
        var friday = Path.Combine(Repository, "tables", "friday");

        var (text, line) = Rulebook.LayerLike(File.ReadAllText(Path.Combine(book, "equipment", "armor.yml")), "Shield", "Tower Shield",
            "Copied from Shield in equipment/armor.yml.")!.Value;

        page.Should().Contain($"```yaml\n{text.ReplaceLineEndings("\n")}```");
        page.Should().Contain($"`Tower Shield is in rules/tower-shield.yml, line {line}.`");

        var table = Directory.CreateTempSubdirectory("anyrpg-tests").FullName;

        try
        {
            File.WriteAllText(Path.Combine(table, "table.yml"), $"book: '{book}'");
            Directory.CreateDirectory(Path.Combine(table, "rules"));
            foreach (var file in Directory.GetFiles(Path.Combine(friday, "rules")))
                File.Copy(file, Path.Combine(table, "rules", Path.GetFileName(file)));

            text.Should().Contain("AC: { add: 2 }");
            File.WriteAllText(Path.Combine(table, "rules", "tower-shield.yml"), text.Replace("AC: { add: 2 }", "AC: { add: 3 }"));

            var borin = Studio.Party.Load(table, [Path.Combine(friday, "party")]).Members.Single();

            borin.IfTried([], [borin.Book!.Layer("Tower Shield")]).Lines
                .Should().Contain(said => said.TrimStart().StartsWith("AC ") && said.EndsWith(" 20, was 17"));
            page.Should().Contain("the box now says 20 for Borin's `AC`, where his sheet says 17.");
        }
        finally
        {
            Directory.Delete(table, recursive: true);
        }
    }

    [TestCaseSource(nameof(Printouts))]
    public void PrintoutIsWhatTheProgramPrints(string file, int line)
    {
        var page = Page.Read(file);
        if (!page.Lines[line - 1].EndsWith(" -->"))
            Assert.Fail($"{file}, line {line}: the printed by comment does not end on its line. Write it on one line, ending with -->.");

        var printouts = page.Printouts;
        var index = printouts.FindIndex(printout => printout.Line == line);
        var steps = StepsOf(page, upTo: index);
        var step = steps[index];

        using var folder = new AnyRpgFolder();
        var printed = new List<string>();
        try
        {
            foreach (var change in steps.Take(index).SelectMany(earlier => earlier.Changes))
                change(folder, page);

            // A step of several changes runs after each of them, and a step of none runs once.
            foreach (var change in step.Changes.DefaultIfEmpty((_, _) => { }))
            {
                change(folder, page);
                var run = step.Run?.Invoke(folder, page) ?? Anyrpg(folder, step.Comment);
                printed.AddRange(run.Lines().Select(text => text.TrimEnd()));
            }
        }
        catch (StepException problem)
        {
            Assert.Fail($"{file}, line {line}: the page cannot be played up to here. {problem.Message}");
        }

        var wrong = Compare(printouts[index], step, printed);
        if (wrong != null)
            Assert.Fail($"""
                {file}, line {line}: {wrong}
                The comment: {printouts[index].Comment}
                The program prints:
                {string.Join("\n", printed.Select(text => $"  | {text}"))}
                """);
    }

    // Every printout of the pages, named by its page and the line of its comment: "wiki/Getting-started.md:34".
    private static IEnumerable<TestCaseData> Printouts() =>
        Directory.GetFiles(Path.Combine(Repository, "docs"), "*.md")
            .Concat(Directory.GetFiles(Path.Combine(Repository, "wiki"), "*.md"))
            .Select(path => Path.GetRelativePath(Repository, path).Replace('\\', '/'))
            .Prepend("README.md")
            .Order(StringComparer.Ordinal)
            .SelectMany(file => Page.Read(file).Printouts.Select(printout =>
                new TestCaseData(file, printout.Line).SetArgDisplayNames($"{file}:{printout.Line}")));

    /// <summary>
    /// The C# examples of Using the engine from code with no printout under them are built and run all the same,
    /// so that a change to the engine cannot break one unseen. A comment at the end of a line says what it gives:
    /// <c>// 15</c> is a line of what is printed, and <c>// throws: </c> the message the program stops with.
    /// </summary>
    [TestCaseSource(nameof(Examples))]
    public void CSharpExampleGivesWhatItsCommentsSay(string after)
    {
        var page = Page.Read(UsingTheEngine);
        using var folder = new AnyRpgFolder();
        var printed = folder.RunCSharp(Programs[after](page));

        var unsaid = Said(page.CSharp(after))
            .Where(said => said.StartsWith(Throws) ? !printed.Contains(said[Throws.Length..]) : !printed.Lines().Contains(said))
            .ToList();
        if (unsaid.Count > 0)
            Assert.Fail($"""
                {UsingTheEngine}, the C# after '{after}': its comments say what the program no longer gives: {string.Join(", ", unsaid)}
                The program prints:
                {string.Join("\n", printed.Lines().Select(text => $"  | {text}"))}
                """);
    }

    // The C# examples with no printout, named by the words their block follows: "## Answer choices".
    private static IEnumerable<string> Examples() => Programs.Keys;

    // The steps that play a page up to a printout. A page left out of Plays has only bare commands, like
    // "anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC": they need no step, and run on a copy of the repository as it is.
    private static Step[] StepsOf(Page page, int upTo)
    {
        var printouts = page.Printouts;

        if (!Plays.TryGetValue(page.File, out var steps))
        {
            var said = printouts[upTo];
            if (!IsBare(said.Comment))
                Assert.Fail($"{page.File}, line {said.Line}: the comment says more than a command of anyrpg. "
                    + "Add the page to DocsTests.Plays, with a step for each printout that does what its comment says.");

            return [.. printouts.Select(printout => new Step(printout.Comment))];
        }

        for (var i = 0; i <= upTo; i++)
            if (i >= steps.Length || steps[i].Comment != printouts[i].Comment)
                Assert.Fail($"""
                    {page.File}, line {printouts[i].Line}: printout {i + 1} of the page has the comment
                      {printouts[i].Comment}
                    and step {i + 1} of the page in DocsTests.Plays plays
                      {(i < steps.Length ? steps[i].Comment : "nothing: there is no such step")}
                    A step does in code what its comment says in words: change them together.
                    """);

        if (upTo == printouts.Count - 1 && steps.Length > printouts.Count)
            Assert.Fail($"{page.File} has {printouts.Count} printouts, and DocsTests.Plays has {steps.Length} steps for it: "
                + $"take out the steps after \"{steps[printouts.Count - 1].Comment}\".");

        return steps;
    }

    // What anyrpg prints for each command of the comment, one after the other.
    private static string Anyrpg(AnyRpgFolder folder, string comment) =>
        string.Join("\n", CommandsOf(comment).Select(arguments => folder.Anyrpg(arguments).TrimEnd()));

    /// <summary>
    /// What is wrong with the printout, or null. A printout under its comment is compared line by line:
    /// it is a part of what is printed, and a <c>...</c> line stands for lines left out.
    /// A comment above words, not a printout, is compared with the words: each line printed is in them,
    /// or each quote the step names is in what is printed.
    /// </summary>
    private static string? Compare(Printout printout, Step step, List<string> printed)
    {
        if (printout.Block != null)
        {
            var at = 0;
            foreach (var (from, part) in Parts(printout))
            {
                var found = IndexOf(printed, part, at);
                if (found < 0)
                    return $"from line {from}, the page has lines the program no longer prints there:\n"
                        + string.Join("\n", part.Select(text => $"  | {text}"));
                at = found + part.Count;
            }

            return null;
        }

        if (step.Quotes.Length > 0)
        {
            var missing = step.Quotes.Where(quote => !Squeezed(string.Join("\n", printed)).Contains(Squeezed(quote))).ToList();
            return missing.Count == 0 ? null : $"the words of the page quote what the program no longer prints: {string.Join(", ", missing)}";
        }

        // A line the program starts with spaces, like the second way of its Usage, is quoted without them.
        var words = Squeezed(string.Join("\n", printout.Words));
        var unsaid = printed.Where(text => text.Length > 0 && !words.Contains(Squeezed(text.Trim()))).ToList();
        return unsaid.Count == 0 ? null : $"the words under the comment do not say what the program prints: {string.Join(", ", unsaid)}";
    }

    // The runs of lines of a printout between its "..." lines, each with the line of the page it starts at.
    private static IEnumerable<(int From, List<string> Lines)> Parts(Printout printout)
    {
        var part = new List<string>();
        var from = printout.BlockLine;

        for (var i = 0; i < printout.Block!.Length; i++)
        {
            var text = printout.Block[i].TrimEnd();
            if (text.Trim() != "...")
            {
                part.Add(text);
                continue;
            }

            if (part.Count > 0)
                yield return (from, part);
            part = [];
            from = printout.BlockLine + i + 1;
        }

        if (part.Count > 0)
            yield return (from, part);
    }

    private static int IndexOf(List<string> printed, List<string> part, int from)
    {
        for (var i = from; i + part.Count <= printed.Count; i++)
            if (printed.Skip(i).Take(part.Count).SequenceEqual(part))
                return i;

        return -1;
    }

    // A quote in the words of a page need not line up its columns as the program does.
    private static string Squeezed(string text) => Regex.Replace(text, " +", " ");

    // "anyrpg rules/dnd5e fighter.yml AC, with ..." runs anyrpg once, with three arguments; "anyrpg; anyrpg a b" runs it twice.
    private static IEnumerable<string[]> CommandsOf(string comment) =>
        comment.Split(';')
            .Select(part => part.Split(',', '(')[0].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(words => words.Length > 0 && words[0] == "anyrpg")
            .Select(words => words[1..]);

    private static bool IsBare(string comment) => comment.StartsWith("anyrpg ") && comment.IndexOfAny([',', ';', '(']) < 0;

    // ponytail: the pages are read where they are, in the folder above the tests that holds AnyRpg.slnx,
    // not copied next to the tests like the rules.
    private static readonly string Repository = FolderWith("AnyRpg.slnx");

    private static string FolderWith(string file)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, file)))
            folder = folder.Parent ?? throw new InvalidOperationException($"No folder above the tests holds {file}.");

        return folder.FullName;
    }

    /// <summary>
    /// How a printout was printed, in code: the changes the page made to the repository before it, and the run.
    /// A step of several changes runs after each, and the printout is what all the runs print, one after the other.
    /// </summary>
    private sealed record Step(string Comment, params Action<AnyRpgFolder, Page>[] Changes)
    {
        /// <summary>
        /// For a comment above words, not a printout: what the words rely on, as the program prints it.
        /// Each quote is looked for in what is printed, not in the words: the words and the quotes change together.
        /// </summary>
        public string[] Quotes { get; init; } = [];

        /// <summary>What runs, when the comment names no command of anyrpg: the C# of a page.</summary>
        public Func<AnyRpgFolder, Page, string>? Run { get; init; }
    }

    private const string Fighter = "characters/dnd5e/fighter.yml";
    private const string Goblin = "characters/dnd5e/monsters/goblin.yml";
    private const string Dwarf = "rules/dnd5e/races/dwarf.yml";
    private const string Elf = "rules/dnd5e/races/elf.yml";
    private const string Ours = "tables/ours/table.yml";
    private const string Borin = "tables/ours/party/borin.yml";
    private const string ForgeDwarf = "tables/ours/rules/forge-dwarf.yml";
    private const string Cloak = "tables/ours/rules/cloak.yml";
    private const string OurTable = "tables/ours/rules/our-table.yml";
    private const string Scratch = "rules/dnd5e/scratch.yml";
    private const string Base = "mine/couriers/base.yml";
    private const string Homelands = "mine/couriers/homelands.yml";
    private const string Gear = "mine/couriers/gear.yml";
    private const string Callings = "mine/couriers/callings.yml";
    private const string Courier = "mine/courier.yml";
    private const string Paths = @"anyrpg; anyrpg courier.yml rules/couriers; anyrpg rules/couriers courier.yml Nope; anyrpg rules/courier courier.yml; anyrpg rules/couriers curier.yml; all from C:\Code\AnyRpg";

    /// <summary>
    /// How each page that changes something got to its printouts: one step for each printout, in the order of the page.
    /// The steps of a page are played one after the other, as a reader does them: each starts where the one before left.
    /// </summary>
    private static readonly Dictionary<string, Step[]> Plays = new()
    {
        ["README.md"] =
        [
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml"),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC ArmorBase"),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml Initiative"),
            new("""anyrpg rules/dnd5e characters/dnd5e/fighter.yml Initiative, after adding "Initiative: { add: 1 }" under "Speed: { add: 25 }" in rules/dnd5e/races/dwarf.yml""",
                (folder, _) => folder.Change(Dwarf, "  Speed: { add: 25 }\n", "  Speed: { add: 25 }\n  Initiative: { add: 1 }\n")),
        ],

        ["docs/rule-files.md"] =
        [
            new("anyrpg rules/couriers courier.yml",
                (folder, _) => folder.Write("courier.yml", Page.Read("rules/couriers/README.md").Yaml(after: "## A courier"))),
            new("anyrpg rules/couriers courier.yml Grit Stamina"),
            new("anyrpg charms courier.yml Grit, where charms holds a Base with Grit: 0, the Lucky Charm and the Saint's Medal above, and courier.yml is: base: Base, values: Grit: 4, layers: [Lucky Charm, Saint's Medal]",
                (folder, page) => folder
                    .Write("charms/charms.yml", "name: Base\nsheet:\n  Grit: 0\n---\n" + page.Yaml(after: "### Adding up to a cap") + "---\n" + page.Yaml(after: "A saint's medal adds 2"))
                    .Write("courier.yml", "base: Base\nvalues:\n  Grit: 4\nlayers: [Lucky Charm, Saint's Medal]\n")),
            new("anyrpg charms courier.yml Grit, with layers: [Saint's Medal, Lucky Charm] in courier.yml",
                (folder, _) => folder.Change("courier.yml", "[Lucky Charm, Saint's Medal]", "[Saint's Medal, Lucky Charm]")),
            new("anyrpg checks strong.yml, where checks holds the Base above and strong.yml is: base: Base, values: Strength: 22",
                (folder, page) => folder
                    .Write("checks/base.yml", page.Yaml(after: "## Checks"))
                    .Write("strong.yml", "base: Base\nvalues:\n  Strength: 22\n")),
            new("anyrpg boons courier.yml, where boons holds a Base, the Boon above, Mighty and Swift, and courier.yml is: base: Base, layers: [Boon, Boon], picks: Boon: [{ Gift: Mighty }]; the end of what it prints",
                (folder, page) => folder
                    .Write("boons/boons.yml", "name: Base\n---\n" + page.Yaml(after: "### Each copy answers its own choices") + "---\nname: Mighty\n---\nname: Swift\n")
                    .Write("courier.yml", "base: Base\nlayers: [Boon, Boon]\npicks:\n  Boon:\n    - Gift: Mighty\n")),
            new("anyrpg mule mule.yml, where mule holds the four layers above and mule.yml is: base: Mule, picks: Mule: Load: [Tent, Rope]",
                (folder, page) => folder
                    .Write("mule/mule.yml", page.Yaml(after: "### More than one way to answer"))
                    .Write("mule.yml", "base: Mule\npicks:\n  Mule:\n    Load: [Tent, Rope]\n")),
            new("anyrpg knight knight.yml, where knight holds Base, Squire and the Knight above, and knight.yml is: base: Base, layers: [Knight]",
                (folder, page) => folder
                    .Write("knight/knight.yml", "name: Base\n---\nname: Squire\n---\n" + page.Yaml(after: "## A layer that requires another"))
                    .Write("knight.yml", "base: Base\nlayers: [Knight]\n")),
            new("anyrpg guilds courier.yml, where guilds holds Base, the guilds Carters, Boatmen and Riders, and the Guild Pass above, and courier.yml is: base: Base, layers: [Guild Pass]",
                (folder, page) => folder
                    .Write("guilds/guilds.yml", "name: Base\n---\nname: Carters\n---\nname: Boatmen\n---\nname: Riders\n---\n" + page.Yaml(after: "### One of a list"))
                    .Write("courier.yml", "base: Base\nlayers: [Guild Pass]\n")),
            new("anyrpg cloak cloak.yml, where cloak holds the Grey Cloak and a Base with Level: 0 and Stealth: 0, and cloak.yml is: base: Base, values: Level: 3, layers: [Grey Cloak]",
                (folder, page) => folder
                    .Write("cloak/cloak.yml", "name: Base\nsheet:\n  Level: 0\n  Stealth: 0\n---\n" + page.Yaml(after: "## Facts about a layer"))
                    .Write("cloak.yml", "base: Base\nvalues:\n  Level: 3\nlayers: [Grey Cloak]\n")),
            new("anyrpg tables/friday tables/friday/party/borin.yml Initiative Speed"),
            new("anyrpg rules/dnd5e tables/friday/party/borin.yml"),
            new("anyrpg diff rules/dnd5e tables/friday characters/dnd5e"),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with ad for add in Constitution of rules/dnd5e/races/dwarf.yml",
                (folder, _) => folder.Change(Dwarf, "Constitution: { add: 2 }", "Constitution: { ad: 2 }")),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with Hil Dwarf for Hill Dwarf",
                (folder, _) => folder.Restore(Dwarf).Change(Fighter, "Subrace: Hill Dwarf", "Subrace: Hil Dwarf")),
            // The courier of the first printout again: the charms, the boons and the guild pass wrote courier.yml over it.
            new(Paths, (folder, _) => folder
                .Restore(Fighter)
                .Write("courier.yml", Page.Read("rules/couriers/README.md").Yaml(after: "## A courier")))
            {
                // A path is named whole, so the page has the folder it was printed in, as Windows writes it.
                Run = (folder, _) => Anyrpg(folder, Paths).Replace(folder.FullName, @"C:\Code\AnyRpg").Replace('/', '\\'),
            },
            new("anyrpg check rules/couriers"),
            new("anyrpg check rules/dnd5e characters/dnd5e"),
            new("anyrpg check rules/dnd5e characters/dnd5e, with ad for add in Constitution of races/dwarf.yml and in Dexterity of races/elf.yml",
                (folder, _) => folder
                    .Change(Dwarf, "Constitution: { add: 2 }", "Constitution: { ad: 2 }")
                    .Change(Elf, "Dexterity: { add: 2 }", "Dexterity: { ad: 2 }")),
            new("anyrpg check rules/dnd5e characters/dnd5e, with Hil Dwarf for Hill Dwarf in fighter.yml and Scimtar for Scimitar in monsters/goblin.yml",
                (folder, _) => folder
                    .Restore(Dwarf)
                    .Restore(Elf)
                    .Change(Fighter, "Subrace: Hill Dwarf", "Subrace: Hil Dwarf")
                    .Change(Goblin, "  - Scimitar\n", "  - Scimtar\n")),
            new("anyrpg check rules/couriers courier.yml, with the lines Wits: { add: Charm } and Charm: { add: Wits } added to the sheet of Pack Mule",
                (folder, _) => folder.Change("rules/couriers/gear.yml", "sheet:\n", "sheet:\n  Wits: { add: Charm }\n  Charm: { add: Wits }\n")),
            new("anyrpg diff rules/dnd5e tougher-dwarves characters/dnd5e, where tougher-dwarves is a copy of rules/dnd5e with HP: { add: 2 * Level } in the Hill Dwarf and 2 for each 1 in its Dwarven Toughness",
                (folder, _) => folder
                    .Restore(Fighter)
                    .Restore(Goblin)
                    .Copy("rules/dnd5e", "tougher-dwarves")
                    .Change("tougher-dwarves/races/dwarf.yml", "  HP: { add: Level }\n", "  HP: { add: 2 * Level }\n")
                    .Change("tougher-dwarves/races/dwarf.yml", "increases by 1, and by 1 more", "increases by 2, and by 2 more")),
            new("anyrpg diff rules/dnd5e stout-dwarves characters/dnd5e, where stout-dwarves is a copy of rules/dnd5e with name: Stout Dwarf for name: Hill Dwarf",
                (folder, _) => folder
                    .Copy("rules/dnd5e", "stout-dwarves")
                    .Change("stout-dwarves/races/dwarf.yml", "name: Hill Dwarf", "name: Stout Dwarf")),
            new("anyrpg diff rules/dnd5e one-letter characters/dnd5e, where one-letter is a copy of rules/dnd5e with groups: Fighting Styl in the Defense Fighting Style",
                (folder, _) => folder
                    .Copy("rules/dnd5e", "one-letter")
                    .Change("one-letter/fighting-styles.yml", "name: Defense Fighting Style\ngroups: Fighting Style\n", "name: Defense Fighting Style\ngroups: Fighting Styl\n")),
        ],

        ["wiki/Change-a-rule.md"] =
        [
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml Initiative, with Initiative and Stout Heart added to races/dwarf.yml",
                (folder, page) => folder
                    .Change(Dwarf, "  SlowedByHeavyArmor: { at_most: 0 }\n", "  SlowedByHeavyArmor: { at_most: 0 }\n  Initiative: { add: 1 }\n")
                    .Change(Dwarf, "\n---\n", "\n" + page.Yaml(after: "So that the sheet says it in words too") + "---\n")),
            // From here the page plays a table of its own: the book it names, and Borin, a copy of the fighter in its party.
            new("anyrpg tables/ours tables/ours/party/borin.yml Initiative, with tables/ours/table.yml made and fighter.yml copied to its party as borin.yml",
                (folder, page) => folder
                    .Write(Ours, page.Yaml(after: "and in it a file `table.yml`"))
                    .Write(Borin, folder.Read(Fighter)))
            {
                Quotes = ["Initiative 2", "Base: Creature  add 1  reads DexterityMod", "Dwarf           add 1"],
            },
            new("anyrpg tables/ours tables/ours/party/borin.yml Strength, with rules/forge-dwarf.yml and the Forge Dwarf picked",
                (folder, page) => folder
                    .Write(ForgeDwarf, page.Yaml(after: "make a file `forge-dwarf.yml`"))
                    .Change(Borin, "Subrace: Hill Dwarf", "Subrace: Forge Dwarf")),
            new("anyrpg tables/ours tables/ours/party/borin.yml, with the Forge Dwarf picked and its groups line taken out",
                (folder, _) => folder.Change(ForgeDwarf, "groups: Dwarf Subrace\n", "")),
            new("anyrpg tables/ours tables/ours/party/borin.yml, with the Forge Dwarf, rules/cloak.yml, and Cloak of the Mountain under layers",
                (folder, page) => folder
                    .Write(ForgeDwarf, page.Yaml(after: "make a file `forge-dwarf.yml`"))
                    .Write(Cloak, page.Yaml(after: "make a file `cloak.yml`"))
                    .Change(Borin, "  - Chain Mail\n", "  - Chain Mail\n  - Cloak of the Mountain\n")),
            new("anyrpg tables/ours tables/ours/party/borin.yml ArmorBase, with the Forge Dwarf and the cloak, its AC line changed to ArmorBase",
                (folder, _) => folder.Change(Cloak, "  AC: { add: 1 }", "  ArmorBase: { add: 1 }")),
            new("anyrpg tables/ours tables/ours/party/borin.yml Initiative, with races/dwarf.yml as it ships, the Forge Dwarf, the cloak, and rules/our-table.yml under layers",
                (folder, page) => folder
                    .Change(Cloak, "  ArmorBase: { add: 1 }", "  AC: { add: 1 }")
                    .Restore(Dwarf)
                    .Write(OurTable, page.Yaml(after: "make `our-table.yml` in the `rules` of your table"))
                    .Change(Borin, "  - Cloak of the Mountain\n", "  - Cloak of the Mountain\n  - Our Table\n")),
            // The book knows no rule of the table. And the fighter that ships was never changed: the page says so, and this holds it.
            new("anyrpg rules/dnd5e tables/ours/party/borin.yml, with the table as it is",
                (folder, _) => folder.Read(Fighter).Should().Be(File.ReadAllText(Path.Combine(Repository, Fighter)).ReplaceLineEndings("\n"))),
            new("anyrpg tables/ours tables/ours/party/borin.yml, with Our Table, its Initiative line written Initative",
                (folder, _) => folder.Change(OurTable, "Initiative: { add: 1 }", "Initative: { add: 1 }")),
            new("anyrpg tables/ours tables/ours/party/borin.yml, with Our Table, its Stout Heart text changed to Initiative: +1 for every dwarf.",
                (folder, _) => folder
                    .Change(OurTable, "Initative: { add: 1 }", "Initiative: { add: 1 }")
                    .Change(OurTable, "Stout Heart: You add 1 to your initiative.", "Stout Heart: Initiative: +1 for every dwarf.")),
        ],

        ["wiki/Getting-started.md"] =
        [
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml"),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml HP; anyrpg rules/dnd5e characters/dnd5e/fighter.yml")
            {
                Quotes = ["Base: Fighter as first class", "Champion with Fighter 3"],
            },
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC ArmorBase"),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the four new lines two spaces further left",
                (folder, page) => folder.Change(Fighter, "  Fighter 1:\n", FourNewLines(page, left: 2) + "  Fighter 1:\n")),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the skills answered and the Longsword and Shield lines added",
                (folder, page) => folder
                    .Restore(Fighter)
                    .Change(Fighter, "  Fighter 1:\n", FourNewLines(page, left: 0) + "  Fighter 1:\n")
                    .Change(Fighter, "  - Chain Mail\n", page.Yaml(after: "### Wield a longsword and wear a shield"))),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the skills answered, the Longsword and Shield added, and Strength 21",
                (folder, _) => folder.Change(Fighter, "Strength: 16", "Strength: 21")),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the skills answered, the Longsword and Shield added, and Athletics misspelled",
                (folder, _) => folder
                    .Change(Fighter, "Strength: 21", "Strength: 16")
                    .Change(Fighter, "- Athletics Proficiency", "- Athletcs Proficiency")),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, after a copy of fighter.yml was put in rules/dnd5e",
                (folder, _) => folder.Restore(Fighter).Write("rules/dnd5e/fighter.yml", folder.Read(Fighter))),
        ],

        ["wiki/Glossary.md"] =
        [
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml")
            {
                Quotes = ["regain 1d10 + 4 hit points", "Champion with Fighter 3", "Second Wind (Fighter 1)"],
            },
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC HP Strength CriticalOn SimpleWeaponProficiency")
            {
                Quotes =
                [
                    "Base: Fighter as first class", "Fighter 1: Simple Weapon Proficiency", "Champion with Fighter 3", "Player add 16",
                    "AC 17", "HP 44", "Fighter 1: Defense Fighting Style", "Fighter 4: Strength +1", "Fighter 1 add 24 reads FighterLevel",
                ],
            },
        ],

        ["wiki/How-a-sheet-is-worked-out.md"] =
        [
            new("anyrpg rules/couriers courier.yml, with the lines Wits: { add: Charm } and Charm: { add: Wits } added to the sheet of Pack Mule",
                (folder, page) => folder
                    .Write("courier.yml", page.Yaml(after: "That is all the courier keeps"))
                    .Change("rules/couriers/gear.yml", "sheet:\n", "sheet:\n  Wits: { add: Charm }\n  Charm: { add: Wits }\n")),
            new("anyrpg rules/couriers courier.yml Stamina Load Pace",
                (folder, _) => folder.Restore("rules/couriers/gear.yml")),
            new("anyrpg rules/couriers courier.yml Grit, with rules/couriers/charms.yml as above, and Lucky Charm, then Saint's Medal, under layers in courier.yml",
                (folder, page) => folder
                    .Write("rules/couriers/charms.yml", page.Yaml(after: "make a file `charms.yml`"))
                    .Change("courier.yml", "  - Pack Mule\n", "  - Pack Mule\n  - Lucky Charm\n  - Saint's Medal\n")),
            new("anyrpg rules/couriers courier.yml Grit, with the two charms swapped in courier.yml",
                (folder, _) => folder.Change("courier.yml", "  - Lucky Charm\n  - Saint's Medal\n", "  - Saint's Medal\n  - Lucky Charm\n")),
            // The page deletes charms.yml too. That changes nothing printed once no charm is on the courier, so it stays here.
            new("anyrpg rules/couriers courier.yml, with Grit 5 in place of 3",
                (folder, _) => folder
                    .Change("courier.yml", "  - Saint's Medal\n  - Lucky Charm\n", "")
                    .Change("courier.yml", "Grit: 3", "Grit: 5")),
        ],

        ["wiki/The-YAML-you-need.md"] =
        [
            new("anyrpg rules/dnd5e borin.yml, with borin.yml the six lines above and Dexterity at the left edge; then one space before Dexterity; then four; then a tab in place of the spaces before Dexterity; then before Subrace",
                (folder, page) => folder.Write("borin.yml", SixLines(page).Replace("  Dexterity", "Dexterity")),
                (folder, page) => folder.Write("borin.yml", SixLines(page).Replace("  Dexterity", " Dexterity")),
                (folder, page) => folder.Write("borin.yml", SixLines(page).Replace("  Dexterity", "    Dexterity")),
                (folder, page) => folder.Write("borin.yml", SixLines(page).Replace("  Dexterity", "\tDexterity")),
                (folder, page) => folder.Write("borin.yml", SixLines(page).Replace("    Subrace", "\tSubrace"))),
            new("anyrpg rules/dnd5e borin.yml, with borin.yml the four lines above, \"  Dwarf\" and \"  Chain Mail\" without \"- \"",
                (folder, page) => folder.Write("borin.yml", page.Yaml(after: "## 3. A list").Replace("- ", ""))),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the three lines above in rules/dnd5e/scratch.yml",
                (folder, page) => folder.Write(Scratch, page.Yaml(after: "## 4. The short form"))),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the four lines above in rules/dnd5e/scratch.yml, no quotes on line 3; then none on line 4",
                (folder, page) => folder.Write(Scratch, WithoutQuotes(page.Yaml(after: "## 5. Quotes around a text"), line: 3)),
                (folder, page) => folder.Write(Scratch, WithoutQuotes(page.Yaml(after: "## 5. Quotes around a text"), line: 4))),
            new("anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the three lines above and a fourth, ---, in rules/dnd5e/scratch.yml",
                (folder, page) => folder.Write(Scratch, page.Yaml(after: "## 7. Several layers in one file") + "---\n")),
        ],

        // The C# examples run as the page runs them: as the Program.cs of a console program next to the AnyRpg folder.
        ["docs/using-the-engine-from-code.md"] =
        [
            new("dotnet run, in MySheet, with the Program.cs above")
            {
                Run = (folder, page) => folder.RunCSharp(page.CSharp(after: "Replace the content of `Program.cs` with:"), from: "MySheet"),
            },
            new("the code above, run from the AnyRpg folder")
            {
                Run = (folder, page) => folder.RunCSharp(CSharpProgram(page.CSharp(after: "## Load the rules once"), page.CSharp(after: "## Read the sheet"))),
            },
            new("CharacterFile.Write(monk), with the Monk of this page, once the loop picked Monk as first class, then Acrobatics Proficiency and Stealth Proficiency, then Flute Proficiency")
            {
                Run = (folder, page) => folder.RunCSharp(CSharpProgram(
                    page.CSharp(after: "## Load the rules once"),
                    page.CSharp(after: "## Make a character"),
                    """
                    // ponytail: what the player types in the loop, counted by hand in the lists it prints: Monk as first class is
                    // the 6th first class, Acrobatics and Stealth the 1st and 6th skills, the Flute the 21st tool or instrument.
                    // A layer that comes before one of them in its list moves it: count again in what the loop prints.
                    Console.SetIn(new StringReader("6\n1,6\n21\n"));
                    """,
                    page.CSharp(after: "A loop that asks the player"),
                    page.CSharp(after: "## Keep a character"),
                    """
                    Console.Write(File.ReadAllText("monk.yml"));
                    """)),
            },
            new("the code above, run from the AnyRpg folder, with Stealth Proficiency written Stealh Proficiency in monk.yml",
                (folder, page) => folder.Write("monk.yml", page.Yaml(after: "For the Monk of this page").Replace("Stealth Proficiency", "Stealh Proficiency")))
            {
                Run = (folder, page) => folder.RunCSharp(CSharpProgram(page.CSharp(after: "## Handle mistakes"))),
            },
        ],

        // "You need the files that Your first rule file leaves in mine": the courier game as it ships, and the courier of that page.
        ["wiki/Writing-a-class.md"] =
        [
            new("anyrpg mine/couriers mine/courier.yml RiderLevel",
                (folder, page) => folder
                    .Write("mine/couriers/base.yml", folder.Read("rules/couriers/base.yml"))
                    .Write("mine/couriers/homelands.yml", folder.Read("rules/couriers/homelands.yml"))
                    .Write("mine/couriers/gear.yml", folder.Read("rules/couriers/gear.yml"))
                    .Write(Courier, Page.Read("wiki/Your-first-rule-file.md").Yaml(after: "## What you wrote"))
                    .Write(Callings, page.Yaml(after: "## 1. Levels and counts"))
                    .Change(Courier, "picks:", "layers: [Rider 1, Rider 2]\npicks:")),
            new("anyrpg mine/couriers mine/courier.yml (its last lines)",
                (folder, page) => folder
                    .Change(Callings, "  2:\n    sheet:\n      Pace: { add: 1 }\n  3:\n", page.Yaml(after: "Levels 2 and 3 become:"))
                    .Change(Courier, "[Rider 1, Rider 2]", "[Rider 1, Rider 3]")),
            new("anyrpg mine/couriers mine/courier.yml",
                (folder, page) => folder
                    .Change(Courier, "[Rider 1, Rider 3]", "[Rider 1, Rider 2]")
                    .Change(Callings, "  1:\n    features:\n      Saddle-Born: You can sleep in the saddle.\n", page.Yaml(after: "Level 1 becomes:"))),
            new("anyrpg mine/couriers mine/courier.yml Stamina",
                (folder, _) => folder.Change(Courier, "[Rider 1, Rider 2]", "[Rider 1, Rider 2, Pack Mule]")),
            new("anyrpg mine/couriers mine/courier.yml (its last lines)",
                (folder, page) => folder
                    .Change(Courier, "[Rider 1, Rider 2, Pack Mule]", "[Rider 1, Rider 2]")
                    .Change(Callings, "  2:\n    requires: Rider 1\n    sheet:\n      Pace: { add: 1 }\n", page.Yaml(after: "Level 2 becomes:"))
                    .Append(Callings, page.Yaml(after: "The routes go at the end of `callings.yml`"))),
            new("anyrpg mine/couriers mine/courier.yml Pace",
                (folder, page) => folder
                    .Change(Courier, "picks:\n  Base:\n    Homeland: Hill Folk\n", page.Yaml(after: "`picks` becomes:"))
                    .Append(Callings, page.Yaml(after: "## 5. Parts that wait"))
                    .Change(Courier, "[Rider 1, Rider 2]", "[Rider 1, Rider 2, Rider 3]")),
        ],

        ["wiki/Your-first-rule-file.md"] =
        [
            new("anyrpg mine/couriers mine/courier.yml",
                (folder, page) => folder
                    .Write(Base, page.Yaml(after: "## 1. The base layer"))
                    .Write(Courier, page.Yaml(after: "## 2. Work out a sheet"))),
            new("anyrpg mine/couriers mine/courier.yml Grit Stamina",
                (folder, page) => folder
                    .Write(Homelands, page.Yaml(after: "## 3. A layer"))
                    .Append(Courier, "layers: [Hill Folk]\n")),
            new("anyrpg mine/couriers mine/courier.yml (its last lines)",
                (folder, page) => folder
                    .Write(Homelands, page.Yaml(after: "## 4. A choice"))
                    .Append(Base, page.Yaml(after: "At the end of `mine/couriers/base.yml`, add:"))
                    .Change(Courier, "layers: [Hill Folk]\n", "")),
            new("anyrpg mine/couriers mine/courier.yml Grit",
                (folder, page) => folder.Append(Courier, page.Yaml(after: "Answer it at the end of `mine/courier.yml`"))),
            new("anyrpg mine/couriers mine/courier.yml, with Grit: 5 in mine/courier.yml",
                (folder, page) => folder
                    .Change(Homelands, "  Pace: { add: 1 }\n", "  Pace: { add: 1 }\n  Homelands: 1\n")
                    .Change(Homelands, "  Charm: { add: 1 }\n", "  Charm: { add: 1 }\n  Homelands: 1\n")
                    .Change(Base, "choose:", page.Yaml(after: "## 5. A check") + "choose:")
                    .Change(Courier, "Grit: 3", "Grit: 5")),
            new("anyrpg mine/couriers mine/courier.yml Pace",
                (folder, page) => folder
                    .Change(Courier, "Grit: 5", "Grit: 3")
                    .Write(Gear, page.Yaml(after: "## 6. An item"))
                    .Change(Courier, "picks:", "layers: [Pack Mule]\npicks:")),
            new("anyrpg mine/couriers mine/courier.yml, with Stamina: 10 + Grt * 2 in base.yml",
                (folder, _) => folder
                    .Change(Courier, "layers: [Pack Mule]\n", "")
                    .Change(Base, "10 + Grit * 2", "10 + Grt * 2")),
            new("anyrpg mine/couriers mine/courier.yml, with Grit: { ad: 1 } in homelands.yml",
                (folder, _) => folder
                    .Change(Base, "10 + Grt * 2", "10 + Grit * 2")
                    .Change(Homelands, "Grit: { add: 1 }", "Grit: { ad: 1 }")),
            new("anyrpg mine/couriers mine/courier.yml, with Grt: { add: 1 } in homelands.yml",
                (folder, _) => folder.Change(Homelands, "Grit: { ad: 1 }", "Grt: { add: 1 }")),
        ],
    };

    private const string UsingTheEngine = "docs/using-the-engine-from-code.md";

    /// <summary>
    /// The C# examples of Using the engine from code with no printout, by the words their block follows,
    /// each as the program a reader runs: the code of the page it needs first, then the block.
    /// </summary>
    private static readonly Dictionary<string, Func<Page, string>> Programs = new()
    {
        ["as most likely a typo"] = page => CSharpProgram(page.CSharp(after: "## Load the rules once"), page.CSharp(after: "as most likely a typo")),
        ["can point at the line"] = page => CSharpProgram(page.CSharp(after: "## Load the rules once"), page.CSharp(after: "can point at the line")),
        ["## Answer choices"] = page => CSharpProgram(
            page.CSharp(after: "## Load the rules once"),
            """
            // The cleric of the page: a character with Cleric 1.
            var cleric = new Character(rules.Layer("Base"));
            cleric.Add(rules.Layer("Cleric 1"));
            """,
            page.CSharp(after: "## Answer choices"),
            """
            // What the two lines of the page count, printed.
            Console.WriteLine(rules.Options(fromCharacter).Count());
            Console.WriteLine(rules.Options(fromLayer).Count());
            """),
        ["## Layers written in C#"] = page => page.CSharp(after: "## Layers written in C#"),
    };

    // The lines Getting started marks "# new", moved left by as many spaces as asked.
    private static string FourNewLines(Page page, int left) => string.Concat(
        page.Yaml(after: "add the four lines marked `# new`").Split('\n')
            .Where(text => text.Contains("# new"))
            .Select(text => text[left..] + "\n"));

    private static string SixLines(Page page) => page.Yaml(after: "## 2. Two spaces further in");

    private static string WithoutQuotes(string yaml, int line) =>
        string.Join("\n", yaml.Split('\n').Select((text, index) => index == line - 1 ? text.Replace("\"", "") : text));

    // A program of the C# of a page: the using lines of every part first, as C# wants them, then the statements in order.
    // The parts after the first program of the page leave out its two using lines.
    private static string CSharpProgram(params string[] parts)
    {
        var lines = parts.SelectMany(part => part.Split('\n')).ToList();
        var usings = lines.Where(IsUsing).Prepend("using AnyRpg.Rules;").Prepend("using AnyRpg.Core;").Distinct();

        return string.Join("\n", usings.Concat(lines.Where(text => !IsUsing(text))));
    }

    private static bool IsUsing(string line) => Regex.IsMatch(line, @"^using [\w.]+;$");

    private const string Throws = "throws: ";

    // The comments at the end of the lines of C#: "Console.WriteLine(courier.Sheet["Parcels"]);  // 7" says 7.
    private static IEnumerable<string> Said(string csharp) =>
        Regex.Matches(csharp, @"; +// (.+)$", RegexOptions.Multiline).Select(match => match.Groups[1].Value);

    /// <summary>A printout: the comment that says how it was printed, and the block under it, or the words.</summary>
    private sealed record Printout(int Line, string Comment, string[]? Block, int BlockLine, string[] Words);

    /// <summary>A page of the docs, with its lines as written, whatever the line ends of the machine.</summary>
    private sealed class Page
    {
        // No space at the end: a comment that goes on to the next line right after the colon counts too.
        private const string Opening = "<!-- printed by:";

        private Page(string file, string[] lines)
        {
            File = file;
            Lines = lines;
        }

        public string File { get; }

        public string[] Lines { get; }

        public static Page Read(string file) =>
            new(file, System.IO.File.ReadAllText(Path.Combine(Repository, file)).Lines());

        /// <summary>
        /// The comments that say how a printout was printed, each with what is under it.
        /// A comment that goes on to the next line counts too, so that its test fails instead of leaving it out.
        /// </summary>
        public List<Printout> Printouts => Lines
            .Select((text, index) => (Text: text, Index: index))
            .Where(line => line.Text.StartsWith(Opening))
            .Select(line => Under(line.Index, line.Text[Opening.Length..].Replace(" -->", "").Trim()))
            .ToList();

        // A fence right under the comments is a printout; anything else is words, up to the next empty line.
        private Printout Under(int index, string comment)
        {
            var next = index + 1;
            while (next < Lines.Length && Lines[next].StartsWith(Opening))
                next++;

            if (next < Lines.Length && Lines[next].StartsWith("```"))
            {
                var end = Array.FindIndex(Lines, next + 1, text => text.StartsWith("```"));
                return new(index + 1, comment, Lines[(next + 1)..end], next + 2, []);
            }

            var words = Lines.Skip(next).TakeWhile(text => text.Trim().Length > 0).ToArray();
            return new(index + 1, comment, null, 0, words);
        }

        /// <summary>The YAML of the first <c>```yaml</c> block after the first line that holds the words.</summary>
        public string Yaml(string after) => Fenced("```yaml", after);

        /// <summary>The C# of the first <c>```csharp</c> block after the first line that holds the words.</summary>
        public string CSharp(string after) => Fenced("```csharp", after);

        private string Fenced(string fence, string after)
        {
            var line = Array.FindIndex(Lines, text => text.Contains(after, StringComparison.Ordinal));
            if (line < 0)
                throw new StepException($"{File} has no line with '{after}'.");

            var start = Array.FindIndex(Lines, line, text => text.StartsWith(fence));
            if (start < 0)
                throw new StepException($"{File} has no {fence} block after '{after}'.");

            var end = Array.FindIndex(Lines, start + 1, text => text.StartsWith("```"));
            return string.Concat(Lines[(start + 1)..end].Select(text => text + "\n"));
        }
    }

    /// <summary>A step that does not fit the page or the files any more.</summary>
    private sealed class StepException(string message) : Exception(message);

    /// <summary>
    /// A copy of the AnyRpg folder, as the pages call the repository: its rules, its characters and its tables, in a folder of its own.
    /// The C# of a page goes in MySheet, next to it. The changes of a page are made here, never in the repository.
    /// </summary>
    private sealed class AnyRpgFolder : IDisposable
    {
        private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("anyrpg-docs");

        public AnyRpgFolder()
        {
            FullName = Path.Combine(_scratch.FullName, "AnyRpg");

            foreach (var folder in new[] { "rules", "characters", "tables" })
                foreach (var file in Directory.GetFiles(Path.Combine(Repository, folder), "*", SearchOption.AllDirectories))
                    Write(Path.GetRelativePath(Repository, file), File.ReadAllText(file));
        }

        public string FullName { get; }

        public string Read(string file) => File.ReadAllText(Full(file)).ReplaceLineEndings("\n");

        public AnyRpgFolder Write(string file, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Full(file))!);
            File.WriteAllText(Full(file), text.ReplaceLineEndings("\n"));
            return this;
        }

        /// <summary>Puts <c>with</c> in place of the first <c>text</c> of the file.</summary>
        public AnyRpgFolder Change(string file, string text, string with)
        {
            var now = Read(file);
            var at = now.IndexOf(text, StringComparison.Ordinal);
            if (at < 0)
                throw new StepException($"{file} has no '{text}'.");

            return Write(file, now[..at] + with + now[(at + text.Length)..]);
        }

        public AnyRpgFolder Append(string file, string text) => Write(file, Read(file) + text);

        /// <summary>Copies a folder, with all in it, to another.</summary>
        public AnyRpgFolder Copy(string folder, string to)
        {
            foreach (var file in Directory.GetFiles(Full(folder), "*", SearchOption.AllDirectories))
                Write(Path.Combine(to, Path.GetRelativePath(Full(folder), file)), File.ReadAllText(file));

            return this;
        }

        /// <summary>Puts back the file as the repository has it.</summary>
        public AnyRpgFolder Restore(string file) => Write(file, File.ReadAllText(Path.Combine(Repository, file)));

        /// <summary>
        /// What anyrpg prints, run from this folder: its paths start here, and its errors are printed too.
        /// The paths are the first two words, or every word after check or diff.
        /// </summary>
        public string Anyrpg(string[] arguments)
        {
            var printed = new StringWriter();
            var allPaths = arguments is ["check" or "diff", ..];
            Program.Run(arguments.Select((text, index) => (allPaths ? index > 0 : index < 2) ? Full(text) : text).ToArray(), printed, printed);
            return printed.ToString();
        }

        /// <summary>What a console program prints with this C# as its Program.cs, run from this folder or from MySheet.</summary>
        public string RunCSharp(string program, string from = "AnyRpg")
        {
            var sheet = Path.Combine(_scratch.FullName, "MySheet");
            Directory.CreateDirectory(sheet);
            File.WriteAllText(Path.Combine(sheet, "Program.cs"), program);
            File.WriteAllText(Path.Combine(sheet, "MySheet.csproj"), $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net10.0</TargetFramework>
                    <ImplicitUsings>enable</ImplicitUsings>
                    <Nullable>enable</Nullable>
                  </PropertyGroup>
                  <ItemGroup>
                    <ProjectReference Include="{Path.Combine(Repository, "src", "AnyRpg.Rules", "AnyRpg.Rules.csproj")}" />
                  </ItemGroup>
                </Project>
                """);

            // AnyRpg.Rules is built already, with the tests: MySheet builds nothing of the repository, and two can build at once.
            // A build server would outlive the build and hold its output open, and on Linux reading it would never end.
            var build = Dotnet(sheet, "build", "-c", Configuration, "--no-dependencies", "--disable-build-servers", "-nologo", "-v", "q");

            if (build.ExitCode != 0)
                throw new StepException($"Its C# does not build:\n{build.Printed}\n{program}");

            return Dotnet(Path.Combine(_scratch.FullName, from), Path.Combine(sheet, "bin", Configuration, "net10.0", "MySheet.dll")).Printed;
        }

        // Debug or Release, as the tests were built.
        private static readonly string Configuration =
            typeof(DocsTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;

        // Long enough for a first build on a slow machine, while the other tests build too. A program that waits for ever,
        // say for a line typed in, is stopped then.
        private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);

        private static (int ExitCode, string Printed) Dotnet(string folder, params string[] arguments)
        {
            var start = new ProcessStartInfo("dotnet", arguments) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(Limit))
            {
                process.Kill(entireProcessTree: true);
                throw new StepException($"dotnet {string.Join(" ", arguments)} did not end in {Limit.TotalMinutes} minutes, and was stopped.");
            }

            return (process.ExitCode, output.Result + errors.Result);
        }

        private string Full(string file) => Path.Combine(FullName, file);

        public void Dispose() => _scratch.Delete(recursive: true);
    }
}
