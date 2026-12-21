namespace AnyRpg.Core;

/// <summary>A rule reads a value no layer defines: most likely a typo in its name.</summary>
public class UndefinedValueException : MistakeException
{
    public UndefinedValueException(IReadOnlyList<string> problems)
        : base(string.Join(Environment.NewLine, problems))
    {
    }
}
