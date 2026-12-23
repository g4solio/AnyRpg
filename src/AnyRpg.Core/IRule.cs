namespace AnyRpg.Core;

/// <summary>
/// One rule of the game, like "a Dwarf has +2 Constitution" or "AC is 10 plus the Dexterity modifier".
/// <para>
/// A rule reads the sheet and answers with the changes it wants: what to do to which value.
/// It never writes to the sheet itself. The engine collects the changes of every rule
/// and builds the next sheet from them.
/// </para>
/// <para>
/// The engine asks every rule again and again, each time showing it the sheet built from the previous
/// answers, until the answers stop changing. Two things follow:
/// a rule must give the same answer for the same sheet,
/// and a rule must not add a value to itself. "Add Constitution + 2 to Constitution" would read
/// its own result on the next pass and grow forever; say "add 2 to Constitution" instead.
/// </para>
/// </summary>
public interface IRule
{
    IEnumerable<Change> Apply(SheetReader sheet);

    /// <summary>Where the rule is written, for a rule read from a file. A rule made in C# is written in none.</summary>
    Place? At => null;
}
