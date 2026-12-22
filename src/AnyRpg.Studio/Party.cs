using AnyRpg.Cli;
using AnyRpg.Core;

namespace AnyRpg.Studio;

/// <summary>
/// The characters the studio shows, read with the rules as the check of the console reads them.
/// A mistake of the rules, or a folder that cannot be opened, leaves no character: the mistakes are all there is.
/// </summary>
internal record Party(IReadOnlyList<Member> Members, IReadOnlyList<string> Mistakes)
{
    public static Party Load(string rules, IReadOnlyList<string> characters)
    {
        try
        {
            var missing = new StringWriter();
            if (!Program.AreThere(characters, missing))
                return new([], [missing.ToString().Trim()]);

            if (Program.RulesOf(rules, out var mistakes) is not { } book)
                return new([], mistakes);

            return new([.. characters.SelectMany(Program.CharacterFiles).Select(file => Member.Read(file.File, file.Name, book))], []);
        }
        // What the console answers with its message is answered here the same way.
        catch (Exception problem) when (problem is MistakeException or IOException or UnauthorizedAccessException)
        {
            return new([], [problem.Message]);
        }
    }
}

/// <summary>
/// One character file, under the name the check gives it: its sheet as the console prints it, title by title,
/// or the first mistake of the file. The lines under <see cref="Program.Values"/> are of one value each,
/// in the order of the sheet. Two files can go by one name, so it is the file that tells a character from another.
/// </summary>
internal record Member(
    string File,
    string Name,
    Character? Character,
    IReadOnlyList<(string Title, IReadOnlyList<string> Lines)> Sheet,
    string? Mistake)
{
    public static Member Read(string file, string name, Rules.Rulebook rules) =>
        Program.Read(() => System.IO.File.ReadAllText(file), name, rules, character => new Member(
            file,
            name,
            character,
            [.. Program.SheetOf(character, rules).Select(Printed)],
            null)) switch
        {
            ({ } member, _) => member,
            (_, var mistake) => new(file, name, null, [], mistake),
        };

    // What a screen reader says of the row of the character.
    public override string ToString() => Name;

    /// <summary>The value picked, with what it comes to, and under it the steps that make it, as the console prints them.</summary>
    public (string Title, IReadOnlyList<string> Lines) Steps(string value) => Printed(Program.StepsOf(Character!.Sheet, value));

    // As the console prints them: no line ends with the spaces that line up a column.
    private static (string, IReadOnlyList<string>) Printed(Program.Section part) =>
        (part.Title, [.. part.Lines.Select(line => line.TrimEnd())]);
}
