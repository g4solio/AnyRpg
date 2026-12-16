using MyRpg.Core;
using MyRpg.Rules;

// A local workbench server: the real engine behind a few JSON endpoints, and a page with no build step.
// Usage: myrpg-studio <rulebook folder> <character file>
var rulebook = Path.GetFullPath(args[0]);
var characterFile = Path.GetFullPath(args[1]);

var builder = WebApplication.CreateSlimBuilder();
builder.WebHost.UseUrls("http://127.0.0.1:5124");
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

// Every request reads the rules again: a warm read of the whole D&D rulebook takes about 50 ms.
app.MapGet("/api/sheet", () =>
{
    try
    {
        var rules = Rulebook.Load(rulebook);
        var character = CharacterFile.Load(characterFile, rules);
        var sheet = character.Sheet;
        return Results.Json(new
        {
            values = sheet.Values.Select(v => new { name = v, value = sheet[v], steps = sheet.Explain(v).Select(s => new { s.Source, operation = s.Operation.ToString(), s.Amount, s.Reads }) }),
            features = sheet.Features.Select(f => new { f.Name, f.Source }),
            open = character.OpenChoices.Select(c => new { c.Name, c.Source }),
            failed = sheet.FailedChecks.Select(c => new { c.Name, c.Source }),
        });
    }
    catch (MistakeException mistake)
    {
        return Results.Json(new { mistake = mistake.Message });
    }
});

app.MapGet("/api/file", (string path) => Results.Text(File.ReadAllText(Path.Combine(rulebook, path))));

// Saves a rule file; the page asks for the sheet again, which says the first mistake if there is one.
app.MapPut("/api/file", async (string path, HttpRequest request) =>
{
    var full = Path.GetFullPath(Path.Combine(rulebook, path));
    if (!full.StartsWith(rulebook)) return Results.BadRequest();
    using var reader = new StreamReader(request.Body);
    await File.WriteAllTextAsync(full, await reader.ReadToEndAsync());
    return Results.NoContent();
});

app.Run();
