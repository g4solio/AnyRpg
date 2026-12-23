using AnyRpg.Core;
using AnyRpg.Rules;

namespace AnyRpg.Tests;

/// <summary>Where a step is written: the file and the line of the rule that asked for it.</summary>
public class PlaceTests
{
    private const string Rules = """
        name: Base
        sheet:
          Grit: 0
          Armor: 10 + Grit
          Level: 0
        ---
        name: Helmet
        sheet:
          Armor:
            add: 1
            if: Grit > 0
        ---
        name: Guard
        counts: Level
        levels:
          1:
            sheet:
              Armor: { at_least: 12 }
          2:
        """;

    private static IEnumerable<string> StepsOf(Character character, string value) =>
        character.Sheet.Explain(value).Select(step => $"{step.Source}: {step.At}");

    // A line is where the name of its value is, however many lines the rest of it takes.
    [Test]
    public void StepOfALineSaysTheFileAndTheLineOfThatLine()
    {
        var character = CharacterFile.Read("base: Base\nvalues:\n  Grit: 2\nlayers: [Helmet]", Rulebook.Parse(Rules));

        StepsOf(character, "Armor").Should().Equal("Base: rules, line 4", "Helmet: rules, line 9");
    }

    // A level counts in a value because the file says so in one place, for all its levels.
    [Test]
    public void StepOfALevelThatCountsSaysWhereTheFileSaysWhatItsLevelsCount()
    {
        var character = CharacterFile.Read("base: Base\nlayers: [Guard 1, Guard 2]", Rulebook.Parse(Rules));

        StepsOf(character, "Level").Should().Equal("Base: rules, line 5", "Guard 1: rules, line 14", "Guard 2: rules, line 14");
        StepsOf(character, "Armor").Should().Equal("Base: rules, line 4", "Guard 1: rules, line 18");
    }

    // A list written under counts starts on the line after it: the place is still the line of the word.
    [Test]
    public void StepOfALevelSaysTheLineOfCountsWhenItsListIsWrittenUnderIt()
    {
        var rules = Rulebook.Parse("name: Base\nsheet:\n  Level: 0\n---\nname: Guard\ncounts:\n  - Level\nlevels:\n  1:");
        var character = CharacterFile.Read("base: Base\nlayers: [Guard 1]", rules);

        StepsOf(character, "Level").Should().Equal("Base: rules, line 3", "Guard 1: rules, line 6");
    }

    // What the player enters is of the character, and a rule made in C# is written in no file.
    [Test]
    public void StepOfWhatThePlayerEntersAndOfARuleMadeInCodeHasNoPlace()
    {
        var character = CharacterFile.Read("base: Base\nvalues:\n  Grit: 2", Rulebook.Parse(Rules));
        character.Add(new Layer("Charm", [new ConstantRule("Grit", 1)]));

        StepsOf(character, "Grit").Should().Equal("Base: rules, line 3", "Player: ", "Charm: ");
    }

    [Test]
    public void StepOfARulebookFolderNamesTheFileAsAMistakeDoes()
    {
        var folder = Directory.CreateTempSubdirectory("anyrpg-tests");

        try
        {
            Directory.CreateDirectory(Path.Combine(folder.FullName, "gear"));
            File.WriteAllText(Path.Combine(folder.FullName, "base.yml"), "name: Base\nsheet:\n  Armor: 10");
            File.WriteAllText(Path.Combine(folder.FullName, "gear", "helmet.yml"), "# A helmet.\nname: Helmet\nsheet:\n  Armor: { add: 1 }");

            var character = CharacterFile.Read("base: Base\nlayers: [Helmet]", Rulebook.Load(folder.FullName));

            StepsOf(character, "Armor").Should().Equal("Base: base.yml, line 3", "Helmet: gear/helmet.yml, line 4");
            character.Sheet.Explain("Armor")[1].At.Should().Be(new Place("gear/helmet.yml", 4));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
