using AnyRpg.Core;

namespace AnyRpg.Rules;

/// <summary>
/// Something is wrong in a rule file or in a character file; the message says where.
/// FileName, Line and Problem give its parts apart, for a program that points at the mistake.
/// </summary>
public class RuleFileException : MistakeException
{
    public string FileName { get; }

    public long Line { get; }

    public string Problem { get; }

    public RuleFileException(string file, long line, string problem, Exception? cause = null)
        : base($"{file}, line {line}: {problem}", cause)
    {
        FileName = file;
        Line = line;
        Problem = problem;
        At = new Place(file, line);
    }
}
