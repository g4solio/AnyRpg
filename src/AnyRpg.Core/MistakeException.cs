namespace AnyRpg.Core;

/// <summary>
/// Something is wrong in what a person wrote: the rules, or a character kept in a file.
/// The message is for whoever wrote it, so a program can show it as it is.
/// A fault of the program, or of a rule written in C#, is never one of these.
/// </summary>
public class MistakeException : Exception
{
    public MistakeException(string message, Exception? cause = null)
        : base(message, cause)
    {
    }
}
