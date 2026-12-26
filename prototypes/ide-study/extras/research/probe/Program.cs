// A probe of what the MyRpg engine offers a tool today, with no engine change.
// Usage: probe <repo folder> <section ...>   sections: counts index timing passes mistakes trace edit stack all
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using MyRpg.Core;
using MyRpg.Rules;
using YamlDotNet.RepresentationModel;

var repo = args.Length > 0 ? args[0] : "C:/Code/MyRpg";
var sections = args.Skip(1).ToHashSet();
bool Want(string s) => sections.Count == 0 || sections.Contains("all") || sections.Contains(s);

var dnd = Path.Combine(repo, "rules", "dnd5e");
var fighterFile = Path.Combine(repo, "characters", "dnd5e", "fighter.yml");
var outDir = Path.GetDirectoryName(typeof(Probe).Assembly.Location)!;

// ---------------------------------------------------------------- timing (first: the cold numbers need a fresh process)
if (Want("timing"))
{
    var sw = Stopwatch.StartNew();
    var rules = Rulebook.Load(dnd);
    var coldLoad = sw.Elapsed.TotalMilliseconds;

    sw.Restart();
    var fighter = CharacterFile.Load(fighterFile, rules);
    var coldChar = sw.Elapsed.TotalMilliseconds;

    sw.Restart();
    var sheet = fighter.Sheet;
    var coldSettle = sw.Elapsed.TotalMilliseconds;

    sw.Restart();
    var open = fighter.OpenChoices.ToList();
    var coldOpen = sw.Elapsed.TotalMilliseconds;

    Console.WriteLine($"COLD (first call in a fresh process, JIT included): load {coldLoad:F1} ms, character file {coldChar:F1} ms, settle {coldSettle:F1} ms, open choices {coldOpen:F1} ms");

    var loads = Repeat(30, () => Rulebook.Load(dnd));
    var chars = Repeat(50, () => CharacterFile.Load(fighterFile, rules));
    var settles = Repeat(100, () => { fighter.Set("Strength", 16); _ = fighter.Sheet; });
    var opens = Repeat(100, () => { _ = fighter.OpenChoices.ToList(); });
    var choices = Repeat(100, () => { _ = fighter.Choices.ToList(); });
    var roundTrip = Repeat(50, () => { var again = CharacterFile.Read(CharacterFile.Write(fighter), rules); _ = again.Sheet; });

    Console.WriteLine($"WARM load rulebook      {Stats(loads)}");
    Console.WriteLine($"WARM read character     {Stats(chars)}");
    Console.WriteLine($"WARM settle sheet       {Stats(settles)}");
    Console.WriteLine($"WARM open choices       {Stats(opens)}");
    Console.WriteLine($"WARM all choices        {Stats(choices)}");
    Console.WriteLine($"WARM write+read+settle  {Stats(roundTrip)}");

    // Bigger characters, built with the public API.
    var wizard = Build(rules, "Wizard", 20);
    var wizSettle = Repeat(50, () => { wizard.Set("Strength", 10); _ = wizard.Sheet; });
    var wizOpen = Repeat(20, () => { _ = wizard.OpenChoices.ToList(); });
    Console.WriteLine($"Wizard 20: {wizard.Sheet.Values.Count()} values; settle {Stats(wizSettle)}; open choices {Stats(wizOpen)} ({wizard.OpenChoices.Count()} open)");

    var sink = Build(rules, "Fighter", 20);
    foreach (var cls in new[] { "Monk", "Cleric", "Wizard", "Paladin" })
        for (var level = 1; level <= 20; level++) sink.Add(rules.Layer($"{cls} {level}"));
    sink.Add(rules.Layer("Dwarf")); sink.Add(rules.Layer("Chain Mail")); sink.Add(rules.Layer("Longsword"));
    var sinkSettle = Repeat(20, () => { sink.Set("Strength", 10); _ = sink.Sheet; });
    Console.WriteLine($"Stress (Fighter, Monk, Cleric, Wizard, Paladin 20 each = 100 levels): {sink.Sheet.Values.Count()} values; settle {Stats(sinkSettle)}");
}

// ---------------------------------------------------------------- counts, from the engine's own objects (reflection: the API lists no layers)
Rulebook dndRules = Rulebook.Load(dnd);
var allLayers = (Dictionary<string, Layer>)typeof(Rulebook).GetField("_layers", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dndRules)!;
var allValues = (HashSet<string>)typeof(Rulebook).GetField("_values", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dndRules)!;

if (Want("counts"))
{
    var parts = allLayers.Values.SelectMany(l => l.Parts.Values).ToList();
    var everything = allLayers.Values.Concat(parts).ToList();
    var groups = allLayers.Values.SelectMany(l => l.Groups).Concat(everything.SelectMany(l => l.AddsTo.Keys)).Distinct().ToList();
    var groupMembers = allLayers.Values.SelectMany(l => l.Groups.Select(g => (g, l.Name))).ToLookup(x => x.g, x => x.Name);
    var rules = everything.SelectMany(l => l.Rules).ToList();

    Console.WriteLine($"layers in the rulebook (levels and 'follows' levels each a layer): {allLayers.Count}");
    Console.WriteLine($"parts (with): {parts.Count}");
    Console.WriteLine($"groups: {groups.Count}  (by membership: {groupMembers.Count}; only filled by adds_to: {groups.Count - groupMembers.Count})");
    Console.WriteLine($"values the rules give: {allValues.Count}");
    Console.WriteLine($"rules: {rules.Count} (FormulaRule {rules.OfType<FormulaRule>().Count()}, counters {rules.OfType<ConstantRule>().Count()}, with an if {rules.OfType<FormulaRule>().Count(r => r.Condition != null)})");
    Console.WriteLine($"features: {everything.Sum(l => l.Features.Count)} (with an if: {everything.Sum(l => l.Features.Count(f => f.Condition != null))})");
    Console.WriteLine($"checks: {everything.Sum(l => l.Checks.Count)}");
    Console.WriteLine($"choices: {everything.Sum(l => l.Choices.Count)} (ways: {everything.Sum(l => l.Choices.Sum(c => c.Ways.Count))}, with more than one way: {everything.Sum(l => l.Choices.Count(c => c.Ways.Count > 1))})");
    Console.WriteLine($"requires edges: {everything.Sum(l => l.Requires.Count)}");
    Console.WriteLine($"brings edges: {everything.Sum(l => l.Brings.Count)}");
    Console.WriteLine($"adds_to entries: {everything.Sum(l => l.AddsTo.Sum(a => a.Value.Count))} in {everything.Sum(l => l.AddsTo.Count)} groups");
    Console.WriteLine($"from entries: {everything.Sum(l => l.Choices.Sum(c => c.Ways.Sum(w => w.From.Count)))}");
    Console.WriteLine($"stacking layers: {allLayers.Values.Count(l => l.Stacks)}");
    Console.WriteLine($"layers with about: {everything.Count(l => l.About.Count > 0)}");
    Console.WriteLine($"biggest groups: {string.Join(", ", groupMembers.OrderByDescending(g => g.Count()).Take(6).Select(g => $"{g.Key} {g.Count()}"))}");
    Console.WriteLine($"groups of one layer: {groupMembers.Count(g => g.Count() == 1)}");

    // What the public API alone gives: no list of layers, groups or values.
    var publicMembers = typeof(Rulebook).GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Where(m => m is not MethodInfo { IsSpecialName: true }).Select(m => m.Name).Distinct();
    Console.WriteLine($"Rulebook public members: {string.Join(", ", publicMembers)}");
    Console.WriteLine($"RuleFileException public properties of its own: {string.Join(", ", typeof(RuleFileException).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(p => p.Name).DefaultIfEmpty("(none)"))}");
    Console.WriteLine($"Formula public members: {string.Join(", ", typeof(Formula).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).Distinct())}");
    Console.WriteLine($"Character public members: {string.Join(", ", typeof(Character).GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m is not MethodInfo { IsSpecialName: true } && m is not ConstructorInfo).Select(m => m.Name).Distinct())}");
    Console.WriteLine($"Sheet public members: {string.Join(", ", typeof(Sheet).GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m is not MethodInfo { IsSpecialName: true }).Select(m => m.Name).Distinct())}");

    // The same for the courier game.
    var couriers = Rulebook.Load(Path.Combine(repo, "rules", "couriers"));
    var cl = (Dictionary<string, Layer>)typeof(Rulebook).GetField("_layers", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(couriers)!;
    var cv = (HashSet<string>)typeof(Rulebook).GetField("_values", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(couriers)!;
    Console.WriteLine($"couriers: {cl.Count} layers, {cv.Count} values");
}

// ---------------------------------------------------------------- an index of names, from the YAML nodes alone (no engine)
if (Want("index"))
{
    var sw = Stopwatch.StartNew();
    var index = YamlIndex.Build(dnd);
    var ms = sw.Elapsed.TotalMilliseconds;
    var refs = index.Refs;

    Console.WriteLine($"index built in {ms:F0} ms (cold) from {index.Files} files, {index.Documents} documents: {refs.Count} references");
    foreach (var g in refs.GroupBy(r => (r.Kind, r.Role)).OrderBy(g => g.Key.Kind).ThenBy(g => g.Key.Role))
        Console.WriteLine($"  {g.Key.Kind,-6} {g.Key.Role,-10} {g.Count()}");

    var warm = Repeat(10, () => YamlIndex.Build(dnd));
    Console.WriteLine($"index warm {Stats(warm)}");

    var defined = refs.Where(r => r.Kind == "value" && r.Role == "writes").Select(r => r.Name).ToHashSet();
    var read = refs.Where(r => r.Kind == "value" && r.Role == "reads").Select(r => r.Name).ToHashSet();
    Console.WriteLine($"values written by the YAML walk: {defined.Count}; engine says {allValues.Count}; same set: {defined.SetEquals(allValues)}");
    Console.WriteLine($"values read by some formula: {read.Count}; written and read by no formula: {defined.Except(read).Count()}");
    Console.WriteLine($"  e.g. {string.Join(", ", defined.Except(read).OrderBy(x => x).Take(25))}");

    Console.WriteLine("most read values:");
    foreach (var g in refs.Where(r => r.Kind == "value" && r.Role == "reads").GroupBy(r => r.Name).OrderByDescending(g => g.Count()).Take(8))
        Console.WriteLine($"  {g.Key,-22} read {g.Count(),4} times in {g.Select(r => r.File).Distinct().Count()} files, written {refs.Count(r => r.Kind == "value" && r.Role == "writes" && r.Name == g.Key)} times");

    void Show(string kind, string name)
    {
        var mine = refs.Where(r => (r.Kind == kind || r.Kind == "name") && r.Name == name).ToList();
        Console.WriteLine($"references of {kind} '{name}': {mine.Count}");
        foreach (var r in mine.Take(12))
            Console.WriteLine($"  {r.File}:{r.Line}:{r.Column}  {r.Role,-9} in {r.Layer}");
        if (mine.Count > 12) Console.WriteLine($"  ... {mine.Count - 12} more");
    }
    Show("value", "ClericSpellsPrepared");
    Show("layer", "Spell Slots");
    Show("group", "Cleric Spell List");
    Show("group", "Fighting Style");

    // Layers nothing names: a player adds them, or they are a typo of nothing. (Levels named by requires are named.)
    var layerNames = allLayers.Keys.ToHashSet();
    var named = refs.Where(r => r.Kind == "layer" && r.Role != "defines").Select(r => r.Name).ToHashSet();
    var groupOf = allLayers.Values.Where(l => l.Groups.Count > 0).Select(l => l.Name).ToHashSet();
    var unnamed = layerNames.Where(n => !named.Contains(n) && !groupOf.Contains(n)).OrderBy(n => n).ToList();
    Console.WriteLine($"layers no rule names and in no group (a player adds them): {unnamed.Count}, e.g. {string.Join(", ", unnamed.Take(20))}");

    File.WriteAllText(Path.Combine(outDir, "index.json"), JsonSerializer.Serialize(refs, new JsonSerializerOptions { WriteIndented = false }));
}

// ---------------------------------------------------------------- passes: a rule that only counts how often the engine asks it
if (Want("passes"))
{
    var fighter = CharacterFile.Load(fighterFile, dndRules);
    var counter = new CountingRule();
    fighter.Add(new Layer("Probe", [counter]));
    _ = fighter.Sheet;
    Console.WriteLine($"fighter: {fighter.Sheet.Values.Count()} values, {fighter.Sheet.Features.Count} features, {fighter.Sheet.FailedChecks.Count} failed checks, settled in {counter.Calls} passes");

    var wizard = Build(dndRules, "Wizard", 20);
    var c2 = new CountingRule();
    wizard.Add(new Layer("Probe", [c2]));
    _ = wizard.Sheet;
    Console.WriteLine($"wizard 20: {wizard.Sheet.Values.Count()} values, settled in {c2.Calls} passes");
}

// ---------------------------------------------------------------- mistakes: how many a load reports, and what a tool gets of them
if (Want("mistakes"))
{
    var temp = Path.Combine("C:/Users/daddi/AppData/Local/Temp/claude/s/352875575728/scratchpad/ide/research/probe/work", "myrpg-probe-" + Guid.NewGuid().ToString("N")[..8]);
    CopyFolder(dnd, temp);
    try
    {
        // Three typos in three files: a value read (checked last), a required layer (checked before), and a key (checked while parsing).
        Replace(Path.Combine(temp, "base.yml"), "Initiative: DexterityMod", "Initiative: DexterityMd");
        Replace(Path.Combine(temp, "classes", "cleric.yml"), "requires: Cleric 1\n", "requires: Clerc 1\n");
        Replace(Path.Combine(temp, "races", "dwarf.yml"), "Constitution: { add: 2 }", "Constitution: { ad: 2 }");

        for (var round = 1; round <= 4; round++)
        {
            try
            {
                Rulebook.Load(temp);
                Console.WriteLine($"round {round}: loads");
                break;
            }
            catch (MistakeException mistake)
            {
                Console.WriteLine($"round {round}: {mistake.GetType().Name}: {mistake.Message}");
                // Fix the one reported, as a person would, and load again.
                if (mistake.Message.Contains("DexterityMd")) Replace(Path.Combine(temp, "base.yml"), "DexterityMd", "DexterityMod");
                else if (mistake.Message.Contains("Clerc")) Replace(Path.Combine(temp, "classes", "cleric.yml"), "Clerc 1", "Cleric 1");
                else if (mistake.Message.Contains("'ad'")) Replace(Path.Combine(temp, "races", "dwarf.yml"), "{ ad: 2 }", "{ add: 2 }");
                else break;
            }
        }

        // A YAML syntax mistake, and what the message holds.
        Replace(Path.Combine(temp, "feats.yml"), "name: Grappler", "name: [Grappler");
        try { Rulebook.Load(temp); } catch (Exception m) { Console.WriteLine($"syntax: {m.GetType().FullName} (a MistakeException: {m is MistakeException}): {m.Message}"); }
        Replace(Path.Combine(temp, "feats.yml"), "name: [Grappler", "name: Grappler");

        // What an editor sends the loader all the time: text half typed. Which of these escape as something other than a mistake?
        string[] halfTyped =
        [
            "name: [Grappler", "name: {Grappler", "name: 'Grappler", "name: \"Grappler",
            "name: X\nsheet:\n  Strength: { add: 2", "name: X\nsheet:\n  Strength: [1, 2", "name: X\nsheet:\n  Strength: {add: 2}}",
            "name: X\nsheet:\n\tStrength: 1", "name: X\nsheet:\n  Strength: 1\n  Strength: 2", "name: X\n---\n", "",
            "name: X\nsheet:\n  Strength: [1, 2]", "name: X\nsheet:\n  Strength:", "- a\n- b", "name:", "name: X\nsheet:\n  Y: max(1",
            "name: X\nsheet:\n  Y: 1 +", "name: X\nlevels:\n  a: ", "name: X\nchoose:\n  C: []", "name: *a", "name: X\nabout:\n  A: [1]",
            "name: X\nfeatures:\n  A: \"{Level\"", "name: X\nsheet:\n  Y: 1\n  Z: { add: 1, if: Y > }", "name: X\n  sheet: 1",
            "name: X\nsheet:\n  Y: \"Y +\"", "name: X\nsheet:\n  Y: 'a' + 1", "name: X\nwith:\n  : {}", "name: X\nstacks: maybe",
            File.ReadAllText(Path.Combine(dnd, "feats.yml")).Replace("name: Grappler", "name: [Grappler"),
            "name: [X\ngroups: Feat", "name: [X\nfeatures:\n  A: b", "name: [X\nfeatures:\n  A: b; c", "name: [X\nfeatures:\n  A: b, c",
            "name: [X\nfeatures:\n  A: if it, then", "name: [X\n  A: b, c: d", "name: [X\nA: b: c",
            "name: X\nsheet:\n  Y: [a\n  Z: 1", "name: X\nchoose:\n  C:\n    pick: 1\n    from: [A, B\n",
            "name: X\nchoose:\n  C:\n    pick: 1\n    from: [A, B\nfeatures:\n  F: It is red, and blue: and green.",
            "name: {X\ngroups: Feat", "name: X\nsheet:\n  Y: { add: 1\n  Z: 1", "name: X\nsheet: {\n  Y: 1", "name: 'X\ngroups: Feat", "name: \"X\ngroups: Feat",
        ];
        var escaped = 0; var loaded = 0; var mistakes = 0;
        foreach (var text in halfTyped)
        {
            try { Rulebook.Parse(text); loaded++; Console.WriteLine($"loaded: [{text.Replace("\n", "\\n")}]"); }
            catch (MistakeException) { mistakes++; }
            catch (Exception e) { escaped++; Console.WriteLine($"half-typed text escapes as {e.GetType().FullName}: {text.Replace("\n", "\\n").Replace("\t", "\\t")}  -- {e.Message.Split('\n')[0]}"); }
        }
        Console.WriteLine($"half-typed texts tried: {halfTyped.Length}; loaded: {loaded}; a mistake: {mistakes}; escaped as no MistakeException: {escaped}");

        // A mistake only a character shows: a value read that only some layers give.
        var rules = Rulebook.Parse("name: Base\nsheet:\n  Level: 0\n  Bonus: Shield\n---\nname: Buckler\nsheet:\n  Shield: 2\n");
        try { _ = new Character(rules.Layer("Base")).Sheet; } catch (MistakeException m) { Console.WriteLine($"settle: {m.GetType().Name}: {m.Message}"); }

        // A formula that reads but cannot be worked out.
        var bad = Rulebook.Parse("name: Base\nsheet:\n  Level: 0\n  Odd: \"Level + 'one'\"\n");
        try { _ = new Character(bad.Layer("Base")).Sheet; } catch (MistakeException m) { Console.WriteLine($"settle: {m.GetType().Name}: {m.Message}"); }

        // The sheet that never settles.
        var loop = Rulebook.Parse("name: Base\nsheet:\n  HP: 1\n  Grow: { add: HP }\n---\nname: Feed\nsheet:\n  HP: { add: Grow }\n");
        var looping = new Character(loop.Layer("Base")); looping.Add(loop.Layer("Feed"));
        try { _ = looping.Sheet; } catch (MistakeException m) { Console.WriteLine($"settle: {m.GetType().Name}: {m.Message}"); }
    }
    finally { Directory.Delete(temp, true); }
}

// ---------------------------------------------------------------- trace: why a value is what it is, followed back through the reads
if (Want("trace"))
{
    var fighter = CharacterFile.Load(fighterFile, dndRules);
    var sheet = fighter.Sheet;
    void Tree(string value, string indent, HashSet<string> seen, int depth)
    {
        Console.WriteLine($"{indent}{value} = {sheet[value]}");
        if (!seen.Add(value) || depth > 4) return;
        foreach (var step in sheet.Explain(value))
        {
            Console.WriteLine($"{indent}  {Op(step.Operation)} {step.Amount}  from {step.Source}{(step.Reads.Count > 0 ? "  reads " + string.Join(", ", step.Reads) : "")}");
            foreach (var r in step.Reads) Tree(r, indent + "      ", seen, depth + 1);
        }
    }
    Tree("AC", "", [], 0);

    // Who reads a value, on this sheet: the reverse of the reads, worked out by the tool.
    var readers = sheet.Values.SelectMany(v => sheet.Explain(v).SelectMany(s => s.Reads.Select(r => (Read: r, By: v, s.Source)))).ToLookup(x => x.Read);
    Console.WriteLine($"on this sheet, Proficiency is read by {readers["Proficiency"].Count()} steps: {string.Join(", ", readers["Proficiency"].Select(x => x.By).Distinct().Take(12))} ...");
    Console.WriteLine($"steps in all: {sheet.Values.Sum(v => sheet.Explain(v).Count)}; steps that read nothing: {sheet.Values.Sum(v => sheet.Explain(v).Count(s => s.Reads.Count == 0))}");

    // What the trace does not hold: the rule with an if that did not hold.
    Console.WriteLine("ArmorBase steps: " + string.Join(" | ", sheet.Explain("ArmorBase").Select(s => $"{s.Source} {Op(s.Operation)} {s.Amount}")));
    var baseRule = fighter.BaseLayer.Rules.OfType<FormulaRule>().First(r => r.Value == "ArmorBase");
    Console.WriteLine($"  the Base rule that did not apply, found by the tool in the layer: '{baseRule}' (no file, no line: Formula keeps them private)");

    // A check holds a delegate. Its formula is reachable only through the delegate's target.
    var check = fighter.BaseLayer.Checks.First();
    Console.WriteLine($"check '{check.Name}': Holds.Target is {check.Holds.Target?.GetType().Name} '{check.Holds.Target}'");
    var feature = sheet.Features.First(f => f.Name == "Second Wind");
    Console.WriteLine($"feature '{feature.Name}' from {feature.Source}: worked-out text '{feature.Description}'; the formula text is gone from the sheet's copy, kept in the layer's: '{dndRules.Layer("Fighter 1").Features.First(f => f.Name == "Second Wind").Description}'");
}

// ---------------------------------------------------------------- the stack: what a tool can and cannot see of a character's layers
if (Want("stack"))
{
    var fighter = CharacterFile.Load(fighterFile, dndRules);
    Console.WriteLine($"Character.Layers (what the player added): {string.Join(", ", fighter.Layers.Select(l => l.Name))}");
    var stack = (IReadOnlyList<Layer>)typeof(Character).GetMethod("Stack", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(fighter, null)!;
    Console.WriteLine($"the laid-out stack (private Stack(), reached by reflection): {stack.Count} layers");
    foreach (var l in stack) Console.WriteLine($"  {l.Source}");
    var sources = fighter.Sheet.Values.SelectMany(v => fighter.Sheet.Explain(v)).Select(s => s.Source).Distinct().ToList();
    Console.WriteLine($"layers a tool sees through the steps alone: {sources.Count} of {stack.Count}; missing: {string.Join(", ", stack.Select(l => l.Source).Except(sources))}");
    Console.WriteLine("choices:");
    foreach (var choice in fighter.Choices)
    {
        var picks = fighter.Picks(choice).Select(p => p.Name).ToList();
        var open = fighter.OpenChoices.Any(o => o.Source == choice.Source && o.Name == choice.Name);
        Console.WriteLine($"  {choice.Source} / {choice.Name}: {string.Join(" or ", choice.Ways.Select(w => $"{fighter.PicksAsked(choice, w)} of [{string.Join(", ", w.From)}] ({dndRules.Options(w).Count()} options)"))} -> {(picks.Count == 0 ? "-" : string.Join(", ", picks))}{(open ? "  OPEN" : "")}");
    }
}

// ---------------------------------------------------------------- an edit, tried without touching the real files
if (Want("edit"))
{
    var temp = Path.Combine("C:/Users/daddi/AppData/Local/Temp/claude/s/352875575728/scratchpad/ide/research/probe/work", "myrpg-probe-" + Guid.NewGuid().ToString("N")[..8]);
    var sw = Stopwatch.StartNew();
    CopyFolder(dnd, temp);
    var copy = sw.Elapsed.TotalMilliseconds;
    try
    {
        var fighter = CharacterFile.Load(fighterFile, dndRules);
        var saved = CharacterFile.Write(fighter);
        var before = fighter.Sheet["AC"];

        // The DM makes chain mail 17. Edit, reload all, replay the character, settle.
        var times = Repeat(20, () =>
        {
            Replace(Path.Combine(temp, "equipment", "armor.yml"), "ArmorBase: { at_least: 16 }", "ArmorBase: { at_least: 17 }");
            var rules = Rulebook.Load(temp);
            var again = CharacterFile.Read(saved, rules);
            _ = again.Sheet["AC"];
            Replace(Path.Combine(temp, "equipment", "armor.yml"), "ArmorBase: { at_least: 17 }", "ArmorBase: { at_least: 16 }");
        });
        Replace(Path.Combine(temp, "equipment", "armor.yml"), "ArmorBase: { at_least: 16 }", "ArmorBase: { at_least: 17 }");
        var after = CharacterFile.Read(saved, Rulebook.Load(temp)).Sheet["AC"];
        Console.WriteLine($"copy of the rulebook to a temp folder: {copy:F0} ms. AC before {before}, after the edit {after}. edit -> reload -> replay -> settle: {Stats(times)}");

        // Rulebook.Parse takes one text: every file joined, and every mistake then names "rules".
        var joined = string.Join("\n---\n", Directory.EnumerateFiles(dnd, "*.yml", SearchOption.AllDirectories).Select(f => File.ReadAllText(f).Trim()));
        var parse = Repeat(10, () => Rulebook.Parse(joined));
        Console.WriteLine($"Rulebook.Parse of every file joined: {Stats(parse)}");
    }
    finally { Directory.Delete(temp, true); }
}

// ---------------------------------------------------------------- where a load spends its time
if (Want("split"))
{
    var texts = Directory.EnumerateFiles(dnd, "*.yml", SearchOption.AllDirectories).Select(File.ReadAllText).ToList();
    var read = Repeat(20, () => { foreach (var f in Directory.EnumerateFiles(dnd, "*.yml", SearchOption.AllDirectories)) _ = File.ReadAllText(f); });
    var yaml = Repeat(20, () => { foreach (var t in texts) new YamlStream().Load(new StringReader(t)); });
    var index = YamlIndex.Build(dnd);
    var formulas = index.Refs.Count; // stand-in; real formula texts below
    var formulaTexts = new List<string>();
    foreach (var t in texts)
    {
        var s = new YamlStream(); s.Load(new StringReader(t));
        foreach (var d in s.Documents) Collect(d.RootNode, formulaTexts);
    }
    var ncalc = Repeat(20, () => { foreach (var f in formulaTexts) _ = new NCalc.Expression(f, NCalc.ExpressionOptions.NoCache).GetParameterNames(); });
    var load = Repeat(20, () => Rulebook.Load(dnd));
    Console.WriteLine($"read 45 files {Stats(read)}");
    Console.WriteLine($"YAML parse of 45 files {Stats(yaml)}");
    Console.WriteLine($"NCalc parse of {formulaTexts.Count} scalar texts under sheet/checks (no cache) {Stats(ncalc)}");
    Console.WriteLine($"whole Rulebook.Load {Stats(load)}");

    static void Collect(YamlNode node, List<string> into, string? key = null)
    {
        switch (node)
        {
            case YamlMappingNode m:
                foreach (var (k, v) in m.Children) Collect(v, into, key is "sheet" or "checks" ? "@" + key : (k as YamlScalarNode)?.Value);
                break;
            case YamlSequenceNode q:
                foreach (var c in q.Children) Collect(c, into, key);
                break;
            case YamlScalarNode s when key is "add" or "at_least" or "at_most" or "if" or "pick" or "@sheet" or "@checks":
                into.Add(s.Value!);
                break;
        }
    }
}

// ---------------------------------------------------------------- writing back: what a YamlDotNet round trip keeps of a hand-written file
if (Want("roundtrip"))
{
    foreach (var name in new[] { "base.yml", "classes/cleric.yml", "equipment/weapons.yml" })
    {
        var path = Path.Combine(dnd, name);
        var original = File.ReadAllText(path).ReplaceLineEndings("\n");
        var stream = new YamlStream();
        stream.Load(new StringReader(original));
        var writer = new StringWriter();
        stream.Save(writer, assignAnchors: false);
        var again = writer.ToString().ReplaceLineEndings("\n");
        var lines = original.Split('\n');
        var comments = lines.Count(l => l.TrimStart().StartsWith('#'));
        var commentsAfter = again.Split('\n').Count(l => l.TrimStart().StartsWith('#'));
        var same = lines.Intersect(again.Split('\n')).Count();
        Console.WriteLine($"{name}: {lines.Length} lines, {comments} comment lines; after load+save: {again.Split('\n').Length} lines, {commentsAfter} comment lines; lines kept word for word: {same}");
        if (name == "base.yml") Console.WriteLine(string.Join("\n", again.Split('\n').Take(8).Select(l => "    | " + l)));
    }
}

// ---------------------------------------------------------------- the graph a big-picture view would draw, as data for a prototype
if (Want("graph"))
{
    var index = YamlIndex.Build(dnd);
    var where = index.Refs.Where(r => r.Kind == "layer" && r.Role == "defines").GroupBy(r => r.Name).ToDictionary(g => g.Key, g => g.First());
    var parts = allLayers.Values.SelectMany(l => l.Parts.Select(p => (Owner: l.Name, WaitsFor: p.Key, Part: p.Value))).ToList();
    object Node(Layer l, string kind) => new
    {
        name = l.Name, kind, file = where.GetValueOrDefault(l.Name)?.File, line = where.GetValueOrDefault(l.Name)?.Line,
        groups = l.Groups, stacks = l.Stacks, rules = l.Rules.Count, features = l.Features.Select(f => f.Name), checks = l.Checks.Select(c => c.Name),
        writes = l.Rules.OfType<FormulaRule>().Select(r => r.Value).Distinct(),
        about = l.About.Count,
    };
    var nodes = allLayers.Values.Select(l => Node(l, "layer")).Concat(parts.Select(p => Node(p.Part, "part"))).ToList();
    var everything = allLayers.Values.Concat(parts.Select(p => p.Part)).ToList();
    var edges = new List<object>();
    foreach (var l in everything)
    {
        edges.AddRange(l.Requires.Select(r => new { from = l.Name, to = r, kind = "requires" }));
        edges.AddRange(l.Brings.Select(b => new { from = l.Name, to = b.Name, kind = "brings" }));
        edges.AddRange(l.Groups.Select(g => new { from = l.Name, to = g, kind = "joins" }));
        foreach (var c in l.Choices)
            foreach (var (w, i) in c.Ways.Select((w, i) => (w, i)))
                edges.AddRange(w.From.Select(f => new { from = l.Name, to = f, kind = "offers", choice = c.Name, way = i }));
        foreach (var (g, names) in l.AddsTo)
            edges.AddRange(names.Select(n => new { from = l.Name, to = g, kind = "adds_to", adds = n }));
    }
    edges.AddRange(parts.Select(p => new { from = p.Part.Name, to = p.WaitsFor, kind = "waits_for" }));
    var reads = index.Refs.Where(r => r.Kind == "value" && r.Role == "reads").GroupBy(r => r.Name).ToDictionary(g => g.Key, g => g.Count());
    var writes = index.Refs.Where(r => r.Kind == "value" && r.Role == "writes").GroupBy(r => r.Name).ToDictionary(g => g.Key, g => g.Select(r => r.Layer).Distinct().ToList());
    var values = allValues.OrderBy(v => v).Select(v => new { name = v, writtenBy = writes.GetValueOrDefault(v) ?? [], reads = reads.GetValueOrDefault(v) });
    var target = Path.Combine("C:/Users/daddi/AppData/Local/Temp/claude/s/352875575728/scratchpad/ide/research", "dnd5e-graph.json");
    File.WriteAllText(target, JsonSerializer.Serialize(new { rulebook = "rules/dnd5e", commit = "6bcab97", nodes, edges, values }, new JsonSerializerOptions { WriteIndented = false }));
    Console.WriteLine($"wrote {target}: {nodes.Count} nodes, {edges.Count} edges, {allValues.Count} values, {new FileInfo(target).Length / 1024} KB");
    foreach (var g in edges.GroupBy(e => (string)e.GetType().GetProperty("kind")!.GetValue(e)!)) Console.WriteLine($"  {g.Key} {g.Count()}");
}

// ---------------------------------------------------------------- a watch: a formula worked out on a character's sheet, with public types only
if (Want("watch"))
{
    var fighter = CharacterFile.Load(fighterFile, dndRules);
    // SheetReader cannot be made outside the engine, so the formula goes in a scratch layer of its own, writing a value nobody reads.
    var watches = new[] { "ArmorBase + Proficiency", "if(WearingArmor == 0, 1, 0)", "MeleeAttack + LongswordProficiency * Proficiency" };
    // One copy for each watch: a watch that reads a value nothing defines takes the whole sheet down with it.
    for (var i = 0; i < watches.Length; i++)
    {
        var copy = CharacterFile.Read(CharacterFile.Write(fighter), dndRules);
        copy.Add(new Layer("Watch", [new FormulaRule("Watch", Operation.Add, new Formula(watches[i], "watch", 1))]));
        try { Console.WriteLine($"watch '{watches[i]}' = {copy.Sheet["Watch"]}"); }
        catch (MistakeException m) { Console.WriteLine($"watch '{watches[i]}': no sheet at all: {m.Message}"); }
    }
    // Why a rule gave no step: its condition, worked out the same way.
    var skipped = fighter.BaseLayer.Rules.OfType<FormulaRule>().Where(r => r.Condition != null).ToList();
    var why = new Layer("Why", skipped.Select((r, i) => (IRule)new FormulaRule($"Why{i}", Operation.Add, new Formula($"if({r.Condition}, 1, 0)", "why", 1))).ToList());
    var copy2 = CharacterFile.Read(CharacterFile.Write(fighter), dndRules);
    copy2.Add(why);
    for (var i = 0; i < skipped.Count; i++)
        Console.WriteLine($"Base rule '{skipped[i]}': condition {(copy2.Sheet[$"Why{i}"] == 1 ? "holds" : "does not hold")}");
}

// ---------------------------------------------------------------- helpers
static Character Build(Rulebook rules, string cls, int levels)
{
    var c = new Character(rules.Layer("Base"));
    foreach (var (ability, score) in new[] { ("Strength", 10), ("Dexterity", 14), ("Constitution", 14), ("Intelligence", 16), ("Wisdom", 12), ("Charisma", 8) })
        c.Set(ability, score);
    c.Choose(c.OpenChoices.Single(ch => ch.Name == "First Class"), rules.Layer($"{cls} as first class"));
    for (var level = 1; level <= levels; level++) c.Add(rules.Layer($"{cls} {level}"));
    return c;
}

static List<double> Repeat(int times, Action action)
{
    action(); // one more, unmeasured, so the numbers are warm
    var list = new List<double>();
    for (var i = 0; i < times; i++)
    {
        var sw = Stopwatch.StartNew();
        action();
        list.Add(sw.Elapsed.TotalMilliseconds);
    }
    return list;
}

static string Stats(List<double> ms)
{
    var sorted = ms.OrderBy(x => x).ToList();
    return $"median {sorted[sorted.Count / 2]:F2} ms (min {sorted[0]:F2}, max {sorted[^1]:F2}, n={ms.Count})";
}

static string Op(Operation op) => op switch { Operation.Add => "add", Operation.AtLeast => "at least", _ => "at most" };

static void CopyFolder(string from, string to)
{
    foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
    {
        var target = Path.Combine(to, Path.GetRelativePath(from, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
    }
}

static void Replace(string file, string from, string to)
{
    var text = File.ReadAllText(file).ReplaceLineEndings("\n");
    if (!text.Contains(from)) throw new InvalidOperationException($"'{from}' not in {file}");
    File.WriteAllText(file, text.Replace(from, to));
}

class Probe;

class CountingRule : IRule
{
    public int Calls;
    public IEnumerable<Change> Apply(SheetReader sheet) { Calls++; return []; }
    public override string ToString() => "counting";
}

/// <summary>A reference to a name, where it is written: what a tool can build from the YAML nodes alone.</summary>
record Ref(string Kind, string Name, string Role, string File, long Line, long Column, string Layer);

/// <summary>
/// Walks the rule files with YamlDotNet, as the engine does, and keeps every name with its line and column.
/// It knows the keywords of docs/rule-files.md; it does not use the engine.
/// </summary>
class YamlIndex
{
    private static readonly Regex Braces = new(@"\{\{|\}\}|\{([^{}]*)\}");
    public List<Ref> Refs { get; } = [];
    public int Files;
    public int Documents;

    public static YamlIndex Build(string folder)
    {
        var index = new YamlIndex();
        foreach (var path in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                     .Where(f => f.EndsWith(".yml", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase)))
        {
            index.Files++;
            var file = Path.GetRelativePath(folder, path).Replace('\\', '/');
            var stream = new YamlStream();
            stream.Load(new StringReader(File.ReadAllText(path)));
            foreach (var doc in stream.Documents)
            {
                index.Documents++;
                index.Layer(file, (YamlMappingNode)doc.RootNode);
            }
        }
        return index;
    }

    private void Add(string kind, YamlNode node, string role, string file, string layer, string? name = null, long columnOffset = 0) =>
        Refs.Add(new Ref(kind, name ?? ((YamlScalarNode)node).Value!, role, file, node.Start.Line, node.Start.Column + columnOffset, layer));

    private static IEnumerable<YamlNode> Items(YamlNode node) => node is YamlSequenceNode s ? s.Children : [node];

    private void Layer(string file, YamlMappingNode map)
    {
        var nameNode = map.Children[new YamlScalarNode("name")];
        var name = ((YamlScalarNode)nameNode).Value!;
        Add("layer", nameNode, "defines", file, name);

        if (map.Children.TryGetValue(new YamlScalarNode("counts"), out var counts))
            foreach (var c in Items(counts)) Add("value", c, "writes", file, name);
        if (map.Children.TryGetValue(new YamlScalarNode("follows"), out var follows))
            Add("value", follows, "reads", file, name);

        if (map.Children.TryGetValue(new YamlScalarNode("levels"), out var levels))
        {
            foreach (var (key, content) in ((YamlMappingNode)levels).Children)
            {
                var level = $"{name} {((YamlScalarNode)key).Value}";
                Add("layer", key, "defines", file, level, level);
                if (content is YamlMappingNode m) Content(file, level, m);
            }
        }
        Content(file, name, map);
    }

    private void Content(string file, string layer, YamlMappingNode map)
    {
        foreach (var (k, v) in map.Children)
        {
            switch (((YamlScalarNode)k).Value)
            {
                case "groups": foreach (var g in Items(v)) Add("group", g, "joins", file, layer); break;
                case "requires": foreach (var l in Items(v)) Add("layer", l, "requires", file, layer); break;
                case "brings": foreach (var l in Items(v)) Add("layer", l, "brings", file, layer); break;
                case "adds_to":
                    foreach (var (group, added) in ((YamlMappingNode)v).Children)
                    {
                        Add("group", group, "adds_to", file, layer);
                        foreach (var a in Items(added)) Add("name", a, "added", file, layer);
                    }
                    break;
                case "sheet":
                    foreach (var (value, line) in ((YamlMappingNode)v).Children)
                    {
                        Add("value", value, "writes", file, layer);
                        if (line is YamlScalarNode) Formula(file, layer, line);
                        else foreach (var (_, f) in ((YamlMappingNode)line).Children) Formula(file, layer, f);
                    }
                    break;
                case "features":
                    foreach (var (fname, f) in ((YamlMappingNode)v).Children)
                    {
                        Add("feature", fname, "defines", file, layer);
                        if (f is YamlScalarNode) Text(file, layer, f);
                        else foreach (var (key, part) in ((YamlMappingNode)f).Children)
                            if (((YamlScalarNode)key).Value == "text") Text(file, layer, part); else Formula(file, layer, part);
                    }
                    break;
                case "checks":
                    foreach (var (cname, f) in ((YamlMappingNode)v).Children) { Add("check", cname, "defines", file, layer); Formula(file, layer, f); }
                    break;
                case "choose":
                    foreach (var (cname, c) in ((YamlMappingNode)v).Children)
                    {
                        Add("choice", cname, "defines", file, layer);
                        foreach (YamlMappingNode way in Items(c))
                        {
                            var pick = way.Children[new YamlScalarNode("pick")];
                            if (!double.TryParse(((YamlScalarNode)pick).Value, out _)) Formula(file, layer, pick);
                            foreach (var o in Items(way.Children[new YamlScalarNode("from")])) Add("name", o, "offered", file, layer);
                        }
                    }
                    break;
                case "with":
                    foreach (var (waitsFor, part) in ((YamlMappingNode)v).Children)
                    {
                        var partName = $"{layer} with {((YamlScalarNode)waitsFor).Value}";
                        Add("layer", waitsFor, "waits_for", file, layer);
                        Add("layer", waitsFor, "defines", file, partName, partName);
                        if (part is YamlMappingNode pm) Content(file, partName, pm);
                    }
                    break;
            }
        }
    }

    // Each name a formula reads, at the column it is written at (exact for a plain scalar on one line).
    private void Formula(string file, string layer, YamlNode node, long offset = 0, string? text = null)
    {
        var scalar = (YamlScalarNode)node;
        text ??= scalar.Value!;
        var quote = scalar.Style is YamlDotNet.Core.ScalarStyle.SingleQuoted or YamlDotNet.Core.ScalarStyle.DoubleQuoted ? 1 : 0;
        foreach (var read in new NCalc.Expression(text, NCalc.ExpressionOptions.IgnoreCaseAtBuiltInFunctions).GetParameterNames())
        {
            var at = Regex.Match(text, $@"(?<![\w]){Regex.Escape(read)}(?![\w])");
            Add("value", node, "reads", file, layer, read, offset + quote + (at.Success ? at.Index : 0));
        }
    }

    private void Text(string file, string layer, YamlNode node)
    {
        var text = ((YamlScalarNode)node).Value!;
        foreach (Match m in Braces.Matches(text))
            if (m.Groups[1].Success) Formula(file, layer, node, m.Groups[1].Index, m.Groups[1].Value);
    }
}
