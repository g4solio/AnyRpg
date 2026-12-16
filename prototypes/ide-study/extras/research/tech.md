# A rulebook workbench: the technology, with honest costs

What it takes to build a place to see, change and debug a rulebook: which technology, what each one costs
to build and to keep, and in what order to build it. Written for MyRpg as it is on `main` at `6bcab97`.

Nothing here is guessed when it could be tried. I built five small spikes against the real engine and the real
`rules/dnd5e`, from copies in the scratchpad, without changing a file of the project.
Their code and output are in [spikes](spikes), and the pictures in [shots](shots).

## In one minute

**The finding that matters most is not about a UI.** Every option needs the same three things from the engine,
and the engine has none of them yet:

1. **All the mistakes at once, each with its place.** Today the engine stops at the first one.
   Three typos in three files take three runs to find (tried: see [What the engine needs to give](#what-the-engine-needs-to-give)).
2. **An index**: where every layer, group and value is written, and every place that names it.
   The rule file reader already finds all of this, and throws it away.
3. **A way to read rules from texts, not only from a folder**, so an editor can check what is typed before it is saved.

That is a few days of work in `MyRpg.Rules`. It stays game-neutral: it speaks of layers, values, groups and choices.
Once it is there, each UI below is a thin shell around it. Without it, each UI rebuilds a piece of the engine.

**The other good news: the engine is fast enough to simply start over.** It reads the whole D&D rulebook,
45 files, again in **48 ms**, and works out a sheet in **3 ms**. No tool needs to be clever about what changed:
read everything again after each keystroke, with a short pause.

**My recommended order, cheapest value first:**

| Step | What | Cost | What you get |
|---|---|---|---|
| 1 | A JSON Schema for rule files and character files | ½–1 day | Red marks while typing in VS Code or Zed: a wrong key, a value name with spaces, `pick: 0`. Help on hover for every keyword. Layer names offered while typing. |
| 2 | The workbench core in `MyRpg.Rules`, and `myrpg check` | 2–4 days | All the mistakes of a rulebook in one run. The base of everything after. |
| 3 | A language server, and a small VS Code extension | 3–5 days | Go to definition across files, find who names a layer, hover that shows what a value does on a sample sheet, rename. |
| 4 | `myrpg studio`: a local web app on the real engine | 2–4 weeks, in slices | The big picture, the YAML next to it, and forms for the DM. Opens in any browser, works offline. |
| 5 | Optional: the same front end hosted on a web page, the engine running in the browser | 3–5 days, later | Nothing to install, to show a rulebook to players. |

Not recommended now: a desktop app (Avalonia, MAUI, Electron), VS Code webviews as the main big picture, notebooks.
Why is below, option by option.

## What I tried

| Spike | What it shows | Where |
|---|---|---|
| The YAML language server with a schema I wrote | What option (a) catches, and what it cannot | [spikes/schema](spikes/schema), output in `probe-output.txt` and `probe-named-output.txt` |
| The console program on a broken copy of the rules | The engine stops at the first mistake | below |
| A timing program on the real rulebook | How fast a tool can read everything again | [spikes/engine-copy/timing](spikes/engine-copy/timing) |
| A language server in C#, on the engine | What option (b) gives, and what it costs | [spikes/lsp](spikes/lsp), 240 lines; output in `probe-lsp-output.txt` |
| A local web app: minimal API and one HTML page | Option (c), with an edit that the sheet follows | [spikes/webapp](spikes/webapp), picture [local-webapp-live-edit.png](shots/local-webapp-live-edit.png) |
| Blazor WebAssembly running the engine | Option (d): does the engine run unchanged in a browser, how big, how fast | [spikes/wasm](spikes/wasm), pictures [wasm-engine-in-browser.png](shots/wasm-engine-in-browser.png), [wasm-engine-mistake.png](shots/wasm-engine-mistake.png) |
| Writing a rule file back through a YAML library | Whether a form can save without breaking the author's file | [spikes/roundtrip](spikes/roundtrip) |
| A CodeMirror editor bundled once | The size of a browser code editor with no build step in the app | [spikes/cm-entry](spikes/cm-entry) |

## What the engine needs to give

### It stops at the first mistake

I put three typos in a copy of `rules/dnd5e`, in two files, and ran the console program after each fix:

```
run 1   races\dwarf.yml, line 8: unknown key 'ad'; expected one of: add, at_least, at_most, if.
run 2   classes\cleric.yml, line 8: Cleric as first class requires 'Clerik 1', which is no layer.
run 3   classes\cleric.yml, line 41: '8 + Proficiency + WisdomMood' reads 'WisdomMood', which no layer defines.
```

That is fine for a console program and poor for an editor, which wants all three marked at once.
The reason is in the code: reading a rule file throws at the first problem
(`RuleFile.cs` has 16 `throw`s, `YamlFile.cs` 5, `Rulebook.cs` 3, `Formula.cs` 8), and the place is only inside the message text:
`RuleFileException` has no `File` or `Line` the program can read, so my language server spike had to pull them out of the message with a regular expression.

What it would take, without breaking the 983 tests that assert the messages as they are:

- A `Mistake` record: the file, where it starts and ends (line and column), and the message as today.
  `RuleFileException` carries one, and its message stays the same.
- Each file read on its own, so a broken file stops only itself. That gives one mistake per file almost for free.
  The names a broken file would have given are then unknown, so the checks across files should not report them as missing a second time.
- The checks done once every file is read (unknown names, unknown values, a layer that brings itself) are already loops:
  each `throw` inside them becomes "add to the list".
- `Rulebook.Load` stays as it is, throwing the first mistake. A new `Rulebook.Check` returns them all.

### It keeps where things are, then throws it away

To say "this name is no layer" the reader already keeps, for every name it meets, the YAML node it was written in:
`_parts`, `_requires`, `_brings`, `_options` and `_added` in `RuleFile.cs`. Each formula knows the values it reads.
That is most of an index. It is private, and gone once the rulebook is read.
My language server spike read every file a second time with YamlDotNet to find the same things again (about 50 lines).
It still missed `ClericLevel`, which only `counts` gives: a second reader drifts from the first one. The index belongs in `MyRpg.Rules`.

### It reads a folder, not texts

`Rulebook.Load(folder)` reads files from disk, and `Rulebook.Parse(yaml)` reads one text. An editor holds the file being typed,
not yet saved; a browser has no folder. Both spikes worked around it: the language server copies the rulebook to a temporary folder
on every change, and the browser spike writes the files to the browser's in-memory file system first.
A `Rulebook.Read(files)` that takes names and texts removes both tricks.

### A sketch of the core

All game-neutral: it knows layers, values, groups and choices, and nothing of D&D.

```csharp
// New in MyRpg.Rules: what every tool asks of a rulebook. Never throws for a mistake in a file.
public record SourceFile(string Path, string Text);
public record Span(int Line, int Column, int EndLine, int EndColumn);
public record Mistake(string File, Span Where, string Message);

public static RulebookCheck Check(IEnumerable<SourceFile> files);   // on Rulebook

public record RulebookCheck(Rulebook? Rules, IReadOnlyList<Mistake> Mistakes, RulebookIndex Index);

public class RulebookIndex
{
    public IReadOnlyList<Symbol> Layers { get; }      // also "Monk 3" and "Way of the Open Hand with Monk 6"
    public IReadOnlyList<Symbol> Groups { get; }
    public IReadOnlyList<Symbol> Values { get; }
    public IReadOnlyList<Place> Mentions(Symbol symbol);  // requires, brings, from, adds_to, with, and formulas
    public IReadOnlyList<Symbol> Reads(Symbol value);     // what its rules read
    public IReadOnlyList<Symbol> ReadBy(Symbol value);    // change Strength, and these move
    public Symbol? At(string file, int line, int column); // what is under the cursor
}
```

### Starting over is fast enough

Measured with the real `rules/dnd5e` and `characters/dnd5e/fighter.yml`, Release build, on this machine:

| | First time | Again (median of 20) |
|---|---|---|
| Read the 45 files | 305 ms | **48 ms** |
| Read the character and work out its sheet | 32 ms | **3 ms** |
| The same in the browser (WebAssembly) | 380–500 ms | 205–225 ms, and 40 ms for the sheet |

So a language server or a web app reads everything again after each change, 300 ms after the last keystroke,
and nobody notices. This keeps every tool simple: no incremental compiler, no cache to get wrong.

## The options

Each one with what it is good for, what it costs to build and to keep, how it uses the engine,
how a DM who is not a developer runs it, whether it works offline, and what it locks you into.

### (a) A JSON Schema for rule files, used by the YAML language server

**What it is.** One JSON file that describes what a rule file may hold: the keywords, where each goes, what kind of value it takes.
Any editor that runs Red Hat's YAML language server reads it: VS Code with the YAML extension, Zed (which you have installed),
Neovim, JetBrains IDEs through a plugin, and the browser editor Monaco through `monaco-yaml`. There is no UI to write.

**Facts checked.** yaml-language-server **2.0.0**, MIT. JSON Schema draft-04, draft-07, 2019-09 and 2020-12.
A file is tied to a schema by a setting (`yaml.schemas`, a glob per schema) or by a first-line comment
`# yaml-language-server: $schema=...`. I wrote a schema for rule files (about 200 lines,
[rule-file.schema.json](spikes/schema/rule-file.schema.json)) and drove the real server over its protocol, as an editor does:

- **All 48 rule files of the project pass**, D&D and couriers: no false alarm.
- **Files with several layers work**: a typo in the second layer of a file is marked at its own line.
- It caught 8 of my 9 broken files, as you type:

```
  what was typed                                what the editor marks
  --------------------------------------------  ------------------------------------------------------------
  HP: { ad: Level }        (2nd layer of file)  line 7: Property ad is not allowed.
  Sleight of Hand: { at_least: 1 }              a value is one word: letters, digits and _, without spaces
                                                or dots. Write SleightOfHand, not Sleight of Hand.
  sheet: next to levels:                        next to 'levels' go only 'name', 'counts' and 'follows';
                                                everything else goes inside a level.
  levels:  first:                               a level must be a number, starting from 1.
  pick: 0                                       Value is below the minimum of 1.
  choose: inside a level that follows a value   a level that follows a value holds only sheet and features.
  Strength: { add: 2, at_least: 21 }            Matches multiple schemas when only one must validate.
  follows: Rank  with  counts: Rank             Matches a schema that is not allowed.
  requires: Squier   and   AC: 10 + Dexterty    (nothing: a schema cannot know names or formulas)
```

- **Hover** on a keyword shows its help, written in the words of `docs/rule-files.md`:

```
  sheet:
    ArmorBase:
      at_least: 10 + DexterityMod      <- hover:  at_least: raises the value to the amount, if it is lower.
                                                  Applied after every add.
```

- **Completion of keys** works on a new line: under `Speed:` it offers `add, at_least, at_most, if`.
  Inside the short form `{ }`, which the rulebook uses on most lines, my probe got no suggestion.
- **Names can be offered too, if the schema is written from the rulebook.** A small generator
  ([generate-named-schemas.mjs](spikes/schema/generate-named-schemas.mjs); the real one would be `myrpg schema`)
  found 544 layers, 56 groups and 223 values in `rules/dnd5e` and wrote them into two schemas:
  - in a **rule file**, the names are only *suggested*: after `requires: ` the editor offers all 544 layers, and a new name is not refused,
    since it may be the layer you are about to write;
  - in a **character file**, the names are *refused* when unknown: the rulebook does not change while a player writes a character.
    `Hil Dwarf` is marked "no layer of the rulebook has this name", `Strenght: 16` is marked "no layer of the rulebook gives this value",
    and the real `fighter.yml` passes clean.

**Limits, all seen in the probe.** It knows the shape of a file, never its meaning:
no check that a layer exists, no value names in formulas, no "go to definition" (it only follows YAML anchors), nothing across files.
Its own messages are sometimes generic English ("Matches multiple schemas when only one must validate"):
a schema can set its own message for a wrong type, key, pattern or list of values, not for "exactly one of".

**Cost to build:** ½–1 day, with the character-file schema and a line in the docs.
**Cost to keep:** one more place to change when a keyword is added. A test can stop it drifting:
every keyword of `Keywords.cs` is in the schema, and every shipped rule file passes it.
**Engine reuse:** none at runtime; it is a second description of the format. That is its one real risk.
**For a DM:** needs VS Code or Zed and the YAML extension: a developer's setup. **Offline:** yes; turn off SchemaStore downloads.
Red Hat's VS Code extension asks to send telemetry, which can be turned off. **Lock-in:** none. JSON Schema is a standard, and the same file works in five editors.

**Verdict: do it first.** Almost free, useful at once, and reused later by the browser editor if it is Monaco.

### (b) A language server in C#, on MyRpg.Rules, used from VS Code

**What it is.** A small program that an editor starts and talks to over the Language Server Protocol.
It uses the real engine, so it knows everything the engine knows: names across files, formulas, a sample character's sheet.
The protocol is a standard: the same server works in VS Code, Zed, Neovim, and JetBrains IDEs through a plugin.
Only the "start the server" glue is per editor.

**What the spike does** ([spikes/lsp/Program.cs](spikes/lsp/Program.cs), 240 lines, driven over the protocol on the real `classes/cleric.yml`):

- **Mistakes as you type**, from the engine: shown 140–160 ms after the change. Today only the first one (see above).
- **Go to definition across files**: on `brings: Spell Slots` it jumps to `spell-slots.yml`, line 4;
  on `requires: Cleric 1` to the line of `1:` in `classes/cleric.yml`.
- **Hover that says what a value does**, and what it is for a sample character. Hover on `HP` in `HP: 5 * ClericLevel`:

```
  HP, a value. 27 lines of the rules change it:
    - Base: add ConstitutionMod * Level
    - Barbarian as first class: add 5
    - Barbarian 1: add 7 * BarbarianLevel
    - ...and 24 more
  For the sample character: 44
    - Base: Add 12
    - Base: Fighter as first class: Add 4
    - Fighter 1: Add 24
    - Dwarf: Hill Dwarf: Add 4
```

  That is "debug a rulebook" in one gesture: the steps the console prints for `AC`, right where the rule is written.
  It stays game-neutral: the sample character is whatever file the author points it at.

What a full one would add, on the core of step 2: every mistake at once; find every place that names a layer or a group;
completion of value names inside formulas (`10 + Dex|` offers `Dexterity`, `DexterityMod`); rename a value or a layer in every file;
an outline of the layers of a file; "what reads this value" for a value.

**Facts checked: the libraries.**

| Library | Licence | Latest | Notes |
|---|---|---|---|
| EmmyLua.LanguageServer.Framework | MIT | 0.9.2, April 2026 | **No dependencies**, protocol 3.18, ready for AOT. Targets net8 and net9; **runs on net10: the spike uses it.** About 57K downloads, one main author. |
| OmniSharp.Extensions.LanguageServer | MIT | 0.19.11, October 2026 | The best known, about 3M downloads, targets net10. A three-year gap before that release (0.19.9 was September 2023). Brings MediatR, Newtonsoft.Json, System.Reactive, Nerdbank.Streams. **MediatR from version 13 is no longer free** (RPL 1.5 or a paid licence since July 2025): this package asks for 12.4.1 or later, so the version must be pinned below 13. |
| Microsoft.VisualStudio.LanguageServer.Protocol | not checked | 17.2.8, May 2022 | Only the message types, and not updated in four years. |
| StreamJsonRpc, with message types of our own | MIT | maintained by Microsoft | The fallback: one or two days more, no framework to depend on. |

My pick: the EmmyLua framework, since it is small and has nothing under it. The handlers hold no logic of their own,
only calls to the core, so changing library later is about a day.

**The VS Code side.** An extension is a `package.json` and about 40 lines of TypeScript with `vscode-languageclient`
(12.0.0, MIT) that start the server. It needs Node once, to package it as a `.vsix` file with `vsce`,
which installs offline with "Install from VSIX", no Marketplace account needed.
The server is either a 1 MB folder that needs .NET 10 (the .NET Install Tool extension can fetch it per user, with its `dotnet.acquire` command),
or a self-contained program of tens of MB per operating system. Zed needs its own small extension, written in Rust, to start a server;
Neovim a few lines of configuration.

**Cost to build:** 3–5 days on the core: server 2–3 days, VS Code extension half a day to a day, packaging a day.
**Cost to keep:** low. The protocol is stable, the server is thin, and its logic is tested where the engine is tested.
**Engine reuse:** complete, in the same process. **For a DM:** still an editor of text; good for the author, too much for most DMs.
**Offline:** yes. **Lock-in:** low. The protocol is a standard; only the 40-line client is per editor.

**Verdict: do it third, after the core.** It is where the author writes rules, and the cheapest place to show "where does this number come from".

### (c) A local web app: ASP.NET Core minimal API on the engine, a browser front end with no build step

**What it is.** `myrpg studio rules/dnd5e` starts a small web server on this machine and opens the browser.
The server is the real engine behind a few JSON addresses; the page is HTML and JavaScript, served as it is written, no npm in the app.

**What the spike does** ([spikes/webapp](spikes/webapp): 50 lines of C#, one HTML page of 53 lines).
The page shows `races/dwarf.yml` next to Borin's sheet. Changing `Constitution: { add: 2 }` to `{ add: 4 }` saves the file,
and 300 ms later the sheet follows: Constitution 16 to 18, HP 44 to 48, each with its steps, the changed lines lit.
Picture: [local-webapp-live-edit.png](shots/local-webapp-live-edit.png).

```
  races/dwarf.yml                          Borin's sheet
  +-------------------------------------+  Constitution  18   Base Add 0 / Player Add 14 / Dwarf Add 4
  | name: Dwarf                         |  HP            48   Base Add 16 / Base: Fighter as first class Add 4
  | sheet:                              |                     Fighter 1 Add 24 / Dwarf: Hill Dwarf Add 4
  |   Races: 1                          |  Speed         25   Base Add 0 / Dwarf Add 25
  |   Constitution: { add: 4 }   <-- typed                ...
  +-------------------------------------+
```

**Facts checked.**

- **Size for a DM.** Measured on Windows x64:
  - 1.1 MB, if .NET 10 is installed (the ASP.NET Core runtime);
  - **50 MB as one self-contained file** (compressed single file): it starts and answers in under 0.3 s, using about 120 MB of memory;
  - 104 MB uncompressed. Trimmed it was 19 MB, but it failed to start (a type the trimmer removed): trimming is not worth the trouble now.
- **A code editor without a build step in the app.** Monaco, the editor of VS Code, now needs a bundler: its no-bundler build is deprecated as of 0.58,
  and `monaco-yaml` needs a bundler and a web worker. CodeMirror 6 (MIT) with YAML support, bundled once into one file and kept in the repository,
  is **436 KB, 139 KB compressed** (measured). The app then loads it like any script, and nobody needs Node to run or change the app.
  Its marks, hovers and completions are fed by the same core the language server uses.
- **Inside VS Code too, for free.** VS Code can show a local page in a tab with its built-in Simple Browser,
  so an author gets the big picture next to the YAML without a VS Code webview.

**Cost to build:** the server 1–2 days on the core. The front end is the real work: 2–4 weeks for the big-picture views,
best done in slices (a map of the layers, a character's stack, the steps of a value, a form for a new item).
**Cost to keep:** moderate and calm. Plain JavaScript with one vendored editor does not break when npm moves; ASP.NET Core comes with .NET 10,
supported until November 2028. **Engine reuse:** complete, in the same process, native speed.
**For a DM:** double-click one file, the browser opens. Two honest frictions: Windows SmartScreen warns about an unsigned program
(code signing costs money each year, or the DM clicks "Run anyway"), and a port on localhost. **Offline:** yes, entirely.
**Lock-in:** low. JSON over HTTP; the page can move to another server, or to (d), without a rewrite.

**Verdict: do it fourth, and make it the DM's place.** It is the only option that is both a real UI and easy to run for someone who is not a developer.

### (d) Blazor WebAssembly: the engine in the browser

**What it is.** .NET compiled to WebAssembly, so the engine runs inside the page, with no server at all.
The page can be a static site, on GitHub Pages for instance.

**Facts checked** ([spikes/wasm](spikes/wasm)).

- **The engine runs unchanged.** The page fetches the 45 files, writes them to the browser's in-memory file system,
  and calls `Rulebook.Load` as the console does: AC 17, HP 44, the same steps, the same open choice.
  A typo shows the engine's own message, `races/dwarf.yml, line 8: unknown key 'ad'...`.
  Pictures: [wasm-engine-in-browser.png](shots/wasm-engine-in-browser.png), [wasm-engine-mistake.png](shots/wasm-engine-mistake.png).
- **Size:** 10.3 MB, or **3.1 MB compressed** (brotli), for the .NET runtime, the engine, YamlDotNet and NCalc.
  About 0.6 MB of it is three language tables, of which a browser loads one; the engine reads numbers the same in every language,
  so a setting can drop them all.
- **Speed:** about 1 s from opening the page to the sheet, on this machine. Reading the rulebook takes 380–500 ms the first time,
  205–225 ms again: **about 4 times slower than native**, still fine after a pause in typing.
- **Files:** a web page cannot open a folder, except in Chrome and Edge, with an API that MDN marks experimental and that
  Firefox and Safari do not have. So a hosted page shows and tries a rulebook well, and edits one badly: download, change, upload.

**Cost to build:** if the UI is written in Blazor, as (c) but in C#, 2–4 weeks. Cheaper: keep the front end of (c)
and run only the engine in WebAssembly behind the same JSON calls, 3–5 days once (c) exists.
**Cost to keep:** Blazor moves with each yearly .NET release. **Engine reuse:** complete, compiled to WebAssembly.
**For a DM:** open a link, nothing to install. **Offline:** after the first visit, if made an installable web app.
**Lock-in:** medium if the UI is in Blazor, low if only the engine is.

**Verdict: later, as a second way to run the front end of (c)**, when there is something to show players without asking them to install anything.

### (e) A desktop app: Avalonia, MAUI, Electron

- **Avalonia** (MIT, version 12): C# and XAML on Windows, macOS and Linux, with AvaloniaEdit (MIT) for text.
  Good native feel, the engine in the same process. But every view is drawn by hand in XAML, there is no ready YAML editor
  with the protocol features, and graphs of layers are custom drawing. **3–6 weeks** for what (c) gives in 2–4,
  plus an installer per system and code signing. Lock-in: high, the UI is Avalonia's.
- **MAUI:** no Linux desktop. Not a fit.
- **Electron:** the web front end of (c) inside its own copy of Chromium, about 100 MB more, a Node tool chain,
  and the engine as a second process beside it. All the work of (c), and more to ship.
- A lighter shell, **Photino** (Apache 2.0), wraps a web page in the system's own browser control.
  The original project is now carried on by forks (PhotinoX, InfiniFrame): a risk for something to keep for years.

**Verdict: not now.** A desktop shortcut that starts `myrpg studio` and opens the browser gives a DM the same "an app with an icon".

### (f) A VS Code extension with webview panels for the big picture

**What it is.** Panels inside VS Code, drawn with HTML, that talk to the extension by messages.
A "custom text editor" can even show a YAML file as a form, kept in step with its text, with undo and save done by VS Code,
and "Reopen With" to switch between the form and the text.

**Facts checked.** Microsoft's toolkit of ready controls for webviews was **deprecated in January 2025** and archived;
community libraries replace it (TypeFox's Baukasten, July 2026, which needs React and a build).
The front end needs a bundler in practice, and its code runs only inside VS Code.

**Cost to build:** 1–2 weeks on top of the front end, for the messaging and VS Code's rules for webviews.
**Cost to keep:** VS Code's API changes, and a second home for the same views. **For a DM:** they must install VS Code. **Lock-in:** high.

**Verdict: skip.** Show the page of (c) in VS Code's Simple Browser instead: the same big picture, no second front end.

### Others I looked at

- **A rulebook map written to the wiki.** `myrpg map rules/dnd5e` could write Markdown pages with Mermaid diagrams
  (GitHub draws them in the wiki): what each class brings at each level, which choices offer which groups, what reads `Strength`.
  Read-only, but zero install, and it helps the wiki remake. 1–2 days on the index of step 2.
- **Notebooks.** Microsoft deprecated Polyglot Notebooks in 2026, and .NET Interactive with it. Not a base to build on.

## Comparison

| | (a) Schema | (b) Language server | (c) Local web app | (d) WebAssembly | (e) Desktop | (f) VS Code webviews |
|---|---|---|---|---|---|---|
| Big picture | no | no | **yes** | yes | yes | yes |
| Down to one YAML file | yes | **yes** | yes | yes | yes | yes |
| Mistakes while typing | shape only | **all the engine finds** | all the engine finds | all the engine finds | all the engine finds | all the engine finds |
| Names, references, rename | offers names | **yes** | yes | yes | yes | yes |
| Cost to build | ½–1 day | 3–5 days + core | 2–4 weeks + core | 3–5 days after (c) | 3–6 weeks + core | 1–2 weeks after (c) |
| Cost to keep | low (drift) | low | moderate | moderate | high | high |
| Engine reuse | none | in process | in process | in browser | in process | through a server |
| A DM can run it | no | no | **yes, one file** | **yes, a link** | yes, installer | needs VS Code |
| Offline | yes | yes | yes | after first visit | yes | yes |
| Lock-in | none | low | low | low to medium | high | high |

## Decisions to make, with pros and cons

### Where does the big picture live?

| | Pros | Cons |
|---|---|---|
| **A local web app (c)** | Runs for a DM. Any browser. One front end that can also go static (d) and into VS Code's Simple Browser. | A port and a program to start. SmartScreen on an unsigned file. |
| VS Code webviews (f) | Next to the text for the author. | Not for a DM. VS Code only. Its UI toolkit is gone. |
| Desktop (e) | Feels native. | Most work; per-system installers and signing. |

I recommend the web app, with the language server for the text. They share the core, so there is one engine and one set of answers.

### Server or engine in the browser?

Server first: it reads and writes the real folder, so git, other editors and the console all see the same files;
it runs at native speed; it is the simplest to debug. The engine in the browser later, behind the same JSON calls, for a page nothing needs installing for.

### Which editor in the browser?

| | Pros | Cons |
|---|---|---|
| A plain text box | Nothing to add. | No colours, no marks in the text. Fine for a first slice. |
| **CodeMirror 6, bundled once** | 139 KB compressed, one file in the repository, no build in the app. Marks, hovers, completion fed by the core. | Its YAML colours and keyboard feel are less familiar than VS Code's. |
| Monaco with `monaco-yaml` | VS Code's own editor; reuses the schema of step 1. | Needs a bundler and a web worker, and megabytes. Its no-bundler build is deprecated. |

### How does a form write YAML back? This one is easy to get wrong

The rulebook is written for people: comments on most lines, `{ add: 2 }` on one line, lists in brackets.
A form that saves by reading the file into a YAML library and writing it out again damages it. Measured on `races/dwarf.yml`:

```
  YamlDotNet, which the engine uses:   3 comment lines before, 0 after.  { add: 2 } becomes {add: 2}.
  The JavaScript `yaml` library:       comments kept, but 28 lines changed for one number;
                                       2 lines with its best settings, one of them not the one edited.
```

So a form never rewrites a file. It changes only the text it means to change, at the place the index of step 2 knows:
`Constitution: { add: 2 }` becomes `Constitution: { add: 4 }`, and nothing else moves. A new item is a new layer added at the end of a file,
which touches nothing else. And the block views are *views*: they show the layers, and send you to the YAML or to a small form to change them.

### Write the schema by hand, or from the C#?

By hand, next to the docs, with a test against drift (every keyword is there; every shipped file passes).
It reads like the docs, and hover shows the docs' own words. The part that knows names is written from the rulebook by a command (`myrpg schema`),
into a folder git ignores, since it changes with every new layer.

### How does a DM get it?

| | Size | For whom |
|---|---|---|
| `dotnet tool install -g myrpg`, then `myrpg studio` | about 1 MB | anyone with .NET 10 |
| One self-contained file, `myrpg-studio.exe` | 50 MB | a DM with nothing installed; SmartScreen warns unless the file is signed |
| A link to a hosted page, step 5 | 3 MB the first time | anyone, to look and try; editing a folder only in Chrome and Edge |

## What I would challenge in the idea

- **"A linter" is already there: it is the engine.** The gap is that it says one mistake, with its place only in words.
  Do not write a second set of rules for a linter: the schema checks shape only, and every question of meaning goes to the engine.
- **"An IDE" is better borrowed than built.** VS Code or Zed through the language server for authors, CodeMirror in the browser for the DM.
  Building an editor is months of work that adds nothing about rules.
- **"Blocks" are a view first.** Editing through blocks means keeping blocks and YAML in step, with the comments kept: the costliest piece.
  Start with blocks you read and click through to the YAML, and forms only for the few things a DM makes often:
  a new item, a new feat, a number changed.
- **The DM's place and the author's place can be one program.** The DM sees the big picture and forms first; the author opens the YAML.
  Same server, same core.

## Side findings

- `NCalcSync`, which `MyRpg.Rules` references at 7.6.0, is now a package that only points to `NCalc.Core` (its own page says so).
  Nothing is broken; a future update can reference `NCalc.Core` directly.
- The Blazor WebAssembly template of the 10.0.402 SDK pulls `Microsoft.Extensions.Validation` 10.0.13, which NuGet flags with a high-severity advisory.
  It does not touch the project today; a WebAssembly step should start from a later patch.

## Sources

- yaml-language-server: [README](https://github.com/redhat-developer/yaml-language-server), and version 2.0.0 of its npm package, read and run in the probe.
- [OmniSharp.Extensions.LanguageServer on NuGet](https://www.nuget.org/packages/OmniSharp.Extensions.LanguageServer), [its repository](https://github.com/OmniSharp/csharp-language-server-protocol), [OmniSharp.Extensions.JsonRpc 0.19.11 dependencies](https://www.nuget.org/packages/OmniSharp.Extensions.JsonRpc/0.19.11).
- [EmmyLua.LanguageServer.Framework on NuGet](https://www.nuget.org/packages/EmmyLua.LanguageServer.Framework/), [its repository](https://github.com/CppCXY/LanguageServer.Framework).
- [Microsoft.VisualStudio.LanguageServer.Protocol on NuGet](https://www.nuget.org/packages/Microsoft.VisualStudio.LanguageServer.Protocol).
- MediatR's licence change: [MediatR commercial version launched](https://github.com/LuckyPennySoftware/MediatR/discussions/1123).
- [VS Code custom editors](https://code.visualstudio.com/api/extension-guides/custom-editors); the Webview UI Toolkit's deprecation: [its repository mirror](https://gitee.com/mirrors_microsoft/vscode-webview-ui-toolkit), [TypeFox's Baukasten announcement](https://www.typefox.io/blog/baukasten-announcement/).
- [.NET Install Tool commands](https://github.com/dotnet/vscode-dotnet-runtime/blob/main/Documentation/commands.md).
- Monaco's AMD build deprecated: [Monaco Editor changelog 0.58.0](https://cdn.jsdelivr.net/npm/monaco-editor@0.58.0/CHANGELOG.md); [monaco-yaml](https://github.com/remcohaszing/monaco-yaml).
- [showDirectoryPicker on MDN](https://developer.mozilla.org/en-US/docs/Web/API/Window/showDirectoryPicker).
- [Avalonia](https://github.com/AvaloniaUI/Avalonia), [Avalonia.AvaloniaEdit on NuGet](https://www.nuget.org/packages/Avalonia.AvaloniaEdit); Photino forks: [PhotinoX.Native on NuGet](https://www.nuget.org/packages/PhotinoX.Native).
- Polyglot Notebooks' deprecation: [The Register](https://theregister.com/2026/02/12/polyglot_notebooks_deprecation).
- [NCalcSync 7.6.0 on NuGet](https://www.nuget.org/packages/NCalcSync/7.6.0).
- Versions of `codemirror`, `@codemirror/lang-yaml`, `monaco-editor`, `monaco-yaml`, `vscode-languageclient` and `@vscode/vsce`: read from npm on 16 December 2026.
