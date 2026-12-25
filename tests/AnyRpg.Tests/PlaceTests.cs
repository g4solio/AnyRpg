using AnyRpg.Core;
using AnyRpg.Rules;

namespace AnyRpg.Tests;

/// <summary>Where a step is written: the file and the line of the rule that asked for it. And where a feature, a check, a choice and a layer are.</summary>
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

    private const string Guides = """
        name: Base
        sheet:
          Grit: 0
        features:
          Breath: Hold it for a minute.
          Second Wind:
            text: Regain {Grit} points.
            if: Grit > 0
        checks:
          Grit is at most 3: Grit <= 3
        choose:
          Role:
            pick: 1
            from: [Scout, Envoy]
        ---
        name: Scout
        ---
        name: Envoy
        """;

    // As for a line: the place is where the name is, however many lines the rest takes.
    [Test]
    public void FeatureSaysTheFileAndTheLineItIsWrittenAt()
    {
        var character = CharacterFile.Read("base: Base\nvalues:\n  Grit: 2", Rulebook.Parse(Guides));

        character.Sheet.Features.Select(feature => $"{feature.Name}: {feature.At}")
            .Should().Equal("Breath: rules, line 5", "Second Wind: rules, line 6");
    }

    [Test]
    public void CheckThatFailsSaysTheFileAndTheLineItIsWrittenAt()
    {
        var character = CharacterFile.Read("base: Base\nvalues:\n  Grit: 4", Rulebook.Parse(Guides));

        character.Sheet.FailedChecks.Select(check => $"{check.Name}: {check.At}").Should().Equal("Grit is at most 3: rules, line 10");
    }

    [Test]
    public void ChoiceSaysTheFileAndTheLineItIsWrittenAt()
    {
        var character = CharacterFile.Read("base: Base", Rulebook.Parse(Guides));

        character.OpenChoices.Select(choice => $"{choice.Name}: {choice.At}").Should().Equal("Role: rules, line 12");
    }

    // A mistake found while a sheet is worked out says where the rule it blames is written, for a program that goes there.
    private static Place? PlaceOfTheMistake(string rules, string character, Func<Character, object>? ask = null) =>
        FluentActions.Invoking(() => (ask ?? (read => read.Sheet))(CharacterFile.Read(character, Rulebook.Parse(rules))))
            .Should().Throw<MistakeException>().Which.At;

    [Test]
    public void MistakeWrittenInAFileSaysItsFileAndItsLineAsItsPlace() =>
        FluentActions.Invoking(() => Rulebook.Parse("name: Base\nsheet:\n  Pace: { ad: 1 }"))
            .Should().Throw<RuleFileException>().Which.At.Should().Be(new Place("rules", 3));

    // Two steps round one value two ways: the place is of the second, which is the one to change or to take away.
    [Test]
    public void ValueRoundedTwoWaysSaysThePlaceOfTheStepThatRoundsAnotherWay() =>
        PlaceOfTheMistake("""
            name: Base
            sheet:
              Pace: 3
            ---
            name: Horse
            sheet:
              Pace: { times: 0.5, round: down }
            ---
            name: Ferry
            sheet:
              Pace: { times: 1.5, round: up }
            """, "base: Base\nlayers: [Horse, Ferry]").Should().Be(new Place("rules", 11));

    [Test]
    public void AmountThatIsNoNumberSaysThePlaceOfItsRule() =>
        PlaceOfTheMistake("""
            name: Base
            sheet:
              Grit: 0
              Zero: 0
              Pace: Grit / Zero
            """, "base: Base").Should().Be(new Place("rules", 5));

    // Hunger adds Thirst and Thirst adds Hunger. Each moves in every other pass, and the place is of the one
    // that moved in the last pass: a rule of the loop, which is where to look.
    [Test]
    public void SheetThatDoesNotSettleSaysThePlaceOfAStepThatStillMoves() =>
        PlaceOfTheMistake("""
            name: Base
            sheet:
              Hunger: 0
              Thirst: 0
            ---
            name: Curse
            sheet:
              Hunger: { add: Thirst + 1 }
              Thirst: { add: Hunger }
            """, "base: Base\nlayers: [Curse]").Should().Be(new Place("rules", 9));

    // Luck is of a layer the character does not have.
    [Test]
    public void ValueReadThatNothingDefinesSaysThePlaceOfTheRuleThatReadIt() =>
        PlaceOfTheMistake("""
            name: Base
            sheet:
              Pace: 3 + Luck
            ---
            name: Charm
            sheet:
              Luck: 1
            """, "base: Base").Should().Be(new Place("rules", 3));

    [Test]
    public void CheckThatReadsWhatNothingDefinesSaysItsPlace() =>
        PlaceOfTheMistake("""
            name: Base
            sheet:
              Pace: 3
            checks:
              Luck is at most 3: Luck <= 3
            ---
            name: Charm
            sheet:
              Luck: 1
            """, "base: Base").Should().Be(new Place("rules", 5));

    [Test]
    public void ChoiceThatAsksForHalfAPickSaysItsPlace() =>
        PlaceOfTheMistake("""
            name: Base
            sheet:
              Grit: 0
            choose:
              Role:
                pick: Grit / 2
                from: [Scout]
            ---
            name: Scout
            """, "base: Base\nvalues:\n  Grit: 1", character => character.OpenChoices.ToList()).Should().Be(new Place("rules", 5));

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

    // The layers a character has, in the order the sheet is worked out from, each with where it is written.
    private static IEnumerable<string> LayersOf(Character character) =>
        character.Stack().Select(layer => $"{layer.Source}: {layer.At}");

    // A layer is where its name is. The numbers the player enters are of the character, and a layer made in C# is written in no file.
    [Test]
    public void LayerSaysTheFileAndTheLineOfItsName()
    {
        var character = CharacterFile.Read("base: Base\nlayers: [Helmet]", Rulebook.Parse(Rules));
        character.Add(new Layer("Charm", []));

        LayersOf(character).Should().Equal("Base: rules, line 1", "Player: ", "Helmet: rules, line 7", "Charm: ");
    }

    // A level is a layer of its own, written where its number is. A level the file skips is written nowhere but in the name of them all.
    [Test]
    public void LevelSaysTheLineOfItsNumber()
    {
        var rules = Rulebook.Parse("name: Base\n---\nname: Guard\nlevels:\n  1:\n    features:\n      Watch: Stand it.\n  3:");
        var character = CharacterFile.Read("base: Base\nlayers: [Guard 1, Guard 2, Guard 3]", rules);

        LayersOf(character).Should().Equal(
            "Base: rules, line 1", "Player: ", "Guard 1: rules, line 5", "Guard 2: rules, line 3", "Guard 3: rules, line 8");
    }

    // The layer that follows a value is where its name is, and each level it brings where its number is.
    [Test]
    public void LevelThatFollowsAValueSaysTheLineOfItsNumber()
    {
        var rules = Rulebook.Parse(
            "name: Base\nsheet:\n  Rank: 0\n---\nname: Honors\nfollows: Rank\nlevels:\n  2:\n    features:\n      Medal: Wear it.");
        var character = CharacterFile.Read("base: Base\nlayers: [Honors]", rules);

        LayersOf(character).Should().Equal(
            "Base: rules, line 1", "Player: ", "Honors: rules, line 5", "Honors: Honors 2: rules, line 8");
    }

    // A part is written inside its layer, where the layer it waits for is named.
    [Test]
    public void PartSaysTheLineOfTheLayerItWaitsFor()
    {
        var rules = Rulebook.Parse(
            "name: Base\n---\nname: Oath\nwith:\n  Squire:\n    features:\n      Vow: Keep it.\n---\nname: Squire");
        var character = CharacterFile.Read("base: Base\nlayers: [Oath, Squire]", rules);

        LayersOf(character).Should().Equal(
            "Base: rules, line 1", "Player: ", "Oath: rules, line 3", "Squire: rules, line 9", "Oath with Squire: rules, line 5");
    }

    // A layer picked for a choice comes right after the layer that asked, and is written where any layer is.
    [Test]
    public void LayerPickedForAChoiceSaysWhatItCameWithAndWhereItIsWritten()
    {
        var character = CharacterFile.Read("base: Base\npicks:\n  Base:\n    Role: Envoy", Rulebook.Parse(Guides));

        LayersOf(character).Should().Equal("Base: rules, line 1", "Base: Envoy: rules, line 18", "Player: ");
    }

    // Every layer of the rules, for a program that looks for one by what it knows of it: here by where it is written.
    // A level is a layer, written at its number. The guard itself is none: its levels are.
    [Test]
    public void RulebookListsItsLayers()
    {
        var rules = Rulebook.Parse(Rules);

        rules.Layers.Select(layer => $"{layer.Name}: {layer.At}").Should().BeEquivalentTo(
            "Base: rules, line 1", "Helmet: rules, line 7", "Guard 1: rules, line 16", "Guard 2: rules, line 19");
        rules.Layers.Should().OnlyContain(layer => ReferenceEquals(layer, rules.Layer(layer.Name)));

        // A part is no layer of the list: it is under the layer that writes it.
        var knight = Rulebook.Parse("name: Knight\nwith:\n  Steed:\n    sheet:\n      Pace: { add: 1 }\n---\nname: Steed\n---\nname: Base\nsheet:\n  Pace: 3");

        knight.Layers.Select(layer => layer.Name).Should().BeEquivalentTo("Knight", "Steed", "Base");
        knight.Layer("Knight").Parts.Values.Select(part => part.Name).Should().Equal("Knight with Steed");
    }

    // Every line that starts a value, whichever layer writes it. The armor starts with the bare formula of the base layer,
    // and with the at_least of the first level of the guard: the helmet adds to it, and starts nothing.
    // A value the levels count starts where "counts" names it, once however many levels.
    [Test]
    public void RulebookSaysEveryLineThatStartsAValue()
    {
        var rules = Rulebook.Parse(Rules);

        rules.Starts("Armor").Select(place => $"{place}").Should().BeEquivalentTo("rules, line 4", "rules, line 18");
        rules.Starts("Level").Select(place => $"{place}").Should().BeEquivalentTo("rules, line 5", "rules, line 14");
        rules.Starts("Luck").Should().BeEmpty();
    }

    // A part is no layer of its own, and a bare formula of it starts a value as one of a layer does.
    [Test]
    public void RulebookSaysTheLineOfAPartThatStartsAValue() =>
        Rulebook.Parse("name: Base\nsheet:\n  Grit: 0\n---\nname: Oath\nwith:\n  Base:\n    sheet:\n      Grit: 1")
            .Starts("Grit").Select(place => $"{place}").Should().BeEquivalentTo("rules, line 3", "rules, line 9");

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
