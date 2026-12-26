# Build the rulebook studio around the party, and keep the YAML in VS Code

MyRpg, research for the next step: an environment to see, change, build and debug a rulebook.
Written overnight, 16 December 2026. The same report as a page: [index.html](index.html).

**The direction.** Make the party the home of a small studio: open a few characters, click any number to see why it is
what it is, try a change on copies, and see every sheet before and after, with its *reach*: the choices that could offer
what you made. Let the rule author keep typing in VS Code, with a language server that marks the engine's mistakes at their
line and adds go to definition, references and rename. Run both, and the console, on one game-neutral core in `MyRpg.Rules`,
so they can never print different sheets.

> **Decide first.** Yes or no to the shape: the studio opens on the party ([D1](#d1-what-does-the-studio-open-on)), and the
> author's editor is VS Code, not one we build ([D2](#d2-build-our-own-editor-or-borrow-one)). Steps 4 and after follow
> from that answer.
>
> Steps 1 and 2 need no decision. Step 3 needs a small one: which sample characters the book keeps
> ([D5](#d5-who-keeps-the-sample-characters-and-how-many)). Two decisions add to what the console reads, later: a one-line
> `table.yml` ([D4](#d4-where-does-a-table-live-and-how-does-it-name-its-book), step 6), and a keyword for what today's
> keywords cannot say about house rules ([D3](#d3-how-does-a-table-change-what-the-book-wrote), step 9). Raising a number
> the book wrote already works.
>
> **Held tonight, on the cases it was tuned on:** a prototype showed the surprise of 8 real rules changes in the first
> 12 lines, with no sheet layout made for D&D, and matched the console on all 58 sheets. I wrote the pass or fail and judged
> it, and tuned the ranking on those same 8 cases, so the next test is one nobody tuned for
> (see [What is still fake](#what-is-still-fake)).

```
   rules/dnd5e              characters/dnd5e           tables/friday
   the author's book,       the book's own party       a DM's homebrew and party
   read only from a table
            \                       |                        /
             \                    read                      /   read on top of the book
              v                     v                      v
        +--------------------------------------------------------------+
        |  THE CORE, in MyRpg.Rules, with no D&D in it                 |
        |  reads folders and unsaved text · mistakes with their place  |
        |  an index of every name · reach · replays a party and        |
        |  compares sheets                                             |
        +--------------------------------------------------------------+
          /  mistakes, names           | sheets, before and after     \  the party, why, reach
         v                             v                               v
   VS Code + language server     The console                     THE STUDIO (new)
   mistakes at their line        myrpg · myrpg check             the party and its sheets
   F12, Shift F12, F2 rename     myrpg diff for a pull request   why a number is · try a change
   for the rule author           for the reviewer, the developer for the DM and the player
```

*One core, three doors.* The rule files stay plain YAML in git. The core reads them and works out every answer once; each
door shows those answers to the person who comes through it. Only the studio is new. The author lives in VS Code and glances
at the studio; the DM lives in the studio and never needs VS Code.

*Two words used all through.* A **table** is a DM's group: the people who play together, their homebrew and their party,
kept in a folder such as `tables/friday`. A grid of rows and columns is always called a *grid* here, never a table.
**Reach** is the list of choices that could offer a layer: Frost Spark joins `Wizard Cantrip`, so Wizard 1, the High Elf and
the Pact of the Tome could all offer it.

Contents: [What was studied](#what-was-studied-four-kinds-of-research-three-concepts-three-judges-one-prototype) ·
[The people](#the-people-each-starts-somewhere-else) ·
[Your ideas](#your-ideas-references-and-the-yaml-hold-the-blocks-do-not) ·
[What replaces the map](#what-replaces-the-map-grids-ladders-and-lists-around-one-thing) ·
[Three concepts](#three-concepts-each-pushed-as-far-as-it-honestly-goes) ·
[Scores and direction](#the-judges-sheet-first-and-editor-first-are-close-because-they-are-not-rivals) ·
[Decisions](#the-decisions-five-shape-the-first-steps-the-rest-have-a-lean) ·
[The DM](#the-dm-and-homebrew-creating-and-raising-a-number-work-today-lowering-or-rewording-needs-a-decision) ·
[Prototype](#the-prototype-a-partys-before-and-after-reads-well-with-no-sheet-layout-made-for-the-game) ·
[Roadmap](#the-roadmap-cheapest-value-first-each-step-useful-alone) ·
[Open questions](#open-questions) · [Files](#where-everything-is)

---

## What was studied: four kinds of research, three concepts, three judges, one prototype

You asked for a place to see, change, build and debug a rulebook. I studied the people who would use it, 17 tools others
built, the engine and the technology. Then I drew three concepts, had three judges score them, and built a prototype of the
riskiest idea. Every step worked on the real rulebook and the real console program, on copies; every name, number and line
of YAML in this report is real: from `rules/dnd5e` at commit `0a4f0ac`, where the work was done, and checked again after
review on `main` at `ab108e3`, where it still holds. No file of the engine changed, and nothing was pushed.

While this report was revised, `main` moved on with the night's D&D work (to `9210084`: magic items, monsters, every class
to level 20), from 53 rule files and 545 written layers to 86 and 958. Counts and line numbers here stay at `ab108e3`.
The direction does not rest on them, and the growth makes the case against a picture of the whole book stronger.

*Three counts of layers appear in this report, and each counts something else.* **545** is what the files hold at `ab108e3`,
one per `name:`. **790** is what the engine knows from them, because each level of a class is a layer of its own
(`Fighter 3`); it has 63 parts on top, like `Champion with Fighter 3`. **595** is layers and parts together at `6bcab97`,
the commit before the 246 new spells, when the map-first concept counted its boxes.

- **The people.** Four people who would use it: the rule author, the DM, the player and the engine developer, plus the
  reviewer of a change and, added after review, the agents that write rule files. 20 stories in the project's own names,
  each with what the console prints today.
- **The prior art.** 17 tools others built: VS Code with the YAML language server, language servers in general, Foundry VTT,
  Fantasy Grounds, D&D Beyond homebrew, Roll20, articy:draft, Twine, Inky, Unreal Blueprints, Godot's inspector,
  Machinations, CastleDB, Obsidian, Excel, the Dhall, CUE and Nickel playgrounds, and Storybook.
- **The engine.** What it already gives a tool, what it keeps private, and how fast it is, measured on `rules/dnd5e`.
- **The technology.** Seven spikes on the real engine: a JSON Schema in the YAML language server, a language server in C#
  (240 lines), a local web app, the engine in the browser with Blazor WebAssembly, YAML written back by two libraries,
  a CodeMirror bundle, and timings.
- **Three concepts.** Sheet first, editor first and map first, each pushed as far as it honestly goes, each with mockups
  at 1440 by 900 built from the console's real output.
- **Three judges, one prototype.** Three lenses: the people who use it, the engineering, and how it carries to other games,
  a bigger book and shared homebrew. Then a one-night prototype of the riskiest idea, with pass or fail written before building.

### What the prior art says, in five lines

1. **The text stays the source, and pictures are views of it.** The tools that made the picture the only home (Blueprints,
   articy, D&D Beyond's forms) paid for it in diffs, merges or a ceiling on what can be said.
2. **A live result beside the source, from the real engine.** Inky, the playgrounds and Excel do it. The one that cheats,
   Roll20's preview, is the one its users warn about.
3. **Navigate by references, and draw only the neighbourhood.** Go to definition, backlinks, Excel's trace precedents.
   Global maps (Obsidian's graph, Twine's map at scale) are pretty and little used.
4. **People author by copying something close.** D&D Beyond's templates, Foundry's advice to copy an effect.
   "New layer like this one" is the first button a DM needs.
5. **Ordering knobs are a smell.** Hero Lab's phases and Foundry's priorities fill forum threads. MyRpg has none, and a tool
   must not add them back.

### What the engine gives a tool, and what it lacks

**It gives**

- **Speed to start over.** It reads the whole D&D rulebook again in 30 to 40 ms once fully compiled, which a tool can ask
  for (the prototype does), and in 60 to 80 ms with .NET's default settings; it works out a sheet in under 4 ms. Either way
  a tool can read everything after each pause in typing, with no cleverness about what changed.
- **Every number's story.** `myrpg rules/dnd5e fighter.yml AC` prints the steps behind 17.
- **Mistakes in plain words**, with file and line: `base.yml, line 3: unknown key 'ad'; expected one of: add, at_least, at_most, if.`
- **No ordering knobs.** Rules are applied again and again until the sheet stops changing.

**It lacks**

- **More than one mistake.** It stops at the first, and the mistake is text: no file or line a tool can read.
  Three typos in three files took three runs.
- **Public lists.** There is no way to list the layers, groups or values of a rulebook, and a character's stack is private.
- **Calm on half-typed text.** An unclosed `[` followed by more lines crashes the loader with a stack trace (a YamlDotNet
  error that is not a mistake). It is still so on the current branch.
- **"Why not".** A rule whose `if` did not hold leaves no step, so "why is Borin not slowed by his chain mail?" has no answer.
- **Safe writing.** Read and written back through YamlDotNet, `base.yml` keeps 0 of its 22 comment lines. A tool must change
  text in place, never rewrite a file.

![Spike: a local web app on the real engine](spike-local-web-app.png)

*Spike: a local web app on the real engine, one HTML file and no build step. Edit `races/dwarf.yml`, and 300 ms later
Borin's Constitution and HP follow, each with its steps.*

To run it (it needs the .NET 10 SDK; it builds on a copy of the engine kept beside it, and edits only its own copy of the rules):

```
cd extras/research/spikes/webapp
dotnet run -- rules-work/dnd5e ../engine-copy/characters/dnd5e/fighter.yml
# then open http://127.0.0.1:5124, change "Constitution: { add: 2 }" to 4 in the box, and Borin's sheet follows
# stop it with Ctrl C
```

I ran these steps again after review, from the copy in `extras`: the page answers, and `/api/sheet` returns Borin's sheet.

![Spike: the engine in the browser](spike-engine-in-browser.png)

*Spike: the engine runs unchanged in a browser with Blazor WebAssembly. 3.1 MB compressed, about four times slower than
native, still fine after a pause in typing. A later step, for a link a player can open.*

---

## The people: each starts somewhere else

The research wrote 20 stories in the project's real names. Four people come to a rulebook, and a fifth reviews changes to it.
A review of this report added a sixth that the research missed: the Claude agents that wrote most of the recent rule files
(the commits that added the spells carry their name). They ask different first questions, so they need different first
screens over the same answers.

| Who | Writes | First question | Fears | Comes | Starts at |
|---|---|---|---|---|---|
| **Rule author** | A whole game: `rules/dnd5e`, 53 files | Is it right? | A rule that loads fine and is wrong. A rename that breaks something far away | Every day while writing a game | A file, or a number that looks wrong |
| **DM** | One homebrew file, a handful of layers | What does this change at my table? | Breaking the party's sheets. Not knowing how far a change reaches | Before a session, an hour a week | The party |
| **Player** | Nothing of the rules; their character file, maybe | Why is my sheet like this? | "The app is wrong", and no way to tell | At level-up, and at the table | The sheet |
| **Engine developer** | C# in `src/`, tests in `tests/` | What did I break? | A sheet that changed where nobody looked. Docs that drift | With each feature or bug | A test, or a bug report |
| **Reviewer** | Nothing; reads a git diff of YAML | What did this pull request do? | Approving a typo that loads fine | With each pull request | A diff |
| **Agents writing rules** | Whole rule files at a time, such as the 246 spells of `0a4f0ac` | Does it load, and does it say what the book says? | A mistake found one run at a time: three typos in three files took three runs | Overnight, many files in one go | The console; they never open a screen |

**What the agents need is in the console, not on a screen:** every mistake at once, the schema, and `myrpg diff` on the
book's party. That, and tonight's first task (finish D&D), says the coming weeks are mostly writing rules. So D6 now leans
to the language server and one mistake per file before the studio's home, and the roadmap follows.

### What the 20 stories need

```
Show what changed on real characters   ################     8
References by meaning                  ##############       7
Explain a number, and why not          ##########           5
Every mistake at once, while typing    ##########           5
Sample characters kept with the book   ##########           5
Grids and timelines of levels          ######               3
New layer like this one                ######               3
Why a choice is still open             ####                 2
Watch the passes of a settle           ##                   1
```

Stories that need each thing, out of 20. The top five carry almost every story, and **none of the five is a picture of
blocks**. The most needed thing is not on your list at all: the before and after on real characters.

### Three stories, as they go today

**The player: "Why is my cleric's AC 18? And why doesn't my Dexterity count?"**

```
AC 18
  Base    add 16  reads ArmorBase
  Shield  add 2

ArmorBase 16
  Chain Mail  at least 16
```

The console says what applied. It cannot say why Base's own `10 + DexterityMod` lost: a rule whose `if` was false leaves no step.

**The DM: "+1 to hit with melee weapons. What does it change for my party?"** Copy the rules folder, write the item, add it
to three character files, run `myrpg` three times, compare by eye. And miss that Pip's rapier does not move, because
`FinesseAttack` takes Dexterity when it is the better, and the +1 rides on `MeleeAttack`.

**The author: "Rename the group Fighting Style to Combat Style."** A text search finds 30 lines in 5 files, naming 5 different
things. Change the group lines and run `myrpg`: `classes\champion.yml, line 28: ... no layer`. Fix, run again:
`classes\fighter.yml, line 46`. A sample character outside the folder breaks, and nobody sees it.

---

## Your ideas: references and the YAML hold; the blocks do not

You gave six ideas and one question. Here is each one with a verdict, the reason, and what it becomes in the direction.

| Your idea | Verdict | Why | What it becomes |
|---|---|---|---|
| An IDE: an environment to see, change, build and debug a rulebook | **Holds, reshaped** | The parts of an IDE about text (typing, F12, rename) already exist in VS Code. The parts about rules (why, what changed, where it shows up) exist nowhere. | A studio for rules, plus a borrowed IDE for text, on one core. |
| "A more layered, blockish way to see the big picture" | **Challenged** | "The big picture" is three different pictures (below). Blocks lie about this engine in four places (below). A block map of the whole book scored lowest with all three judges. | The honest layered picture is a character's stack: 22 to 50 layers, folded to a screen, never draggable. The book is shown from one thing you picked: a grid of a group, a ladder of levels, references and reach ([sketched below](#what-replaces-the-map-grids-ladders-and-lists-around-one-thing)). |
| "Go down to the single YAML if necessary" | **Holds for the DM, reversed for the author** | For the author the YAML is home, not the bottom: formulas, prose and comments read best as text. For the DM it is one click from any number, never the start. The player never needs it. | Every number is one click from its line. |
| A linter | **Holds, mostly built** | The engine is already a strict linter with good messages. Missing: calm on half-typed YAML, the place as data, more than one mistake per run. And a second kind: notes for what loads fine and is probably wrong. | The engine's mistakes in its own words, plus four notes drawn from the book's own patterns, never from D&D. |
| Search | **Holds, by meaning** | Text search is free in any editor. "Fighting Style" is 30 lines naming 5 different things; only search by meaning tells them apart. | `Ctrl K` in the studio; `Ctrl P` and Shift F12 in VS Code. |
| References | **Holds, the strongest** | 7 of the 20 stories are reference questions: who gives `ArmorBase`, who offers Bless, what a rename touches. | References in both doors. Reach is references two hops deep. |
| "The place where the DM tweaks stuff and creates new rules and items?" | **Yes for creating and raising a number; lowering or rewording needs a decision** | Creating is add-only: a layer joins a group, and every choice that offers the group offers it, with no file of the author touched. Raising a number the author wrote works too, with a part (`with:`): chain mail gives 17 in five lines. Lowering a number or rewording a feature is a fork today. | The table folder, and decision D3. See the DM. |

> **The balance you asked about:** blocks for reading, text for writing. Every picture is a view that clicks to a line.
> Nothing is edited on a block, except two small, safe moves: "New layer like this one" and "Give it to".

### "The big picture" is three pictures

- **The map of the book.** *How is it wired?* Layers, groups and choices across files, each wire written at one end only.
  At `6bcab97`, before the 246 new spells, there were already 1,043 wires between 595 layers and parts. In the studio:
  grids, ladders and lists from one thing you picked (below).
- **The stack of a character.** *How is she built?* Borin Flintbeard has 22 layers: Base, Fighter 1 to 4, Champion, Dwarf,
  Hill Dwarf, Chain Mail and what they brought. Sister Maren has 50, and 18 of them are Spell Slots and its 17 levels, of which
  2 give her anything at caster level 2. In the studio: the left column, marked by how each came, folded, never draggable.
- **The tree of a number.** *Where does 17 come from?* Values and the steps that gave them, with the rules that did not apply
  and the branch a formula took. In the studio: the "why" panel.

### Four places where blocks lie about this engine

```
  A PILE OF BLOCKS SAYS

  +---------------------------+
  | Chain Mail · ArmorBase 16 |  -->  27: they add up
  +---------------------------+
  | Base · ArmorBase 11       |  -->  16: the top one wins
  +---------------------------+
  Swap the two blocks, and the engine still says 16. Both readings are wrong.

  WHAT THE ENGINE DOES

  +----------------------------------+   applies          +---------------+
  | Chain Mail: at least 16          | -----------------> | best wins: 16 |
  +----------------------------------+                    +-------+-------+
  + - - - - - - - - - - - - - - - - -+                            |
  | Base: at least 10 + DexterityMod |   1 == 0:                  | read by AC
  |   if WearingArmor == 0           |   did not apply            v
  + - - - - - - - - - - - - - - - - -+   +----------------------------------------+
                                         | AC 16 + 1 (Defense, in armor) = 17     |
                                         +----------------------------------------+
```

*Borin's armor class, from `base.yml` line 53 and `equipment/armor.yml` line 84.* A pile of blocks invites two wrong readings.
The engine applies every `add`, then every `at_least`, then every `at_most`, and the best `at_least` that applies wins; order
changes no number. So the studio shows winners and losers, never sums, and nothing can be dragged into an order.

| Where | A block picture says | The engine does | So the studio |
|---|---|---|---|
| **Order** | The top block wins | Every `add`, then every `at_least`, then every `at_most`, again until nothing changes | Has nothing to drag into an order |
| **Flow** | Arrows Base, race, class, sheet: one pass, left to right | Passes until nothing changes. The Monk's AC follows Wisdom even when an item raises it later | Draws no flow of values |
| **at_least** | Bars that add up to `ArmorBase` | The best one that applies wins; the others lose | Shows winners and losers, not sums |
| **Words** | A "Longsword line" block you could drop "2d6 fire" on | The line is one text the weapon owns. Another layer can raise the 5 values it reads, and nothing else | Shows a feature's hooks: the values its formulas read |

### Where text wins, and where structure wins

**Text wins**

- A formula with branches: `CasterLevel: if(CasterClasses <= 1, ceiling(PaladinLevel / 2), floor(PaladinLevel / 2))`
- A text that holds formulas: every weapon line in `equipment/weapons.yml`
- Prose: the 49 spells of `spells/1st-level.yml`
- Intent in comments: `# Every way to work out the armor class raises ArmorBase, and the best one that applies wins.`
- A new layer made by copying a close one, and review in a pull request

**Structure wins**

- Wiring across files: `Paladin 3` asks for a Sacred Oath; `oath-of-devotion.yml` joins it and waits for Paladin 3, 5, 7, 9,
  13, 15, 17 and 20
- Two hops through groups: Frost Spark in `Wizard Cantrip` reaches Wizard 1, the High Elf and the Pact of the Tome
- A grid written as steps: `spell-slots.yml`, 17 written levels of `at_least`
- Competing ways to one value: 16 layers give `ArmorBase`
- Repetition: the Ability Score Improvement asked 63 times, `requires` on 228 levels

So the YAML stays the source, edited as text. Structure is shown as read-only grids, ladders and lists around one thing,
each clicking back to its line.

---

## What replaces the map: grids, ladders and lists around one thing

The map's questions are real; a picture of the whole book is the wrong answer to them. Each question gets a small view
that starts from one thing you picked, and every row clicks to its line. Four of them, on the book's real names.
*Added after review, which found them named and never drawn.*

**A grid of a group: what joins `Wizard Cantrip`.** One row per layer, one column per line they share. It is also the DM's
catalog: find something close, then **New layer like this one**. Frost Spark's odd cell shows with no note at all.

```
WIZARD CANTRIP   15 layers join it · offered by Wizard 1, High Elf, Pact of the Tome    [ New layer like this one ]
  layer             school         range      brings         also in              where
  Acid Splash       Conjuration    60 feet    Cantrip Dice   Sorcerer             spells/cantrips.yml:12
  Chill Touch       Necromancy     120 feet   Cantrip Dice   Sorcerer, Warlock    spells/cantrips.yml:24
  Dancing Lights    Evocation      120 feet                  Bard, Sorcerer       spells/cantrips.yml:36
  Fire Bolt         Evocation      120 feet   Cantrip Dice   Sorcerer             spells/cantrips.yml:70
  ... 9 more
  Ray of Frost      Evocation      60 feet    Cantrip Dice   Sorcerer             spells/cantrips.yml:183
  Frost Spark  new  Evocation      60 feet    Cantrip Dice   none                 tables/friday/rules/spells.yml:2
```

**A ladder of levels: the Paladin, and the oath that waits for its levels.** What each level writes, and what the Oath of
Devotion adds at it. `Paladin 7` writes nothing of its own: the oath's Aura of Devotion is all a paladin gets there, which a
map's rung would draw empty.

```
PALADIN, LEVEL BY LEVEL    classes/paladin.yml                         Oath of Devotion adds, oath-of-devotion.yml
   1   HP; Divine Sense, Lay on Hands; 2 weapon proficiencies
   2   Fighting Style and Spells to pick; Spell Slots; the 1st-level list
   3   Sacred Oath to pick; Divine Health, Channel Divinity             Sacred Weapon, Turn the Unholy; 2 spells
   4   Ability Score Improvement
   5   Extra Attack; the 2nd-level list                                 2 spells
   6   Aura of Protection: 6 saves
   7   nothing of its own                                               Aura of Devotion
   8   Ability Score Improvement
   9   the 3rd-level list                                               2 spells
  10   Aura of Courage
  11   Improved Divine Smite
  12   Ability Score Improvement
  13   the 4th-level list                                               2 spells
  14   Cleansing Touch
  15   nothing of its own                                               Purity of Spirit
  16   Ability Score Improvement
  17   the 5th-level list                                               2 spells
  18   Aura Improvements
  19   Ability Score Improvement
  20   nothing of its own                                               Holy Nimbus
```

**References: who gives `ArmorBase`.** Every layer that writes the value, split by the character you have open. The same
list answers "who offers Bless" for a group, and reach answers it for a new layer (see the sketch of trying a change).

```
ARMORBASE   16 layers give it; the best at_least that applies wins · read by AC, base.yml:54
  On Sister Maren
    wins           Chain Mail               at least 16                    equipment/armor.yml:84
    did not apply  Base                     at least 10 + DexterityMod,    base.yml:53
                                            if WearingArmor == 0
  Not on her
                   Monk 1                   10 + Dex + Wis, no armor       classes/monk.yml:39
                   Barbarian 1              10 + Dex + Con, no armor       classes/barbarian.yml:42
                   Draconic Bloodline       13 + Dex, no armor             classes/draconic-bloodline.yml:11
                     with Sorcerer 1
                   11 more armors           Padded Armor to Plate Armor    equipment/armor.yml:12 to 104
```

**A folded stack: Sister Maren's 50 layers in 17 rows.** 18 of her layers are Spell Slots and its 17 levels, and at caster
level 2 only 2 of those levels give her anything. The stack folds by rules that know no game: the levels of a layer fold
under it, with how many give a step; what one layer brought, or one choice picked, folds into one row; a part sits under
its layer. A click unfolds a row.

```
LAYERS ON SISTER MAREN   50, in 17 rows                          gives to AC 18
●  Base                                                          AC add 16
   ↳  Weapon Attacks
   ◆  Cleric as first class                          +3
✎  Player                                                        6 typed in
●  Cleric 1
   ↳  Spell Slots, 2 of its 17 levels give           +17
   ◆  3 cantrips, 5 spells, and Cantrip Dice         +9
   ◆  Life Domain
      ⋯  Life Domain with Cleric 1                   +2
●  Cleric 2
      ⋯  Life Domain with Cleric 2
●  Dwarf
   ↳  4 weapon proficiencies                         +4
   ◆  Hill Dwarf
●  Chain Mail                                                    ArmorBase at least 16
●  Shield                                                        AC add 2
●  Mace

   ● added   ◆ picked   ↳ brought   ⋯ part   ✎ typed in   +3 folded inside the row
```

The grid, the references and the folded stack are in the direction's mockups below; the ladder comes later (D13). None of
them is a map, and nothing in them can be dragged.

---

## Three concepts, each pushed as far as it honestly goes

Each concept took one starting point and followed it all the way: same engine, same files, same people. Their mockups are
static pages, but every name, line and number in them is the console's, run on the real rules or on a copy.

### Sheet first: the character is the home (22 of 30)

You open a character. Click any number, and a panel says why: the steps, the rules that did not apply and why not, and the
line of YAML behind each step. From there you change a rule or write a new layer. Nothing is saved yet, and the sheet shows
what changed, on this character and on the rest of the party. It is a debugger whose program is the rulebook and whose test
case is a character.

```
   the sheet  ---- click a number ---->  why: the steps, and the rules that did not apply
       ^                                   |
       |                                   +-- click a step --> its line of YAML  --+
       |                                   |                                        |
       |                                   +-- "in the rules" --> who else gives    |
       |                                          this value                        |
       |                                                                            v
       +------------ before and after, on every character of the party <---- change it
```

![Sheet first: the home](concept-sheet-first-home.png)

*The home: Borin Flintbeard with `AC 17` clicked. Left, the party and his 22 layers; middle, the sheet as the console prints
it; right, why: Chain Mail's 16 wins, Base's 11 did not apply because `WearingArmor == 0` is false.*

![Sheet first: trying a change](concept-sheet-first-try.png)

*Trying a change: Gauntlets of the Brawler in a new table file. Borin's Unarmed Strike goes +6 to +7; on the right, Pip's
rapier stays +5, with the branch `FinesseAttack` took worked out part by part.*

**Good at:** explaining a number, including why not; trying a change safely, on copies of the party; catching surprises before
the table does (the rapier the gauntlets miss, the first hit die counted twice); cheapest to first value (today's public API
plus a public `Character.Stack`); checking a class against the book, as a grid of values, level by level.

**Weak at:** a character shows only its own layers (Borin has 22 of the 790 layers the engine knows); "where will my new
cantrip show up?" is a question
about the book, not a character; a change to the Druid is invisible on a party with no druid; words-only content, where a diff
can say "text changed", not whether it is right.

**In the direction:** all of it, as the home of the studio.

### Editor first: the YAML is the home (21.5 of 30)

The place where you work is a real code editor, open on the rule files. It reads the whole book again after each pause in
typing and replays a chosen character, so each line can say in grey what it just did (`HP: 5 * ClericLevel` ... `+10 -> HP 21`).
A mistake is underlined where it is, in the engine's own words. Every name is a link. Panels beside the text give the outline,
a small graph around the cursor, the live sheet, and the party.

```
+------------------------------------------------------------------------------------------------+
|  MyRpg Studio   [ Go to a layer, group, value, choice or file   Ctrl P ]   (SM) Sister Maren v |
+----+--------------+-------------------------------------------------+--------------------------+
|    | RULEBOOK     | tabs: rule files, and character files           | AROUND                   |
|  a |  the files   |-------------------------------------------------|  the layer or the value  |
|  c |              |  THE YAML, as written, with                     |  under the cursor        |
|  t | PARTY        |   ~~~  the engine's mistakes, underlined        |--------------------------|
|  i |  the sample  |   grey what the line did on the chosen          | SHEET                    |
|  v |  characters  |        character, at the end of the line        |  of the chosen character,|
|  i | OUTLINE      |-------------------------------------------------|  as the console prints   |
|  t |  the layers  | PROBLEMS | REFERENCES | PARTY | TRACE           |  it, live                |
+----+--------------+-------------------------------------------------+--------------------------+
```

![Editor first: writing the Cleric](concept-editor-first-write.png)

*Writing the Cleric. Grey text at the end of a line says what it did to Sister Maren; the hover on `HP` lists the four lines
that give her 21; a mistake from `cleric.yml` line 76 sits in Problems.*

![Editor first: rename by meaning](concept-editor-first-rename.png)

*Rename by meaning: of 30 lines that say "Fighting Style", 8 name the group. The party is replayed before anything is written:
Borin loads, unchanged.*

![Editor first: the DM's table](concept-editor-first-table.png)

*The DM's table: a homebrew file on top of the read-only book, and the party below it.*

![Editor first: why a number is what it is](concept-editor-first-why.png)

*Why is Sister Maren's AC 18: the trace as a tree, with the line that did not apply, and the winning line opened in place.*

**Good at:** the author's home, with the engine's knowledge at the line and nothing new to learn; the text stays the source,
so every change ends as a git diff a person can read; references answer most big-picture questions, in any editor that speaks
the protocol; cheapest start: a schema in a day, a language server in a week on the core.

**Weak at:** the DM's first screen is a file; the player has no reason to open it; no overview of the whole book beyond
`Ctrl P`; an editor shell in the browser is 5 to 9 weeks, and ends as a worse VS Code.

**In the direction:** its spine, a language server in VS Code, is the author's door. Its split of the engine's *mistakes* from
the studio's *notes* is grafted into the studio.

### Map first: the rulebook as a map you zoom into (12.5 of 30)

Every wire of a rulebook is written at one end only: `Cleric 1` says `from: Cleric Spell List`, and Bless says
`groups: [1st-Level Cleric Spell, ...]`. A map is the one place where both ends are on screen at once. So the map is the home:
blocks folded into ladders, trays and sockets, laid out from the author's own folders, with lenses for a character, a value,
the problems and the changes. The YAML is one click away.

```
  zoom stop        what a block is            what you see                                  on screen
  ---------        ----------------           ---------------------------------------       ----------
  1  Game          a file                     folders as regions, files as tiles,          53 tiles
                                              the wires between files, added up
  2  File          a layer                    one file and everything it touches:          30 to 60
                   (a class is one ladder)    levels as a ladder, groups as trays,          blocks
                                              choices as sockets, parts snapped to rungs
  3  Layer         a line                     one layer opened: its lines and its wires    one card
  beside, always   the YAML                   the lines of the block you picked            one editor
```

![Map first: the File stop on cleric.yml](concept-map-first-file.png)

*The File stop on `classes/cleric.yml`: the Cleric as a ladder of 20 rungs, Life Domain's parts snapped to the rungs they
wait for, the spell list as a tray, Sister Maren's picks lit.*

![Map first: the whole game](concept-map-first-game.png)

*The Game stop while a DM makes Frost Spark: three choices offer it, through one group. The High Elf is the surprise; the
Sorcerer, which offered Fire Bolt, does not offer the copy.*

**Good at:** both ends of every wire on one screen; "where does this show up", drawn as wires; what breaks a pattern stands out
(a red rung, a tray with no wire in); a structural diff for pull requests, wires added and cut.

**Weak at:** it does not explain numbers ("why is AC 18" goes to a drawer); it scales worst, and the growth already happened:
the layers written in the files went from 299 to 545 in one night, almost all spells, and 309 of the 320 layers in `spells/`
change no number (the three counts of layers are told apart under
[What was studied](#what-was-studied-four-kinds-of-research-three-concepts-three-judges-one-prototype)); a rung
shows what its level writes, not what it changes (`Cleric 3` looks empty, and moves nine numbers on Maren); the most to learn
and to build, 6 to 8 weeks of custom drawing, plus a list for keyboard and screen-reader users.

**In the direction:** its best pieces turn out to be queries, not pictures. *Reach* ("who could offer this layer?") becomes a
list in the studio and a section of `myrpg diff`; the tray with no wire in becomes a note.

---

## The judges: sheet first and editor first are close, because they are not rivals

Three judges scored each concept out of 10 through one lens each: the people who use it, the engineering, and how it carries
to other games, a book ten times bigger, and shared homebrew.

```
                 People         Engineering    Other games      Total
  Sheet first    ########  8    ########  8    ######     6     22 of 30
  Editor first   #######   7    ######-   6.5  ########   8     21.5 of 30
  Map first      #####     5    ###-      3.5  ####       4     12.5 of 30
```

- **Sheet first won the people and the engineering.** It is fast at four of the DM's five common jobs (why is this number,
  what does this change do to my party, tweak a number, explain a number to a player), every DM can already read a sheet,
  and its first slice runs on today's public API.
- **Editor first won the long run**, for one reason: the text of the rule files is what carries to other games, to a bigger
  book and to sharing. The direction keeps that spine whole.
- **They are close because they are not rivals.** Editor first is at its best in VS Code, where the author types; sheet first
  is at its best in the studio, where everyone else comes. The direction takes each where it is strongest.
- **Map first came last with all three**: the most to learn and to build, and it scales worst. Its best pieces became lists.

### The direction: sheet first, with two grafts

| Graft | From | Fixes | Example |
|---|---|---|---|
| **Reach**, shown in "Try a change" | Map first | Sheet first's weakest DM job: "where will my new thing show up?" | Frost Spark is offered by Wizard 1, the High Elf and the Pact of the Tome; unlike Fire Bolt, not by Sorcerer 1 |
| **Reach lost**, in `myrpg diff`: the choices that offered a layer before a change and do not after | Map first | The silent typo a sheet diff misses when nobody in the party holds the layer | `groups: Fighting Styl` loads today, and Defense Fighting Style quietly leaves Fighter 1's choice |
| **Mistakes kept apart from notes** | Editor first | Copy mistakes a party diff misses: it loads, and it is probably wrong | A homebrew weapon without `Weapons: 1`, when all 37 weapons of the book have it |

Reach costs the engine little. It already works it out, privately, to refuse a saved pick that no choice could offer
(`Rulebook.CanOffer`). Making it public adds no new meaning to the engine.

### The direction, drawn

The two screens the direction is built around, drawn after review the way the three concepts were: static pages at 1440 by 900,
with every name, line and number the console's, on `main` at `ab108e3`. The pages are in `extras/mockups`.

![The direction's home: Sister Maren, AC 18](direction-home.png)

*The home. Sister Maren with `AC 18` clicked. Left, the party and her 50 layers folded into 17 rows (Spell Slots and its 17
levels are one row). Middle, the sheet as the console prints it. Right, why: Chain Mail's 16 wins, Shield adds 2, and Base's
`10 + DexterityMod` did not apply, a line that needs step 8 of the roadmap; under it, the 16 layers that give `ArmorBase`,
and the line of the book, read only.*

![The direction's try a change: Frost Spark](direction-try.png)

*Trying a change, the screen the two grafts are for. Left, the DM's new file, copied from Fire Bolt, with the five lines that
differ lit. Middle, reach (map first's graft): three choices offer Frost Spark, Sorcerer 1 offers Fire Bolt and not the copy,
and the grid of `Wizard Cantrip` shows the one odd cell; then the notes (editor first's graft) and the engine's mistakes.
Right, the party: no number moves, and Ilwen's two open choices offer 15 cantrips, not 14.*

### Sketch: trying a change, with both grafts

The same screen as text. The DM copies Fire Bolt into a cantrip of their own. Nothing is saved yet. The middle column is
reach, the graft from map first; the notes under it are the graft from editor first. Every number is the console's, run on
a copy of the rules with this file in it.

```
+------------------------------------------------------------------------------------------------------+
| Trying a change. Nothing is saved yet: tables/friday/rules/spells.yml (new)       [Discard]  [Save]  |
+----------------------------------+-------------------------------------+-----------------------------+
| spells.yml   new, like Fire Bolt | WHERE IT SHOWS UP                   | ON THE PARTY   4 tried      |
|  1 # Our table's spells. Copied  | Frost Spark joins Wizard Cantrip.   | Ilwen                       |
|    from Fire Bolt ...            | Offered by                          |  Cantrips, Wizard 1         |
|  2 name: Frost Spark             |  Wizard 1   Cantrips   wizard.yml:60|    pick 3 of 15 (was 14)    |
|  3 groups: Wizard Cantrip        |  High Elf   Cantrip       elf.yml:32|  Cantrip, High Elf          |
|  4 brings: Cantrip Dice          |  Pact of the Tome  Cantrips         |    pick 1 of 15 (was 14)    |
|  5 about:                        |                     warlock.yml:271 | Borin         no change     |
|  6   School: Evocation           | Not like Fire Bolt any more:        | Sister Maren  no change     |
|  ...                             |  Sorcerer 1  Cantrips  not offered  | Pip           no change     |
|  8   Range: 60 feet              |  [ Put it in Sorcerer Cantrip too ] |                             |
| 11 features:                     |-------------------------------------| Words only: no number moves.|
| 12   Frost Spark: A creature in  | NOTES (it loads; worth a look)      | Whether 1d6 cold is fair is |
|      range makes a Constitution  |  i words only: no rule reads it     | yours to judge.             |
|      saving throw ...            | MISTAKES (the engine's words)  0    |                             |
+----------------------------------+-------------------------------------+-----------------------------+
```

The High Elf is the surprise: a race offers the wizard list. It is right by the book, and a DM rarely thinks of it.
The sheet-first concept, whose party was Borin, Maren and Pip with no wizard, answered this case with "nobody in the party
is offered it", which reads like a no. Here Ilwen, a High Elf wizard, is in the party and is offered it twice; but only reach
names the Pact of the Tome, and only the comparison with Fire Bolt shows that Sorcerer 1 does not offer the copy.

Before: Fire Bolt, in `spells/cantrips.yml`

```yaml
name: Fire Bolt
groups: [Sorcerer Cantrip, Wizard Cantrip]
brings: Cantrip Dice
about:
  School: Evocation
  Casting Time: 1 action
  Range: 120 feet
  Components: V, S
  Duration: Instantaneous
features:
  Fire Bolt: A ranged spell attack against a creature or an object. On a hit it takes {CantripDice}d10 fire damage, ...
```

After: Frost Spark, the DM's copy

```yaml
# Our table's spells. Copied from Fire Bolt in spells/cantrips.yml, then changed.
name: Frost Spark
groups: Wizard Cantrip
brings: Cantrip Dice
about:
  School: Evocation
  Casting Time: 1 action
  Range: 60 feet
  Components: V, S
  Duration: Instantaneous
features:
  Frost Spark: A creature in range makes a Constitution saving throw. On a failure it takes {CantripDice}d6 cold damage, and its speed drops by 10 feet ...
```

### Before and after, for two everyday jobs

**The DM: "Gauntlets, +1 to hit with melee weapons. What would they do on each of the party? Then give them to Borin."**

| Today | With the direction |
|---|---|
| 1. Copy the rules folder, write `items.yml` | 1. Try a change, then New layer like Shield |
| 2. Add the layer to the three character files, to try it on each | 2. Type one line: `MeleeAttack: { add: 1 }` |
| 3. Run `myrpg` three times and compare by eye | 3. See the party before and after, on copies: Borin's Unarmed Strike +6 to +7; Maren's Mace +4 to +5; Pip's Rapier +5, the same, because `FinesseAttack` took `DexterityMod` (`-1 >= 3` is false) |
| 4. Miss that Pip's rapier does not move, then take the layer out of Maren's and Pip's files | 4. Save, and give it to Borin: one line in `borin.yml`; no other file was touched |

**The author: rename the group `Fighting Style` to `Combat Style`.**

| Today | With the direction |
|---|---|
| 1. Find "Fighting Style": 30 lines naming 5 kinds of thing | 1. F2 on the group in VS Code: 8 lines in 3 files |
| 2. Change the group lines, run `myrpg`: `classes\champion.yml, line 28: ... no layer` | 2. 22 lines that spell the same words and mean something else stay as they are |
| 3. Fix, run again: `classes\fighter.yml, line 46` | 3. The party is replayed before anything is written: Borin loads, unchanged, because his file answers the choice, not the group |
| 4. A sample character breaks outside the folder, and nobody sees it | 4. The pull request gets `myrpg diff`: no sheet moved |

---

## The decisions: five shape the first steps, the rest have a lean

For each, the options side by side with what speaks for and against them. The one I recommend is marked.
Steps 1 and 2 of the roadmap wait on none of these; step 3 needs D5.

### D1. What does the studio open on?

| Option | For | Against |
|---|---|---|
| **The party and its sheets (recommended)** | The DM and the player start there; every DM can read a sheet; "what changed" is the centre | A character shows only its own layers, so questions about the whole book go through reach and references |
| The YAML of a file | The author's natural place | The DM starts at a file tree; the screen is crowded; VS Code already does it better |
| A map of the book | Both ends of every wire on one screen | The most to learn and to build; scales worst; numbers go to a drawer |

**Lean: the party.** The YAML home already exists: it is VS Code with the language server.

### D2. Build our own editor, or borrow one?

| Option | For | Against |
|---|---|---|
| Our own editor in the studio | One product | 5 to 9 weeks to rebuild tabs, panels, peek and rename, and it ends as a worse VS Code |
| VS Code only | Least to build: a schema and a language server | No place for the party, the why-tree, the before and after; a DM must install a code editor |
| **Both, on one core (recommended)** | Each person in the right place, with one set of answers | Two front doors to keep; the studio must resist growing editor features |

**Lean: both.** The studio keeps one plain editor for a table file, and an "Open in VS Code" button. Rename, find and replace stay in VS Code.

### D3. How does a table change what the book wrote?

"At our table, chain mail gives 17." The 16 is the author's, at `equipment/armor.yml` line 84: `ArmorBase: { at_least: 16 }`.

**Raising a number already works, with today's keywords.** A layer in the table's folder gives Chain Mail a part with
`with:`, and the best `at_least` wins:

```yaml
# tables/friday/rules/house-rules.yml
name: Friday House Rules
with:
  Chain Mail:
    sheet:
      # The book says 16. The best at_least wins, so 17 wins.
      ArmorBase: { at_least: 17 }
```

Tried on a copy of the book (`extras/house-rule-test`): Borin's AC goes from 17 to 18 and Sister Maren's from 18 to 19;
Pip, in leather, does not change. The console already says why, with both numbers:

```
ArmorBase 17
  Chain Mail                          at least 16
  Friday House Rules with Chain Mail  at least 17
```

Every character of the table can get it without a line in each `layers:` list, also today: a layer of the table brings the
book's base and the house rules, and each character file names it in its `base:` line. Tried on the same copy: Borin, Maren
and Pip print the same sheets, line for line, as with the house rules listed in each file.

```yaml
# tables/friday/rules/friday.yml
# Every character of the Friday table starts here: the book's base, and the table's house rules.
name: Friday Table
brings: [Base, Friday House Rules]
```

```yaml
# tables/friday/party/borin.yml: the one line that differs from the book's own party
base: Friday Table
```

**What today's keywords cannot do:**

- **Lower a number cleanly.** A table cannot take back an `at_least` of the book. An `at_most` caps the whole value, whatever
  gives it, and `add: -1` works only where the book wrote an `add`, and reads like a trick.
- **Reword or remove a feature.** Circle of the Land's Bonus Cantrip says "one more". A table can add a feature beside it,
  not change its words.
- **Leave the character files alone.** The `base:` line works, but each character file names its table, so a character who
  moves to another table is edited.

| Option | For | Against |
|---|---|---|
| A. Edit the book's file | Nothing new | A fork. Every new version of the book is merged by hand, and nobody can tell the table's rules from the book's |
| B. A patch the studio keeps | No engine change; listed in one place | A format outside the rule files. The console cannot read it, so `myrpg` and the studio print different sheets; it stops applying when the author changes the same line |
| **C. Today's keywords: a part with `with:`, and a table layer in `base:` (recommended now)** | Works tonight, with no engine work; the console, git and a pull request see it; the trace shows both numbers, the book's 16 losing to the table's 17 | Raises only: it cannot lower a number or reword a feature; each character file names its table |
| D. C, plus a list in `table.yml` (D4) of the layers every character of the table gets | Character files stay as the book's party writes them (`base: Base`); one file says what the table plays by; small, since D4 brings `table.yml` anyway | One more line for the console to read; still raises only |
| E. A new keyword that writes in place of the book | Lowers, rewords and removes; the trace could say "17, in place of 16" | Engine work and a new idea in the docs. And the shape this report first sketched, `changes:` from a layer to what it becomes, looks just like `with:` and means the opposite: `with:` adds to what the book wrote, `changes:` would write instead of it. The same YAML read two ways is the opposite of readable |

```yaml
# Today: with: adds a part, beside what the book wrote.
name: Friday House Rules
with:
  Chain Mail:
    sheet:
      ArmorBase: { at_least: 17 }
```

```yaml
# Sketched first, and dropped: changes: would replace what the book wrote,
# and it reads exactly like the with: above.
name: Friday House Rules
changes:
  Chain Mail:
    sheet:
      ArmorBase: { at_least: 17 }
```

**Lean: C now, D when `table.yml` comes (step 6), and E only for lowering a number and rewording a feature**, designed in
its own pass the way `adds_to` was: two or three shapes tried on real files, the YAML that reads easiest winning. Its first
question: how does a line show, by itself, that it replaces the book's line instead of adding to it? Other questions: can it
reach a level (`Cleric 1`) and a part (`Circle of the Land with Druid 2`)?

*Changed after review.* This report first leaned to a new keyword for every house rule, and said changing a number the
author wrote was a fork today. A review wrote the chain mail rule with today's keywords; I ran it again, and tried the table
layer in `base:` too. Both hold, so the keyword shrinks to what they cannot say, and the rule about new keywords (park them,
design them in their own pass) costs the DM nothing in the meantime.

### D4. Where does a table live, and how does it name its book?

| Option | For | Against |
|---|---|---|
| Inside the book: `rules/dnd5e/homebrew/` | Works today; the engine reads subfolders | Book and table mixed; an update of the book has to step around it; one book cannot serve two tables |
| The command line lists the folders | No new file | Every command repeats it, and it is easy to print a sheet without the table's homebrew |
| **A table folder with a one-line `table.yml` (recommended)** | `myrpg tables/friday party/borin.yml` and `myrpg studio tables/friday` just work; one book, many tables | A new kind of file beside rule files and character files, which the console must read (step 6), and which the docs must explain |

```yaml
# tables/friday/table.yml
book: ../../rules/dnd5e
```

**Lean: the table folder.** A path to the book is enough for now. Later, the same file may list the layers every character
of the table gets (D3, option D). Naming the book's version matters once tables are shared outside this repository; decide it then.

### D5. Who keeps the sample characters, and how many?

| Option | For | Against |
|---|---|---|
| Only the DM's party | Real characters | A change to the Druid is invisible on a party of a fighter, a cleric and a rogue |
| Stand-ins built around a changed layer | Covers anything, on demand | Heuristic code, proven on two cases; borrows typed-in values; one more idea to explain |
| **A small party kept with the book, plus each table's own (recommended)** | Covers the book once, for the author, the tests, `myrpg diff` and the studio alike | Someone writes 8 to 12 character files, and renames must fix them (the language server does) |

**Lean: grow `characters/dnd5e`** from its one character (`fighter.yml`) to about 10, so every class appears at a level where
its subclass has joined, with a finesse fighter and a multiclass among them. Stand-ins later, only if gaps remain.

### D6 to D14: smaller decisions, each with what speaks for and against

These have a lean, so nothing waits on them. D6, D7, D8 and D13 touch your own words (which door, what it is built with,
what the blocks may do, a picture of the book), so they come first and in full.

#### D6. After step 3, which door first?

| Option | For | Against |
|---|---|---|
| The studio's home first | What you asked for: a place to see and debug; the DM and the player get a screen; the prototype says its riskiest part reads well | The people writing rules now are agents, who never open a screen; three typos in three files still take three runs until the language server's step |
| **The language server first, with one mistake per file in `myrpg check` (recommended now)** | Every rule written next month gets its mistakes where they are: in VS Code for you, in `myrpg check` for the agents; rename by meaning before the book grows more; the index it needs also gives the studio `Ctrl K` and its references | Nothing new to look at for about a week and a half; a DM gets nothing yet |

**Lean, changed after review: the language server first.** The evidence at hand points to a month of writing rules: tonight's
first task is finishing D&D, and the recent rule files were written by agents, whose needs are all in the console. The first
version of this report leaned the other way while saying "swap them if next month is mostly writing rules"; the evidence says
it is. If next month is mostly playing, build the index first (1 to 2 days of step 4), then the home, then the language
server.

#### D7. What is the studio built with?

| Option | For | Against |
|---|---|---|
| **A local web app, `myrpg studio` (recommended)**: ASP.NET Core minimal API on the engine, plain JavaScript, CodeMirror bundled once (139 KB compressed) | The real engine in the same process, at native speed; any browser; a DM double-clicks one file (50 MB with nothing installed, about 1 MB with .NET 10); works offline; the page can later run on the engine in the browser without a rewrite; the spike ran tonight | A port on this machine and a program to start; Windows SmartScreen warns about an unsigned file; the front end is the real work, 2 to 4 weeks in slices |
| A desktop app (Avalonia) | Feels native; the engine in the same process | Every view drawn by hand; no ready YAML editor with marks and hovers; 3 to 6 weeks for what the web app gives in 2 to 4; an installer and signing per system; the UI is Avalonia's for good. MAUI has no Linux desktop; Electron adds about 100 MB and Node |
| VS Code webviews | Next to the author's text | A DM must install VS Code; Microsoft deprecated its webview toolkit in January 2025; the front end runs only inside VS Code. The web app's page opens in VS Code's Simple Browser anyway |
| The engine in the browser (Blazor WebAssembly) | A link, nothing to install; the engine runs unchanged (spike: 3.1 MB compressed) | About 4 times slower; a page can open a folder only in Chrome and Edge, with an experimental API, so it shows a rulebook well and edits one badly |

**Lean: the local web app.** The engine in the browser later, behind the same calls, for a link players can open.

#### D8. What may the studio write? The DM's half of the blocks idea

| Option | For | Against |
|---|---|---|
| Views only | Nothing can damage a file; the least to build | The DM leaves for a text editor to make anything; no "New layer like this one" |
| **Text edits at one known place (recommended)**: a new layer at the end of a table file, one line under `layers:`, a part with `with:` | Every write is a few lines a person would have typed, comments kept, and reads as such in git; the party is replayed before Save | The DM still reads YAML: nine lines for the gauntlets; needs the index's places (step 4) |
| Block gestures: drag a layer onto a character or into a group | The blockish feel you described; nothing to type | Order changes no number, so a drag promises something the engine does not do; each gesture must still become a text edit at one place underneath; the costliest piece to keep in step with the YAML |
| Forms for the commonest things: a new item, a new feat, a number raised | No YAML for those jobs; D&D Beyond's homebrew works this way | A form per kind is a ceiling on what can be said (D&D Beyond's users hit it); written back through a YAML library, files are damaged (`base.yml` kept 0 of its 22 comment lines; the JavaScript `yaml` library rewrote 28 lines of `races/dwarf.yml` for one number), so a form must also write text at one place |

**Lean: text edits at one place**, with two gestures that are text edits underneath: "New layer like this one" and
"Give it to". Forms later for the three commonest things, only if a real DM stumbles on the nine lines (open question 4),
and always with "Open as YAML".

#### D13. A picture of the book? Your blockish big picture

| Option | For | Against |
|---|---|---|
| A whole map (map first) | Both ends of every wire on one screen; the big picture you described | 790 layers and 63 parts drawn whole is a hairball (595 boxes and 1,043 lines already at `6bcab97`); 6 to 8 weeks of custom drawing; a rung shows what a level writes, not what it changes; the lowest score with all three judges |
| **Small pictures around one thing (recommended)**: grids, ladders and lists, [sketched above](#what-replaces-the-map-grids-ladders-and-lists-around-one-thing) | They answer what people ask (where does this show up, what does Paladin 7 give, who gives `ArmorBase`); they grow with the book; the grid doubles as the DM's catalog for "New layer like this one" | No single overview: to browse the whole book, you browse by folder and by group |
| None | Nothing to build | Wiring is checked by reading files, editor first's weakest spot |

**Lean: small pictures around one thing.** Grids and lists first; the ladder of a class later, if checking wiring by eye
stays slow.

#### D9 to D12 and D14

| # | Decision | Options, with for and against | Lean |
|---|---|---|---|
| D9 | How is the sheet laid out? | **As the console prints it, with filters** (changed, in this trace, pinned): game-neutral, nothing to design per game, and the prototype read well with it; but 101 to 110 values in a flat list. **A layout per game**: reads like a paper sheet; but it is the question you set aside, and a second description of the game to keep in step | As the console prints it, with filters |
| D10 | Which notes, and where are they silenced? | **Many opinions** (a style checker): catches more; but rules about D&D creep into a tool, and false alarms teach people to skip notes. **A few patterns from the book itself**: game-neutral, few false alarms; but they miss what no pattern shows. Silenced **in the studio's settings**: no tool marks in rule files; but a second person does not see the silence. **In the YAML**: travels with the file; but a tool's mark in a file people read | Four patterns: a layer unlike all its siblings; a group one layer joins and nothing offers; a level that does not require the one before when all others do; "words only". Silenced in the studio's settings |
| D11 | Every mistake at once? | **One per run** (today): nothing to build; but three typos in three files take three runs. **One per file**: cheap when a file cannot be read as YAML, since it then stops only itself; but names are checked across files after every file is read, so a dropped file makes knock-on "no layer" mistakes in every file that names its layers, and holding those back is the real work. **All**: one run says everything; but 2 to 4 days, and it changes how the loader fails | One per file in step 4, with the knock-on mistakes held back (1 to 2 days, not free). All at once later |
| D12 | Should the engine keep the rules that did not apply? | **No**: nothing to build, short traces; but "why is Borin not slowed by his chain mail?" and "why doesn't my Dexterity count?" have no answer. **Yes**: game-neutral, answers the player's commonest "why not", and the prototype's best finding was a branch not taken; but about a week of engine work, and longer traces (folded by default) | Yes, in step 8 |
| D14 | How does a second DM get it? | **`dotnet tool install`**: about 1 MB, one command to update; but it needs .NET 10, and a DM is rarely a developer. **One self-contained file**: double-click, starts and answers in under 0.3 s; but 50 MB, and SmartScreen warns unless it is signed, which costs money every year. **A hosted page**: a link, nothing to install; but it edits a folder only in Chrome and Edge, and someone hosts it | The dotnet tool for you; a single file when a second DM appears |

---

## The DM and homebrew: creating and raising a number work today; lowering or rewording needs a decision

You asked whether this is where the DM tweaks rules and creates items. Yes, with two corrections. The DM's home is the party,
not the rule files: they come to see what a change does to Borin and Sister Maren. And creating is easy today, and so is
raising a number the author wrote, while lowering one or rewording a feature is not.

### The table folder

```
tables/friday/
  table.yml                  says which book this table plays                (D4)
  rules/                     the table's own rule files, read after the book's
    items.yml                  Gauntlets of the Brawler
    spells.yml                 Frost Spark
    house-rules.yml            what this table plays differently               (D3)
    friday.yml                 Friday Table: the book's base and the house rules
  party/
    borin.yml  maren.yml  pip.yml  ilwen.yml
```

The table's rule files are rule files like any other: git diffs them, a pull request shows them, the console reads them.
A table can be zipped and shared, and it stays plain YAML. The DM never edits the author's files.

### Creating: a new layer, with today's keywords

Most homebrew is a new layer: an item, a spell, a feat, a fighting style. Groups wire it in: a spell that joins
`Wizard Cantrip` is offered by every choice that offers that group. So the DM's first button is **New layer like this one**:
a copy of a close layer, renamed, added at the end of a table file.

```yaml
# tables/friday/rules/items.yml
# Copied from Shield in equipment/armor.yml, then changed.
name: Gauntlets of the Brawler
about:
  Rarity: Uncommon
  Attunement: No
sheet:
  MeleeAttack: { add: 1 }
features:
  Gauntlets of the Brawler: +1 to hit with melee weapons.
```

Nine lines. Before Save, the studio shows the party on copies, where the layer could show up, and the notes. After Save,
**Give it to** adds one line under `layers:` in the chosen character's file. Nothing else changes.

```
   +--------------------------------------------------------+
+->| You type in a table file                               |
|  | tables/friday/rules/items.yml, not saved yet           |
|  +--------------------------------------------------------+
|                 |  read again, 30 to 80 ms
|                 v
|  +--------------------------------------------------------+
|  | The book, then the table's files                       |
|  | rules/dnd5e is only read, never written                |
|  +--------------------------------------------------------+
|                 |  replay each character on a copy
|                 v
|  + - - What you see before anything is saved - - - - - - -+
|  |  Borin   Unarmed Strike +6 -> +7                       |
+--|  Maren   Mace +4 -> +5                                 |   change it again
   |  Pip     Rapier +5, the same, and why                  |
   |  Where it shows up        |  Notes, mistakes           |
   + - - - - - - - - - - - - - - - - - - - - - - - - - - - -+
                  |  Save
                  v
   +--------------------------------------------------------+
   | The table file is written: a rule file like any other  |
   +--------------------------------------------------------+
                  |  Give it to Borin
                  v
   +--------------------------------------------------------+
   | One line under layers: in borin.yml                    |
   +--------------------------------------------------------+
```

*Trying a change.* Everything above Save happens on copies, after each pause in typing; the author's book is only read.
Only two things are ever written: the table file, and one line in a character's file.

> **What the tool cannot judge:** words. The words say "melee weapons"; the numbers say "melee weapons used with Strength",
> so Pip's rapier gains nothing. The studio shows the difference and the DM decides. The engine judges numbers, the DM judges
> words, and the studio never shows a green "no conflict".

### Tweaking: changing a number the book wrote

"At our table, chain mail gives 17." The 16 belongs to the author. Today a table has three ways:

- **Edit the author's file.** A fork, merged by hand at every new version of the book.
- **Add a part with `with:`, where the book wrote an `at_least`.** Clean: the best wins, and the trace shows the book's 16
  losing to the table's 17. Five lines, tried tonight ([D3](#d3-how-does-a-table-change-what-the-book-wrote)).
- **Add a part where the book wrote an `add`.** Easy to get wrong, because adds stack. The prototype caught one going wrong:

```yaml
# House rules of the Friday table.
# Every level gives the whole hit die: a layer with parts, added to every character.
name: Max Hit Points
with:
  Cleric 1:
    sheet:
      HP: 3 * ClericLevel
  Fighter 1:
    sheet:
      HP: 4 * FighterLevel
```

Written the way a DM would, it gives Borin **60 HP, not 56**. His first level already gets the whole die from
`Base: Fighter as first class`, so level 1 counts it twice. And Pip, a rogue, and Ilwen, a wizard, get nothing: the rule names
only the Cleric and the Fighter. The prototype knows no rules. It printed the whole sum of steps, and the two steps sat side by side:

```
Borin Flintbeard: HP 44 -> 60, now the sum of
  Base 12 + Base: Fighter as first class 4
  + Fighter 1 24 + Max Hit Points with Fighter 1 16
  + Dwarf: Hill Dwarf 4
```

So the studio offers **Raise it at this table** only on a line the book wrote as an `at_least`, where a part cannot count
twice, and shows the party before Save every time. Lowering a number or rewording a feature waits for the keyword of D3,
option E; until then the studio says plainly that such a tweak needs the book's file.

### What keeps it safe

1. **The studio never writes into the book.** It writes only a table's files and character files. The author edits the
   book in VS Code, and the studio shows the before and after of each save.
2. **Nothing is saved until Save.** "Trying a change" is a banner the whole time.
3. **Before Save, the party.** Every character is replayed on a copy. A character that does not change says why, so a change
   that reaches nobody is the loudest line on the screen, and reach says who could get it.
4. **The tool writes text at one known place, and nowhere else.** No file is read into a YAML library and written back.
   Through YamlDotNet `base.yml` keeps 0 of its 22 comment lines; the JavaScript `yaml` library keeps comments, and still
   rewrote 28 lines of `races/dwarf.yml` to change one number.
5. **No tool marks in rule files.** A sentence a person would write is fine ("Copied from Fire Bolt, then changed"). A note the
   DM silences is silenced in the studio's settings, never with a comment in the YAML.
6. **No studio-only format.** Whatever changes a sheet is in a rule file or a character file, so `myrpg` prints what the studio shows.
7. **Mistakes are the engine's words.** The studio adds a way out ("Did you mean DexterityMod?"), never a second set of rules.
8. **Nothing can be dragged into an order**, because the order changes no number.
9. **Undo.** The editor's undo while trying; a History tab with the before and after of every save in the session; git for the long run.

---

## The prototype: a party's before and after reads well, with no sheet layout made for the game

The riskiest idea was tested in one night on eight real changes, with pass or fail written before building.
All six criteria passed, on the 8 cases the ranking was tuned on, judged by the one who built it. That is a good sign, not a
proof: see [What is still fake](#what-is-still-fake) for the case that would make it one.

> **The riskiest idea:** a game-neutral before and after of whole sheets on a party, explained by its cause and helped by
> reach, is enough for a DM to judge any change, without anyone designing a sheet layout for the game.

It was the riskiest because the whole home of the studio stands on it, and every worry of the judges meets there:

- **Big changes may drown.** Change `Proficiency`, and some thirty values move on every character.
- **Words-only changes move nothing.** 309 of the 320 layers in `spells/` change no number of their own.
- **A change nobody in the party has shows nothing**, and "no change" reads like "no effect".
- **A flat list of 101 values may not be readable**, which would bring back the per-game layout question you set aside.

The rest of the roadmap is known engineering: the spikes already ran a language server, a local web app and the engine in a
browser. This one was a question about whether the output reads well, and only real cases could answer it.

### What partydiff is

A throwaway .NET 10 console program, about 2,400 lines of C#, in `prototypes/partydiff` on its own branch. It uses the engine's
DLLs, changes nothing in the engine and adds no package. It reads the two private things it needs, the list of layers and a
character's stack, by reflection; the product would get them from steps 1 and 3 of the roadmap.

For a rulebook before and after one edit, and a party, it writes a text file and a static page:

- **Look here first:** alerts before notes, in plain words, each with its rule and `file:line`.
- **On the party:** one line per character. Characters that did not change share one line per reason.
- **Each character:** changes grouped by cause. First the step that changed, then the values that moved only because they read
  it, folded with a count. Texts with the words around each change, features added or gone, open choices whose options changed,
  and a file that no longer loads, in the engine's words.
- **The rulebook:** the YAML lines that changed; each changed layer with who has it and its reach before and after; look-alikes;
  the words of a layer whose numbers moved but whose text did not.

```
   Rules before          Rules after           The party
   a copy of the book    the same, one edit    4 character files
          \                    |                    /
           v                   v                   v
   +-------------------------------------------------------------+
   | The engine replays every sheet, twice                       |
   | unchanged; two private lists read by reflection             |
   +-------------------------------------------------------------+
        | every step, what it read          | every layer
        v                                   v
   +---------------------------+     +---------------------------+
   | Group by cause            |     | Reach, before and after   |
   | a changed step is a cause;|     | which choices offer each  |
   | what read it follows,     |     | changed layer, who has it |
   | folded                    |     |                           |
   +---------------------------+     +---------------------------+
        | rank                              | rank
        v                                   v
   +-------------------------------------------------------------+
   | Look here first: alerts, then notes, each with file:line    |
   +-------------------------------------------------------------+
                          | write, then check
                          v
   +-------------------------------------------------------------+
   | A text file and a page per case                             |
   | every number checked against myrpg                          |
   +-------------------------------------------------------------+
```

*How partydiff works.* No rule about any game is written anywhere in it: the grouping follows what each step of the engine read.

### The eight cases

| # | Change | What had to be seen at a glance | Where it was |
|---|---|---|---|
| 1 | Gauntlets of the Brawler, a new item given to all four | Pip's rapier: the same, and the branch `FinesseAttack` took | Lines 5 to 7, the first alert |
| 2 | Chain Mail gives 17, not 16 (`armor.yml` line 84) | AC +1 on Borin and Maren; Pip and Ilwen do not change, and why | Lines 10 to 12 |
| 3 | Proficiency starts at 3, not 2 (`base.yml` line 40) | One cause, then the values that read it, folded | Line 5, then one line per character |
| 4 | Frost Spark, copied from Fire Bolt | No number moves; offered by Wizard 1, High Elf and Pact of the Tome; Sorcerer left out; Ilwen's two open choices offer 15, not 14 | Lines 5 to 11 |
| 5 | Circle of the Land with Druid 2 adds 2 cantrips, not 1 | Nobody has it, said loudly; where it is offered; "Bonus Cantrip" still says "one more" | Lines 5 to 9 |
| 6 | `groups: Fighting Styl` (`fighting-styles.yml` line 11), which loads today with no mistake | Borin no longer loads, in the engine's words; Fighter 1 and Champion with Fighter 10 lose Defense; Paladin 2 and Ranger 2 keep it | Lines 5 to 9 |
| 7 | Max Hit Points, an add-only house rule with parts | Borin HP 44 to 60, with both steps that give his first level's die; Pip and Ilwen have it and do not change | Lines 5 to 11 |
| 8 | On `rules/couriers`: River Folk get 2 Charm, not 1 | Runs unchanged on a second game; Wren (Hill Folk) does not change; offered by Base, through Homeland | Lines 5, 6 and 12 |

### Pass or fail, written before building

| Result | Criterion |
|---|---|
| **pass** | **The surprise of each case is in the first 12 text lines and on the first screen of its page.** Every one sits between lines 5 and 12, above the fold. |
| **pass** | **Proficiency, the biggest change, fits in 15 lines or fewer per character.** 26 values and 11 texts move on the party; folded, Borin takes 4 lines, Ilwen 6, Maren 6 and Pip 5. So the per-game sheet question does not need to come back to you. |
| **pass** | **Frost Spark, Circle of the Land and Fighting Styl never print a bare "no change".** Every "no change" says why, and each of these cases starts with an alert. |
| **pass** | **Every number matches `myrpg`.** 58 sheets, before and after, replayed by both: every value, feature, open choice, failed check and load error the same. |
| **pass** | **Under 300 ms once warm.** 112 to 138 ms for D&D, 2 ms for the couriers. It needed full compilation on first call in the prototype's project file; with the default JIT a warm run took 263 to 282 ms. |
| **pass** | **No D&D word in the code, and the couriers case runs unchanged.** `check-words.sh` finds none of its 53 words in 2,451 lines. |

### The screenshots

All at 1440 by 900, on the real `rules/dnd5e` with Borin, Sister Maren, Pip and Ilwen; the last one is `rules/couriers` with Wren.

![1. Gauntlets of the Brawler](proto-01-gauntlets.png)

*1. Gauntlets of the Brawler, given to all four. First alert: Pip's `FinesseAttack` stays 3, because its `if` took the
Dexterity branch, so the rapier gains nothing.*

![1, the cards](proto-02-gauntlets-cards.png)

*1, the cards. One cause each (`MeleeAttack`), then the values and texts that follow it, and the feature added.*

![2. Chain Mail gives 17](proto-03-chain-mail-17.png)

*2. Chain Mail gives 17. Borin and Maren AC +1; Ilwen and Pip share one line, with the reason they do not change.*

![3. Proficiency starts at 3](proto-04-proficiency-3.png)

*3. Proficiency starts at 3. One cause, "moves 26 values and 11 texts on 4 characters", one line per character.*

![3, the cards](proto-05-proficiency-3-cards.png)

*3, the cards. Each character folded under the cause. Pip's Sleight of Hand and Stealth move by 2, from expertise, with no
D&D grouping in the tool.*

![4. Frost Spark](proto-06-frost-spark.png)

*4. Frost Spark. No number moves: nobody has it, where it is offered, the Sorcerer left out next to its look-alike, Ilwen's two
open choices now 15 options.*

![5. Circle of the Land](proto-07-circle-of-the-land.png)

*5. Circle of the Land. A change nobody in the party has, said as an alert, with where it could come from, and the words
"one more" that did not change.*

![6. Fighting Styl](proto-08-fighting-styl.png)

*6. Fighting Styl. A typo that loads fine. Borin no longer loads, in the engine's words; Fighter 1 and Champion with Fighter 10
lose Defense; Paladin 2 and Ranger 2 keep it.*

![7. Max Hit Points](proto-09-max-hit-points.png)

*7. Max Hit Points. Borin 44 to 60 with the whole sum of steps; Ilwen and Pip have the rule and do not change, and why.*

![8. River Folk, on the couriers](proto-10-couriers-river-folk.png)

*8. River Folk, on the couriers. The same program on the second game, unchanged.*

### What it prints

The first lines of case 1, as printed:

```
partydiff 01  Gauntlets of the Brawler: a new item, given to everyone
The change: homebrew/items.yml is new. 1 layer new: Gauntlets of the Brawler. 4 character files add Gauntlets of the Brawler.

LOOK HERE FIRST
! Pip Underbough: FinesseAttack 3, the same, though its rule names MeleeAttack, which moved -1 -> 0.
    Its rule, in Base: Weapon Attacks: if(StrengthMod >= DexterityMod, MeleeAttack, DexterityMod)
    It read StrengthMod -1 and DexterityMod 3, not MeleeAttack. It shows in Rapier: +5 to hit, 1d8+3 piercing damage.
i MeleeAttack (Gauntlets of the Brawler, homebrew/items.yml:7) moves 10 values and 7 texts on 4 characters.
```

And one character of case 3, the biggest change, still in a few lines:

```
-- Ilwen, ilwen.yml ------------------------------------------------------------------------------------------
  Proficiency 2 -> 3       step changed: Base, add 2 -> 3   base.yml:40
    and 8 values that read it: IntelligenceSave 5 -> 6, WisdomSave 3 -> 4, Arcana 5 -> 6, History 5 -> 6,
      Perception 3 -> 4, PassivePerception 13 -> 14, WizardSpellSaveDC 13 -> 14, WizardSpellAttack 5 -> 6
    and 4 texts: Unarmed Strike +1 -> +2 to hit, ...; Spellcasting ... DC is 13 -> 14 and your ... bonus
      is 5 -> 6. You know ...; Quarterstaff +1 -> +2 to hit, ...; Quarterstaff in two hands +1 -> +2 to hit, ...
```

### What it taught

- **The best finding was a value that did not move.** The engine keeps what each step read, and `if()` is lazy, so the steps
  show the branch taken. "Its rule names MeleeAttack, which moved, but it read StrengthMod and DexterityMod" explains Pip's
  rapier in one line. Nobody wrote a rule about finesse weapons.
- **Cause first, then what followed, is the whole trick for big changes.** Without it, Proficiency is 26 lines of numbers.
  With it, one line per character in the summary, and 4 to 6 in the card.
- **"No change" needs a reason, and reach gives it.** "Not on the character", next to "it joins a character that has Druid 2
  and Circle of the Land, offered by Druid 2 > Druid Circle", turns an empty report into a useful one.
- **It found a real mistake in a house rule without knowing any rules**: the first hit die counted twice (see the DM).
- **The engine names a source two ways.** A step says `Base: Weapon Attacks`; a feature says `Weapon Attacks`. Easy to trip on;
  the engine could give one name.
- **Speed is the rulebook load**: 35 to 40 ms per rulebook once fully compiled, 60 to 80 ms with .NET's default settings.
  A studio that stays open reads the book once, then only the edited file, and is faster still.

### Decisions taken during the night, and why

| Decision | Why |
|---|---|
| Full compilation on first call, in the prototype's project file only | With the default JIT the warm run was too close to 300 ms. No engine change was needed. |
| A value that held is an alert only when a text of the sheet shows it | The rapier's to-hit, which a player reads, matters more than an inner value. |
| Characters that did not change share one line per reason | "Ilwen and Pip Underbough: no change: Chain Mail is not on the character" keeps case 2's surprise inside 12 lines. |
| Texts compared word by word, a number with its sign as one word | "+6 -> +7 to hit" reads better than a diff that splits "+6". |
| The character cards are a CSS `:target`, not a script | Headless Edge left a blank band when it shot a page scrolled to an anchor. |
| Rendering in PowerShell | From Git Bash, Edge returned at once and wrote the PNG later. `Start-Process -Wait` waits for every Edge process, so none is left running. |
| The look-alike is the existing layer with the most lines in common | It found that Frost Spark misses Sorcerer 1, where Ray of Frost is offered. It picked Ray of Frost over Fire Bolt, the real source; both give the same answer. |

### What is still fake

- The cases are whole copies of the rulebook, made by a script. A studio would compare the working files with the last saved version.
- The party is four files picked by hand. There is no party file.
- Reach reads two private members of the engine by reflection (`Rulebook._layers`, `Character.Stack`).
- What counts as an alert, and the order of "Look here first", was tuned on these 8 cases only. One rule was added during
  the night to keep case 2's surprise inside 12 lines (see the decisions above).
- I wrote the pass or fail, built the tool, and judged it. Nobody else has.
- The look-alike is a count of lines in common: it cannot know what was really copied.
- The pages are static: no editing, no search, no links into the YAML. **No DM has read them yet.**
- Timing is from one machine, in one process, best of 3 warm runs.

**The held-out case to run next.** One change nobody tuned for: pull request #54 of tonight's D&D work (`ce9744e`, the
Cleric and the Druid to level 20), which touches `cleric.yml` and `life-domain.yml` under Sister Maren and
`circle-of-the-land.yml` of case 5. Run partydiff unchanged on its rules before and after, with the four characters, and
read its first 12 lines before you read the diff. If what the diff shows is there, the riskiest idea holds on a case it was
not shaped around; if the diff shows something partydiff buried, that is the next thing to fix.

### How to run it

Branch `feature/rulebook-ide-prototype`, commit `b64c46c`, on top of `0a4f0ac`. Committed, not pushed. The worktree is
`C:\Code\MyRpg\.claude\worktrees\wf_093b99ed-a47-12`. It needs the .NET 10 SDK, PowerShell 7 and Microsoft Edge, which this
machine has.

```
# from Git Bash, in the worktree
cd prototypes/partydiff
./run.sh

# one case alone
dotnet partydiff/bin/Release/net10.0/partydiff.dll cases/03-proficiency-3 out

# where the time goes
dotnet partydiff/bin/Release/net10.0/partydiff.dll --profile cases/03-proficiency-3
```

`run.sh` builds `MyRpg.slnx`, makes the 8 cases, builds partydiff and runs it on every case (`out/*.txt`, `out/*.html`), checks
every sheet against `myrpg` (`out/verify.txt`), runs `check-words.sh`, and renders the PNGs with headless Edge. On that branch
`dotnet build MyRpg.slnx` gives 0 warnings and `dotnet test MyRpg.slnx` passes 1,713 tests. `RESULT.md` beside it has the
evidence for each criterion.

---

## The roadmap: cheapest value first, each step useful alone

Steps 1 to 3 take under a week together and help today's way of working at once: whoever writes rules, you or an agent,
gets a schema, a `myrpg check` that does not crash, and a `myrpg diff` that shows what a pull request did to real characters.
Steps 1 to 8 are about 6 to 9 weeks of full-time work.

*Changed after review:* the language server now comes before the studio's home (D6), and the home now waits for a step to
know its rule and line, which "every number one click from its line" needs. Each step lists what it needs.

```
  week     1         2         3         4         5         6         7         8         9
           |         |         |         |         |         |         |         |         |
  1        ##                                                                                        three engine fixes, and myrpg check
  2          #                                                                                       a JSON Schema
  3           ####                                                                                   myrpg diff, and a party for the book
  4               ##############                                                                     the index and the language server
  5                             #################                                                    studio: the home, read only
  6                                              ###                                                 the engine reads texts and tables
  7                                                 ###############                                  studio: try a change
  8                                                                ####################              why not
  9                                                                                    ##########    house rules beyond raising a number
```

*Bars use the middle of each estimate, in working days, one after the other. In the page, steps 1 to 3 are yellow: the three
steps that are useful alone within days. If next month is mostly playing, not writing rules, build the index of step 4,
then step 5, then the rest of step 4 (D6).*

| Step | What you get | What it needs | Size |
|---|---|---|---|
| **1. Three engine fixes, and `myrpg check`** | No stack trace on a half-typed file; mistakes carry their file, line and column; a character's stack is public. `myrpg check rules/dnd5e characters/dnd5e` reads the book and its characters and prints the first mistake in the engine's words, or that there is none, with an exit code a script can read | The crash fix; `File`, `Line`, `Column` on the mistake; `Character.Stack` public. No decision | ½ to 1 day |
| **2. A JSON Schema** for rule files and character files | In VS Code or Zed, today: a wrong key marked as you type, help on hover for every keyword in the words of `docs/rule-files.md`, keys completed. The spike passed all 48 rule files the book had then (it has 53 now) and caught 8 of 9 typos. A test keeps it in step with the keywords | Nothing in the engine. No decision | ½ to 1 day |
| **3. `myrpg diff`, and a party for the book** | The before and after of every sample character between two versions of the rules, explained by cause; changed layers nobody has; reach gained and lost. For pull requests, engine changes, and the DM in a console. It is partydiff made real | The list of layers made public. One decision: which characters the book keeps (D5) | 1 to 2 days, plus ½ day of characters |
| **4. The index, the language server, and one mistake per file** | In VS Code: the engine's mistakes at their line, F12, Shift F12 and rename by meaning (character files too), hover with a sample character's steps. `myrpg check` lists one mistake per file, for agents and pull requests. In `myrpg diff`: wires added and cut | The index of names with their places; one mistake per file, with the knock-on "no layer" mistakes of a dropped file held back (D11). Unsaved text is copied to a scratch folder and read from there, as the spike did, until step 6 reads texts | Index 1 to 2 days; one mistake per file 1 to 2 days; server and extension 3 to 5 days |
| **5. Studio, slice 1: the home, read only** | `myrpg studio rules/dnd5e characters/dnd5e`: the party, the stack folded, the sheet, the why panel with the branch a formula took, every number one click from its line, `Ctrl K`, "what if" (add a level, compare the options of an open choice), and the before and after of every save made in any editor. "Did not apply" comes with step 8 | Step 1; the index of step 4; a step keeps its rule and the line it was written on. Decisions D1, D7 | 1 to 2 weeks, plus about a day of engine |
| **6. The engine reads texts and tables** | Unsaved texts and a table folder on top of a book; lists of layers, groups and values; reach in public | `Rulebook.Load` from texts; the lists; reach; the console reads `table.yml`. Decision D4 | 1 to 2 days |
| **7. Studio, slice 2: try a change** | The table folder; an editor on a table file; "New layer like this one" from a grid of a group; "Give it to"; "Raise it at this table"; the party live as you type; where it shows up; the engine's mistake at its line with the last good sheet greyed; the four notes | Step 6. Decisions D8, D10 | 1 to 2 weeks |
| **8. Why not** | "Did not apply, because..." in the trace; a check worked out part by part; why a choice is still open ("you have Bless already: Life Domain with Cleric 1 brings it") | The rules that gave nothing; the formula of a check; a reason per pick that does not fit. Decision D12 | About 1 week of engine, 1 week of studio |
| **9. House rules beyond raising a number** | The DM lowers a number or rewords a feature the book wrote, from the table, in YAML the console reads | The keyword of D3, option E, after its design pass | A design pass, then 2 to 4 days |
| **Later** | Every mistake at once; a sheet that survives a mistake; stand-ins; ladders pinned as tests; a pass inspector; the ladder of a class; the engine in a page for players; a single-file download | | Once the rest is used |

Every engine item is about files, places, mistakes and steps. None brings D&D into C#, and all are additive.

---

## Open questions

For you, roughly in the order they are needed.

1. **The shape.** Does the studio open on the party, with the author staying in VS Code (D1, D2)? This is the one to answer first.
2. **Next month: mostly writing rules, or mostly playing?** The evidence says writing, so the language server now comes
   before the studio's home (D6). Say so if it is playing: the index comes first, then the home, then the language server.
3. **The book's party.** Which ten or so characters should live in `characters/dnd5e` (D5)? My lean: every class at a level
   where its subclass has joined, a finesse fighter, a multiclass. Step 3 needs this.
4. **A real DM.** Can a DM who has never seen YAML write the nine lines of the gauntlets? No night can answer it; it needs a
   real DM in front of step 7. Who could that be?
5. **House rules (D3).** Raising a number works today, with `with:` and a table layer named in `base:`. Does that read well
   enough to you? Should `table.yml` list what every character of the table gets (option D)? For lowering a number or
   rewording a feature a new keyword is needed, and its shape must not read like `with:`.
6. **The held-out case.** Will you read partydiff's first 12 lines on pull request #54 (`ce9744e`) before its diff, as the
   test nobody tuned for?
7. **One name for a source.** A step says `Base: Weapon Attacks`, a feature says `Weapon Attacks`. Should the engine give one
   name? It is small and game-neutral, and could ride with step 1.
8. **Players.** Is a read-only link for players (the engine in the browser, 3.1 MB) worth building, and when?
9. **The book's version.** When tables are shared outside this repository, how does a table name the version of the book it
   plays (D4)?

---

## Where everything is

Everything this report points to is in this one folder, `report/`, so it can be kept, committed or shared as one piece.
`extras/README.md` lists it again.

- **This report**: `report.md`, and the same as a page, `index.html`, with its pictures beside it. The page loads nothing
  from the internet.
- **The prototype**, durable: branch `feature/rulebook-ide-prototype`, commit `b64c46c`, folder `prototypes/partydiff` with
  `README.md`, `RESULT.md` and `out/`. Worktree: `C:\Code\MyRpg\.claude\worktrees\wf_093b99ed-a47-12`.
- **`extras/direction.md`**: the long version of the direction, written before the prototype.
- **`extras/research/`**: `people.md` (the 20 stories), `prior-art.md` (with sources), `engine.md`, `tech.md`, and the
  spikes in `extras/research/spikes`: the JSON Schema (`schema`, which step 2 builds on), the language server (`lsp`), the
  local web app (`webapp`, with the run steps above), the engine in the browser (`wasm`), the YAML write-back test
  (`roundtrip`), the CodeMirror entry and its bundle (`cm-entry`), and the copy of the engine they build on
  (`engine-copy`). Build output and downloaded npm packages are left out; `dotnet build` and `npm install` bring them back.
- **`extras/concepts/`**: `sheet-first`, `editor-first`, `map-first`, each with `concept.md` and its mockup pages.
- **`extras/mockups/`**: the two pages of the direction, drawn after review.
- **`extras/house-rule-test/`**: the two house rule files of D3 and the party that tried them, with how to run them.
- **`extras/prototype-notes.md`**, and the last full run of partydiff in `extras/run-log.txt`.

**This folder is not safe yet.** It sits in the session's scratch folder,
`C:/Users/daddi/AppData/Local/Temp/claude/s/352875575728/scratchpad/ide/report/`, which a reboot or a clean-up can clear.
I did not commit it: tonight's rule was to change no file in the repository after the prototype's own commit. To keep it
beside the prototype, from Git Bash:

```
cd /c/Code/MyRpg/.claude/worktrees/wf_093b99ed-a47-12
cp -r /c/Users/daddi/AppData/Local/Temp/claude/s/352875575728/scratchpad/ide/report prototypes/ide-report
git add prototypes/ide-report
git commit -m "Add the rulebook studio research report"
```

It is about 19 MB, most of it the concepts' work folders; the report and its pictures alone are about 5 MB.

---

Written overnight for MyRpg, 16 December 2026, and revised after a review the same night. Every number comes from
`rules/dnd5e` at `0a4f0ac`, checked again on `main` at `ab108e3`, from the console program `myrpg`, or from the last run of
partydiff. No file of the engine changed; the prototype is committed on its own branch and was not pushed.
