using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AnyRpg.Studio;

/// <summary>
/// The editor the place of a step is opened in. Its command names a program and what the program takes,
/// with {file} and {line} where the place goes: <c>zed {file}:{line}</c>.
/// It is the command of the variable ANYRPG_EDITOR, or Zed when the variable is not set and Zed is installed.
/// </summary>
internal sealed record Editor(string Program, IReadOnlyList<string> Takes)
{
    public const string Variable = "ANYRPG_EDITOR";

    private const string Zed = "zed {file}:{line}";

    /// <summary>
    /// The editor of this machine. With none, the problem says why when the variable asked for one.
    /// A machine with no variable and no Zed has nothing wrong: its places stay text.
    /// </summary>
    public static (Editor? Editor, string? Problem) Find() =>
        Find(Environment.GetEnvironmentVariable(Variable), Environment.GetEnvironmentVariable("PATH"));

    internal static (Editor? Editor, string? Problem) Find(string? command, string? path)
    {
        if (string.IsNullOrWhiteSpace(command))
            return (Of(Zed, path), null);

        if (Of(command, path) is { } editor)
            return (editor, null);

        var kind = OperatingSystem.IsWindows() ? ", as a .exe or a .com" : "";
        return (null, $"{Variable} is '{command}', and its program was not found{kind}. A click on the place of a step opens nothing.");
    }

    // The parts of a command are split at its spaces, before the file is put in: a file with a space in its name stays one part.
    // A part in quotes is one part too, for a program in a folder like Program Files.
    private static Editor? Of(string command, string? path)
    {
        var parts = Regex.Matches(command, "\"([^\"]*)\"|(\\S+)")
            .Select(part => part.Groups[1].Success ? part.Groups[1].Value : part.Value)
            .ToList();

        return parts.Count > 0 && Where(parts[0], path) is { } program ? new(program, parts[1..]) : null;
    }

    // The whole path of a program: as the command names it, or in the first folder of the PATH that has it.
    // The folder the studio was started in is not looked in, unless the PATH names it.
    // On Windows only a .exe or a .com is found. A .cmd or a .bat is run by cmd.exe, which reads a file name
    // like a&b.yml as two commands: a rule file could be named to run one.
    private static string? Where(string program, string? path)
    {
        string[] endings = OperatingSystem.IsWindows() ? [".exe", ".com"] : [""];
        string[] names = endings.Any(ending => ending != "" && program.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            ? [program]
            : [.. endings.Select(ending => program + ending)];
        string[] folders = Path.GetFileName(program) == program
            ? (path ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [""];

        return folders
            .SelectMany(folder => names.Select(name => Path.Combine(folder, name)))
            .Where(File.Exists)
            .Select(Path.GetFullPath)
            .FirstOrDefault();
    }

    /// <summary>What starts the editor at a place: the program, and what it takes with the file and the line put in.</summary>
    internal ProcessStartInfo Start(string file, long line)
    {
        // No shell in between: each part reaches the program as it is, whatever the name of the file has in it.
        var start = new ProcessStartInfo(Program) { UseShellExecute = false, CreateNoWindow = true };

        // The line goes in first: a number has no {file} in it, and the name of a file can have {line} in it.
        foreach (var part in Takes)
            start.ArgumentList.Add(part.Replace("{line}", line.ToString(CultureInfo.InvariantCulture)).Replace("{file}", file));

        return start;
    }

    /// <summary>Opens the file at the line. The editor goes on by itself: the studio does not wait for it.</summary>
    public void Open(string file, long line) => Process.Start(Start(file, line))?.Dispose();
}
