namespace MyRpg.Tests;

/// <summary>The facts a layer says about itself: docs/rule-files.md, "Facts about a layer".</summary>
public class AboutTests
{
    private const string Rules = """
        name: Base
        sheet:
          Weight: 0
        ---
        name: Rope
        about:
          Weight: 10
          Made of: Hemp
          Looks: |
            Old and grey.
            Frayed at one end.
        ---
        name: Coin
        stacks: true
        about:
          Made of: "{Weight} grams of gold"
        ---
        name: Smith
        levels:
          1:
            about:
              Guild: The Anvil
        ---
        name: Sailor
        with:
          Rope:
            about:
              Knots: Twelve
        """;

    private static readonly Rulebook Book = Rulebook.Parse(Rules);

    [Test]
    public void SheetGivesTheFactsOfALayerInTheOrderTheyAreWritten()
    {
        var sheet = CharacterWith("Rope").Sheet;

        sheet.About.Keys.Should().Equal("Rope");
        sheet.About["Rope"].Should().Equal(new Dictionary<string, string>
        {
            ["Weight"] = "10",
            ["Made of"] = "Hemp",
            ["Looks"] = "Old and grey.\nFrayed at one end.\n",
        });
        sheet.About["Rope"].Keys.Should().Equal("Weight", "Made of", "Looks");
    }

    [Test]
    public void FactNamedLikeAValueChangesNoNumber()
    {
        CharacterWith("Rope").Sheet["Weight"].Should().Be(0);
    }

    [Test]
    public void FactIsShownAsWrittenWithNoFormulaWorkedOut()
    {
        CharacterWith("Coin").Sheet.About["Coin"]["Made of"].Should().Be("{Weight} grams of gold");
    }

    [Test]
    public void FactsLeaveTheSheetWithTheirLayer()
    {
        var character = CharacterWith("Rope");

        character.Remove(Book.Layer("Rope"));

        character.Sheet.About.Should().BeEmpty();
    }

    [Test]
    public void LayerOnTheCharacterTwiceGivesItsFactsOnce()
    {
        CharacterWith("Coin", "Rope", "Coin").Sheet.About.Keys.Should().Equal("Coin", "Rope");
    }

    [Test]
    public void LevelAndAPartHaveFactsToo()
    {
        var about = CharacterWith("Smith 1", "Sailor", "Rope").Sheet.About;

        about["Smith 1"]["Guild"].Should().Be("The Anvil");
        about["Sailor with Rope"]["Knots"].Should().Be("Twelve");
    }

    [TestCase("about: Hemp", "rules, line 2: expected 'name: value' lines here.")]
    [TestCase("about: { Weight: }", "rules, line 2: expected a value here.")]
    [TestCase("about: { Made of: [Hemp, Silk] }", "rules, line 2: expected a value here.")]
    public void FactThatIsNoTextIsReportedWithItsLine(string about, string problem)
    {
        var reading = () => Rulebook.Parse($"name: Rope\n{about}");

        reading.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    private static Character CharacterWith(params string[] layers)
    {
        var character = new Character(Book.Layer("Base"));
        foreach (var layer in layers)
            character.Add(Book.Layer(layer));

        return character;
    }
}
