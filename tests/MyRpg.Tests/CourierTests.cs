namespace MyRpg.Tests;

/// <summary>
/// The courier game of rules/couriers, played as wiki/Your-first-rule-file.md plays it, section by section.
/// The numbers that page and wiki/How-a-sheet-is-worked-out.md print are the numbers asserted here.
/// <para>
/// The game has no classes, no levels and no ability modifiers. Every test lists the whole sheet,
/// so a value the rule files do not name would fail it: the engine adds nothing of another game.
/// </para>
/// </summary>
public class CourierTests
{
    private Rulebook _rules = null!;
    private Character _courier = null!;

    [SetUp]
    public void Courier()
    {
        _rules = TestRulebook.Couriers();
        _courier = new Character(_rules.Layer("Base"));
        _courier.Set("Grit", 3);
        _courier.Set("Wits", 2);
        _courier.Set("Charm", 4);
    }

    // Section 2 of the tutorial, "Work out a sheet".
    [Test]
    public void BaseLayerWorksOutTheSheet()
    {
        _courier.Sheet.Numbers().Should().Equal("Grit 3", "Wits 2", "Charm 4", "Stamina 16", "Load 5", "Pace 3", "Homelands 0");
        Features(_courier).Should().BeEmpty();
        _courier.FailedChecks().Should().BeEmpty();
    }

    // Section 3, "A layer": the homeland is added like any layer, before the tutorial makes it a choice.
    [Test]
    public void LayerChangesTheValuesThatReadGrit()
    {
        _courier.Add(_rules.Layer("Hill Folk"));

        _courier.Sheet.Numbers().Should().Equal("Grit 4", "Wits 2", "Charm 4", "Stamina 18", "Load 6", "Pace 4", "Homelands 1");
        Features(_courier).Should().Equal("Sure-Footed, from Hill Folk");
        Steps(_courier, "Grit").Should().Equal("Base: Add 0", "Player: Add 3", "Hill Folk: Add 1");
    }

    // Section 4, "A choice".
    [Test]
    public void HomelandIsAChoiceOfTheBaseLayer()
    {
        var homeland = _courier.OpenChoices.Single();
        homeland.Name.Should().Be("Homeland");
        homeland.Source.Should().Be("Base");
        _rules.Options(homeland).Select(option => option.Name).Should().Equal("Hill Folk", "River Folk");
        Steps(_courier, "Grit").Should().Equal(["Base: Add 0", "Player: Add 3"], "a choice left open stops nothing");

        _courier.Choose(homeland, _rules.Layer("Hill Folk"));

        _courier.OpenChoices.Should().BeEmpty();
        _courier.Sheet.Numbers().Should().Equal("Grit 4", "Wits 2", "Charm 4", "Stamina 18", "Load 6", "Pace 4", "Homelands 1");
        Features(_courier).Should().Equal("Sure-Footed, from Hill Folk");
        Steps(_courier, "Grit").Should().Equal(
            ["Base: Add 0", "Base: Hill Folk: Add 1", "Player: Add 3"],
            "a picked layer comes right after the layer that asked for it, before the numbers typed in");
    }

    [Test]
    public void RiverFolkIsTheOtherHomeland()
    {
        _courier.Choose(_courier.ChoiceNamed("Homeland"), _rules.Layer("River Folk"));

        _courier.Sheet.Numbers().Should().Equal("Grit 3", "Wits 2", "Charm 5", "Stamina 16", "Load 5", "Pace 3", "Homelands 1");
        Features(_courier).Should().Equal("Boatwise, from River Folk");
    }

    // Section 5, "A check".
    [Test]
    public void ScoreAbove5FailsTheCheckAndStopsNothing()
    {
        _courier.Choose(_courier.ChoiceNamed("Homeland"), _rules.Layer("Hill Folk"));
        _courier.Set("Grit", 5);

        _courier.Sheet.Numbers().Should().Equal(
            ["Grit 6", "Wits 2", "Charm 4", "Stamina 22", "Load 8", "Pace 4", "Homelands 1"],
            "the hills add 1 to the 5 typed in, and the sheet is worked out all the same");
        _courier.FailedChecks().Should().Equal("Base: Scores are at most 5");
        Steps(_courier, "Grit").Should().Equal("Base: Add 0", "Base: Hill Folk: Add 1", "Player: Add 5");
    }

    [Test]
    public void SecondHomelandFailsTheCheckAndStopsNothing()
    {
        _courier.FailedChecks().Should().BeEmpty();
        _courier.Choose(_courier.ChoiceNamed("Homeland"), _rules.Layer("Hill Folk"));
        _courier.FailedChecks().Should().BeEmpty();

        _courier.Add(_rules.Layer("River Folk"));

        _courier.Sheet.Numbers().Should().Equal(
            ["Grit 4", "Wits 2", "Charm 5", "Stamina 18", "Load 6", "Pace 4", "Homelands 2"],
            "River Folk is added, not picked, and both homelands give all the same");
        _courier.FailedChecks().Should().Equal("Base: One homeland");
    }

    // Section 6, "An item".
    [Test]
    public void MuleIsPutDownAgain()
    {
        _courier.Choose(_courier.ChoiceNamed("Homeland"), _rules.Layer("Hill Folk"));

        _courier.Add(_rules.Layer("Pack Mule"));

        _courier.Sheet.Numbers().Should().Equal("Grit 4", "Wits 2", "Charm 4", "Stamina 18", "Load 10", "Pace 2", "Homelands 1");
        Features(_courier).Should().Equal("Sure-Footed, from Hill Folk", "Stubborn, from Pack Mule");
        Steps(_courier, "Pace").Should().Equal("Base: Add 3", "Base: Hill Folk: Add 1", "Pack Mule: AtMost 2");

        _courier.Remove(_rules.Layer("Pack Mule"));

        _courier.Sheet.Numbers().Should().Equal("Grit 4", "Wits 2", "Charm 4", "Stamina 18", "Load 6", "Pace 4", "Homelands 1");
        Features(_courier).Should().Equal("Sure-Footed, from Hill Folk");
    }

    [Test]
    public void MuleHoldsThePaceWhateverTheOrderOfTheLayers()
    {
        _courier.Add(_rules.Layer("Pack Mule"));
        _courier.Add(_rules.Layer("Hill Folk"));

        _courier.Sheet["Pace"].Should().Be(2, "at most comes after every add, even one of a later layer");
        Steps(_courier, "Pace").Should().Equal("Base: Add 3", "Hill Folk: Add 1", "Pack Mule: AtMost 2");
    }

    // The steps of "How a sheet is worked out".
    [Test]
    public void StepTellsWhichValuesItsRuleRead()
    {
        _courier.Choose(_courier.ChoiceNamed("Homeland"), _rules.Layer("Hill Folk"));
        _courier.Add(_rules.Layer("Pack Mule"));

        Steps(_courier, "Stamina").Should().Equal(["Base: Add 18"], "10 + Grit 4 * 2");
        Steps(_courier, "Load").Should().Equal(["Base: Add 6", "Pack Mule: Add 4"], "2 + Grit 4, and the mule");
        _courier.Sheet.Explain("Stamina").Single().Reads.Should().Equal("Grit");
        _courier.Sheet.Explain("Load").Select(step => step.Reads.Count).Should().Equal([1, 0], "the mule reads nothing");
    }

    // Section 7, "When something is wrong": the two mistakes, each made in a copy of the rule files.
    // Both show when the rules are read.
    [Test]
    public void TypoInANameShowsWhenTheRulesAreRead()
    {
        var reading = () => CouriersWith("base.yml", "10 + Grit * 2", "10 + Grt * 2");

        reading.Should().Throw<RuleFileException>()
            .WithMessage("base.yml, line 9: '10 + Grt * 2' reads 'Grt', which no layer defines.");
    }

    [Test]
    public void MistakeInTheShapeOfAFileShowsWhenTheRulesAreRead()
    {
        var reading = () => CouriersWith("homelands.yml", "Grit: { add: 1 }", "Grit: { ad: 1 }");

        reading.Should().Throw<RuleFileException>()
            .WithMessage("homelands.yml, line 4: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.");
    }

    [Test]
    public void CourierIsSavedAndReadBack()
    {
        _courier.Choose(_courier.ChoiceNamed("Homeland"), _rules.Layer("Hill Folk"));
        _courier.Add(_rules.Layer("Pack Mule"));

        var text = CharacterFile.Write(_courier);
        var copy = CharacterFile.Read(text, _rules);

        text.Lines().Should().Equal("""
            base: Base
            values:
              Grit: 3
              Wits: 2
              Charm: 4
            layers:
              - Pack Mule
            picks:
              Base:
                Homeland: Hill Folk
            """.Lines());
        copy.Sheet.Numbers().Should().Equal("Grit 4", "Wits 2", "Charm 4", "Stamina 18", "Load 10", "Pace 2", "Homelands 1");
        Features(copy).Should().Equal("Sure-Footed, from Hill Folk", "Stubborn, from Pack Mule");
        copy.OpenChoices.Should().BeEmpty();
        CharacterFile.Write(copy).Should().Be(text);
    }

    private static IEnumerable<string> Features(Character character) =>
        character.Sheet.Features.Select(feature => $"{feature.Name}, from {feature.Source}");

    // Each step of a value, from Sheet.Explain: "Hill Folk: Add 1", which myrpg prints as "Hill Folk  add 1".
    private static IEnumerable<string> Steps(Character character, string value) =>
        character.Sheet.Explain(value).Select(step => $"{step.Source}: {step.Operation} {step.Amount}");

    // The rules of a copy of the folder, with one line of one file written wrong.
    private static Rulebook CouriersWith(string file, string line, string mistake)
    {
        var copy = Directory.CreateTempSubdirectory().FullName;

        try
        {
            foreach (var path in Directory.GetFiles(TestRulebook.CouriersFolder))
                File.Copy(path, Path.Combine(copy, Path.GetFileName(path)));

            var changed = Path.Combine(copy, file);
            File.WriteAllText(changed, File.ReadAllText(changed).Replace(line, mistake));

            return Rulebook.Load(copy);
        }
        finally
        {
            Directory.Delete(copy, recursive: true);
        }
    }
}
