namespace MyRpg.Tests;

public static class TestCharacters
{
    /// <summary>Answers what the D&amp;D base rules ask: the class the character starts with.</summary>
    public static Character WithFirstClass(this Character character, Rulebook rules, string className)
    {
        character.Choose(character.ChoiceNamed("First Class"), rules.Layer($"{className} as first class"));
        return character;
    }

    /// <summary>Adds the levels of a class, from the first to the one given.</summary>
    public static Character WithLevels(this Character character, Rulebook rules, string className, int upTo)
    {
        for (var level = 1; level <= upTo; level++)
            character.Add(rules.Layer($"{className} {level}"));

        return character;
    }

    /// <summary>How many layers a choice of one way asks for now.</summary>
    public static int PicksAsked(this Character character, Choice choice) =>
        character.PicksAsked(choice, choice.Ways.Single());

    /// <summary>The choice of this name that the character's layers ask.</summary>
    public static Choice ChoiceNamed(this Character character, string name) =>
        character.Choices.Single(choice => choice.Name == name);

    public static IEnumerable<string> FeatureNames(this Character character) =>
        character.Sheet.Features.Select(feature => feature.Name);

    /// <summary>What the feature of this name says on the sheet of the character.</summary>
    public static string DescriptionOf(this Character character, string feature) =>
        character.Sheet.Features.Single(given => given.Name == feature).Description;

    /// <summary>The checks the character does not pass, each with the layer that asks it: "Base: Strength is at most 20".</summary>
    public static IEnumerable<string> FailedChecks(this Character character) =>
        character.Sheet.FailedChecks.Select(check => $"{check.Source}: {check.Name}");

    /// <summary>A value that a class gives only from some level on counts as 0 before it.</summary>
    public static double ValueOrZero(this Sheet sheet, string value) => sheet.Defines(value) ? sheet[value] : 0;

    /// <summary>The spell slots of each spell level, from the first to the highest the character has.</summary>
    public static IEnumerable<int> SpellSlots(this Sheet sheet) =>
        Enumerable.Range(1, 9).Select(level => (int)sheet.ValueOrZero($"SpellSlots{level}")).TakeWhile(slots => slots > 0);
}
