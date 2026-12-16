# What the engine gives a rulebook tool, and what it lacks

Research for the rulebook IDE: what a tool could show from the engine as it is today, and what an IDE needs added.
Measured on commit `6bcab97` (main, clean). Nothing in `C:\Code\MyRpg` was changed or built.
Every number comes from a probe that references the DLLs the repository had already built:
`research/probe/Program.cs` (run it with `dotnet bin/Release/net10.0/Probe.dll C:/Code/MyRpg <section>`).
The engine DLLs are Debug builds, so a Release build would be a little faster than the times below.

## In one screen

- **Speed is not a problem.** Loading the whole D&D rulebook takes 20-40 ms once the program is warm
  (about 180 ms for the first load in a new process). Working out a sheet takes 1.4 ms.
  Edit a rule, reload everything, replay a character and work out its sheet: about 66 ms.
  So a tool can **reload everything on every save**. Reloading only the changed file is not worth building now.
- **The engine already knows almost everything a tool wants, but keeps it private.**
  `Rulebook` has 4 public members (`Load`, `Parse`, `Options`, `Layer`) and **no way to list its layers, groups or values**.
  The order of a character's layers (`Stack`) is private. A tool today reaches them by reflection.
- **Positions are thrown away.** YamlDotNet gives every node a line and a column. The engine keeps a line for
  formulas and for the `name` of a layer, no column, and a `Layer` object knows neither its file nor its line.
  A tool's own walk over the YAML gets every position back: 3,670 references in about 37 ms, and its list of values
  is exactly the engine's (223 of 223).
- **One mistake at a time.** A load stops at the first mistake and throws it as a text: `RuleFileException` has no
  `File` or `Line` property. Three typos in three files took three rounds of fix-and-reload,
  and they came out in the order the engine checks things, not in the order of the files.
- **A bug the probe found:** an unclosed `[` (or `{`) followed by more lines crashes the loader with an
  `InvalidOperationException` from YamlDotNet, which is not a `MistakeException`. The console program then prints a
  stack trace. In an editor, where the text is half typed most of the time, this would happen often.
- **The trace is good but one-sided.** A step says which layer, which operation, the amount and the values it read.
  It does not hold the formula, its file or its line, and **a rule whose `if` did not hold leaves no step at all**:
  "why does chain mail not slow Borin?" has no answer in the trace.
- **A sheet with one mistake is no sheet.** One formula that reads an undefined value makes `Character.Sheet` throw,
  and nothing of the sheet is left to show.
- **Writing YAML back loses the comments.** A YamlDotNet load-and-save of `base.yml` keeps 0 of its 22 comment lines.
  Any visual editing has to change the text in place, at the position of the node, never rewrite the file.

## 1. The D&D rulebook in numbers

| What | How many |
|---|---|
| Files | 45 (`.yml`), 198 KB |
| Lines | 5,368: 4,727 with content, 328 comment lines, 313 blank |
| Biggest files | `spells/1st-level.yml` 595 lines, `equipment/weapons.yml` 457, `spells/cantrips.yml` 284 |
| Layers as written (YAML documents) | 299 |
| Layers the engine makes | 544: every level of a class is a layer (`Cleric 1` ... `Cleric 20`), the class itself is not |
| Parts (`with`) | 51, each a layer of its own on the sheet (`Champion with Fighter 3`) |
| Blocks a tool could draw | 595 (544 layers + 51 parts) |
| Groups | 56: 48 that layers join, 8 that only `adds_to` fills (like `Cleric Spell List`) |
| Values | 223: 177 read by some formula, 46 read by none (the "results": `AC`, `HP`, the skills, ...) |
| Rules (lines of `sheet`) | 1,238: 658 written, 580 counters that `counts` makes; 50 with an `if` |
| Features | 491, 21 with an `if` |
| Checks | 22 |
| Choices | 129, with 192 ways; 63 have more than one way (mostly the Ability Score Improvements) |
| `requires` | 259, of which 228 are "level N requires level N-1" |
| `brings` | 97: 80 written, 17 that `follows` makes (`Spell Slots` brings its levels) |
| Names in `from` | 271 |
| `adds_to` | 10 names in 9 groups |
| Layers that stack | 32 |
| Layers with `about` | 106 (spells, weapons) |
| Biggest groups | `1st-Level Wizard Spell` 27, `Martial Weapon` 23, `1st-Level Bard Spell` 20, `Skill Proficiency` 18 |
| Groups of one layer | 17 (like `Dwarf Subrace`: only `Hill Dwarf`) |
| References to a name, anywhere | 3,670 (699 reads of a value, 687 writes, 607 layer definitions, 355 group memberships, ...) |

The courier rulebook: 3 files, 4 layers, 6 values.

The sample fighter (`characters/dnd5e/fighter.yml`): 6 layers added by the player, 22 in the laid-out stack,
101 values, 135 steps (88 of them read nothing), 18 features, 6 choices (1 open), 0 failed checks,
settled in 5 passes.

## 2. How long things take

| What | First time in a new process | Warm (median) |
|---|---|---|
| `Rulebook.Load("rules/dnd5e")` | 165-185 ms | 20-41 ms over several runs (min 18, max 65) |
| `CharacterFile.Load` (the fighter) | 15 ms | 0.5 ms |
| Work out the sheet (fighter, 101 values) | 22 ms | 1.4 ms |
| Work out the sheet (Wizard 20, 116 values) | | 1.6 ms |
| Work out the sheet (100 class levels: Fighter, Monk, Cleric, Wizard, Paladin 20 each) | | 4.0 ms |
| `OpenChoices` (fighter) | 2 ms | 0.4 ms |
| Write a character to text, read it back, work out its sheet | | 2.0 ms |
| Edit one rule file, reload all, replay the character, work out the sheet | | 66 ms |
| The console program, start to end (`myrpg rules/dnd5e fighter.yml`) | 270-360 ms | |

Where a warm load goes: reading the 45 files about 4-5 ms, YamlDotNet 4-20 ms (it varies a lot from run to run),
parsing the 924 formula texts with NCalc, without its cache, about 1.5 ms. The rest is the engine's own checks of each formula and of the names
across files.

What it means:

```
  keystroke ... pause 300 ms ... save to memory ... reload all (30 ms) ... replay character (2 ms) ... show
                                                     \_____________ well under a frame of thought ___/
```

A rulebook ten times bigger (the whole SRD with its 300-odd spells is about four times this one) would still load in
well under half a second warm. Reloading one file alone is not worth its cost today.

## 3. The engine as a tool sees it

```
  rules/dnd5e/*.yml
        |
        v
  RuleFile            YamlDotNet nodes: line AND column for every key and value          (internal)
        |             keeps, privately: the line of each formula (so of each check and description)
        |                               and the line of each layer's name
        |             drops: every column; the line of a level (it gets its layer's), of a choice
        v
  Layer objects       Name, Rules, Features, Checks, Choices, Groups, AddsTo,              (public records)
        |             Requires, Brings, Stacks, Parts, About
        |             no file, no line
        v
  Rulebook            checks names and values across files, throws the FIRST mistake      (4 public members)
        |             Load, Parse, Options(choice / way), Layer(name)
        |             no list of layers, groups or values (all private)
        v
  Character           what the player decided: Entered, Layers, Picks, About              (public)
        |             Choices, OpenChoices, PicksAsked, Choose, Restore, Add, Remove, Set
        |             Stack(): the laid-out layers, with picks, brought layers and parts    (private)
        v
  SheetEngine.Settle  passes until nothing changes; throws on any mistake                 (public, static)
        |             how many passes: not told
        v
  Sheet               Values, this[value], Explain(value) -> Steps, Features,              (public)
                      FailedChecks, About
                      Step = Source, Operation, Amount, Reads
```

What is public, and what a tool has to reach some other way:

| A tool wants | Public today | Otherwise |
|---|---|---|
| Every layer of the rulebook | no | reflection on `Rulebook._layers`, or its own YAML walk |
| Every value, every group | no | reflection on `Rulebook._values`, or its own YAML walk |
| Where a layer is written | no | its own YAML walk |
| The rules, features, checks, choices of a layer | yes, through `Rulebook.Layer(name)` | |
| The formula of a sheet line | yes: `FormulaRule.Amount.ToString()`, `.Condition` | |
| The formula of a check | no: `Check.Holds` is a delegate | `check.Holds.Target as Formula` (works, but it is a trick) |
| The reads of a formula | no | parse it again with NCalc: `GetParameterNames()` |
| A mistake's file and line | only inside the message text | parse `"file, line N: ..."` |
| The laid-out stack of a character | no | reflection on `Character.Stack()` |
| The sheet, its steps, features, failed checks | yes | |
| The choices, picks, how many to pick, the options | yes | |
| Work a formula out on a sheet | no: `SheetReader`'s constructor is internal | a scratch layer (see 4.6) |

## 4. What a tool can show today, with no engine change

### 4.1 The graph of layers

Everything the big-picture view needs is in the `Layer` objects: `groups`, `requires`, `brings`, the parts of `with`,
`adds_to`, and each choice with its ways and its `from`. The probe exported it all as
`research/dnd5e-graph.json` (595 nodes, 1,043 edges, 223 values with who writes them and how often they are read),
for a prototype to draw.

Drawn as it is, it is a hairball: 595 boxes and 1,043 lines. Two kinds of line are most of it:

```
  requires   259   228 of them are "Cleric 5 requires Cleric 4"       -> draw a class as one block with 20 rows
  joins      355   "Bless is in the group 1st-Level Cleric Spell"     -> draw a group as a box that holds its members
```

Folded that way, levels and parts into their layer, members into their group, it is 299 blocks, 56 groups and
296 lines (164 offers, 80 brings, 31 requires, 12 waits-for, 9 adds-to). By file it is 45 boxes and 56 lines.
Big enough to need a focus (one block and its neighbours), small enough to draw.

What the cleric looks like with what the engine has today (from `classes/cleric.yml`):

```
  Base --choose "First Class"--> [First Class] 12 layers
                                   |
                                   +-- Cleric as first class --requires--> Cleric 1
                                          brings Simple Weapon Proficiency
                                          choose "Skills": pick 2 of 5 skill layers

  Cleric 1 --brings-----> Spell Slots --brings--> Spell Slots 1 ... 20 (17 levels written; they follow CasterLevel)
           --adds_to----> [Cleric Spell List] <-- 1st-Level Cleric Spell (a group: 15 spells)
           --choose "Spells", pick ClericSpellsPrepared, from [Cleric Spell List]
           --choose "Cantrips", pick ClericCantrips, from [Cleric Cantrip]
           --choose "Divine Domain", pick 1, from [Divine Domain]
                                                   |
                                                   +-- Life Domain --with Cleric 1, 2, 6, 8, 14, 17-->
  Cleric 2 --requires--> Cleric 1
  ...
```

### 4.2 Where each name is defined and used

The probe walks the YAML itself (`YamlIndex` in `Program.cs`, about 135 lines) and keeps every name with its file,
line and column. It knows the keywords of `docs/rule-files.md`, and for formulas it asks NCalc which names they read.
It does not use the engine, and it agrees with it: it finds the same 223 values.

```
  references of value 'ClericSpellsPrepared': 3
    classes/cleric.yml:43:7    writes   in Cleric 1        ClericSpellsPrepared: max(1, WisdomMod + ClericLevel)
    classes/cleric.yml:58:15   reads    in Cleric 1        pick: ClericSpellsPrepared
    classes/cleric.yml:61:199  reads    in Cleric 1        ... and prepare {ClericSpellsPrepared} spells ...

  references of layer 'Spell Slots': 8
    spell-slots.yml:4:7        defines
    classes/bard.yml:35:13     brings   in Bard 1
    classes/cleric.yml:34:13   brings   in Cleric 1
    ... Druid 1, Paladin 2, Ranger 2, Sorcerer 1, Wizard 1

  the most read values: Proficiency 91 times in 15 files, DexterityMod 25, CharismaMod 24, MeleeAttack 22
```

That is "go to definition", "find references" and "rename" for a prototype. It builds in about 37 ms.

What falls out of it as hints for a linter (none of these is a mistake):

- 46 values nothing reads. Most are what the sheet is for (`AC`, `HP`, the skills), but a value a DM added and forgot
  would show up here too.
- 17 groups of one layer.
- 42 layers no rule names and no group holds: the races, `Acolyte`, `Raging`, the top level of every class. A player
  adds them; a layer here that nobody can add is a sign of a typo elsewhere.

Its limits:

- It repeats what the engine knows about keywords. The engine's `Keywords` class is internal, so a new keyword means
  changing two places. A test that compares the walk's values with the engine's, as the probe does, catches a drift.
- A name in `from` is a layer or a group, and only the whole rulebook tells which.
- A column inside a formula is exact for a plain scalar on one line; a quoted or a folded one needs more care.
- The document `name: Cleric` is no layer: its levels are. The walk has to know that rule of the engine.

### 4.3 Mistakes when loading

The probe put three typos in a copy of the rulebook: one in `base.yml`, one in `classes/cleric.yml`,
one in `races/dwarf.yml`. Then it loaded, fixed the one reported, and loaded again:

```
  round 1: races\dwarf.yml, line 8: unknown key 'ad'; expected one of: add, at_least, at_most, if.
  round 2: classes\cleric.yml, line 8: Cleric as first class requires 'Clerc 1', which is no layer.
  round 3: base.yml, line 41: 'DexterityMd' reads 'DexterityMd', which no layer defines.
  round 4: loads
```

- One mistake per load. A linter that shows every problem at once needs the engine to collect them.
- The order is the engine's: first how each file is written, then the names across files, then the values read.
  So `base.yml` came last, though it is the first file.
- The file and the line are only in the text. `RuleFileException` adds no property, so a tool has to read them back
  out of `"races\dwarf.yml, line 8: ..."`. The separator is the machine's (`\` on Windows), and there is no column.
- When a sheet is worked out, the messages name a layer, not a file:
  `Base (Bonus: add Shield) reads 'Shield', which nothing defines.` A formula that fails to work out does name its file
  and line: `rules, line 4: 'Level + 'one'' cannot be worked out: ...`.

**The crash.** Of 44 half-typed texts given to `Rulebook.Parse`, 32 came back as a mistake with its line, 1 loaded
(the empty text) and 11 crashed: every one an unclosed `[` or `{` with a `key: value` line after it. YamlDotNet throws `InvalidOperationException`, and
`YamlFile.Documents` only turns a `YamlException` into a mistake.

```
  name: [Base            <- the [ is never closed
  sheet:
    Level: 0

  $ myrpg rules base-only/hero.yml
  Unhandled exception. System.InvalidOperationException: Operation is not valid due to the current state of the object.
     at YamlDotNet.Core.Scanner.ScanPlainScalar(Boolean& isMultiline)
     ...
```

A character file crashes the same way (`layers: [Base` and a line after it). The fix is small: in
`YamlFile.Documents`, turn whatever YamlDotNet throws into a `RuleFileException` at the line it reached.

### 4.4 A character's sheet and its open choices

All public. For the fighter:

```
  Base / First Class                  1 of [First Class] (12 options)          -> Fighter as first class
  Fighter as first class / Skills     2 of [Acrobatics Proficiency, ...] (8)   -> -                       OPEN
  Fighter 1 / Fighting Style          1 of [Fighting Style] (6 options)        -> Defense Fighting Style
  Fighter 3 / Martial Archetype       1 of [Martial Archetype] (1 option)      -> Champion
  Fighter 4 / Ability Score Improvement
                                      2 of [Ability Increase] (6) or 1 of [Feat] (1)
                                                                               -> Strength +1, Strength +1
  Dwarf / Subrace                     1 of [Dwarf Subrace] (1 option)          -> Hill Dwarf
```

What is missing is the stack itself. The player added 6 layers; the sheet is built from 22:

```
  Base                            Fighter 3
  Base: Weapon Attacks            Fighter 3: Champion          <- no step names it: it has no sheet
  Base: Fighter as first class    Champion with Fighter 3
  Player                          Fighter 4
  Fighter 1                       Fighter 4: Strength +1
  Fighter 1: Simple Weapon ...    Fighter 4: Strength +1
  Fighter 1: Martial Weapon ...   Dwarf
  Fighter 1: Defense Fighting ... Dwarf: Battleaxe Proficiency ... (4 weapons)
  Fighter 2                       Dwarf: Hill Dwarf
                                  Chain Mail
```

A tool sees 20 of these 21 names through the steps of the values: all but `Fighter 3: Champion`. The rest it can only get by reflection, or by doing again
what `Character.Stack()` does (brought layers once, parts after the layer they wait for), which would drift.

One more thing a tool has to know: a feature names its layer without the layer it came with.
The steps of `AC` say `Fighter 1: Defense Fighting Style`; the feature says `Defense (Defense Fighting Style)`.

### 4.5 Why a value is what it is

The steps, followed back through what each one read, already make a tree:

```
  AC = 17
    add 16       from Base                                reads ArmorBase
        ArmorBase = 16
          at least 16   from Chain Mail
    add 1        from Fighter 1: Defense Fighting Style   reads WearingArmor
        WearingArmor = 1
          add 0         from Base
          at least 1    from Chain Mail
```

And reversed, they say who uses a value on this sheet: `Proficiency` is read by 24 steps (the six saves, the skills,
...). Both work today with public types.

What the trace does not hold:

| Missing | Example |
|---|---|
| The formula | `add 16 from Base` and not `AC: ArmorBase`. The rule is in the layer, but the step does not point at it. |
| The file and the line | The formula knows them, privately. |
| Rules whose `if` did not hold | `ArmorBase` lists only `Chain Mail`. Base's `ArmorBase: { at_least: 10 + DexterityMod, if: WearingArmor == 0 }` left no step. Nor did Chain Mail's `Speed: { add: -10, if: Strength < 13 and SlowedByHeavyArmor == 1 }`, so "why is Borin not slowed?" has no answer in the trace. |
| What a check or a feature read | Only the rules' steps keep their reads. |
| How many passes | 5 for the fighter, found by adding a layer whose rule counts how often it is asked. |

### 4.6 Watches and "why not", with public types only

`SheetReader` cannot be made outside the engine, so a tool cannot work a formula out on a sheet. It can still do it
with public types: put the formula in a scratch layer that writes a value nobody reads, add the layer to a copy of the
character, and read the value.

```
  watch 'ArmorBase + Proficiency'                          = 18
  watch 'if(WearingArmor == 0, 1, 0)'                      = 0
  Base rule 'ArmorBase: at_least 10 + DexterityMod if WearingArmor == 0': condition does not hold
  watch 'MeleeAttack + LongswordProficiency * Proficiency' : no sheet at all:
        Watch (Watch: add ...) reads 'LongswordProficiency', which nothing defines.
```

The last line shows the hard limit: one formula that reads an undefined value, anywhere, and `Character.Sheet` throws.
There is no sheet left to show, so the tool cannot show the sheet with the one bad line marked. A copy of the
character for each watch avoids it for watches, not for a mistake in the rules.

### 4.7 Trying a change without saving

`Rulebook.Load` reads a folder from disk, and `Rulebook.Parse` reads one text. Today a tool can:

- copy the folder to a temporary one (32 ms), write the edited text there, and load it: the 66 ms cycle above. The
  messages then name the right files.
- or join every file into one text for `Parse` (about 60 ms): the messages then name `rules` and a line of the joined
  text, which is no file and no line the DM can find.

Replaying a character on the changed rules works today: `CharacterFile.Write` then `CharacterFile.Read` (2 ms).
A layer renamed in the rules breaks every saved character that names it (`'X' is no layer.`), so a rename has to
change the character files too.

### 4.8 Writing YAML back

| File | Lines | Comment lines | After a YamlDotNet load and save |
|---|---|---|---|
| `base.yml` | 135 | 22 | 100 lines, 0 comments |
| `classes/cleric.yml` | 193 | 12 | 163 lines, 0 comments, 91 lines the same |
| `equipment/weapons.yml` | 458 | 29 | 465 lines, 0 comments, 137 lines the same |

The comments are half of what makes these files readable. So a form, a block editor or a "rename" must change the
text at the node's position (YamlDotNet gives the start and the end of every node) and leave the rest as it is.

## 5. What is missing for an IDE

"Contract" here is three things: the rule-file language with its messages (`docs/rule-files.md`), the character file,
and the public C# API. "Additive" means nothing that works today changes.

| # | Need | Today | Change | Cost | Contract |
|---|---|---|---|---|---|
| 1 | Never crash on half-typed YAML | `InvalidOperationException` escapes | `YamlFile.Documents` turns anything YamlDotNet throws into a mistake | XS (an hour, with a test) | a bug fix; the message is "what the YAML reader says" as documented |
| 2 | A mistake as data | file and line inside the text | `File`, `Line`, `Column` on `RuleFileException` | XS | additive |
| 3 | List layers, groups, values, and the file and line of each layer | reflection | `Rulebook.Layers`, `Groups`, `Values`, `WhereIs(name)` | S (hours) | additive, in Rules only |
| 4 | The laid-out stack of a character | reflection on a private method | `Character.Stack` public | XS | additive, in Core (game-neutral) |
| 5 | Work a formula out on a sheet (watches, "why not") | scratch layer | a public way to read a sheet: `Sheet.Read(Func<SheetReader, T>)` or a public `SheetReader` constructor | XS | additive, in Core |
| 6 | Try a change without saving | copy the folder | `Rulebook.Load(files)`: a list of (file name, text), the editor's buffers | S | additive |
| 7 | The trace with its formula and place | amount only | `Step` keeps its rule (an init property, so the record keeps its shape); `Formula` gives its text, file, line and reads | S | additive, Core gets one property |
| 8 | Who uses this value, on a character | works: reverse the steps' reads | a helper, `Sheet.ReadersOf(value)` | XS | additive |
| 9 | Positions of every name, defined and used, with columns | the tool's own YAML walk (4.2) | `RuleFile` keeps what it reads in an index: (name, kind, role, file, line, column, length) | M (1-2 days) | additive, in Rules only; Core untouched |
| 10 | Who uses this value, in the rules | the same walk | falls out of 9: `Index.ReferencesOf(name)` | S after 9 | additive |
| 11 | Every mistake of a load, not the first | one per round | `Rulebook.Check(folder)` returns the list; `Load` still throws the first | M-L (2-4 days): about 30 places throw, a broken layer must be skipped, the checks across files must run on what is left | additive; the order of the list becomes something to document |
| 12 | Rules that gave no step | scratch layer per condition | the last pass keeps each rule that was asked and gave nothing, with what it read | M | additive; Core needs to know which value a rule is about, which `IRule` does not say: an optional member |
| 13 | A sheet with a mistake is still a sheet | throws, nothing left | `Character.TrySheet()`: the sheet as far as it goes, and the mistakes | M | additive, but a new idea the docs would explain |
| 14 | Passes, and what still changed in each | counting rule | `Sheet.Passes`; for "did not settle", the values of the last passes | XS / S | additive |
| 15 | The keywords as data (completion, hover) | internal `Keywords` | a JSON Schema for rule files in the repository; the YAML extension of VS Code then completes and checks keys with no code | S | none: a new file |
| 16 | The formula of a check, of a feature's `if` | `Holds.Target as Formula` | keep the formula next to the delegate | S | additive |
| 17 | Reload one file only | full reload, 30 ms | keep each file's parse by its text, redo the checks across files | M | internal only. **Not needed** until a rulebook is about ten times this one |
| 18 | Rename a layer everywhere | nothing | 9, plus rewriting character files | M | tooling; character files are part of the contract, so a rename touches them |

All of these are about files, positions, mistakes and traces: none brings D&D into the engine.
What touches Core is small and neutral: the stack (4), reading a sheet (5), a step's rule (7), passes (14),
and the optional "which value" of a rule (12). The rest lives in `MyRpg.Rules`.

### An order that would work

```
  first (about a day, all additive)      1 crash fix, 2 mistake as data, 3 lists, 4 stack,
                                         5 read a sheet, 6 load from buffers, 8 readers
     -> enough for a prototype that shows the graph, the sheet, the trace, one mistake with its place

  then (a few days)                      7 trace with formulas, 9 + 10 index, 15 schema, 16
     -> go to definition, find references, hover, completion, a trace that points into the files

  then (when the debugger matters)       11 every mistake, 12 rules that gave no step, 13 partial sheet, 14
     -> a linter that lists everything at once, "why not", a sheet that survives a typo

  not now                                17 reload one file
```

### How a tool could talk to the engine

The engine is .NET, so the choice of how a tool reaches it shapes the work:

| Way | What it takes | Good for |
|---|---|---|
| In the same process (a .NET desktop or Blazor app) | nothing but the items above | everything; the fastest loop |
| The console program with JSON out (`myrpg --json`) | a JSON writer next to the printer, about a day | a web page or a script reading a sheet, a trace, the mistakes |
| A language server (LSP) in .NET | 9, 10, 2, 11; a few days with a library | the "single YAML" level in VS Code: squiggles, go to definition, find references, hover with the value on a chosen character |

The language server and the JSON output use the same items: the order above does not depend on which tool comes first.

## Files

- `research/probe/Program.cs`: the probe. Sections: `timing counts index passes mistakes trace stack edit split roundtrip graph watch`.
- `research/dnd5e-graph.json`: the D&D rulebook as nodes (layers and parts, with file, line, groups, features, checks,
  the values each writes), edges (`requires`, `brings`, `joins`, `offers` with the choice and the way, `adds_to`,
  `waits_for`) and values (who writes each, how often it is read). For a prototype to draw.
