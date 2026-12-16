using System.Net;
using System.Text;

namespace PartyDiff;

/// <summary>
/// The report as one page with no script: the change and what to look at first, the party and the rulebook side by
/// side, then a card per changed character. The same words as the text report, laid out to be seen at once.
/// </summary>
internal static class HtmlReport
{
    public static string Write(Report report)
    {
        var page = new StringBuilder();
        page.Append($"""
            <!DOCTYPE html>
            <html lang="en"><head><meta charset="utf-8">
            <title>partydiff {report.Number}: {H(report.Title)}</title>
            <style>{Style}</style></head><body><i id="details"></i>
            <header><span class="tag">partydiff {report.Number}</span><h1>{H(report.Title)}</h1>
            <p>{H(report.Change)}{(report.PartyChange is { } party ? " " + H(party) : "")}</p></header>
            <main class="top"><div>
            <section><h2>Look here first</h2>
            """);

        if (report.Findings.Count == 0)
            page.Append("<p class=\"quiet\">Nothing stands out.</p>");
        foreach (var finding in report.Findings)
        {
            page.Append($"<div class=\"finding {(finding.Alert ? "alert" : "note")}\"><b>{finding.Mark}</b><div><p>{H(finding.Text)}</p>");
            foreach (var more in finding.More)
                page.Append($"<p class=\"more\">{H(more)}</p>");
            page.Append("</div></div>");
        }

        var changed = report.Party.Count(member => member.Diff.Changed);
        page.Append($"</section><section><h2>On the party <small>{Words.Count(report.Party.Count, "character", "characters")}, {changed} changed</small></h2><table>");
        foreach (var (who, summary) in report.PartyLines())
        {
            var moved = who[0].Changed;
            var names = moved ? $"<a href=\"#{Id(who[0].File)}\">{H(who[0].Title)}</a>" : string.Join("<br>", who.Select(diff => H(diff.Title)));
            page.Append($"<tr class=\"{(moved ? "moved" : "still")}\"><th>{names}</th><td>{H(summary)}</td></tr>");
        }

        page.Append("</table></section></div>");
        page.Append(Rulebook(report));
        page.Append("</main><section class=\"cards\">");
        foreach (var member in report.Party.Where(member => member.Diff.Changed))
            page.Append(Card(member.Diff));
        page.Append($"""
            </section>
            <footer>Read both rulebooks, replayed {report.Party.Count * 2} sheets, compared them and found the reach in
            {report.Milliseconds.Warm:F0} ms once warm (the first run took {report.Milliseconds.Cold:F0} ms).</footer>
            </body></html>
            """);
        return page.ToString();
    }

    private static string Card(CharacterDiff diff)
    {
        var card = new StringBuilder($"<article id=\"{Id(diff.File)}\"><h3>{H(diff.Title)} <small>{H(diff.File)}</small></h3>");

        if (diff.MistakeAfter != null)
            card.Append($"<p class=\"mistake\">{H(Report.Summary(diff, null!))}</p>");

        if (diff.LayersJoined.Count > 0)
            card.Append($"<p class=\"layers\"><i>+ {Words.Count(diff.LayersJoined.Count, "layer", "layers")}</i> {H(Words.List(diff.LayersJoined))}</p>");
        if (diff.LayersLeft.Count > 0)
            card.Append($"<p class=\"layers\"><i>- {Words.Count(diff.LayersLeft.Count, "layer", "layers")}</i> {H(Words.List(diff.LayersLeft))}</p>");

        foreach (var cause in diff.Causes)
        {
            var value = cause.Value.Changed
                ? $"{H(cause.Value.Value)} <span class=\"was\">{Formulas.Number(cause.Value.Before)}</span> &rarr; <span class=\"now\">{Formulas.Number(cause.Value.After)}</span>"
                : $"{H(cause.Value.Value)} {Formulas.Number(cause.Value.After)}, the same";
            card.Append($"<div class=\"cause\"><div class=\"value\">{value}</div>");
            foreach (var step in cause.Steps)
                card.Append($"<div class=\"step\">{H(step.Line)}{(step.Place == null ? "" : $" <code>{H(step.Place)}</code>")}</div>");
            if (cause.StepsNow.Count > 0)
                card.Append($"<div class=\"sum\">steps now: {H(string.Join(" + ", cause.StepsNow.Select(step => $"{step.Source} {Formulas.Operation(step.Operation)} {Formulas.Number(step.Amount)}")))}</div>");
            if (cause.Readers.Count > 0)
                card.Append($"<div class=\"follow\"><i>and {Words.Count(cause.Readers.Count, "value that reads", "values that read")} it</i> " +
                            string.Join(" ", cause.Readers.Select(reader => $"<span class=\"chip\">{H(reader.Value)} {Formulas.Number(reader.Before)} &rarr; {Formulas.Number(reader.After)}</span>")) + "</div>");
            if (cause.Texts.Count > 0)
                card.Append($"<div class=\"follow\"><i>and {Words.Count(cause.Texts.Count, "text", "texts")}</i><ul>" +
                            string.Concat(cause.Texts.Select(text => $"<li><b>{H(text.Feature)}</b> {Text(text)}</li>")) + "</ul></div>");
            card.Append("</div>");
        }

        foreach (var move in diff.Unexplained)
            card.Append($"<p class=\"odd\">? {H(move.Line)}: no changed step found behind it</p>");
        foreach (var text in diff.Rewritten)
            card.Append($"<p>~ <b>{H(text.Feature)}</b> ({H(text.Source)}), its words changed: {Text(text)}</p>");
        foreach (var text in diff.TextsUnexplained)
            card.Append($"<p class=\"odd\">? <b>{H(text.Feature)}</b> ({H(text.Source)}) {Text(text)}: no value found behind it</p>");

        foreach (var feature in diff.Features)
        {
            var name = feature.Feature == feature.Source ? feature.Feature : $"{feature.Feature} ({feature.Source})";
            card.Append($"<p class=\"feature {(feature.Added ? "added" : "gone")}\">{(feature.Added ? "+" : "-")} feature <b>{H(name)}</b>, {H(feature.Why)}: {H(Words.Cut(feature.Text, 160))}</p>");
        }

        foreach (var held in diff.Held)
        {
            card.Append($"<p class=\"held\">! <b>{H(held.Value)} {Formulas.Number(held.Number)}</b>, the same: its rule names {H(string.Join(", ", held.Named.Select(move => move.Line)))}, " +
                        $"and read {H(Words.List(held.Read.Select(pair => $"{pair.Name} {Formulas.Number(pair.Number)}")))} instead</p>");
            foreach (var text in held.Texts)
                card.Append($"<p class=\"more\">it shows in {H(text)}</p>");
        }

        foreach (var check in diff.ChecksNowFail)
            card.Append($"<p class=\"held\">! check now fails: {H(check)}</p>");
        foreach (var check in diff.ChecksNowHold)
            card.Append($"<p>+ check now holds: {H(check)}</p>");
        foreach (var choice in diff.Choices)
            card.Append($"<p class=\"choice\">? {H(Words.Choice(choice))}</p>");

        return card.Append("</article>").ToString();
    }

    private static string Rulebook(Report report)
    {
        var book = report.Book;
        var side = new StringBuilder($"<aside><h2>The rulebook <small>{H(report.Rules)}</small></h2>");

        if (book.After.Mistake != null)
            side.Append($"<p class=\"mistake\">The rules after the change do not load: {H(book.After.Mistake)}</p>");

        foreach (var file in book.Files)
        {
            side.Append($"<h4>{H(file.File)} <small>{file.Kind}</small></h4><pre>");
            if (file.Kind == "new")
                foreach (var (line, index) in book.After.Text.Files[file.File].Take(14).Select((line, index) => (line, index)))
                    side.Append($"<span class=\"add\"><u>{index + 1}</u>{H(line)}</span>");
            foreach (var change in file.Changes.Take(12))
                side.Append(change.Before != null
                    ? $"<span class=\"del\"><u>{change.BeforeLine}</u>{H(change.Before)}</span>"
                    : $"<span class=\"add\"><u>{change.AfterLine}</u>{H(change.After!)}</span>");
            side.Append("</pre>");
        }

        foreach (var unit in book.Units)
        {
            var holders = report.Holders(unit.Name);
            side.Append($"<div class=\"unit\"><p><b>{H(unit.Name)}</b> {Words.Kind(unit.Kind)}, <code>{H(unit.Place ?? "")}</code>. " +
                        (holders.Count == 0 ? "<em>Nobody in the party has it.</em>" : $"On the party: {H(Words.List(holders))}.") + "</p>");

            if (unit.Kind == UnitKind.New)
                side.Append($"<p class=\"reach\">Reach: {H(Report.ReachSentence(unit.Unit, unit.ReachAfter!))}</p>");
            else if (unit.Kind == UnitKind.Gone)
                side.Append($"<p class=\"reach\">Reach before: {H(Report.ReachSentence(unit.Unit, unit.ReachBefore!))}</p>");
            else if (unit.Gained.Count + unit.Lost.Count == 0)
                side.Append($"<p class=\"reach\">Reach, the same: {H(Report.ReachSentence(unit.Unit, unit.ReachAfter!))}</p>");
            else
            {
                if (unit.Lost.Count > 0)
                    side.Append($"<p class=\"reach lost\">No longer offered by: {H(Words.List(unit.Lost))}</p>");
                if (unit.Gained.Count > 0)
                    side.Append($"<p class=\"reach gained\">Now offered by: {H(Words.List(unit.Gained))}</p>");
                if (unit.Kept.Count > 0)
                    side.Append($"<p class=\"reach\">Still offered by: {H(Words.List(unit.Kept))}</p>");
            }

            side.Append("</div>");
        }

        foreach (var like in book.LookAlikes)
            side.Append($"<p class=\"reach\">{H(like.Unit)} is most like {H(like.Like)} ({like.Same} of {like.Of} lines the same)" +
                        (like.OnlyLike.Count == 0 ? ", and is offered wherever it is.</p>" : $"; {H(like.Like)} is offered by {H(Words.List(like.OnlyLike))} too.</p>"));

        return side.Append("</aside>").ToString();
    }

    // A changed text with what went struck out and what came underlined, a few words around each change.
    private static string Text(TextMove text) =>
        WordDiff.Short(text.Pieces, 2, H, (before, after) =>
            (before.Length > 0 ? $"<del>{H(before)}</del>" : "") + (after.Length > 0 ? $"<ins>{H(after)}</ins>" : ""));

    private static string H(string text) => WebUtility.HtmlEncode(text);

    private static string Id(string file) => "c-" + Path.GetFileNameWithoutExtension(file);

    private const string Style = """
        :root { --ink: #1d2433; --soft: #5b6475; --line: #dde2ea; --paper: #f6f7f9; --alert: #b4231a; --alert-bg: #fdecea;
                --note-bg: #eef1f6; --add: #0b6b3a; --add-bg: #e3f5ea; --del: #a1261b; --del-bg: #fbe7e5; }
        * { box-sizing: border-box; }
        body { margin: 0; font: 14px/1.4 "Segoe UI", system-ui, sans-serif; color: var(--ink); background: var(--paper); }
        header { padding: 14px 24px 12px; background: #fff; border-bottom: 1px solid var(--line); }
        header h1 { display: inline; font-size: 21px; margin: 0 0 0 10px; }
        header p { margin: 4px 0 0; color: var(--soft); }
        .tag { font: 12px "Cascadia Mono", Consolas, monospace; background: var(--ink); color: #fff; padding: 2px 7px; border-radius: 3px; vertical-align: 3px; }
        h2 { font-size: 12px; text-transform: uppercase; letter-spacing: .06em; color: var(--soft); margin: 0 0 8px; }
        h2 small, h3 small, h4 small { text-transform: none; letter-spacing: 0; font-weight: 400; color: var(--soft); margin-left: 6px; }
        .top { display: grid; grid-template-columns: 1fr 560px; gap: 18px; padding: 16px 24px 0; }
        section, aside { background: #fff; border: 1px solid var(--line); border-radius: 6px; padding: 12px 14px; margin-bottom: 14px; }
        .finding { display: flex; gap: 10px; padding: 6px 8px; border-radius: 4px; margin-bottom: 6px; }
        .finding > b { flex: 0 0 20px; height: 20px; border-radius: 50%; text-align: center; font-size: 13px; line-height: 20px; color: #fff; background: var(--soft); }
        .finding.alert { background: var(--alert-bg); } .finding.alert > b { background: var(--alert); }
        .finding.note { background: var(--note-bg); }
        .finding p { margin: 0; } .finding.alert > div > p:first-child { font-weight: 600; }
        .more { color: var(--soft); font-size: 13px; margin: 2px 0 0 !important; }
        .quiet { color: var(--soft); }
        table { border-collapse: collapse; width: 100%; }
        th { text-align: left; white-space: nowrap; padding: 5px 14px 5px 0; vertical-align: top; font-weight: 600; }
        td { padding: 5px 0; } tr + tr th, tr + tr td { border-top: 1px solid var(--line); }
        tr.still { color: var(--soft); } tr.still th { font-weight: 400; }
        a { color: inherit; }
        aside h4 { margin: 10px 0 4px; font: 600 13px "Cascadia Mono", Consolas, monospace; }
        pre { margin: 0 0 6px; font: 12.5px/1.45 "Cascadia Mono", Consolas, monospace; background: var(--paper); border-radius: 4px; padding: 6px 0; overflow: hidden; white-space: pre-wrap; }
        pre span { display: block; padding: 0 8px; } pre u { text-decoration: none; display: inline-block; width: 30px; color: var(--soft); }
        pre .add { background: var(--add-bg); } pre .del { background: var(--del-bg); }
        .unit { border-top: 1px solid var(--line); padding-top: 8px; margin-top: 8px; } .unit p { margin: 0 0 4px; }
        .reach { color: var(--soft); font-size: 13px; margin: 2px 0; } .reach.lost { color: var(--alert); font-weight: 600; } .reach.gained { color: var(--add); }
        code { font: 12px "Cascadia Mono", Consolas, monospace; color: var(--soft); }
        .cards { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; margin: 0 24px 14px; background: none; border: 0; padding: 0; }
        article { background: #fff; border: 1px solid var(--line); border-radius: 6px; padding: 12px 14px; }
        article h3 { margin: 0 0 8px; font-size: 16px; }
        article p { margin: 4px 0; }
        .layers i, .follow i { font-style: normal; color: var(--soft); margin-right: 4px; }
        .cause { border-left: 3px solid var(--ink); padding: 2px 0 2px 10px; margin: 8px 0; }
        .value { font-size: 16px; font-weight: 600; } .was { color: var(--del); } .now { color: var(--add); }
        .step { font-size: 13px; } .sum { font-size: 12.5px; color: var(--soft); }
        .follow { font-size: 13px; margin-top: 4px; } .follow ul { margin: 2px 0 0; padding-left: 18px; }
        .chip { display: inline-block; background: var(--note-bg); border-radius: 3px; padding: 0 6px; margin: 1px 2px; white-space: nowrap; }
        del, ins { padding: 0 3px; border-radius: 2px; margin: 0 1px; } del { background: var(--del-bg); color: var(--del); } ins { background: var(--add-bg); color: var(--add); text-decoration: none; }
        .mistake { background: var(--alert-bg); color: var(--alert); padding: 6px 8px; border-radius: 4px; font-weight: 600; }
        .held { color: var(--alert); } .odd { color: #8a5a00; } .choice { color: var(--soft); }
        .feature.added::first-letter { color: var(--add); } .feature.gone::first-letter { color: var(--del); }
        footer { color: var(--soft); font-size: 12px; padding: 0 24px 18px; }
        /* page.html#details: the cards alone under the header, to be seen or shot without scrolling. */
        body:has(#details:target) .top { display: none; } body:has(#details:target) .cards { margin-top: 16px; }
        td { vertical-align: top; }
        """;
}
