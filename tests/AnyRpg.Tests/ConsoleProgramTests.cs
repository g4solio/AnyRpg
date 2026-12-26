using System.Globalization;
using AnyRpg.Cli;

namespace AnyRpg.Tests;

/// <summary>The console program, run as from a command line: what it prints, and what it does with a mistake.</summary>
public class ConsoleProgramTests
{
    // Too strong for the rules, with a shield and boots, and its two callings still to pick.
    private const string Guard = """
        base: Base
        about:
          Name: Odo
          Post: The north gate
        values:
          Strength: 22
        layers:
          - Shield
          - Boots
        """;

    private static readonly string[] Usage =
    [
        "Usage: anyrpg <rulebook folder> <character file> [value ...]",
        "       anyrpg check <rulebook folder> [character file or folder ...]",
        "       anyrpg diff <old rulebook folder> <new rulebook folder> <character file or folder ...>",
        "       anyrpg lsp <rulebook folder> [character file or folder ...]",
    ];

    private DirectoryInfo _folder = null!;
    private string _rules = null!;

    [SetUp]
    public void RulebookInAFolder()
    {
        _folder = Directory.CreateTempSubdirectory("anyrpg-tests");
        _rules = _folder.CreateSubdirectory("rules").FullName;

        File.WriteAllText(Path.Combine(_rules, "base.yml"), """
            name: Base
            sheet:
              Strength: 0
              StrengthMod: floor((Strength - 10) / 2)
              Armor: 10 + StrengthMod
              Speed: 30
            checks:
              Strength is at most 20: Strength <= 20
            choose:
              Callings:
                pick: 2
                from: Calling
            ---
            name: Scout
            groups: Calling
            ---
            name: Smith
            groups: Calling
            ---
            name: Rider
            groups: Calling
            ---
            name: Shield
            sheet:
              Armor: { add: 2 }
            features:
              Block: You can stop a blow.
            ---
            name: Boots
            sheet:
              Speed: { at_least: 40 }
            """);
    }

    [TearDown]
    public void RemoveFolder() => _folder.Delete(recursive: true);

    [Test]
    public void SheetIsPrintedInSections()
    {
        var run = Run(_rules, CharacterFileWith(Guard));

        run.ExitCode.Should().Be(0);
        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal("""
            About
              Name  Odo
              Post  The north gate

            Values
              Strength     22
              StrengthMod  6
              Armor        18
              Speed        40

            Features
              Block (Shield)
                You can stop a blow.

            Still to choose
              Callings, for Base: pick 2 of
                Scout
                Smith
                Rider

            Checks that fail
              Strength is at most 20 (Base)
            """.Lines());
    }

    [Test]
    public void SectionWithNothingInItIsLeftOut()
    {
        var run = Run(_rules, CharacterFileWith("""
            base: Base
            values:
              Strength: 14
            picks:
              Base:
                Callings:
                  - Scout
                  - Smith
            """));

        run.Output.Lines().Should().Equal("""
            Values
              Strength     14
              StrengthMod  2
              Armor        12
              Speed        30
            """.Lines());
    }

    [Test]
    public void LaterLinesOfATextStartUnderTheFirst()
    {
        var run = Run(_rules, CharacterFileWith("""
            base: Base
            about:
              Name: Odo
              Story: |
                Born in the hills.
                Left at sixteen.
              Post: The north gate
            """));

        run.Output.Lines().Should().StartWith("""
            About
              Name   Odo
              Story  Born in the hills.
                     Left at sixteen.
              Post   The north gate
            """.Lines(), "the line end a text written with | ends with prints no empty line");
    }

    [Test]
    public void LaterLinesOfADescriptionStartUnderTheFirst()
    {
        File.WriteAllText(Path.Combine(_rules, "horn.yml"), """
            name: Horn
            features:
              Call: |
                Blow it, and the guards come.
                Once a day.
              Rally: Friends near you stand fast.
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Horn
            """));

        run.Output.Lines().Should().ContainInConsecutiveOrder("""
            Features
              Call (Horn)
                Blow it, and the guards come.
                Once a day.
              Rally (Horn)
                Friends near you stand fast.
            """.Lines(), "the line end a text written with | ends with prints no empty line");
    }

    [Test]
    public void FactsOfALayerArePrintedOnceAboveItsFirstFeature()
    {
        File.WriteAllText(Path.Combine(_rules, "gear.yml"), """
            name: Rope
            about:
              Weight: 10 lb
            ---
            name: Horn
            about:
              Made of: Bone
              Looks: |
                Old and grey.
                Cracked at one end.
            features:
              Call: Blow it, and the guards come.
              Rally: Friends near you stand fast.
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Rope
              - Horn
            """));

        run.Output.Lines().Should().ContainInConsecutiveOrder("""
            Features
              Call (Horn)
                Made of  Bone
                Looks    Old and grey.
                         Cracked at one end.
                Blow it, and the guards come.
              Rally (Horn)
                Friends near you stand fast.
              Rope
                Weight  10 lb

            """.Lines(), "a layer with facts and no feature comes after the features");
    }

    [Test]
    public void EmptyLineOfATextIsPrintedEmpty()
    {
        var run = Run(_rules, CharacterFileWith("""
            base: Base
            about:
              Story: |
                Born in the hills.

                Left at sixteen.
            """));

        run.Output.Lines().Should().StartWith("""
            About
              Story  Born in the hills.

                     Left at sixteen.
            """.Lines(), "no line is printed with spaces at its end");
    }

    [Test]
    public void DescriptionWhoseLinesEndAsOnWindowsIsPrintedLineByLine()
    {
        File.WriteAllText(Path.Combine(_rules, "horn.yml"), """
            name: Horn
            features:
              Call: "Blow it.\r\nOnce a day."
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Horn
            """));

        run.Output.Split(Environment.NewLine).Should().ContainInConsecutiveOrder(
            ["  Call (Horn)", "    Blow it.", "    Once a day."],
            "the carriage return of the text is not printed");
    }

    [Test]
    public void ChoiceWhoseAnswerNoLongerFitsIsPrintedWithItsPicks()
    {
        var run = Run(_rules, CharacterFileWith("""
            base: Base
            picks:
              Base:
                Callings: Scout
            """));

        run.Output.Lines().Should().Contain("  Callings, for Base (now: Scout): pick 2 of");
    }

    [Test]
    public void ChoiceOfASecondCopyNamesTheCopy()
    {
        File.WriteAllText(Path.Combine(_rules, "boon.yml"), """
            name: Boon
            stacks: true
            choose:
              Gift:
                pick: 1
                from: [Scout, Smith]
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers: [Boon, Boon]
            picks:
              Boon:
                - Gift: Scout
            """));

        run.Output.Lines().Should().ContainInConsecutiveOrder("""
              Gift, for Boon (2): pick 1 of
                Smith
            """.Lines(), "the first boon picked Scout");
    }

    [Test]
    public void OptionTheCharacterHasAlreadyIsLeftOut()
    {
        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Scout
            """));

        run.Output.Lines().Should().ContainInConsecutiveOrder("""
            Still to choose
              Callings, for Base: pick 2 of
                Smith
                Rider
            """.Lines(), "a second Scout would be refused");
    }

    [Test]
    public void WayWithNoOptionLeftSaysSo()
    {
        var run = Run(SquireRules(), CharacterFileWith("""
            base: Base
            layers:
              - Squire
              - Knight
            """));

        run.Output.Lines().Should().ContainInConsecutiveOrder("""
              Training, for Squire: pick 2 of
                Scout
                Smith
                Rider
              or pick 1 of
                (none left)
            """.Lines());
    }

    [Test]
    public void ChoiceOfTwoWaysIsPrintedWhole()
    {
        var run = Run(SquireRules(), CharacterFileWith("""
            base: Base
            layers:
              - Squire
            """));

        run.Output.Lines().Should().ContainInConsecutiveOrder("""
              Training, for Squire: pick 2 of
                Scout
                Smith
                Rider
              or pick 1 of
                Knight
            """.Lines());
    }

    [Test]
    public void ChoiceOfTwoWaysAnsweredWithAMixIsPrintedWithItsPicks()
    {
        var run = Run(SquireRules(), CharacterFileWith("""
            base: Base
            layers:
              - Squire
            picks:
              Squire:
                Training: [Knight, Scout]
            """));

        run.Output.Lines().Should().ContainInConsecutiveOrder("""
              Training, for Squire (now: Knight, Scout): pick 2 of
                Scout
                Smith
                Rider
              or pick 1 of
                Knight
            """.Lines(), "the picks are said once, on the first line");
    }

    [Test]
    public void ValuesNamedAfterTheFileArePrintedWithTheirSteps()
    {
        var run = Run(_rules, CharacterFileWith(Guard), "Armor", "Speed");

        run.ExitCode.Should().Be(0);
        run.Output.Lines().Should().Equal("""
            Armor 18
              Base    add 16  reads StrengthMod
              Shield  add 2

            Speed 40
              Base   add 30
              Boots  at least 40
            """.Lines());
    }

    [Test]
    public void CappedAddIsPrintedWithItsCap()
    {
        File.WriteAllText(Path.Combine(_rules, "ring.yml"), """
            name: Ring of Might
            sheet:
              Strength: { add: 2, up_to: 20 }
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            values:
              Strength: 19
            layers:
              - Ring of Might
            """), "Strength");

        run.Output.Lines().Should().Equal("""
            Strength 20
              Base           add 0
              Player         add 19
              Ring of Might  add 2 up to 20
            """.Lines());
    }

    [Test]
    public void MultiplyingStepIsPrintedWithItsRounding()
    {
        File.WriteAllText(Path.Combine(_rules, "mud.yml"), """
            name: Deep Mud
            sheet:
              Speed: { times: 0.5, round: down }
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Deep Mud
            """), "Speed");

        run.Output.Lines().Should().Equal("""
            Speed 15
              Base      add 30
              Deep Mud  times 0.5 round down
            """.Lines());
    }

    [Test]
    public void UnlimitedIsPrintedAsAWord()
    {
        File.WriteAllText(Path.Combine(_rules, "pass.yml"), """
            name: Royal Pass
            sheet:
              Speed: { at_least: unlimited }
              Debt: -unlimited
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Royal Pass
            """), "Speed", "Debt");

        run.Output.Lines().Should().Equal("""
            Speed unlimited
              Base        add 30
              Royal Pass  at least unlimited

            Debt -unlimited
              Royal Pass  add -unlimited
            """.Lines());
    }

    [Test]
    public void NumberIsPrintedTheSameOnEveryMachine()
    {
        var machine = CultureInfo.CurrentCulture;
        var withAComma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        withAComma.NumberFormat.NumberDecimalSeparator = ",";
        CultureInfo.CurrentCulture = withAComma;

        try
        {
            var run = Run(_rules, CharacterFileWith("""
                base: Base
                values:
                  Strength: 15.5
                """), "Strength");

            run.Output.Lines().Should().StartWith("Strength 15.5", "a machine that writes 15,5 prints a point too");
        }
        finally
        {
            CultureInfo.CurrentCulture = machine;
        }
    }

    // -5 * 0 is -0 for a computer, and 0 for whoever reads the sheet.
    [Test]
    public void NegativeZeroIsPrintedAsZero()
    {
        File.WriteAllText(Path.Combine(_rules, "mud.yml"), """
            name: Mud
            sheet:
              Sink: -5 * Strength
              Speed: { at_most: -5 * Strength }
            features:
              Stuck: "Your speed drops by {-5 * Strength} feet ({signed(-5 * Strength)})."
            """);
        var character = CharacterFileWith("""
            base: Base
            layers:
              - Mud
            """);

        var sheet = Run(_rules, character);
        var steps = Run(_rules, character, "Sink", "Speed");

        sheet.Output.Lines().Should().Contain(["  Speed        0", "    Your speed drops by 0 feet (+0)."]);
        steps.Output.Lines().Should().Equal("""
            Sink 0
              Mud  add 0  reads Strength

            Speed 0
              Base  add 30
              Mud   at most 0  reads Strength
            """.Lines());
    }

    [Test]
    public void ValueTheSheetDoesNotHaveIsAMistake()
    {
        var run = Run(_rules, CharacterFileWith(Guard), "Armor", "Luck");

        run.ExitCode.Should().Be(1);
        run.Output.Should().BeEmpty("nothing is printed of a run that fails");
        run.Errors.Lines().Should().Equal("The sheet has no value named 'Luck'.");
    }

    [Test]
    public void MistakeInTheCharacterFileIsPrintedAsItsMessage()
    {
        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Sheild
            """));

        run.ExitCode.Should().Be(1);
        run.Output.Should().BeEmpty();
        run.Errors.Lines().Should().Equal("character.yml, line 3: 'Sheild' is no layer.");
    }

    [Test]
    public void MistakeInARuleFileIsPrintedAsItsMessage()
    {
        File.WriteAllText(Path.Combine(_rules, "helmet.yml"), """
            name: Helmet
            sheet:
              Armor: { ad: 1 }
            """);

        var run = Run(_rules, CharacterFileWith(Guard));

        run.ExitCode.Should().Be(1);
        run.Output.Should().BeEmpty();
        run.Errors.Lines().Should().Equal(
            "helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.");
    }

    [Test]
    public void RuleThatReadsAValueNothingDefinesIsPrintedAsItsMessage()
    {
        File.WriteAllText(Path.Combine(_rules, "helmet.yml"), """
            name: Helmet
            sheet:
              Armor: { add: Padding }
            ---
            name: Lining
            sheet:
              Padding: 1
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Helmet
            """));

        run.ExitCode.Should().Be(1);
        run.Errors.Lines().Should().Equal("Helmet (Armor: add Padding) reads 'Padding', which nothing defines.");
    }

    [Test]
    public void FormulaThatFailsWhenItIsWorkedOutIsPrintedAsItsMessage()
    {
        File.WriteAllText(Path.Combine(_rules, "helmet.yml"), """
            name: Helmet
            sheet:
              Armor: { add: harden(2) }
            """);

        var run = Run(_rules, CharacterFileWith("""
            base: Base
            layers:
              - Helmet
            """));

        run.ExitCode.Should().Be(1);
        run.Errors.Lines().Should().ContainSingle("a mistake is never a stack trace").Which.Should().Contain("harden");
    }

    [Test]
    public void FileThatIsNotThereIsAMistake()
    {
        var nobody = Path.Combine(_folder.FullName, "nobody.yml");

        var run = Run(_rules, nobody);

        run.ExitCode.Should().Be(1);
        run.Errors.Lines().Should().Equal($"There is no file '{nobody}'.");
    }

    // NUL is a device of Windows, like CON. The test takes NUL: read, it ends at once, where CON waits for what is typed in.
    [Test]
    public void DeviceIsNoCharacterFile()
    {
        var run = Run(_rules, "NUL");

        run.ExitCode.Should().Be(1);
        run.Output.Should().BeEmpty();
        run.Errors.Lines().Should().Equal($"There is no file '{Path.GetFullPath("NUL")}'.");
    }

    [Test]
    public void RulebookFolderThatIsNotThereIsAMistake()
    {
        var run = Run(Path.Combine(_folder.FullName, "nowhere"), CharacterFileWith(Guard));

        run.ExitCode.Should().Be(1);
        run.Errors.Lines().Should().ContainSingle().Which.Should().Contain("nowhere");
    }

    [Test]
    public void FaultOfTheProgramIsNotPrintedAsAMistake()
    {
        var errors = new StringWriter();

        // With nowhere to print, the program fails after the files were read, and both are right.
        var running = () => Program.Run([_rules, CharacterFileWith(Guard)], output: null!, errors);

        running.Should().Throw<NullReferenceException>("only a mistake in what a person wrote is answered with its message");
        errors.ToString().Should().BeEmpty();
    }

    [Test]
    public void TooFewArgumentsPrintHowToCallIt()
    {
        var run = Run(_rules);

        run.ExitCode.Should().Be(1);
        run.Errors.Lines().Should().Equal(Usage);
    }

    [TestCase("")]
    [TestCase(" ")]
    public void PathThatIsEmptyPrintsHowToCallIt(string empty)
    {
        var noRulebook = Run(empty, CharacterFileWith(Guard));
        var noCharacter = Run(_rules, empty);

        noRulebook.ExitCode.Should().Be(1);
        noRulebook.Errors.Lines().Should().Equal(Usage);
        noCharacter.Errors.Lines().Should().Equal(noRulebook.Errors.Lines());
    }

    [Test]
    public void PathsInTheWrongPlacesPrintHowToCallIt()
    {
        var character = CharacterFileWith(Guard);

        var swapped = Run(character, _rules);
        var twoFolders = Run(_rules, _rules);
        var twoFiles = Run(character, character);

        swapped.ExitCode.Should().Be(1);
        swapped.Errors.Lines().Should().Equal(Usage);
        twoFolders.Errors.Lines().Should().Equal(swapped.Errors.Lines(), "a folder is no character file");
        twoFiles.Errors.Lines().Should().Equal(swapped.Errors.Lines(), "a file is no rulebook folder");
    }

    [Test]
    public void CheckSaysTheRulesAndTheCharactersHaveNoMistake()
    {
        var party = PartyWith(("odo.yml", Guard), ("stable/mule.yml", "base: Base"));

        var run = Run("check", _rules, party);

        run.ExitCode.Should().Be(0, "a check that fails and a choice still open are on the sheet, and are no mistakes");
        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal("The rules and 2 character files have no mistake.");
    }

    [Test]
    public void CheckOfTheRulesAloneNamesNoCharacter()
    {
        var run = Run("check", _rules);

        run.ExitCode.Should().Be(0);
        run.Output.Lines().Should().Equal("The rules have no mistake.");
    }

    [Test]
    public void CheckTakesFilesAndFolders()
    {
        var party = PartyWith(("odo.yml", Guard), ("notes.txt", "Odo owes the smith two coins."));

        var run = Run("check", _rules, CharacterFileWith("base: Base"), party);

        run.Errors.Should().BeEmpty("only the .yml and .yaml files of a folder are character files");
        run.Output.Lines().Should().Equal("The rules and 2 character files have no mistake.");
    }

    [Test]
    public void CheckPrintsAMistakeOfTheRulesAndReadsNoCharacter()
    {
        File.WriteAllText(Path.Combine(_rules, "helmet.yml"), """
            name: Helmet
            sheet:
              Armor: { ad: 1 }
            """);

        var run = Run("check", _rules, PartyWith(("odo.yml", "base: Bse")));

        run.ExitCode.Should().Be(1);
        run.Output.Should().BeEmpty();
        run.Errors.Lines().Should().Equal(
            "helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.");
    }

    // Reading the rules stops at their first mistake. The check says the first of each rule file.
    [Test]
    public void CheckPrintsTheFirstMistakeOfEachRuleFile()
    {
        File.WriteAllText(Path.Combine(_rules, "helmet.yml"), """
            name: Helmet
            sheet:
              Armor: { ad: 1 }
              Speed: { ad: 1 }
            """);
        File.WriteAllText(Path.Combine(_rules, "visor.yml"), """
            name: Visor
            stacks: often
            """);

        var run = Run("check", _rules, PartyWith(("odo.yml", "base: Bse")));

        run.ExitCode.Should().Be(1);
        run.Output.Should().BeEmpty();
        run.Errors.Lines().Should().Equal(
            "helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.",
            "visor.yml, line 2: expected true or false here.");
    }

    [Test]
    public void CheckPrintsTheMistakeOfEachCharacterFile()
    {
        File.WriteAllText(Path.Combine(_rules, "helmet.yml"), """
            name: Helmet
            sheet:
              Armor: { add: Padding }
            ---
            name: Lining
            sheet:
              Padding: 1
            """);
        var party = PartyWith(
            ("anna.yml", "base: Base\nlayers:\n  - Sheild\n"),
            ("north/guard.yml", Guard),
            ("south/guard.yml", "base: Base\nlayers:\n  - Shield\n  - Bots\n"),
            ("stable/mule.yml", "base: Base\nlayers:\n  - Helmet\n"));

        var run = Run("check", _rules, party);

        run.ExitCode.Should().Be(1);
        run.Output.Should().BeEmpty("the files with no mistake are not counted when another has one");
        run.Errors.Lines().Should().Equal(
            [
                "anna.yml, line 3: 'Sheild' is no layer.",
                "south/guard.yml, line 4: 'Bots' is no layer.",
                "stable/mule.yml: Helmet (Armor: add Padding) reads 'Padding', which nothing defines.",
            ],
            "a file of a folder is named by its path from the folder, so the two guards are told apart");
    }

    // The mistake of a formula names its rule file, and a character file can have the same name.
    [Test]
    public void CheckNamesTheCharacterBeforeAMistakeOfARuleFileOfTheSameName()
    {
        File.WriteAllText(Path.Combine(_rules, "mule.yml"), """
            name: Mule
            sheet:
              Load: 0
              Share: 100 / Load
            """);

        var run = Run("check", _rules, PartyWith(("mule.yml", "base: Base\nlayers:\n  - Mule\n")));

        run.ExitCode.Should().Be(1);
        run.Errors.Lines().Should().Equal(
            "mule.yml: mule.yml, line 4: '100 / Load' gives an infinite amount: an endless one is written unlimited.");
    }

    [Test]
    public void CheckGoesOnAfterAFileItCannotOpen()
    {
        var party = PartyWith(("anna.yml", Guard), ("odo.yml", "base: Base\nlayers:\n  - Sheild\n"));

        // Held open with nothing shared, the file cannot be read, on Windows and on Linux alike.
        using var held = new FileStream(Path.Combine(party, "anna.yml"), FileMode.Open, FileAccess.Read, FileShare.None);
        var run = Run("check", _rules, party);

        run.ExitCode.Should().Be(1);
        run.Errors.Lines().Should().HaveCount(2);
        run.Errors.Lines()[0].Should().Contain("anna.yml", "the machine says which file it could not open");
        run.Errors.Lines()[1].Should().Be("odo.yml, line 3: 'Sheild' is no layer.");
    }

    [Test]
    public void CheckOfAPathThatIsNotThereIsAMistake()
    {
        var nobody = Path.Combine(_folder.FullName, "nobody.yml");

        var missing = Run("check", _rules, nobody);
        var device = Run("check", _rules, "NUL");

        missing.ExitCode.Should().Be(1);
        missing.Errors.Lines().Should().Equal($"There is no file or folder '{nobody}'.");
        device.Errors.Lines().Should().Equal($"There is no file or folder '{Path.GetFullPath("NUL")}'.");
    }

    [Test]
    public void CheckWithNoRulebookFolderPrintsHowToCallIt()
    {
        var nothing = Run("check");
        var file = Run("check", CharacterFileWith(Guard));
        var empty = Run("check", _rules, " ");

        nothing.ExitCode.Should().Be(1);
        nothing.Errors.Lines().Should().Equal(Usage);
        file.Errors.Lines().Should().Equal(Usage, "a file is no rulebook folder");
        empty.Errors.Lines().Should().Equal(Usage, "an empty path is no path");
    }

    [Test]
    public void DiffPrintsTheValuesOfASheetThatChange()
    {
        File.WriteAllText(Path.Combine(_rules, "lantern.yml"), "name: Lantern\nsheet:\n  Light: 20\n");
        var now = NewRules(("Armor: { add: 2 }", "Armor: { add: 3 }"), ("Light: 20", "Glow: 20"));
        var party = PartyWith(
            ("anna.yml", "base: Base\nlayers:\n  - Shield\n  - Lantern\n"),
            ("stable/mule.yml", "base: Base"));

        var run = Run("diff", _rules, now, party);

        run.ExitCode.Should().Be(0, "a sheet that changes is no mistake");
        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal("""
            anna.yml
              Values
                Armor  8, was 7      base.yml, line 25: Shield add 3, was add 2
                Glow   new, 20       lantern.yml, line 3: Lantern add 20
                Light  gone, was 20  lantern.yml, line 3: Lantern add 20

            The other character file has the same sheet as before.
            """.Lines());
    }

    // Odo is stronger by the new rules, and so better armoured. The rule of his strength is the cause, and is named
    // with its file and its line. His armour has the rules it had: it says the value it reads that changed.
    [Test]
    public void DiffSaysTheRuleThatChangedAValueAndTheValuesThatFollowIt()
    {
        var now = NewRules(("floor((Strength - 10) / 2)", "floor((Strength - 8) / 2)"));

        var run = Run("diff", _rules, now, PartyWith(("odo.yml", Guard)));

        run.Output.Lines().Should().Equal("""
            odo.yml
              Values
                StrengthMod  7, was 6    base.yml, line 4: Base add 7, was add 6
                Armor        19, was 18  reads StrengthMod
            """.Lines());
    }

    // The boots armour too by the new rules: a step the value did not have is new, and one it no longer has is gone.
    // A step that is gone is written in the old rules.
    [Test]
    public void DiffSaysAStepAValueGainsOrLoses()
    {
        var now = NewRules(("Speed: { at_least: 40 }", "Speed: { at_least: 40 }\n  Armor: { add: 1 }"));
        var party = PartyWith(("odo.yml", Guard));

        Run("diff", _rules, now, party).Output.Lines().Should().Equal(
            "odo.yml", "  Values", "    Armor  19, was 18  base.yml, line 32: Boots add 1, new");
        Run("diff", now, _rules, party).Output.Lines().Should().Equal(
            "odo.yml", "  Values", "    Armor  18, was 19  base.yml, line 32: Boots add 1, gone");
    }

    // Three rules of the armour change at once: two are said, and how many more there are.
    [Test]
    public void DiffSaysTwoOfTheRulesThatChangedAValue()
    {
        var now = NewRules(
            ("Armor: 10 + StrengthMod", "Armor: 11 + StrengthMod"),
            ("Armor: { add: 2 }", "Armor: { add: 3 }"),
            ("Speed: { at_least: 40 }", "Speed: { at_least: 40 }\n  Armor: { add: 1 }"));

        var run = Run("diff", _rules, now, PartyWith(("odo.yml", Guard)));

        run.Output.Lines().Should().Equal(
            "odo.yml",
            "  Values",
            "    Armor  21, was 18  base.yml, line 5: Base add 17, was add 16; base.yml, line 25: Shield add 3, was add 2; and 1 more");
    }

    [Test]
    public void DiffSaysWhichTextsOfASheetChange()
    {
        var now = NewRules(
            ("name: Shield", "name: Shield\nabout:\n  Weight: 6 lb"),
            ("You can stop a blow.", "You can stop two blows."),
            ("Speed: { at_least: 40 }", "Speed: { at_least: 40 }\nfeatures:\n  Stride: You walk far."),
            ("pick: 2", "pick: 1"),
            ("Strength is at most 20: Strength <= 20", "Strength is at most 15: Strength <= 15"));

        var run = Run("diff", _rules, now, PartyWith(("odo.yml", Guard)));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal("""
            odo.yml
              Features
                Block (Shield)  changed
                Stride (Boots)  new
                Shield, Weight  new
              Still to choose
                Callings, for Base  changed
              Checks that fail
                Strength is at most 15 (Base)  new
                Strength is at most 20 (Base)  gone
            """.Lines());
    }

    // The feature of a layer the character has twice is on the sheet twice, under one name.
    [Test]
    public void DiffSaysOnceAFeatureTheSheetListsTwice()
    {
        File.WriteAllText(Path.Combine(_rules, "charm.yml"), "name: Charm\nstacks: true\nfeatures:\n  Luck: You reroll a 1.\n");
        var now = NewRules(("You reroll a 1.", "You reroll a 2."));

        var run = Run("diff", _rules, now, PartyWith(("odo.yml", "base: Base\nlayers: [Charm, Charm]\n")));

        run.Output.Lines().Should().Equal("odo.yml", "  Features", "    Luck (Charm)  changed");
    }

    [Test]
    public void DiffOfRulesThatChangeNoSheetCountsTheFiles()
    {
        var now = NewRules(("Speed: 30", "Speed:   30 # feet"));

        var one = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));
        var two = Run("diff", _rules, now, PartyWith(("ox.yml", "base: Base")));

        one.ExitCode.Should().Be(0);
        one.Output.Lines().Should().Equal("The character file has the same sheet as before.");
        two.Output.Lines().Should().Equal("The 2 character files have the same sheet as before.");
    }

    // The mule carries no shield, wears no boots and has no cloak: its sheet is the same, whatever the rules do to those.
    // A change no sheet shows is said after the sheets, layer by layer, with where each is written.
    // The lantern is gone from the new rules: its line is of the old ones.
    [Test]
    public void DiffListsTheLayersThatChangeAndNoCharacterHas()
    {
        File.WriteAllText(Path.Combine(_rules, "lantern.yml"), "name: Lantern\nsheet:\n  Light: 20\n");
        var now = NewRules(("Armor: { add: 2 }", "Armor: { add: 3 }"), ("Speed: { at_least: 40 }", "Speed: { at_least: 45 }"));
        File.Delete(Path.Combine(now, "lantern.yml"));
        File.WriteAllText(Path.Combine(now, "cloak.yml"), "name: Cloak\nsheet:\n  Armor: { add: 1 }\n");

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.ExitCode.Should().Be(0);
        run.Output.Lines().Should().Equal("""
            The character file has the same sheet as before.

            Layers no character has
              Shield   changed  base.yml, line 23
              Boots    changed  base.yml, line 29
              Cloak    new      cloak.yml, line 1
              Lantern  gone     lantern.yml, line 1
            """.Lines());
    }

    // Anna has the shield: her sheet says what its change does, and the shield is not listed. The boots still are.
    [Test]
    public void LayerACharacterHasIsNotListedWithThoseNobodyHas()
    {
        var now = NewRules(("Armor: { add: 2 }", "Armor: { add: 3 }"), ("Speed: { at_least: 40 }", "Speed: { at_least: 45 }"));

        var run = Run("diff", _rules, now, PartyWith(("anna.yml", "base: Base\nlayers: [Shield]")));

        run.Output.Lines().Should().Equal("""
            anna.yml
              Values
                Armor  8, was 7  base.yml, line 25: Shield add 3, was add 2

            Layers no character has
              Boots  changed  base.yml, line 29
            """.Lines());
    }

    // A layer is compared as its file writes it, less what says nothing: a comment, an empty line, the spaces at the end of a line.
    // One that is only written lower in its file has not changed either.
    [Test]
    public void LayerWrittenTheSameHasNotChanged()
    {
        var now = NewRules(
            ("name: Base", "# The rules of the gate.\n\nname: Base"),
            ("name: Boots", "# Good boots.\nname: Boots   \n"),
            ("  Speed: { at_least: 40 }", "\n  # A stride.\n  Speed: { at_least: 40 }"));

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Output.Lines().Should().Equal("The character file has the same sheet as before.");
    }

    // The smith is written into a group nobody offers, a slip of one letter, and a guide joins the callings.
    // The rules still load. After the layers, the diff says the wires that are new and gone, as the rule files word them,
    // and what each choice offers that it did not, and no longer offers.
    [Test]
    public void DiffSaysTheWiresAddedAndCutAndWhatAChoiceOffersNow()
    {
        var now = NewRules(
            // The line that follows, "groups: Calling", is the guide's now.
            ("name: Smith", "name: Smith\ngroups: Caling\n---\nname: Guide"),
            ("name: Shield", "name: Shield\nrequires: Boots"));

        var run = Run("diff", _rules, now, PartyWith(("anna.yml", "base: Base\npicks:\n  Base:\n    Callings: [Scout, Rider]")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal("""
            The character file has the same sheet as before.

            Layers no character has
              Smith   changed  base.yml, line 17
              Guide   new      base.yml, line 20
              Shield  changed  base.yml, line 26

            Wires
              Shield  new   requires Boots
              Smith   new   groups Caling
              Smith   gone  groups Calling

            What a choice offers
              Callings, for Base  new   Guide
              Callings, for Base  gone  Smith
            """.Lines());
    }

    // Every wire a layer writes: the layers it brings, what it adds to a group, the layers it needs one of,
    // and what a choice of its own picks from. A layer that is new or gone says no wire: all of it is new, or gone.
    [Test]
    public void DiffSaysEveryKindOfWire()
    {
        var now = NewRules(
            ("name: Boots", "name: Boots\nbrings: Shield\nadds_to:\n  Calling: Shield\nrequires:\n  - one_of: [Scout, Smith]"),
            ("from: Calling", "from: [Calling, Boots]"));
        File.WriteAllText(Path.Combine(now, "cloak.yml"), "name: Cloak\nrequires: Boots\n");

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().SkipWhile(line => line != "Wires").TakeWhile(line => line.Length > 0).Should().Equal("""
            Wires
              Base   new  chooses Callings from Boots
              Boots  new  adds Shield to Calling
              Boots  new  brings Shield
              Boots  new  requires one of Scout, Smith
            """.Lines());
    }

    // The part of the knight that waits for a shield changes, and nobody is a knight: the part is listed at the name it waits for,
    // and the knight too, whose lines those are.
    [Test]
    public void PartThatChangesAndNoCharacterHasIsListedWithItsLayer()
    {
        File.WriteAllText(Path.Combine(_rules, "knight.yml"), "name: Knight\nwith:\n  Shield:\n    sheet:\n      Armor: { add: 1 }\n");
        var now = NewRules(("Armor: { add: 1 }", "Armor: { add: 4 }"));

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Output.Lines().Should().Equal("""
            The character file has the same sheet as before.

            Layers no character has
              Knight              changed  knight.yml, line 1
              Knight with Shield  changed  knight.yml, line 3
            """.Lines());
    }

    // The second level of the squire changes, and nobody is a squire: that level is listed, at its number, and the first is not.
    [Test]
    public void LevelThatChangesAndNoCharacterHasIsListedAlone()
    {
        File.WriteAllText(Path.Combine(_rules, "squire.yml"), "name: Squire\nlevels:\n  1:\n    sheet:\n      Speed: { add: 5 }\n  2:\n    sheet:\n      Speed: { add: 5 }\n");
        var now = NewRules(("  2:\n    sheet:\n      Speed: { add: 5 }", "  2:\n    sheet:\n      Speed: { add: 10 }"));

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Output.Lines().Should().Equal(
            "The character file has the same sheet as before.", "", "Layers no character has", "  Squire 2  changed  squire.yml, line 6");
    }

    // The boots need a scout or a smith, and the new rules write the two the other way round: either still will do, so no wire is new or gone.
    [Test]
    public void AlternativesWrittenInAnotherOrderAreTheSameWire()
    {
        var file = Path.Combine(_rules, "base.yml");
        File.WriteAllText(file, File.ReadAllText(file).Replace("name: Boots", "name: Boots\nrequires:\n  - one_of: [Scout, Smith]"));
        var now = NewRules(("[Scout, Smith]", "[Smith, Scout]"));

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().NotContain("Wires");
    }

    // One layer called "Rider, Scout" is not the two layers Rider and Scout: a name with a comma is said between quotes,
    // so the wire that needs the one or a smith is told from the wire that needs any of the three.
    [Test]
    public void AlternativeWithACommaInItsNameIsToldFromTwoAlternatives()
    {
        var file = Path.Combine(_rules, "base.yml");
        File.WriteAllText(file, File.ReadAllText(file).Replace("name: Boots", "name: Boots\nrequires:\n  - one_of: [Smith, \"Rider, Scout\"]"));
        File.WriteAllText(Path.Combine(_rules, "pair.yml"), "name: \"Rider, Scout\"\n");
        var now = NewRules(("[Smith, \"Rider, Scout\"]", "[Smith, Rider, Scout]"));

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().SkipWhile(line => line != "Wires").TakeWhile(line => line.Length > 0).Should().Equal("""
            Wires
              Boots  new   requires one of Rider, Scout, Smith
              Boots  gone  requires one of "Rider, Scout", Smith
            """.Lines());
    }

    // A line of a text that starts with a hash is a line of the text, and no comment: the chant nobody sings has changed.
    // A comment at the end of a line says nothing, like one on a line of its own: the shield is written the same.
    [Test]
    public void LineOfATextThatStartsWithAHashIsNoCommentAndACommentAfterALineIs()
    {
        File.WriteAllText(Path.Combine(_rules, "chant.yml"), "name: Chant\nfeatures:\n  Verse: |\n    # First verse\n");
        var now = NewRules(("# First verse", "# Second verse"), ("Armor: { add: 2 }", "Armor: { add: 2 }  # two"));

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal(
            "The character file has the same sheet as before.", "", "Layers no character has", "  Chant  changed  chant.yml, line 1");
    }

    // A comment written at the margin inside a level does not end the level: what the level says under it has changed.
    [Test]
    public void CommentAtTheMarginInsideALevelDoesNotEndTheLevel()
    {
        File.WriteAllText(Path.Combine(_rules, "squire.yml"), "name: Squire\nlevels:\n  1:\n# How far a squire runs.\n    sheet:\n      Speed: { add: 5 }\n");
        var now = NewRules(("Speed: { add: 5 }", "Speed: { add: 10 }"));

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal(
            "The character file has the same sheet as before.", "", "Layers no character has", "  Squire 1  changed  squire.yml, line 3");
    }

    // The first level of a squire armours by 3, and by the new rules the levels of a squire count in the armour too.
    // The step of the level is the step it was, also now that another of the same layer comes before it: the one said new is the count.
    [Test]
    public void StepALayerGainsBeforeOneItKeepsIsTheOneSaidNew()
    {
        File.WriteAllText(Path.Combine(_rules, "squire.yml"), "name: Squire\nlevels:\n  1:\n    sheet:\n      Armor: { add: 3 }\n");
        var now = NewRules(("name: Squire", "name: Squire\ncounts: Armor"));

        var run = Run("diff", _rules, now, PartyWith(("tam.yml", "base: Base\nlayers: [Squire 1]")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal(
            "tam.yml", "  Values", "    Armor  9, was 8  squire.yml, line 2: Squire 1 add 1, new");
    }

    // The charm and the token each quicken up to a limit of their own, so which comes first changes the number.
    // The new rules bring the two the other way round: every step is the step it was, and the order is the cause.
    [Test]
    public void SameStepsInAnotherOrderSayTheOrderAsTheCause()
    {
        File.WriteAllText(Path.Combine(_rules, "luck.yml"), """
            name: Lucky
            brings: [Charm, Token]
            ---
            name: Charm
            sheet:
              Speed: { add: 5, up_to: 40 }
            ---
            name: Token
            sheet:
              Speed: { add: 10, up_to: 42 }
            """);
        var now = NewRules(("[Charm, Token]", "[Token, Charm]"));

        var run = Run("diff", _rules, now, PartyWith(("tam.yml", "base: Base\nlayers: [Lucky]")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().Equal(
            "tam.yml", "  Values", "    Speed  40, was 42  the same steps, in another order");
    }

    // Two choices can print one name: "Path, for Rider" asked by the camp, and "Path" asked by "Rider, for Camp".
    // Each is compared with itself, so what one gains and the other loses is said, and not taken for nothing.
    [Test]
    public void ChoicesThatPrintOneNameAreEachComparedWithItself()
    {
        static string Camp(string first, string second) => $"""
            name: Camp
            choose:
              "Path, for Rider":
                pick: 1
                from: [{first}]
            ---
            name: "Rider, for Camp"
            choose:
              Path:
                pick: 1
                from: [{second}]
            """;

        File.WriteAllText(Path.Combine(_rules, "camp.yml"), Camp("Scout, Smith", "Scout"));
        var now = NewRules();
        File.WriteAllText(Path.Combine(now, "camp.yml"), Camp("Scout", "Scout, Smith"));

        var run = Run("diff", _rules, now, PartyWith(("mule.yml", "base: Base")));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().SkipWhile(line => line != "What a choice offers").Should().Equal("""
            What a choice offers
              Path, for Rider, for Camp  gone  Smith
              Path, for Rider, for Camp  new   Smith
            """.Lines());
    }

    // What a sheet prints the same is the same: a text that only ends another way, and options the rules list in another order.
    [Test]
    public void DiffComparesASheetAsItIsPrinted()
    {
        var folded = NewRules(("Block: You can stop a blow.", "Block: |\n    You can stop a blow.   \n"));
        var text = Run("diff", _rules, folded, PartyWith(("odo.yml", Guard)));

        var moved = NewRules(("name: Scout", "name: Nobody"), ("name: Smith", "name: Scout"), ("name: Nobody", "name: Smith"));
        var options = Run("diff", _rules, moved, PartyWith(("odo.yml", Guard)));
        var sheet = Run(moved, Path.Combine(_folder.FullName, "party", "odo.yml"));

        text.Output.Lines().Should().Equal(["The character file has the same sheet as before."], "the sheet prints no line end after a text");
        sheet.Output.Lines().Should().ContainInConsecutiveOrder(["    Smith", "    Scout", "    Rider"], "the rules list Smith first now");
        options.Output.Lines().Should().Equal(["The character file has the same sheet as before."], "the choice offers what it did");
    }

    [Test]
    public void DiffSaysWhichRulebookHasAMistake()
    {
        const string mistake = "base.yml, line 25: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.";
        var now = NewRules(("Armor: { add: 2 }", "Armor: { ad: 2 }"));
        var party = PartyWith(("odo.yml", Guard));

        var forward = Run("diff", _rules, now, party);
        var back = Run("diff", now, _rules, party);

        forward.ExitCode.Should().Be(1);
        forward.Output.Should().BeEmpty("no character can be read without the rules");
        forward.Errors.Lines().Should().Equal($"In the new rules: {mistake}");
        back.Errors.Lines().Should().Equal($"In the old rules: {mistake}");
    }

    [Test]
    public void DiffSaysTheMistakeOfACharacterFileAndGoesOn()
    {
        var now = NewRules(("name: Shield", "name: Buckler"));
        var party = PartyWith(
            ("anna.yml", "base: Base\nlayers:\n  - Sheild\n"),
            ("odo.yml", Guard),
            ("stable/mule.yml", "base: Base"));

        var run = Run("diff", _rules, now, party);

        run.ExitCode.Should().Be(1);
        run.Errors.Lines().Should().Equal(
            [
                "anna.yml, line 3: 'Sheild' is no layer.",
                "With the new rules: odo.yml, line 8: 'Shield' is no layer.",
            ],
            "a mistake a file has with both rulebooks is its own, and one it has with the new rulebook the change made");

        // Odo had the shield by the old rules, so that it is gone is said by his file. Nobody has the buckler.
        run.Output.Lines().Should().Equal(
            "The other character file has the same sheet as before.", "", "Layers no character has", "  Buckler  new  base.yml, line 23");
    }

    [Test]
    public void DiffOfCharactersThatAreNotThereIsAMistake()
    {
        var nobody = Path.Combine(_folder.FullName, "nobody.yml");

        var missing = Run("diff", _rules, _rules, nobody);
        var none = Run("diff", _rules, _rules, PartyWith(("notes.txt", "Odo owes the smith two coins.")));

        missing.ExitCode.Should().Be(1);
        missing.Errors.Lines().Should().Equal($"There is no file or folder '{nobody}'.");
        none.ExitCode.Should().Be(1);
        none.Errors.Lines().Should().Equal("There is no character file to compare.");
    }

    [Test]
    public void DiffWithoutTwoRulebookFoldersAndACharacterPrintsHowToCallIt()
    {
        var nothing = Run("diff");
        var nobody = Run("diff", _rules, _rules);
        var file = Run("diff", _rules, CharacterFileWith(Guard), PartyWith());
        var empty = Run("diff", _rules, _rules, " ");

        nothing.ExitCode.Should().Be(1);
        nothing.Errors.Lines().Should().Equal(Usage);
        nobody.Errors.Lines().Should().Equal(Usage, "a diff is of characters");
        file.Errors.Lines().Should().Equal(Usage, "a file is no rulebook folder");
        empty.Errors.Lines().Should().Equal(Usage, "an empty path is no path");
    }

    [Test]
    public void RulebookOfTheRepositoryChangesNoSheetAgainstItself()
    {
        var folder = TestContext.CurrentContext.TestDirectory;
        var rules = Path.Combine(folder, "rules", "dnd5e");

        var run = Run("diff", rules, rules, Path.Combine(folder, "characters", "dnd5e"));

        run.Errors.Should().BeEmpty();
        run.Output.Lines().Should().ContainSingle()
            .Which.Should().EndWith(" character files have the same sheet as before.");
    }

    // A table is a folder with a table.yml that names its book, and the rules of its own in its folder rules.
    // What docs/rule-files.md says in "The folder of a table".
    [Test]
    public void TableFolderGoesWhereARulebookFolderGoes()
    {
        var table = TableWith("name: Gauntlets\nsheet:\n  Armor: { add: 2 }");
        var party = PartyWith(("odo.yml", "base: Base\nlayers: [Gauntlets]"));

        var steps = Run(table, Path.Combine(party, "odo.yml"), "Armor");
        var check = Run("check", table, party);

        steps.Errors.Should().BeEmpty();
        steps.Output.Lines().Should().Equal("Armor 7", "  Base       add 5  reads StrengthMod", "  Gauntlets  add 2");
        check.Output.Lines().Should().Equal("The rules and 1 character file have no mistake.");

        // The book alone has no gauntlets: the same file is refused there.
        Run("check", _rules, party).Errors.Lines().Should().Equal("odo.yml, line 2: 'Gauntlets' is no layer.");
    }

    [Test]
    public void MistakesOfATableAreSaidWithTheFileTheyAreIn()
    {
        var table = TableWith("name: Gauntlets\nsheet:\n  Armr: { add: 2 }");

        Run("check", table).Errors.Lines().Should().Equal("rules/gauntlets.yml, line 3: Gauntlets changes 'Armr', which no layer starts.");

        File.WriteAllText(Path.Combine(table, "table.yml"), "bok: ../rules");

        Run("check", table).Errors.Lines().Should().Equal("table.yml, line 1: unknown key 'bok'; expected one of: book.");
        Run(table, CharacterFileWith("base: Base")).Errors.Lines().Should().Equal("table.yml, line 1: unknown key 'bok'; expected one of: book.");
    }

    // The book and the table are two rulebooks to compare: the diff says what the table changes for the characters of the book.
    [Test]
    public void DiffOfABookAndATableOfItSaysWhatTheTableAdds()
    {
        var table = TableWith("name: Gauntlets\nsheet:\n  Armor: { add: 2 }\n---\nname: Brisk\nwith:\n  Base:\n    sheet:\n      Speed: { add: 5 }");

        var run = Run("diff", _rules, table, CharacterFileWith("base: Base\nlayers: [Brisk]"));

        run.Errors.Lines().Should().Equal("With the old rules: character.yml, line 2: 'Brisk' is no layer.");

        run = Run("diff", _rules, table, CharacterFileWith("base: Base"));

        run.Errors.Should().BeEmpty();
        // A layer of the table is new, and its place is its file as the table names it.
        run.Output.Lines().Should().Equal(
            "The character file has the same sheet as before.",
            "",
            "Layers no character has",
            "  Gauntlets        new  rules/gauntlets.yml, line 1",
            "  Brisk            new  rules/gauntlets.yml, line 5",
            "  Brisk with Base  new  rules/gauntlets.yml, line 7");
    }

    [Test]
    public void RulebooksAndCharactersOfTheRepositoryHaveNoMistake()
    {
        var folder = TestContext.CurrentContext.TestDirectory;

        var dnd = Run("check", Path.Combine(folder, "rules", "dnd5e"), Path.Combine(folder, "characters", "dnd5e"));
        var couriers = Run("check", Path.Combine(folder, "rules", "couriers"));
        var friday = Run("check", Path.Combine(folder, "tables", "friday"), Path.Combine(folder, "tables", "friday", "party"));

        dnd.Errors.Should().BeEmpty();
        dnd.ExitCode.Should().Be(0);
        couriers.Output.Lines().Should().Equal("The rules have no mistake.");
        friday.Errors.Should().BeEmpty();
        friday.Output.Lines().Should().Equal("The rules and 1 character file have no mistake.");
    }

    [Test]
    public void SampleFighterOfTheRepositoryIsPrinted()
    {
        var rules = Path.Combine(TestContext.CurrentContext.TestDirectory, "rules", "dnd5e");
        var fighter = Path.Combine(TestContext.CurrentContext.TestDirectory, "characters", "dnd5e", "fighter.yml");

        var sheet = Run(rules, fighter);
        var steps = Run(rules, fighter, "HP", "AC");

        sheet.Errors.Should().BeEmpty();
        sheet.Output.Lines().Should().StartWith(["About", "  Name  Borin Flintbeard"])
            .And.Contain("  Skills, for Fighter as first class: pick 2 of")
            .And.NotContain("Checks that fail");
        steps.Output.Lines().Should().Contain(["HP 44", "AC 17"]);
    }

    private static (int ExitCode, string Output, string Errors) Run(params string[] args)
    {
        var output = new StringWriter();
        var errors = new StringWriter();

        var exitCode = Program.Run(args, output, errors);

        return (exitCode, output.ToString(), errors.ToString());
    }

    // The rules of the guard, and a squire who trains in two callings or becomes a knight.
    private string SquireRules()
    {
        File.WriteAllText(Path.Combine(_rules, "squire.yml"), """
            name: Squire
            choose:
              Training:
                - pick: 2
                  from: Calling
                - pick: 1
                  from: Knight
            ---
            name: Knight
            """);

        return _rules;
    }

    private string CharacterFileWith(string yaml)
    {
        var file = Path.Combine(_folder.FullName, "character.yml");
        File.WriteAllText(file, yaml);
        return file;
    }

    // The rules as they are now, in a second folder: each text of the rule files with another in its place.
    private string NewRules(params (string Text, string With)[] changes)
    {
        var folder = _folder.CreateSubdirectory("new rules").FullName;

        foreach (var file in Directory.GetFiles(_rules))
            File.WriteAllText(Path.Combine(folder, Path.GetFileName(file)),
                changes.Aggregate(File.ReadAllText(file), (text, change) => text.Replace(change.Text, change.With)));

        return folder;
    }

    // A table that plays the rules of the folder, with one rule file of its own.
    private string TableWith(string rules)
    {
        var table = _folder.CreateSubdirectory("friday");

        File.WriteAllText(Path.Combine(table.FullName, "table.yml"), "book: ../rules");
        File.WriteAllText(Path.Combine(table.CreateSubdirectory("rules").FullName, "gauntlets.yml"), rules);

        return table.FullName;
    }

    // A folder of character files, each at its path from the folder.
    private string PartyWith(params (string File, string Yaml)[] characters)
    {
        var party = _folder.CreateSubdirectory("party").FullName;

        foreach (var (file, yaml) in characters)
        {
            var path = Path.Combine(party, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, yaml);
        }

        return party;
    }
}
