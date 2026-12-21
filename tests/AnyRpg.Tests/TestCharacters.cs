namespace AnyRpg.Tests;

public static class TestCharacters
{
    /// <summary>The six ability scores, in the order of the sheet.</summary>
    public static readonly string[] Abilities = ["Strength", "Dexterity", "Constitution", "Intelligence", "Wisdom", "Charisma"];

    /// <summary>The eighteen skills, as the sheet names them.</summary>
    public static readonly string[] Skills =
    [
        "Acrobatics", "AnimalHandling", "Arcana", "Athletics", "Deception", "History", "Insight", "Intimidation",
        "Investigation", "Medicine", "Nature", "Perception", "Performance", "Persuasion", "Religion", "SleightOfHand",
        "Stealth", "Survival",
    ];

    /// <summary>A character of the D&amp;D rules with the levels of one class, its first class.</summary>
    public static Character Dnd5e(string className, int level) => Dnd5e((className, level));

    /// <summary>A character of the D&amp;D rules with the levels of each class, the first of them its first class.</summary>
    public static Character Dnd5e(params (string ClassName, int Levels)[] classes)
    {
        var rules = TestRulebook.Dnd5e();
        var character = new Character(rules.Layer("Base")).WithFirstClass(rules, classes[0].ClassName);
        foreach (var (className, levels) in classes)
            character.WithLevels(rules, className, levels);

        return character;
    }

    /// <summary>A character of one class with the Strength and Dexterity that its attacks follow.</summary>
    public static Character Dnd5e(string className, int level, int strength, int dexterity)
    {
        var character = Dnd5e(className, level);
        character.Set("Strength", strength);
        character.Set("Dexterity", dexterity);
        return character;
    }

    /// <summary>A character of one class with 16 in every ability: +3 to whichever its spells read.</summary>
    public static Character Caster(string className, int level)
    {
        var caster = Dnd5e(className, level);
        foreach (var ability in Abilities)
            caster.Set(ability, 16);

        return caster;
    }

    /// <summary>How many spells the <see cref="Caster"/> of this class and level picks.</summary>
    public static int SpellsAsked(string className, int level) => Caster(className, level).SpellsAsked();

    /// <summary>
    /// How many spells the choices named Spells ask for together: the one of a class that prepares its spells,
    /// or one for each level that gives a class spells known.
    /// </summary>
    public static int SpellsAsked(this Character caster) =>
        caster.Choices.Where(choice => choice.Name == "Spells").Sum(choice => caster.PicksAsked(choice));

    /// <summary>A rogue of this level, whose roguish archetype is the Thief from Rogue 3.</summary>
    public static Character Thief(int level)
    {
        var rogue = Dnd5e("Rogue", level);
        rogue.Choose(rogue.ChoiceNamed("Roguish Archetype"), TestRulebook.Dnd5e().Layer("Thief"));
        return rogue;
    }

    /// <summary>A dwarf fighter of level 1, at speed 25.</summary>
    public static Character DwarfFighter() => Dnd5e("Fighter", 1).With(TestRulebook.Dnd5e(), "Dwarf");

    /// <summary>A character of the Base of these rules, with these layers.</summary>
    public static Character CharacterWith(this Rulebook rules, params string[] layers)
    {
        var character = new Character(rules.Layer("Base"));
        foreach (var layer in layers)
            character.Add(rules.Layer(layer));

        return character;
    }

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

    /// <summary>Adds the layer of this name to the character: a weapon, a race, a condition.</summary>
    public static Character With(this Character character, Rulebook rules, string layer)
    {
        character.Add(rules.Layer(layer));
        return character;
    }

    /// <summary>How many layers a choice of one way asks for now.</summary>
    public static int PicksAsked(this Character character, Choice choice) =>
        character.PicksAsked(choice, choice.Ways.Single());

    /// <summary>The choice of this name that the character's layers ask.</summary>
    public static Choice ChoiceNamed(this Character character, string name) =>
        character.Choices.Single(choice => choice.Name == name);

    /// <summary>The choice of this name that one layer of the character asks: the Spells of "Wizard 1".</summary>
    public static Choice ChoiceNamed(this Character character, string name, string source) =>
        character.Choices.Single(choice => choice.Name == name && choice.Source == source);

    public static IEnumerable<string> FeatureNames(this Character character) =>
        character.Sheet.Features.Select(feature => feature.Name);

    /// <summary>What the feature of this name says on the sheet of the character.</summary>
    public static string DescriptionOf(this Character character, string feature) =>
        character.Sheet.Features.Single(given => given.Name == feature).Description;

    /// <summary>The checks the character does not pass, each with the layer that asks it: "Base: Strength is at most its maximum".</summary>
    public static IEnumerable<string> FailedChecks(this Character character) =>
        character.Sheet.FailedChecks.Select(check => $"{check.Source}: {check.Name}");

    /// <summary>Each value of the sheet with its number, as anyrpg lists it under Values: "Grit 3".</summary>
    public static string[] Numbers(this Sheet sheet) => [.. sheet.Values.Select(value => $"{value} {sheet[value]}")];

    /// <summary>A value that a class gives only from some level on counts as 0 before it.</summary>
    public static double ValueOrZero(this Sheet sheet, string value) => sheet.Defines(value) ? sheet[value] : 0;

    /// <summary>The spell slots of each spell level, from the first to the highest the character has.</summary>
    public static IEnumerable<int> SpellSlots(this Sheet sheet) =>
        Enumerable.Range(1, 9).Select(level => (int)sheet.ValueOrZero($"SpellSlots{level}")).TakeWhile(slots => slots > 0);

    /// <summary>The lines of a printed sheet or a written file, whatever line ends the machine writes.</summary>
    public static string[] Lines(this string text) => text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
}
