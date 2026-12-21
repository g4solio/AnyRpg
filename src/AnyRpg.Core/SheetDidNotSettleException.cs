namespace AnyRpg.Core;

/// <summary>Some rules contradict each other, or one adds back a value it reads.</summary>
public class SheetDidNotSettleException : MistakeException
{
    public IReadOnlyList<string> StillChanging { get; }

    public SheetDidNotSettleException(IReadOnlyList<string> stillChanging, int passes)
        : base($"The sheet did not settle after {passes} passes. Still changing: {string.Join(", ", stillChanging)}. " +
               "A rule probably adds back a value it reads.")
    {
        StillChanging = stillChanging;
    }
}
