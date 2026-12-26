using System.Globalization;
using NCalc.Helpers;

namespace AnyRpg.Tests;

public class RuleFileTests
{
    // A line of a sheet says the values it names, in its formula, after up_to and after if: each once, whichever branch names it.
    // What it read of a sheet can be fewer, so the two together say the branch it took.
    [Test]
    public void LineOfASheetSaysTheValuesItNames()
    {
        var rules = Rulebook.Parse("name: Base\nsheet:\n  Grit: 0\n  Pace: 3\n  Luck: 1\n  Reach: 2\n  Armor: 10\n---\nname: Cloak\nsheet:\n"
            + "  Armor: { add: 'if(Grit > 1, Grit, Pace) + Grit', up_to: 10 + Luck, if: has(Reach) or Pace > unlimited }");

        rules.Layer("Cloak").Rules.OfType<FormulaRule>().Single().Names.Should().BeEquivalentTo("Grit", "Pace", "Luck", "Reach");
        rules.Layer("Base").Rules.OfType<FormulaRule>().Single(line => line.Value == "Pace").Names.Should().BeEmpty();
    }

    [Test]
    public void UnknownKeyIsReportedWithItsLine()
    {
        var parsing = () => Rulebook.Parse("""
            name: Dwarf
            sheet:
              Constitution: { ad: 2 }
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.");
    }

    // A program that points at the mistake, like an editor, does not have to cut the file and the line out of the message.
    [Test]
    public void MistakeGivesItsFileLineAndProblemApart()
    {
        var parsing = () => Rulebook.Parse("""
            name: Dwarf
            sheet:
              Constitution: { ad: 2 }
            """);

        var mistake = parsing.Should().Throw<RuleFileException>().Which;

        mistake.FileName.Should().Be("rules");
        mistake.Line.Should().Be(3);
        mistake.Problem.Should().Be("unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.");
        mistake.Message.Should().Be($"rules, line 3: {mistake.Problem}");
    }

    [Test]
    public void TwoOperationsOnOneLineAreRejected()
    {
        var parsing = () => Rulebook.Parse("""
            name: Belt
            sheet:
              Strength: { add: 2, at_least: 21 }
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: expected exactly one of: add, at_least, at_most, times.");
    }

    [Test]
    public void BrokenFormulaIsReportedWithItsLine()
    {
        var parsing = () => Rulebook.Parse("""
            name: Base
            sheet:
              AC: 10 +
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: '10 +' is not a valid formula.");
    }

    // Wherever a rule file holds a formula: an amount, a condition, a check, a pick, a description.
    [TestCase("sheet:\n  AC: 10 + Dexterty",
        "rules, line 7: '10 + Dexterty' reads 'Dexterty', which no layer defines.")]
    [TestCase("sheet:\n  AC: { add: 2, if: Dexterty > 12 }",
        "rules, line 7: 'Dexterty > 12' reads 'Dexterty', which no layer defines.")]
    [TestCase("sheet:\n  AC: if(1 > 2, Dexterty, 10)",
        "rules, line 7: 'if(1 > 2, Dexterty, 10)' reads 'Dexterty', which no layer defines.",
        Description = "in a branch the formula never takes")]
    [TestCase("checks:\n  Nimble: Dexterty > 12",
        "rules, line 7: 'Dexterty > 12' reads 'Dexterty', which no layer defines.")]
    [TestCase("choose:\n  Tricks:\n    pick: Dexterty\n    from: Base",
        "rules, line 8: 'Dexterty' reads 'Dexterty', which no layer defines.")]
    [TestCase("features:\n  Dodge: Add {Dexterty} to the roll.",
        "rules, line 7: 'Dexterty' reads 'Dexterty', which no layer defines.")]
    public void FormulaReadingAValueNoLayerGivesIsRejected(string content, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            sheet:
              Dexterity: 0
            ---
            name: Rogue
            {content}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    // signed writes a text, so it goes in a description only: an amount, a condition, a check or a pick is a number.
    [TestCase("sheet:\n  AC: signed(Dexterity)",
        "rules, line 7: 'signed(Dexterity)' calls 'signed', which writes a text: it goes only in a description.")]
    [TestCase("sheet:\n  AC: { add: 2, if: signed(Dexterity) > 1 }",
        "rules, line 7: 'signed(Dexterity) > 1' calls 'signed', which writes a text: it goes only in a description.")]
    [TestCase("checks:\n  Nimble: Signed(Dexterity) > 1",
        "rules, line 7: 'Signed(Dexterity) > 1' calls 'Signed', which writes a text: it goes only in a description.")]
    [TestCase("choose:\n  Tricks:\n    pick: SIGNED(Dexterity)\n    from: Base",
        "rules, line 8: 'SIGNED(Dexterity)' calls 'SIGNED', which writes a text: it goes only in a description.")]
    [TestCase("features:\n  Dodge: { text: Add 2., if: signed(Dexterity) > 1 }",
        "rules, line 7: 'signed(Dexterity) > 1' calls 'signed', which writes a text: it goes only in a description.")]
    public void SignedOutsideADescriptionIsRejected(string content, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            sheet:
              Dexterity: 0
            ---
            name: Rogue
            {content}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    // A line reads the sheet of the pass before, so it would read back its own change. Its if may read the value:
    // see SheetEngineTests.ValueThatReadsItselfWithoutAddingToItselfSettles.
    [TestCase("Speed: { add: -floor(Speed / 2) }",
        "rules, line 7: '-floor(Speed / 2)' reads 'Speed', the value its line changes.")]
    [TestCase("Speed: Speed + 5",
        "rules, line 7: 'Speed + 5' reads 'Speed', the value its line changes.",
        Description = "a bare formula is an add")]
    [TestCase("Speed: { add: 5, up_to: Speed + 10 }",
        "rules, line 7: 'Speed + 10' reads 'Speed', the value its line changes.",
        Description = "in the cap")]
    [TestCase("Speed:\n    times: if(Speed > 20, 0.5, 1)",
        "rules, line 8: 'if(Speed > 20, 0.5, 1)' reads 'Speed', the value its line changes.",
        Description = "in the long form")]
    public void LineThatReadsTheValueItChangesIsRejected(string line, string problem)
    {
        var parsing = () => Rulebook.Parse($$"""
            name: Base
            sheet:
              Speed: 30
            ---
            name: Tired
            sheet:
              {{line}}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [Test]
    public void FormulaCanReadWhatAnyLayerGives()
    {
        var parsing = () => Rulebook.Parse("""
            name: Base
            sheet:
              HP: 5 * MonkLevel + Blessing
            ---
            name: Monk
            counts: MonkLevel
            levels:
              1:
            ---
            name: Shrine
            with:
              Monk 1:
                sheet:
                  Blessing: { at_least: 1, if: MonkLevel > 0 }
            """);

        parsing.Should().NotThrow("counts gives MonkLevel, and a part of Shrine gives Blessing");
    }

    [TestCase("flor(Level / 2)", "rules, line 4: 'flor(Level / 2)' calls 'flor', which is no function.")]
    [TestCase("if(Level > 100, flor(Level), 2)",
        "rules, line 4: 'if(Level > 100, flor(Level), 2)' calls 'flor', which is no function.",
        Description = "in a branch the formula never takes")]
    public void FunctionThatDoesNotExistIsRejected(string formula, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 4
              Luck: {formula}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [TestCase("max(Level)", "Max() takes exactly 2 arguments")]
    [TestCase("max(Level, 2, 3)", "Max() takes exactly 2 arguments")]
    [TestCase("floor()", "Floor() takes exactly 1 argument")]
    [TestCase("MAX(Level)", "Max() takes exactly 2 arguments", Description = "in whatever case it is written")]
    [TestCase("max(Level, min(2))", "Min() takes exactly 2 arguments", Description = "inside another call")]
    [TestCase("if(Level > 100, max(Level), 2)", "Max() takes exactly 2 arguments",
        Description = "in a branch the formula never takes")]
    [TestCase("if(Level > 100 and max(Level) > 2, 1, 2)", "Max() takes exactly 2 arguments",
        Description = "after an 'and' that already says no")]
    public void FunctionGivenTheWrongCountOfArgumentsIsRejected(string formula, string whatTheLibrarySays)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 4
              Luck: "{formula}"
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage($"rules, line 4: '{formula}' cannot be worked out: {whatTheLibrarySays}");
    }

    // The count is checked by trying the call with 1 in every place, so every function must take a 1.
    [TestCaseSource(typeof(BuiltInFunctionHelper), nameof(BuiltInFunctionHelper.GetBuiltInFunctionNames))]
    public void EveryFunctionTakesOnesInSomeCount(string function)
    {
        string[] calls = [$"{function}(1)", $"{function}(1, 1)", $"{function}(1, 1, 1)"];

        calls.Where(IsRead).Should().NotBeEmpty();
    }

    private static bool IsRead(string formula)
    {
        try
        {
            Rulebook.Parse($"""
                name: Base
                sheet:
                  Luck: "{formula}"
                """);
            return true;
        }
        catch (RuleFileException)
        {
            return false;
        }
    }

    [TestCase("0", "rules, line 4: 'pick' must be a whole number like 2, written without a point, starting from 1.")]
    [TestCase("1.5", "rules, line 4: 'pick' must be a whole number like 2, written without a point, starting from 1.")]
    [TestCase("2.0", "rules, line 4: 'pick' must be a whole number like 2, written without a point, starting from 1.",
        Description = "whole, but written with a point")]
    [TestCase("Level +", "rules, line 4: 'Level +' is not a valid formula.")]
    public void PickIsCheckedWhenTheRulesAreRead(string pick, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Rogue
            choose:
              Skills:
                pick: {pick}
                from: Stealth Training
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [Test]
    public void NumberIsReadTheSameOnEveryMachine()
    {
        var machine = CultureInfo.CurrentCulture;
        var withAnotherPlusSign = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        withAnotherPlusSign.NumberFormat.PositiveSign = "plus";
        CultureInfo.CurrentCulture = withAnotherPlusSign;

        try
        {
            var rules = Rulebook.Parse("""
                name: Rogue
                choose:
                  Skills:
                    pick: +2
                    from: Stealth Training
                ---
                name: Stealth Training
                """);
            var rogue = new Character(rules.Layer("Rogue"));

            rogue.PicksAsked(rogue.ChoiceNamed("Skills")).Should().Be(2);
        }
        finally
        {
            CultureInfo.CurrentCulture = machine;
        }
    }

    [Test]
    public void EveryLevelAddsOneToWhatItsLayerCounts()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Monk
            counts: [Level, MonkLevel]
            levels:
              2:
            ---
            name: Rogue
            counts: Level
            levels:
              1:
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Monk 1"));
        character.Add(rules.Layer("Monk 2"));
        character.Add(rules.Layer("Rogue 1"));

        character.Sheet["Level"].Should().Be(3);
        character.Sheet["MonkLevel"].Should().Be(2);
        character.Sheet.Defines("RogueLevel").Should().BeFalse("the Rogue counts in Level only");
    }

    [Test]
    public void LevelsCountNothingUnlessTheFileSaysSo()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Monk
            levels:
              1:
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Monk 1"));

        character.Sheet.Values.Should().BeEmpty("the engine names no value of its own");
    }

    [Test]
    public void SheetNextToLevelsIsRejected()
    {
        var parsing = () => Rulebook.Parse("""
            name: Monk
            sheet:
              AC: 1
            levels:
              1:
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(
            "rules, line 2: next to 'levels' go only 'name', 'counts' and 'follows'; everything else goes inside a level.");
    }

    [Test]
    public void CountsWithoutLevelsIsRejected()
    {
        var parsing = () => Rulebook.Parse("""
            name: Dwarf
            counts: Level
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage("rules, line 2: 'counts' goes only next to 'levels'.");
    }

    // Each level would add 2 to it: most likely a slip, as a key written twice is.
    [TestCase("[Level, MonkLevel, Level]", "rules, line 2: Monk counts 'Level' twice.")]
    [TestCase("\n  - Level\n  - Level", "rules, line 4: Monk counts 'Level' twice.")]
    public void ValueCountedTwiceIsRejected(string counts, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Monk
            counts: {counts}
            levels:
              1:
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [TestCase("0")]
    [TestCase("2.0", Description = "whole, but written with a point")]
    public void LevelThatIsNotAWholeNumberFromOneIsRejected(string level)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Monk
            levels:
              1:
              {level}:
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 4: a level must be a whole number like 2, written without a point, starting from 1.");
    }

    [TestCase("1", "rules, line 5: Duplicate key 1", Description = "YAML itself refuses one key twice")]
    [TestCase("01", "rules, line 5: level 1 is written twice.")]
    public void LevelWrittenTwiceIsReportedWithItsLine(string again, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Monk
            levels:
              1:
              2:
              {again}:
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    // Inside a '[' or a '{', every line goes further in than the name it is the value of.
    // The YAML reader stops at a line that does not, and says nothing of its own.
    [TestCase("name: [Base\nsheet:\n  Level: 0", 2)]
    [TestCase("name: {Base\nsheet:\n  Level: 0", 2)]
    [TestCase("name: Base\nsheet:\n  Level: { add: 1\n  Speed: 30", 4)]
    [TestCase("name: Base\nsheet:\n  Level: { add: 1,\n  if: Speed > 0 }", 4,
        Description = "closed on a line indented as the name")]
    public void BracketLeftOpenIsReportedAtTheLineThatFollows(string text, int line)
    {
        var parsing = () => Rulebook.Parse(text);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage($"rules, line {line}: a '[' or '{{' above is still open here: " +
                "close it, or indent this line more.");
    }

    // A '!' at the start of a text makes a YAML tag, which no rule file needs.
    // The YAML reader refuses some tags with no word of its own.
    [TestCase("name: Base\nsheet:\n  Level: !<> 1\n  Speed: 30", 3)]
    [TestCase("name: Base\nsheet:\n  Level: !<::>\n\n\n  Speed: 30", 3)]
    [TestCase("name: Base\nsheet:\n  !<> Level: 1\n  Speed: 30", 3)]
    public void TagTheYamlReaderCannotReadIsAMistake(string text, int line)
    {
        var parsing = () => Rulebook.Parse(text);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage($"rules, line {line}: a '!' at the start of a text makes a YAML tag, " +
                "and this one cannot be read: put the text in quotes.");
    }

    // The YAML reader names a tab in the indentation where the mapping or the value before it starts, lines above.
    [TestCase("name: Base\nsheet:\n  Level: 0\n  Speed: 0\n\tLuck: 1", 5, Description = "after a value")]
    [TestCase("name: Monk\nlevels:\n  1:\n    sheet:\n      Level: 1\n  2:\n    sheet:\n\t  Level: 1", 8,
        Description = "in a mapping")]
    [TestCase("name: Base\n---\nname: Monk\nsheet:\n\tLevel: 1", 5, Description = "in the second layer")]
    [TestCase("name: Base\nabout:\n  Story: |\n    Born\n    \tin the hills.\nsheet:\n\tLevel: 1", 7,
        Description = "after a tab that a text keeps")]
    public void TabInTheIndentationIsReportedAtItsLine(string text, int line)
    {
        var parsing = () => Rulebook.Parse(text);

        parsing.Should().Throw<RuleFileException>().WithMessage($"rules, line {line}: *tab*");
    }

    // YAML reads a --- that ends a file as one more layer, with nothing in it.
    [TestCase("name: Base\n---", 3)]
    [TestCase("name: Base\n---\n", 3)]
    [TestCase("---", 2)]
    public void FileThatEndsWithThreeDashesIsRejected(string text, int line)
    {
        var parsing = () => Rulebook.Parse(text);

        parsing.Should().Throw<RuleFileException>().WithMessage($"rules, line {line}: a file must not end with ---.");
    }

    [Test]
    public void YamlNestedMoreThanAHundredDeepIsAMistake()
    {
        var parsing = () => Rulebook.Parse($"name: {new string('[', 101)}{new string(']', 101)}");

        parsing.Should().Throw<RuleFileException>().WithMessage("rules, line 1: *");
    }

    [Test]
    public void LevelsAndPartsAskChecksToo()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 0
              Wisdom: 0
            ---
            name: Monk
            levels:
              1:
                checks:
                  Monk needs Wisdom 13: Wisdom >= 13
            ---
            name: Way of the Open Hand
            with:
              Monk 1:
                checks:
                  Open Hand needs Wisdom 15: Wisdom >= 15
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Monk 1"));
        character.Add(rules.Layer("Way of the Open Hand"));

        character.Set("Wisdom", 14);

        character.FailedChecks().Should().Equal("Way of the Open Hand with Monk 1: Open Hand needs Wisdom 15");
    }

    [Test]
    public void StacksIsTrueOrFalse()
    {
        var parsing = () => Rulebook.Parse("""
            name: Strength +1
            stacks: twice
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 2: expected true or false here.");
    }

    [Test]
    public void TwoLayersWithOneNameAreRejected()
    {
        var parsing = () => Rulebook.Parse("""
            name: Monk 1
            ---
            name: Monk
            levels:
              1:
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: two layers are named 'Monk 1'; the other is at rules, line 1.");
    }

    [Test]
    public void LayerNamedLikeAPartOfAnotherIsRejected()
    {
        var parsing = () => Rulebook.Parse("""
            name: Squire
            ---
            name: Knight
            with:
              Squire:
            ---
            name: Knight with Squire
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 7: two layers are named 'Knight with Squire'; the other is at rules, line 3.");
    }

    [Test]
    public void LayerNamedLikeWhatThePlayerTypesInIsRejected()
    {
        var parsing = () => Rulebook.Parse("""
            name: Base
            ---
            name: Player
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: 'Player' is the name of what the player types in, so no layer can have it.");
    }

    [Test]
    public void TwoLayersWithOneNameAreReportedAtTheLinesOfTheirNames()
    {
        var parsing = () => Rulebook.Parse("""
            levels:
              1:
            name: Monk
            ---
            name: Other
            ---
            levels:
              1:
            name: Monk
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 9: two layers are named 'Monk 1'; the other is at rules, line 3.");
    }

    [Test]
    public void TwoLayersWithOneNameInTwoFilesNameBothFiles()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;

        try
        {
            File.WriteAllText(Path.Combine(folder, "base.yml"), """
                name: Base
                ---
                name: Monk
                levels:
                  1:
                """);
            File.WriteAllText(Path.Combine(folder, "monk.yml"), "name: Monk 1");

            // The files are read in the order of their names, so the one read later says where the first one is.
            var loading = () => Rulebook.Load(folder);

            loading.Should().Throw<RuleFileException>()
                .WithMessage("monk.yml, line 1: two layers are named 'Monk 1'; the other is at base.yml, line 3.");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // Every file of the rulebook folder is read as rules, a character file kept there too.
    [TestCase("base: Base\nlayers:\n  - Monk 1",
        "rules, line 1: this is a character file, not a rule file: keep it out of the rulebook folder.")]
    [TestCase("# Odo\nbase: Base\nabout:\n  Name: Odo\nvalues:\n  Strength: 16",
        "rules, line 2: this is a character file, not a rule file: keep it out of the rulebook folder.")]
    [TestCase("about:\n  Name: Odo", "rules, line 1: 'name' is missing.", Description = "a layer without its name")]
    [TestCase("name: Monk\nbase: Base", "rules, line 2: unknown key 'base'; *",
        Description = "a layer with a word of a character file")]
    public void CharacterFileReadAsRulesIsRefused(string text, string problem)
    {
        var parsing = () => Rulebook.Parse(text);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    // A message reads the same on every machine, so the docs can quote it.
    [Test]
    public void FileInASubfolderIsNamedWithASlash()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;

        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "races"));
            File.WriteAllText(Path.Combine(folder, "races", "dwarf.yml"), """
                name: Dwarf
                sheet:
                  Constitution: { ad: 2 }
                """);

            var loading = () => Rulebook.Load(folder);

            loading.Should().Throw<RuleFileException>()
                .WithMessage("races/dwarf.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // "C:" alone is the current folder of drive C. The test takes the drive its folder is on, and makes that folder the current one.
    [Test]
    [Platform("Win", Reason = "only Windows has a current folder for each drive")]
    public void DriveAloneIsTheCurrentFolderOfThatDrive()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var drive = Path.GetPathRoot(folder)!.TrimEnd('\\');
        var current = Environment.CurrentDirectory;

        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "races"));
            File.WriteAllText(Path.Combine(folder, "races", "dwarf.yml"), "name: Dwarf");
            Environment.CurrentDirectory = folder;

            var rules = Rulebook.Load(drive);

            rules.Layer("Dwarf").Name.Should().Be("Dwarf", "the files of a subfolder are read from the current folder, not from the root of the drive");
        }
        finally
        {
            Environment.CurrentDirectory = current;
            Directory.Delete(folder, recursive: true);
        }
    }

    // A machine hands out the files of a folder in an order of its own, so they are read by their path from the folder.
    [Test]
    public void OptionsComeInTheOrderOfTheFilesByName()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;

        try
        {
            File.WriteAllText(Path.Combine(folder, "base.yml"), """
                name: Base
                choose:
                  Pet:
                    pick: 1
                    from: Animal
                """);
            File.WriteAllText(Path.Combine(folder, "zz.yml"), "name: Zebra\ngroups: Animal");
            Directory.CreateDirectory(Path.Combine(folder, "aa"));
            File.WriteAllText(Path.Combine(folder, "aa", "x.yml"), "name: Aardvark\ngroups: Animal");

            var rules = Rulebook.Load(folder);

            rules.Offered(rules.Layer("Base").Choices.Single())
                .Should().Equal("Aardvark", "Zebra");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // Every layer of the D&D rules would make a message of 11,000 characters.
    [Test]
    public void UnknownLayerIsNamedAlone()
    {
        var rules = TestRulebook.Load();

        rules.Invoking(r => r.Layer("Palladin 1"))
            .Should().Throw<KeyNotFoundException>()
            .WithMessage("No layer named 'Palladin 1'.");
    }

    [Test]
    public void FileNamedYamlIsReadLikeOneNamedYml()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;

        try
        {
            File.WriteAllText(Path.Combine(folder, "base.yml"), "name: Base");
            File.WriteAllText(Path.Combine(folder, "dwarf.yaml"), "name: Dwarf");
            File.WriteAllText(Path.Combine(folder, "notes.txt"), "not rules");

            var rules = Rulebook.Load(folder);

            rules.Layer("Base").Name.Should().Be("Base");
            rules.Layer("Dwarf").Name.Should().Be("Dwarf");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // A layer like another: the text of a layer of a rule file under a new name, for a tool that makes a layer from a close one.

    private const string Shields =
        "# The shields of the book.\nname: Buckler\nsheet:\n  AC: { add: 1 }\n---\n# The one most carry.\nname: Shield  # the classic\n"
        + "about:\n  Cost: 10 gp  # in any town\nsheet:\n  # A hand is taken.\n  Hands: 1\n  AC: { add: 2 }\n\n---\nname: Pavise\nsheet:\n  AC: { add: 3 }";

    [Test]
    public void LayerLikeAnotherIsItsTextUnderTheNewNameWithTheCommentsInsideIt()
    {
        Rulebook.LayerLike(Shields, "Shield", "Tower Shield", "Copied from Shield in armor.yml.").Should().Be((
            "# Copied from Shield in armor.yml.\nname: Tower Shield  # the classic\nabout:\n  Cost: 10 gp  # in any town\nsheet:\n"
            + "  # A hand is taken.\n  Hands: 1\n  AC: { add: 2 }\n", 2L));
    }

    [TestCase("# The shields.\nname: Shield\nsheet:\n  AC: { add: 2 }\n---\nname: Pavise", "name: Tall\nsheet:\n  AC: { add: 2 }\n", 1,
        Description = "the first of a file, and not the comment above it")]
    [TestCase("name: Buckler\n---\nname: Shield\nsheet:\n  AC: { add: 2 }", "name: Tall\nsheet:\n  AC: { add: 2 }\n", 1,
        Description = "the last of a file that ends with no line break")]
    [TestCase("name: Buckler\r\n---\r\nname: Shield\r\nsheet:\r\n  AC: { add: 2 }\r\n---\r\nname: Pavise\r\n", "name: Tall\r\nsheet:\r\n  AC: { add: 2 }\r\n", 1,
        Description = "the line breaks of Windows")]
    [TestCase("name: Shield\rsheet:\r  AC: { add: 2 }\r---\rname: Pavise\r", "name: Tall\rsheet:\r  AC: { add: 2 }\r", 1,
        Description = "the line breaks of an old Mac")]
    [TestCase("groups: [Gear]\nname: Shield\nsheet:\n  AC: { add: 2 }\n", "groups: [Gear]\nname: Tall\nsheet:\n  AC: { add: 2 }\n", 2,
        Description = "a name that is not the first word")]
    [TestCase("name: \"Shield\"\nsheet:\n  AC: { add: 2 }\n", "name: Tall\nsheet:\n  AC: { add: 2 }\n", 1,
        Description = "a name between double quotes")]
    [TestCase("name: 'Shield'   # worn\nsheet:\n  AC: { add: 2 }\n", "name: Tall   # worn\nsheet:\n  AC: { add: 2 }\n", 1,
        Description = "a name between single quotes")]
    [TestCase("{ name: Shield, sheet: { AC: { add: 2 } } }\n---\nname: Pavise", "{ name: Tall, sheet: { AC: { add: 2 } } }\n", 1,
        Description = "between braces")]
    [TestCase("  name: Shield\n  sheet:\n    AC: { add: 2 }\n", "  name: Tall\n  sheet:\n    AC: { add: 2 }\n", 1,
        Description = "every line further in")]
    [TestCase("name: Shield\nsheet:\n  AC: { add: 2 }\n...\n---\nname: Pavise", "name: Tall\nsheet:\n  AC: { add: 2 }\n", 1,
        Description = "a mark that ends it")]
    [TestCase("name: Shield\nsheet:\n  AC: { add: 2 }\nwith:\n  Pavise:\n    sheet:\n      AC: { add: 1 }\n---\nname: Pavise",
        "name: Tall\nsheet:\n  AC: { add: 2 }\nwith:\n  Pavise:\n    sheet:\n      AC: { add: 1 }\n", 1,
        Description = "with its parts")]
    public void LayerLikeAnotherIsWhatTheFileWritesFromItsFirstWordToTheNextLayer(string text, string copy, int line)
    {
        Rulebook.LayerLike(text, "Shield", "Tall").Should().Be((copy, (long)line));

        // And on a sheet it adds what the other adds.
        var rules = Rulebook.Parse($"name: Base\nsheet:\n  AC: 10\n---\n{text.TrimEnd()}\n---\n{copy}");

        double Armor(string layer)
        {
            var character = new Character(rules.Layer("Base"));
            character.Add(rules.Layer(layer));

            return character.Sheet["AC"];
        }

        Armor("Tall").Should().Be(Armor("Shield")).And.Be(12);
    }

    [TestCase("true")]
    [TestCase("12")]
    [TestCase("Shield: the tall one")]
    [TestCase("# no comment")]
    [TestCase("Scudo \"alto\" è")]
    public void NameYamlWouldReadAnotherWayIsWrittenBetweenQuotesInALayerLikeAnother(string name)
    {
        var copy = Rulebook.LayerLike("name: Shield\nabout:\n  Cost: 10 gp", "Shield", name)!.Value;

        copy.Text.Should().StartWith("name: \"");
        Rulebook.Parse(copy.Text).Layers.Select(layer => layer.Name).Should().Equal(name);
    }

    [TestCase("name: Buckler\n---\nname: Pavise", "Shield", Description = "a name the text does not have")]
    [TestCase("name: Shield\nlevels:\n  1:\n    about:\n      Rank: Squire", "Shield", Description = "a name with levels, which is no layer")]
    [TestCase("name: Shield\nlevels:\n  1:\n    about:\n      Rank: Squire", "Shield 1", Description = "a level")]
    [TestCase("name: Buckler\nwith:\n  Shield:\n    about:\n      Rank: Squire\n---\nname: Shield", "Buckler with Shield", Description = "a part")]
    [TestCase("name: >-\n  Shield\nabout:\n  Rank: Squire", "Shield", Description = "a name written under its word")]
    [TestCase("name: Shield\n  of Oak\nabout:\n  Rank: Squire", "Shield of Oak", Description = "a name on two lines")]
    [TestCase("name: &it Shield\nadds_to: *it", "Shield", Description = "a name another line says again: the copy would say its own name there")]
    public void NoLayerLikeAnotherIsGivenForOneTheTextDoesNotWriteWhole(string text, string layer)
    {
        Rulebook.LayerLike(text, layer, "Tall").Should().BeNull();
    }

    // No layer has a name of spaces, or none: the rules would not read with it.
    [TestCase("")]
    [TestCase("  ")]
    public void NoLayerLikeAnotherIsGivenUnderANameThatIsNone(string name)
    {
        Rulebook.LayerLike("name: Shield", "Shield", name).Should().BeNull();
    }

    // The text is read back before it is given: but for the name, it says what the layer said.
    [Test]
    public void NoLayerLikeAnotherIsGivenWhenWhatIsAddedWouldMakeItSaySomethingElse()
    {
        Rulebook.LayerLike("name: Shield", "Shield", "Tall", "Copied.\nabout: { Rank: Squire }").Should().BeNull();
    }

    [Test]
    public void LayerLikeAnotherOfATextThatCannotBeReadIsAMistake()
    {
        var copying = () => Rulebook.LayerLike("name: Shield\nsheet: [\nabout: {}", "Shield", "Tall");

        copying.Should().Throw<RuleFileException>().WithMessage("rules, line 3: *");
    }

    // A table raises a number of the book with a layer of its own: one part that waits for the layer of the book,
    // with one line. The best at_least wins, so the number of the book stays written and loses.
    [Test]
    public void LayerThatRaisesAValueIsOnePartThatWaitsForTheLayerThatGivesIt()
    {
        var (text, line) = Rulebook.LayerRaising("Chain Mail at this table", "Chain Mail", "ArmorBase", 17, "The book says 16.")!.Value;

        text.Should().Be("# The book says 16.\nname: Chain Mail at this table\nwith:\n  Chain Mail:\n    sheet:\n      ArmorBase: { at_least: 17 }\n");
        line.Should().Be(6);

        // A layer the character has brings it: with chain mail on, the sheet says the number of the table, and says both.
        var rules = Rulebook.Parse("name: Base\nsheet:\n  ArmorBase: 10\n---\nname: Chain Mail\nsheet:\n  ArmorBase: { at_least: 16 }\n---\n"
            + $"name: Friday Table\nbrings: Chain Mail at this table\n---\n{text}");
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Friday Table"));

        character.Sheet["ArmorBase"].Should().Be(10);

        character.Add(rules.Layer("Chain Mail"));

        character.Sheet["ArmorBase"].Should().Be(17);
        character.Sheet.Explain("ArmorBase").Select(step => (step.Source, step.Amount))
            .Should().Equal(("Base", 10), ("Chain Mail", 16), ("Chain Mail at this table with Chain Mail", 17));
    }

    // A name YAML would read another way is written between quotes, and a number that is no whole number is written as it is.
    [Test]
    public void LayerThatRaisesAValueWritesItsNamesAsYamlReadsThem()
    {
        Rulebook.LayerRaising("Shield: ours", "Shield: the tall one", "AC", 2.5)!.Value.Text
            .Should().Be("name: \"Shield: ours\"\nwith:\n  \"Shield: the tall one\":\n    sheet:\n      AC: { at_least: 2.5 }\n");
        Rulebook.LayerRaising("Fighter 3 at this table", "Fighter 3", "Hits", -1)!.Value
            .Should().Be(("name: Fighter 3 at this table\nwith:\n  Fighter 3:\n    sheet:\n      Hits: { at_least: -1 }\n", 5L));
    }

    // The text is read back before it is given: one layer, one part, one line.
    [TestCase("", "Chain Mail", "ArmorBase", 17, null)]
    [TestCase("Ours", " ", "ArmorBase", 17, null)]
    [TestCase("Ours", "Chain Mail", "", 17, null)]
    [TestCase("Ours", "Chain Mail", "ArmorBase", double.PositiveInfinity, null)]
    [TestCase("Ours", "Chain Mail", "ArmorBase", double.NaN, null)]
    [TestCase("Ours", "Chain Mail", "ArmorBase", 17, "The book says 16.\nchecks: { Never: 1 == 2 }")]
    public void NoLayerThatRaisesAValueIsGivenWhenItWouldNotSayThat(string name, string layer, string value, double atLeast, string? note)
    {
        Rulebook.LayerRaising(name, layer, value, atLeast, note).Should().BeNull();
    }

    // One more layer a layer brings is one more name: on a line of its own under the name of the layer when it brings none,
    // and at the end of those it brings when it does. No other letter of the text changes.
    [TestCase("name: Friday Table\nabout:\n  Kind: house\n",
        "name: Friday Table\nbrings: [Ours]\nabout:\n  Kind: house\n", 2, TestName = "{m}(under the name)")]
    [TestCase("name: Friday Table", "name: Friday Table\nbrings: [Ours]", 2, TestName = "{m}(a text that ends with the name)")]
    [TestCase("name: Friday Table\r\nabout:\r\n  Kind: house\r\n",
        "name: Friday Table\r\nbrings: [Ours]\r\nabout:\r\n  Kind: house\r\n", 2, TestName = "{m}(the line breaks of Windows)")]
    [TestCase("# Ours.\nname: Friday Table   # every character has it\nabout:\n  Kind: house\n",
        "# Ours.\nname: Friday Table   # every character has it\nbrings: [Ours]\nabout:\n  Kind: house\n", 3, TestName = "{m}(a comment after the name)")]
    [TestCase("about:\n  Kind: house\nname: \"Friday Table\"\n", "about:\n  Kind: house\nname: \"Friday Table\"\nbrings: [Ours]\n", 4, TestName = "{m}(a name that is not first)")]
    [TestCase("name: Helm\n---\nname: Friday Table\nabout:\n  Kind: house\n---\nname: Cloak\n",
        "name: Helm\n---\nname: Friday Table\nbrings: [Ours]\nabout:\n  Kind: house\n---\nname: Cloak\n", 4, TestName = "{m}(a layer between two others)")]
    [TestCase("  name: Friday Table\n  about:\n    Kind: house\n", "  name: Friday Table\n  brings: [Ours]\n  about:\n    Kind: house\n", 2, TestName = "{m}(further in)")]
    [TestCase("name: Friday Table\nbrings: Gauntlets\n", "name: Friday Table\nbrings: [Gauntlets, Ours]\n", 2, TestName = "{m}(after the one it brings)")]
    [TestCase("name: Friday Table\nbrings: 'Gauntlets'   # found\nabout:\n  Kind: house\n",
        "name: Friday Table\nbrings: ['Gauntlets', Ours]   # found\nabout:\n  Kind: house\n", 2, TestName = "{m}(after the one it brings, between quotes)")]
    [TestCase("name: Friday Table\nbrings: [Gauntlets, Rope]\n", "name: Friday Table\nbrings: [Gauntlets, Rope, Ours]\n", 2, TestName = "{m}(between brackets)")]
    [TestCase("name: Friday Table\nbrings: []\n", "name: Friday Table\nbrings: [Ours]\n", 2, TestName = "{m}(between brackets with nothing in them)")]
    [TestCase("name: Friday Table\nbrings:\n  - Gauntlets\n  - Rope\nabout:\n  Kind: house\n",
        "name: Friday Table\nbrings:\n  - Gauntlets\n  - Rope\n  - Ours\nabout:\n  Kind: house\n", 5, TestName = "{m}(a line of its own under the last)")]
    public void LayerBringsOneMoreLayerAndNoOtherLetterOfTheTextChanges(string text, string with, int line)
    {
        Rulebook.LayerBringing(text, "Friday Table", "Ours").Should().Be((with, (long)line));

        // And the rules read it so: the layer brings those it brought, and this one after them.
        var before = Rulebook.Parse($"{text.TrimEnd()}\n---\nname: Gauntlets\n---\nname: Rope\n---\nname: Ours").Layer("Friday Table").Brings;

        Rulebook.Parse($"{with.TrimEnd()}\n---\nname: Gauntlets\n---\nname: Rope\n---\nname: Ours").Layer("Friday Table").Brings
            .Select(brought => brought.Name).Should().Equal(before.Select(brought => brought.Name).Append("Ours"));
    }

    // A name YAML would read another way is written between quotes.
    [Test]
    public void NameYamlWouldReadAnotherWayIsWrittenBetweenQuotesWhereALayerBringsIt()
    {
        Rulebook.LayerBringing("name: Friday Table\n", "Friday Table", "Shield: ours")
            .Should().Be(("name: Friday Table\nbrings: [\"Shield: ours\"]\n", 2L));
    }

    // None is given for a layer the text does not write whole, nor where the text is written in a way one name cannot be added to.
    [TestCase("name: Fighter\nlevels:\n  1:\n    sheet:\n      Hits: 10\n", "Fighter 1", TestName = "{m}(a level)")]
    [TestCase("name: Fighter\nlevels:\n  1:\n    sheet:\n      Hits: 10\n", "Fighter", TestName = "{m}(what has levels)")]
    [TestCase("name: Helm\nwith:\n  Cloak:\n    sheet:\n      Armor: 1\n", "Helm with Cloak", TestName = "{m}(a part)")]
    [TestCase("name: Helm\n", "Cloak", TestName = "{m}(a layer the text does not have)")]
    [TestCase("{ name: Helm, about: { Kind: house } }\n", "Helm", TestName = "{m}(between braces)")]
    [TestCase("name: Helm\nbrings: [[Cloak], Rope]\n", "Helm", TestName = "{m}(a list in the list)")]
    [TestCase("name: Helm\nbrings:\n  -\n", "Helm", TestName = "{m}(a dash with no name)")]
    [TestCase("name: Helm\nbrings: { Cloak: 1 }\n", "Helm", TestName = "{m}(names with values)")]
    [TestCase("name: >\n  Helm\nabout:\n  Kind: house\n", "Helm\n", TestName = "{m}(a name on the line after its word)")]
    // Said once and named twice: one more name there would be one more in the other place too.
    [TestCase("name: Helm\nbrings: &them [Cloak]\nrequires: *them\n", "Helm", TestName = "{m}(a list another line says again)")]
    [TestCase("name: Helm\nbrings: &it Cloak\nabout:\n  Kind: *it\n", "Helm", TestName = "{m}(a name another line says again)")]
    public void NoLayerIsBroughtWhereTheTextIsWrittenInAWayOneNameIsNotAddedTo(string text, string layer)
    {
        Rulebook.LayerBringing(text, layer, "Ours").Should().BeNull();
    }

    // Nor is a name that is none brought, and a text that cannot be read is a mistake, as for the rules.
    [Test]
    public void LayerBringingOfANameThatIsNoneIsNoneAndOfATextThatCannotBeReadIsAMistake()
    {
        Rulebook.LayerBringing("name: Helm\n", "Helm", " ").Should().BeNull();

        var reading = () => Rulebook.LayerBringing("name: Helm\nabout: [\n", "Helm", "Ours");

        reading.Should().Throw<RuleFileException>().WithMessage("rules, line *");
    }

    // The rules tell one file from another by its whole path, as the system the program runs on does.
    [Test]
    public void TwoSpellingsOfAPathAreOneFileWhereTheSystemSaysSo()
    {
        var file = Path.Combine(Path.GetTempPath(), "anyrpg-tests", "Rules", "helm.yml");

        Rulebook.SameFile(file, Path.Combine(Path.GetTempPath(), "anyrpg-tests", "other", "..", "Rules", "helm.yml")).Should().BeTrue();
        Rulebook.SameFile(file, Path.Combine(Path.GetTempPath(), "anyrpg-tests", "Rules", "cloak.yml")).Should().BeFalse();
        Rulebook.SameFile(file, file.ToUpperInvariant()).Should().Be(OperatingSystem.IsWindows() || OperatingSystem.IsMacOS());
    }

    // No layer of the book says something that a second layer cannot say: a copy of each is a rule file the book reads.
    [Test]
    public void BookReadsWithACopyOfEveryLayerItWritesWhole()
    {
        var book = Path.Combine(TestContext.CurrentContext.TestDirectory, "rules", "dnd5e");
        var table = Directory.CreateTempSubdirectory("anyrpg-tests").FullName;
        var texts = new Dictionary<string, string>();

        try
        {
            var copies = TestRulebook.Dnd5e().Layers
                .Where(layer => layer.At != null)
                .Select(layer =>
                {
                    if (!texts.TryGetValue(layer.At!.File, out var text))
                        texts[layer.At.File] = text = File.ReadAllText(Path.Combine(book, layer.At.File));

                    return Rulebook.LayerLike(text, layer.Name, $"{layer.Name} copy")?.Text;
                })
                .OfType<string>()
                .ToList();

            // Between single quotes YAML reads a path as it is, but for a single quote, which is written twice.
            File.WriteAllText(Path.Combine(table, "table.yml"), $"book: '{book.Replace("'", "''")}'");
            Directory.CreateDirectory(Path.Combine(table, "rules"));
            File.WriteAllText(Path.Combine(table, "rules", "copies.yml"), string.Join("---\n", copies));

            copies.Count.Should().BeGreaterThan(500);
            Rulebook.Mistakes(table).Should().BeEmpty();
            Rulebook.Load(table).Layers.Count().Should().Be(TestRulebook.Dnd5e().Layers.Count() + copies.Count);
        }
        finally
        {
            Directory.Delete(table, recursive: true);
        }
    }
}
