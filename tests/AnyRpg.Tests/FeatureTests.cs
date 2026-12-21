using System.Globalization;

namespace AnyRpg.Tests;

/// <summary>What a feature says can follow the sheet, with formulas in braces: docs/rule-files.md, "Features".</summary>
public class FeatureTests
{
    [Test]
    public void DescriptionCanHoldFormulas()
    {
        var character = CharacterWith("Regain 1d10 + {Level} hit points, {Level * 2} after a rest.");
        character.Set("Level", 4);

        character.DescriptionOf("Second Wind").Should().Be("Regain 1d10 + 4 hit points, 8 after a rest.");

        character.Set("Level", 5);

        character.DescriptionOf("Second Wind")
            .Should().Be("Regain 1d10 + 5 hit points, 10 after a rest.", "the description follows the sheet");
    }

    [TestCase(2, "Trusted by the guild.")]
    [TestCase(-1, "Watched by the guild.")]
    public void FormulaInADescriptionCanGiveAWord(int level, string description)
    {
        var character = CharacterWith("\"{if(Level > 0, 'Trusted', 'Watched')} by the guild.\"");
        character.Set("Level", level);

        character.DescriptionOf("Second Wind").Should().Be(description);
    }

    [TestCase("{signed(Level)}", 4, "+4")]
    [TestCase("{signed(Level)}", 0, "+0")]
    [TestCase("{signed(Level)}", -2, "-2")]
    [TestCase("{signed(Level * -1)}", 0, "+0", Description = "0 times -1 is -0, which has no sign to write")]
    [TestCase("{signed(Level / 8)}", 4, "+0.5", Description = "not a whole number")]
    [TestCase("{signed(Level / 8)}", -4, "-0.5")]
    [TestCase("{SIGNED(Level)}", 4, "+4", Description = "in whatever case it is written")]
    [TestCase("{Signed(Level)}", -2, "-2")]
    public void SignedWritesANumberWithItsSign(string formula, int level, string shown)
    {
        var character = CharacterWith($"Regain 1d10{formula} hit points.");
        character.Set("Level", level);

        character.DescriptionOf("Second Wind").Should().Be($"Regain 1d10{shown} hit points.");
    }

    [Test]
    public void FeatureWithAnIfIsListedOnlyWhileItHolds()
    {
        var character = CharacterWith("{ text: 'Regain 1d10 + {Level} hit points.', if: Level >= 2 }");

        character.FeatureNames().Should().BeEmpty("Level is 0");

        character.Set("Level", 2);
        character.DescriptionOf("Second Wind")
            .Should().Be("Regain 1d10 + 2 hit points.", "the text holds formulas, as a description does");

        character.Set("Level", 1);
        character.FeatureNames().Should().BeEmpty("the feature leaves the sheet when its if no longer holds");
    }

    [Test]
    public void FeatureWithATextAndNoIfIsAlwaysListed()
    {
        CharacterWith("{ text: Regain 1d10 hit points. }")
            .DescriptionOf("Second Wind").Should().Be("Regain 1d10 hit points.");
    }

    // Each dagger says its line, but two daggers make one bonus attack: with once, it is listed with the first dagger only.
    [TestCase("true", new[] { "Dagger", "Bonus Attack", "Dagger" })]
    [TestCase("false", new[] { "Dagger", "Bonus Attack", "Dagger", "Bonus Attack" })]
    public void FeatureWithOnceIsListedOnceHoweverManyCopiesOfItsLayerTheCharacterHas(string once, string[] listed)
    {
        var rules = Rulebook.Parse($$"""
            name: Base
            ---
            name: Dagger
            stacks: true
            features:
              Dagger: A stab.
              Bonus Attack: { text: A stab with the other hand., once: {{once}} }
            """);

        rules.CharacterWith("Dagger", "Dagger").FeatureNames().Should().Equal(listed);
    }

    [TestCase("{ txt: Regain 1d10 hit points. }", "rules, line 5: unknown key 'txt'; expected one of: text, if, once.")]
    [TestCase("{ text: Regain 1d10 hit points., once: twice }", "rules, line 5: expected true or false here.")]
    [TestCase("{ if: Level >= 2 }", "rules, line 5: 'text' is missing.")]
    [TestCase("{ text: Regain 1d10 hit points., if: Level >= }", "rules, line 5: 'Level >=' is not a valid formula.")]
    [TestCase("{ text: Regain 1d10 hit points., if: Levl >= 2 }",
        "rules, line 5: 'Levl >= 2' reads 'Levl', which no layer defines.")]
    public void MistakeInAFeatureWithAnIfIsReportedWithItsLineAsTheRulesAreRead(string feature, string problem)
    {
        var reading = () => CharacterWith(feature);

        reading.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [Test]
    public void IfOfAFeatureReadingAValueNoLayerOfTheCharacterGivesIsAnError()
    {
        var character = CharacterWith("{ text: Regain 1d10 hit points., if: Missing > 0 }");

        character.Invoking(c => c.Sheet)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Base (Second Wind) reads 'Missing', which nothing defines.");
    }

    [Test]
    public void DescriptionWithNoFormulaStaysAsWritten()
    {
        CharacterWith("Regain 1d10 hit points.").DescriptionOf("Second Wind").Should().Be("Regain 1d10 hit points.");
    }

    [Test]
    public void NumberInADescriptionIsWrittenTheSameOnEveryMachine()
    {
        var machine = CultureInfo.CurrentCulture;
        var withAComma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        withAComma.NumberFormat.NumberDecimalSeparator = ",";
        CultureInfo.CurrentCulture = withAComma;

        try
        {
            var character = CharacterWith("An eighth of your level is {Level / 8}.");
            character.Set("Level", 4);

            character.DescriptionOf("Second Wind")
                .Should().Be("An eighth of your level is 0.5.", "a machine that writes 0,5 writes a point too");
        }
        finally
        {
            CultureInfo.CurrentCulture = machine;
        }
    }

    [TestCase("Costs {{2}} coins.", "Costs {2} coins.")]
    [TestCase("Costs {{Level}} coins.", "Costs {Level} coins.")]
    [TestCase("Costs {{{Level}}} coins.", "Costs {4} coins.")]
    [TestCase("Costs {{{{Level}}}} coins.", "Costs {{Level}} coins.")]
    [TestCase("Costs {{{Level} coins.", "Costs {4 coins.")]
    [TestCase("Costs {Level}}} coins.", "Costs 4} coins.")]
    [TestCase("Costs }}{{ coins.", "Costs }{ coins.")]
    public void BraceWrittenTwiceIsShownOnce(string description, string shown)
    {
        var character = CharacterWith(description);
        character.Set("Level", 4);

        character.DescriptionOf("Second Wind").Should().Be(shown);
    }

    [TestCase("Regain {Level hit points.", "rules, line 5: '{' and '}' go in pairs around a formula.")]
    [TestCase("Regain Level} hit points.", "rules, line 5: '{' and '}' go in pairs around a formula.")]
    [TestCase("Regain {max(Level, {Level})} hit points.", "rules, line 5: '{' and '}' go in pairs around a formula.")]
    [TestCase("Regain {{Level} hit points.", "rules, line 5: '{' and '}' go in pairs around a formula.")]
    [TestCase("Regain {Level}} hit points.", "rules, line 5: '{' and '}' go in pairs around a formula.")]
    [TestCase("Regain {max(Level, {{2}})} hit points.", "rules, line 5: '{' and '}' go in pairs around a formula.")]
    [TestCase("Regain {Level +} hit points.", "rules, line 5: 'Level +' is not a valid formula.")]
    [TestCase("Regain {} hit points.", "rules, line 5: '' is not a valid formula.")]
    [TestCase("Regain {Levl} hit points.", "rules, line 5: 'Levl' reads 'Levl', which no layer defines.")]
    [TestCase("Regain {flor(Level / 2)} hit points.",
        "rules, line 5: 'flor(Level / 2)' calls 'flor', which is no function.")]
    [TestCase("Regain {signed()} hit points.",
        "rules, line 5: 'signed()' cannot be worked out: signed() takes exactly 1 argument")]
    [TestCase("Regain {signed(Level, 2)} hit points.",
        "rules, line 5: 'signed(Level, 2)' cannot be worked out: signed() takes exactly 1 argument")]
    [TestCase("Regain {SIGNED(Level, 2)} hit points.",
        "rules, line 5: 'SIGNED(Level, 2)' cannot be worked out: signed() takes exactly 1 argument")]
    public void MistakeInADescriptionIsReportedWithItsLineAsTheRulesAreRead(string description, string problem)
    {
        var reading = () => CharacterWith(description);

        reading.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [Test]
    public void DescriptionReadingAValueNoLayerOfTheCharacterGivesIsAnError()
    {
        var character = CharacterWith("Regain 1d10 + {Missing} hit points.");

        character.Invoking(c => c.Sheet)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Base (Second Wind) reads 'Missing', which nothing defines.");
    }

    [Test]
    public void DescriptionThatCannotBeWorkedOutIsReportedWithItsLine()
    {
        var character = CharacterWith("Regain {true + 1} hit points.");

        character.Invoking(c => c.Sheet)
            .Should().Throw<RuleFileException>()
            .WithMessage("rules, line 5: 'true + 1' cannot be worked out: *");
    }

    [Test]
    public void DescriptionThatFailsAfterReadingAValueNothingDefinesIsReportedAsThatRead()
    {
        var character = CharacterWith("Regain {Round(Level, 10 / Missing)} hit points.");

        character.Invoking(c => c.Sheet)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Base (Second Wind) reads 'Missing', which nothing defines.");
    }

    // A character of base rules with one value, Level, and one feature, Second Wind, on line 5.
    // Missing is a value of the Amulet, which the character has not.
    private static Character CharacterWith(string description)
    {
        var rules = Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 0
            features:
              Second Wind: {description}
            ---
            name: Amulet
            sheet:
              Missing: 1
            """);

        return new Character(rules.Layer("Base"));
    }
}
