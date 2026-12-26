using System.Diagnostics;

namespace PartyDiff;

/// <summary>
/// partydiff: the before and after of every character of a party, between two versions of a rulebook,
/// grouped by cause, with where each changed layer can come from.
/// <code>
/// partydiff &lt;cases folder or one case&gt; &lt;out folder&gt;          writes NN-name.txt and NN-name.html for each case
/// partydiff --verify &lt;cases folder&gt; &lt;myrpg&gt; &lt;out folder&gt;     checks every sheet against what the console prints
/// </code>
/// A case is a folder with before/ and after/ (two rulebooks), party/ (character files) and, when the change gives
/// the party something, party-after/ (the same files, changed). Its title is the first line of case.md.
/// </summary>
public static class Program
{
    private const string Usage =
        "Usage: partydiff <cases folder, or one case> <out folder>\n" +
        "       partydiff --verify <cases folder> <myrpg executable> <out folder>";

    // The pipeline runs this many times for each case: the first run is cold, the best of the others is "warm".
    private const int Runs = 4;

    public static int Main(string[] args)
    {
        if (args is ["--verify", var cases, var myrpg, var verifyOut])
            return Verify.Run(Cases(cases), myrpg, verifyOut);

        if (args is ["--profile", var profiled])
            return Profile(Case.Read(profiled));

        if (args.Length != 2)
        {
            Console.Error.WriteLine(Usage);
            return 1;
        }

        var output = args[1];
        Directory.CreateDirectory(output);

        foreach (var folder in Cases(args[0]))
        {
            var thisCase = Case.Read(folder);
            var report = Timed(thisCase);
            var name = Path.GetFileName(folder);

            File.WriteAllText(Path.Combine(output, $"{name}.txt"), TextReport.Write(report));
            File.WriteAllText(Path.Combine(output, $"{name}.html"), HtmlReport.Write(report));
            Console.WriteLine($"{name}: {report.Milliseconds.Warm:F0} ms warm, {report.Milliseconds.Cold:F0} ms cold, " +
                              $"{report.Findings.Count} findings, {report.Party.Count(member => member.Diff.Changed)} of {report.Party.Count} changed");
        }

        return 0;
    }

    // Where the time of one warm run goes, phase by phase.
    private static int Profile(Case thisCase)
    {
        for (var run = 0; run < 3; run++)
        {
            var clock = Stopwatch.StartNew();
            var phases = new List<string>();
            void Lap(string phase)
            {
                phases.Add($"{phase} {clock.Elapsed.TotalMilliseconds:F0}");
                clock.Restart();
            }

            var before = Book.Load(thisCase.Before);
            Lap("book before");
            var after = Book.Load(thisCase.After);
            Lap("book after");
            var book = BookDiff.Compare(before, after);
            Lap("book diff");
            var members = thisCase.Party.Select(files => (Member.Load(files.Before, before), Member.Load(files.After, after))).ToList();
            Lap("members");
            var diffs = members.Select(pair => CharacterDiff.Compare(pair.Item1, pair.Item2, book)).ToList();
            Lap("diffs");
            Report.Make(thisCase.Number, thisCase.Title, thisCase.Rules, book,
                members.Zip(diffs).Select(pair => new PartyMember(pair.First.Item1, pair.First.Item2, pair.Second)).ToList());
            Lap("report");
            Console.WriteLine(string.Join(", ", phases));
        }

        return 0;
    }

    /// <summary>One case folder, or every case folder in a folder, in the order of their names.</summary>
    internal static IReadOnlyList<string> Cases(string folder) =>
        Directory.Exists(Path.Combine(folder, "before"))
            ? [folder]
            : Directory.GetDirectories(folder).Where(sub => Directory.Exists(Path.Combine(sub, "before"))).Order(StringComparer.Ordinal).ToList();

    // Both rulebooks read, every character replayed on each, compared, and the reach of every changed layer found:
    // the whole of it is timed, the writing of the files is not.
    private static Report Timed(Case thisCase)
    {
        Report? report = null;
        var times = new List<double>();

        for (var run = 0; run < Runs; run++)
        {
            var clock = Stopwatch.StartNew();
            report = thisCase.Compare();
            times.Add(clock.Elapsed.TotalMilliseconds);
        }

        report!.Milliseconds = (times[0], times.Skip(1).Min());
        return report;
    }
}

/// <summary>A case on disk: two rulebooks, a party read with the first, and the same party, maybe changed, read with the second.</summary>
internal sealed record Case(string Folder, string Number, string Title, string Before, string After, IReadOnlyList<(string Before, string After)> Party)
{
    public static Case Read(string folder)
    {
        var name = Path.GetFileName(Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, '/'));
        var number = name.Split('-')[0];
        var description = Path.Combine(folder, "case.md");
        var title = File.Exists(description) ? File.ReadLines(description).First().TrimStart('#', ' ') : name;
        var partyAfter = Directory.Exists(Path.Combine(folder, "party-after")) ? "party-after" : "party";

        var party = Directory.GetFiles(Path.Combine(folder, "party"), "*.yml")
            .Order(StringComparer.Ordinal)
            .Select(file => (file, Path.Combine(folder, partyAfter, Path.GetFileName(file))))
            .ToList();

        return new Case(folder, number, title, Path.Combine(folder, "before"), Path.Combine(folder, "after"), party);
    }

    /// <summary>The name of the rulebook, as the folder it was copied from is called, when the case says it; else "the rules".</summary>
    public string Rules => File.Exists(Path.Combine(Folder, "rules.txt")) ? File.ReadAllText(Path.Combine(Folder, "rules.txt")).Trim() : "the rules";

    public Report Compare()
    {
        var before = Book.Load(Before);
        var after = Book.Load(After);
        var book = BookDiff.Compare(before, after);

        var party = Party
            .Select(files => (Before: Member.Load(files.Before, before), After: Member.Load(files.After, after)))
            .Select(pair => new PartyMember(pair.Before, pair.After, CharacterDiff.Compare(pair.Before, pair.After, book)))
            .ToList();

        return Report.Make(Number, Title, Rules, book, party);
    }
}
