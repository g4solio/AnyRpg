namespace AnyRpg.Core;

/// <summary>
/// Where a rule is written: the file, by the name a mistake gives it, and the line.
/// It prints as a mistake starts: <c>races/dwarf.yml, line 37</c>.
/// </summary>
public record Place(string File, long Line)
{
    public override string ToString() => $"{File}, line {Line}";
}
