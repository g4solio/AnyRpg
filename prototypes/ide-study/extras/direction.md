# The rulebook studio: the direction

The research looked at people, prior art, the engine and the technology. Three concepts were drawn
(sheet first, editor first, map first), and three judges scored them. This page puts it all together:
the direction I recommend, the decisions that are yours, where the DM fits, a roadmap, and a prototype
for the riskiest idea.

Every name, number and line of YAML is real: `rules/dnd5e` on this branch (53 files, 8,542 lines),
the console program, and the runs of the research and the concepts in the scratch folder.
Nothing in `C:\Code\MyRpg` was changed.

## In one screen

- **The studio's home is the party, not a file and not a map.** You open a few characters, click a number
  to see why it is what it is, try a change, and see before and after on every character. That is sheet first,
  the winner of two judges out of three.
- **The author keeps typing in VS Code.** A language server gives VS Code (or Zed) the engine's mistakes
  at their line, go to definition, references and rename by meaning. That is the spine of editor first.
  The studio never rebuilds an editor around it.
- **One core, two doors, one answer.** Both doors, and the console, run the same code in `MyRpg.Rules`.
  A sheet in the studio is the sheet `myrpg` prints. Nothing is drawn by a second engine.
- **Two ideas are grafted on.** From map first: *reach*, "where will my new thing show up?", as a list.
  From editor first: the engine's *mistakes* kept apart from the studio's *notes* (it loads, and it is probably wrong).
- **The DM makes homebrew in a table folder read on top of the book**, and never edits the author's files.
  Changing a number the book wrote is the one decision that needs a new keyword: I recommend putting it in the
  rule files, where the console can read it too, not in a format only the studio knows.
- **Cheapest value first.** Three small engine fixes, a JSON Schema and `myrpg diff` take under a week together
  and are useful alone. The studio comes after, in slices.
- **The riskiest idea** is the one the whole home stands on: that a before-and-after of whole sheets,
  explained by its cause and with no layout designed per game, is readable for any change, big or small,
  numbers or words. A one-night prototype tests it on eight real cases.

## Contents

1. [The direction in pictures](#1-the-direction-in-pictures)
2. [Why this direction](#2-why-this-direction)
3. [Your ideas: which hold, which I challenge](#3-your-ideas-which-hold-which-i-challenge)
4. [Where the DM tweaks and makes homebrew, and what keeps it safe](#4-where-the-dm-tweaks-and-makes-homebrew-and-what-keeps-it-safe)
5. [Decisions for you](#5-decisions-for-you)
6. [Roadmap, cheapest value first](#6-roadmap-cheapest-value-first)
7. [The prototype for one night](#7-the-prototype-for-one-night)
8. [Risks to watch](#8-risks-to-watch)
9. [Sources](#9-sources)

---

## 1. The direction in pictures

### One core, two doors

```
   rules/dnd5e/                     the author's book. Read only from a table.
   characters/dnd5e/                the book's sample characters: the author's party, the tests' corpus
   tables/friday/                   a DM's table:
     rules/                           the table's own rule files, read after the book's
     party/                           the table's characters
              \                          /
               \                        /
        +--------------------------------------------------+
        |  THE CORE, in MyRpg.Rules (no D&D in it)         |
        |  read folders and unsaved texts; mistakes with   |
        |  their place; the index of every name; reach;    |
        |  replay a party and compare the sheets           |
        +--------------------------------------------------+
          /                       |                        \
   THE AUTHOR'S DOOR        THE CONSOLE                THE STUDIO
   VS Code or Zed,          myrpg        a sheet       myrpg studio: a page in the browser
   with the language        myrpg check  every mistake  home: the party and its sheets
   server: type, F12,       myrpg diff   before/after   why a number is what it is
   Shift F12, F2 rename                  for a pull     try a change, on copies
                                         request        where it shows up
```

The author lives in the left door and glances at the right one. The DM lives in the right door and never needs
the left one. The player gets a slice of the right one: a sheet and its "why". A pull request gets the middle one.

### The studio's home (sheet first, unchanged)

Borin Flintbeard, the sample fighter, with `AC 17` clicked. The sheet is printed the way the console prints it:
which values a game's sheet should show is the per-game question you set aside, and it stays set aside.

```
+------------------------------------------------------------------------------------------------------+
| MyRpg Studio   friday > Borin Flintbeard           [ Go to a value, a layer, a group   Ctrl K ]      |
+--------------------------+--------------------------------------------+------------------------------+
| PARTY                    | Borin Flintbeard          1 choice open    | WHY   AC 17                  |
| > Borin Flintbeard       |                                            | + add 16   Base   base.yml:54|
|   Sister Maren           | Values 101  [changed] [in this trace] [all]|     AC: ArmorBase            |
|   Pip Underbough         |  Level 4    Strength 18   AC 17   HP 44 ...|   ArmorBase 16: the best wins|
|   Ilwen                  |                                            |   v at least 16  Chain Mail  |
| LAYERS ON BORIN  22      | Features 18                                |       armor.yml:84     wins  |
| * Base                   |  Unarmed Strike  +6 to hit, 5 bludgeoning  |   x at least 11  Base        |
|   > Weapon Attacks       |  Defense         +1 to AC while ...        |       did not apply:         |
|   + Fighter as first cl. |  ...                                       |       WearingArmor == 0 is   |
| * Fighter 1 ... 4        | Still to choose                            |       false (1, Chain Mail)  |
|   + Defense Fighting St. |  Skills, for Fighter as first class: 2 of 8| + add 1   Fighter 1: Defense |
| * Dwarf  + Hill Dwarf    |                                            |   16 + 1 = 17                |
| * Chain Mail             |                                            | IN THE RULES: 16 layers give |
|  (never draggable: the   |                                            | ArmorBase; Borin has 2       |
|   order changes no number)                                            | [Open in VS Code] [Try a change]
+--------------------------+--------------------------------------------+------------------------------+
   *  added by the player    +  picked for a choice    >  brought by a layer
```

### Trying a change, with the two grafts

The DM copies Fire Bolt into a cantrip of their own. Nothing is saved yet. The middle column is the graft from
map first (reach); the notes under it are the graft from editor first. All numbers are the console's,
run on a copy of the rules with this file in it (map first's `data/dnd5e-home`).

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
|  5 about:                        |                        warlock.yml:271 Borin    no change       |
|  6   School: Evocation           | Not like Fire Bolt any more:        | Sister Maren  no change     |
|  ...                             |  Sorcerer 1  Cantrips  not offered  | Pip           no change     |
|  8   Range: 60 feet              |  [ Put it in Sorcerer Cantrip too ] |                             |
| 11 features:                     |-------------------------------------| Words only: no number moves.|
| 12   Frost Spark: A creature in  | NOTES (it loads; worth a look)      | Whether 1d6 cold is fair is |
|      range makes a Constitution  |  i words only: no rule reads it     | yours to judge.             |
|      saving throw ...            |  MISTAKES (the engine's words)  0   |                             |
+----------------------------------+-------------------------------------+-----------------------------+
```

The YAML on the left is the real file the DM keeps, as a person would write it:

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
  Frost Spark: A creature in range makes a Constitution saving throw. On a failure it takes {CantripDice}d6 cold damage, and its speed drops by 10 feet until the start of your next turn.
```

The High Elf is the surprise: a race offers the wizard list. It is right by the book, and a DM rarely thinks of it.
Sheet first alone answered this with "nobody in the party is offered it", which reads like a no.

---

## 2. Why this direction

### How the judges scored

Three judges, three lenses: the people who use it, the engineering, and how it carries to other games,
a bigger rulebook and shared homebrew.

| Concept | People | Engineering | Other games, scale, sharing | Total |
|---|---|---|---|---|
| **Sheet first**: the character is the home | **8** | **8** | 6 | **22** |
| Editor first: the YAML is the home | 7 | 6.5 | **8** | 21.5 |
| Map first: the rulebook as a map | 5 | 3.5 | 4 | 12.5 |

Sheet first and editor first are close. They are close because they are not really rivals:
editor first is at its best in VS Code, where the author types, and sheet first is at its best in the studio, where
everyone else comes. The direction takes each where it is strongest.

### Why the party is the home of the studio

- **It is fast at four of the DM's five common jobs**, and the easiest to learn: every DM already reads a character sheet.
  The jobs: "why is this number what it is", "what does this change do to my party", "tweak a number", "explain a number
  to a player". The fifth, "where will my new thing show up", is the one reach fixes.
- **"Show what changed on real characters" was the most needed thing in the research**: 8 of the 20 stories.
- **It catches surprises before the table does.** Real examples from the concept runs:
  the Gauntlets of the Brawler give Pip nothing on his rapier, because `FinesseAttack` took Dexterity and the +1 rides on `MeleeAttack`;
  the "whole hit die" house rule counts the first level twice; it forgets Pip, a rogue, entirely.
- **It is the cheapest to first value.** Its first slice runs on today's public API plus a public `Character.Stack`.
  Replaying a character takes 3.5 ms and reading the whole rulebook again 45 ms (measured tonight on this branch),
  so "read everything again after each pause in typing" holds with room to spare.
- **It gives one author job no other concept gives: checking a class against the book.** A table of worked-out values,
  level by level, is what `ClericTests.Table` is today, written by hand.

### Why the author's door is VS Code, not the studio

- The author already lives in a text editor with git, search and themes. A JSON Schema gives VS Code the keywords
  in half a day; a language server gives it the engine's mistakes, F12, references and rename in about a week on the core.
- The alternative, an editor shell in the browser (tabs, panels, peek, rename preview), is 5 to 9 weeks of work
  that ends as a worse VS Code. The studio keeps one small editor for a table file, and an "Open in VS Code" button.
- The third judge scored editor first highest for one reason: the text of the rule files is what carries to other games,
  to a book ten times bigger, and to sharing. This direction keeps that spine whole. The disagreement was only about
  which screen the studio opens on, and you framed the studio as the DM's place.

### Why the map is not the home

- **It scales worst, and the growth already happened.** Overnight the book went from 299 written layers to 545,
  and the engine's from 544 to 790. Almost all of it is spells: 309 of the 320 layers in `spells/` change no number.
  A map draws those as rows of chips that look the same. A table says more.
- **It is the most to learn and the most to build**: ladders, trays, sockets, six wire colours, zoom stops, lenses,
  five gestures; 6 to 8 weeks of custom drawing, plus a list that says the same thing for keyboard and screen-reader users.
- **A level shows what it writes, not what it changes.** `Cleric 3` writes only `requires` and `adds_to`, so a map draws
  it nearly empty, yet taking it moves nine numbers on Sister Maren.
- **Its best pieces are queries, not pictures.** Reach, "a group nothing offers", and "wires added and cut between two
  versions" all come out of the same index of names. They become lists in the studio and lines in `myrpg diff`.

### What the two grafts fix

| Graft | From | Fixes | Example |
|---|---|---|---|
| **Reach**, shown by itself in "Try a change" | map first | sheet first's weakest DM job: "where will my new thing show up" | Frost Spark: Wizard 1, High Elf, Pact of the Tome; no longer Sorcerer 1 |
| **Reach, turned round**, in `myrpg diff` | map first | the silent typo a sheet diff misses when nobody in the party holds the layer | `groups: Fighting Styl` loads today, and Defense Fighting Style leaves Fighter 1's choice |
| **Mistakes apart from notes** | editor first | the DM's copy mistakes a party diff misses | a homebrew weapon without `Weapons: 1`, when all 37 weapons of the book have it |

Reach costs the engine little: it already works it out, privately, to refuse a saved pick no choice could offer
(`Rulebook.CanOffer`, through the public `Choice.Widened`). Exposing it adds no new meaning to the engine.

### Before and after, for two everyday jobs

**The DM: "+1 to hit with melee weapons, for Borin."**

```
  today                                            with the direction
  -----                                            ------------------
  copy the rules folder, write items.yml           Try a change > New layer like Shield
  add the layer to three character files           type one line: MeleeAttack: { add: 1 }
  run myrpg three times, compare by eye            the party, before and after, on copies:
  miss that Pip's rapier does not move               Borin  Unarmed Strike +6 -> +7
                                                     Maren  Mace +4 -> +5
                                                     Pip    Rapier +5, the same  <- why: FinesseAttack took
                                                                                    DexterityMod, -1 >= 3 no
                                                   Save, and give it to Borin: one line in borin.yml
```

**The author: rename the group `Fighting Style` to `Combat Style`.**

```
  today                                            with the direction
  -----                                            ------------------
  find "Fighting Style": 30 lines, 5 kinds of name F2 on the group in VS Code: 8 lines in 3 files
  change the group lines, run myrpg                 22 lines that spell the same words and mean
  classes\champion.yml, line 28: ... no layer       something else stay as they are
  fix, run again: classes\fighter.yml, line 46     the party is replayed before anything is written:
  a sample character breaks outside the folder,      Borin loads, unchanged (he answers the choice,
  and nobody sees it                                 not the group)
                                                   the pull request gets myrpg diff: no sheet moved
```

---

## 3. Your ideas: which hold, which I challenge

| Your idea | Verdict | Why | What it becomes |
|---|---|---|---|
| An IDE, an environment to see, change, build and debug a rulebook | **Holds, reshaped** | The parts of an IDE that are about text (typing, F12, rename) already exist in VS Code; the parts about rules (why, what changed, where it shows up) exist nowhere | A studio for rules, plus a borrowed IDE for text. One core under both |
| "A more layered, blockish way to see the big picture" | **Challenged** | "The big picture" is three different pictures: the map of the book (how is it wired?), the stack of a character (how is she built?), the tree of a number (where does 18 come from?). Blocks lie in four places in this engine (below). A block map of the whole book scored lowest with all three judges | The true layered picture is a character's stack: 22 to 50 rows, small, never draggable. The book is shown from one thing you picked: reach, references, a table of a group, a ladder of levels |
| "Go down to the single YAML if necessary" | **Holds for the DM, reversed for the author** | For the author the YAML is home, not the bottom: formulas, prose and comments read best as text. For the DM the YAML is one click from any number, never the start. The player never needs it | "Every number is one click from its line" |
| A linter | **Holds, but it is mostly built** | The engine is already a strict linter with good messages. What is missing: no crash on half-typed YAML, the place as data, more than one mistake per run. And a second kind: notes for what loads fine and is probably wrong | The engine's mistakes in its own words, plus a few notes that come from the book's own patterns, never from D&D |
| Search | **Holds, as search by meaning** | Plain text search is free in any editor. "Fighting Style" is 30 lines naming 5 different things; only search by meaning tells them apart | `Ctrl K` in the studio, `Ctrl P` and Shift F12 in VS Code |
| References | **Holds, the strongest of the three** | 7 of the 20 stories are reference questions: who gives `ArmorBase`, who offers Bless, what a rename touches | References in both doors; reach is references two hops deep |
| "The place where the DM tweaks stuff and creates new rules and items" | **Holds for creating; tweaking needs one decision** | Creating is add-only: a layer joins a group and every choice that offers the group offers it, with no file of the author touched. Changing a number the author wrote is a fork today | The table folder, and decision D3 |

What none of the ideas named, and what matters most: **the before and after on real characters.**
It answers "what does this change?", which a DM, a player at level-up, a reviewer of a pull request and an engine
developer all ask. It is the centre of the studio, and of `myrpg diff`.

### The four places where blocks lie

```
  1. Order     a pile of blocks says "the top one wins"     the engine: every add, then every at_least,
                                                            then every at_most; the order changes no number
  2. Flow      arrows Base -> race -> class -> sheet         the engine: passes until nothing changes; the Monk's
               say "one pass, left to right"                 AC follows Wisdom even when an item raises it later
  3. at_least  bars that add up to ArmorBase                 the best one that applies wins; the others lose
  4. Words     a "Longsword line" block invites "2d6 fire"   the line is one text the weapon owns; another layer
                                                            can raise the 5 values it reads, and nothing else
```

So no view of the studio is ever drag-to-reorder, the trace shows winners and losers instead of sums,
and a feature shows its hooks (the values its formulas read) instead of a socket to plug things into.

---

## 4. Where the DM tweaks and makes homebrew, and what keeps it safe

### The table folder

```
tables/friday/
  table.yml                  says which book this table plays                (decision D4)
  rules/                     the table's own rule files, read after the book's
    items.yml                  Gauntlets of the Brawler
    spells.yml                 Frost Spark
    house-rules.yml            what this table plays differently              (decision D3)
  party/
    borin.yml  maren.yml  pip.yml  ilwen.yml
```

The table's rule files are rule files like any other: git diffs them, a pull request shows them, the console reads them.
A table can be zipped and shared, and it stays plain YAML.

### Creating: add-only, works with today's keywords

Most homebrew is a new layer: an item, a spell, a feat, a fighting style. Groups wire it in.
The DM's first button is **New layer like this one**: a copy of a close layer, renamed, appended to a table file.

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

Before Save, the studio shows the party on copies, the reach, and the notes. After Save, **Give it to** adds one line
under `layers:` in the chosen character's file. Nothing else changes.

### Tweaking: changing a number the book wrote

"At our table, chain mail gives 17." The 16 is the author's, at `equipment/armor.yml`, line 84.
Today there are only two ways, and neither is good: edit the author's file (a fork, merged by hand at every new version
of the book), or an add-only trick that is easy to get wrong (people.md, D5: the whole hit die counted twice at level 1).

This is decision D3, laid out with its options below. In short: I recommend a keyword in the rule files, designed in its own
pass the way `adds_to` was, because the YAML that reads easiest wins, and because a format only the studio knows would make the
studio and the console print different sheets for the same table. Until then the studio supports add-only homebrew, and says
plainly when a tweak needs the book's file.

### What keeps it safe

1. **The book is read only from a table.** The studio opened on a table never writes into `rules/dnd5e`.
   The author edits the book from VS Code, or from the studio opened on the book itself.
2. **Nothing is saved until Save.** "Trying a change" is a banner, the whole time.
3. **Before Save, the party.** Every character is replayed on copies; their files change only on "Give it to".
   A character that does not change is listed as *no change*, so a change that reaches nobody is the loudest line on the screen,
   and reach then says who could get it.
4. **The tool writes text at one known place, and nowhere else.** A new layer is appended at the end of a table file.
   "Give it to" adds one line under `layers:`. A rename changes the letters of the name and nothing around it.
   No file is ever read into a YAML library and written back: through YamlDotNet `base.yml` keeps 0 of its 22 comment lines,
   and the JavaScript `yaml` library, which keeps comments, still rewrote lines nobody edited in `races/dwarf.yml`
   to change one number (28 lines, or 2 with its best settings).
5. **No tool marks in rule files.** A plain sentence a person would write is fine ("Copied from Fire Bolt, then changed").
   A note the DM silences is silenced in the studio's own settings, never with a `# studio:` comment in the YAML.
6. **No studio-only format.** Whatever changes a sheet is in a rule file or a character file, so `myrpg` prints what the
   studio shows. That is the reason behind the lean of D3.
7. **Mistakes are the engine's words.** The studio adds a way out ("Did you mean DexterityMod?"), never a second set of rules.
8. **Nothing can be dragged into an order**, because the order changes no number.
9. **Undo.** The editor's undo while trying; a History tab with the before and after of every save made in the session;
   git for the long run, if the table folder is a repository.

---

## 5. Decisions for you

The first five shape the first steps. The others have a lean, so nothing waits on them.

### D1. What does the studio open on?

| | For | Against |
|---|---|---|
| **The party and its sheets** (sheet first) | The DM and the player start there; every DM can read a sheet; "what changed" is the centre | A character shows only its own layers; questions about the whole book go through reach and references |
| The YAML of a file (editor first) | The author's natural place | The DM starts at a file tree; the screen is crowded; VS Code already does it better |
| A map of the book (map first) | Both ends of every wire on one screen | The most to learn and to build; scales worst; numbers go to a drawer |

**Lean: the party.** The YAML home exists already: it is VS Code with the language server.

### D2. Build our own editor, or borrow one?

| | For | Against |
|---|---|---|
| Our own editor shell in the studio | One product | 5 to 9 weeks to rebuild tabs, panels, peek and rename; ends as a worse VS Code |
| VS Code only (schema and language server) | Least to build | No place for the party, the why-tree, the before and after; a DM must install a code editor |
| **Both, on one core**: VS Code for typing, the studio for the rest | Each person in the right place; one set of answers | Two front doors to keep; the studio must resist growing editor features |

**Lean: both.** The studio keeps one plain editor for a table file and "Open in VS Code"; rename, find and replace stay in VS Code.

### D3. How does a table change what the book wrote?

| | For | Against |
|---|---|---|
| A. Edit the book's file | Nothing new | A fork: every new version of the book is merged by hand, and nobody can tell the table's rules from the book's |
| B. A patch the studio keeps (old line, new line, applied when the rules are read) | Works with no engine change; listed in one place | A format outside the rule files: the console cannot read it, so `myrpg` and the studio print different sheets; it stops applying when the author changes the same line; a table cannot be shared as plain rule files |
| **C. A keyword in the rule files** | Readable YAML, in the table's folder; the console, git and the pull request all see it; the trace can say "17, Friday House Rules, in place of 16" | Engine work and a new idea in the docs; "where does this number come from" gets one more case to explain |

**Lean: C**, designed in its own pass with two or three shapes tried on real files, the YAML that reads easiest winning.
Two shapes to start from, on two real house rules:

```yaml
# C1: one document lists what the table plays differently, layer by layer.
name: Friday House Rules
changes:
  Chain Mail:
    sheet:
      ArmorBase: { at_least: 17 }          # the book says 16
  Circle of the Land with Druid 2:
    sheet:
      DruidCantrips: { add: 2 }            # the book says 1
    features:
      Bonus Cantrip: You know two more druid cantrips. They are counted with your cantrips.
```

```yaml
# C2: one small document per changed layer, named for the table.
name: Chain Mail at our table
changes: Chain Mail
sheet:
  ArmorBase: { at_least: 17 }
```

Questions the design pass has to answer: does a line for a value the layer already gives replace it, and a new value add to it?
Can it reach a level (`Cleric 1`) and a part (`Circle of the Land with Druid 2`)? Does it apply to every character of the table
without being added to each? That last one matters on its own: today a table-wide rule ("Rules a table plays by") has to be
added to every character file. One keyword could cover both needs, for instance `changes: { Base: { brings: Max Hit Points } }`.

### D4. Where does a table live, and how does it name its book?

| | For | Against |
|---|---|---|
| In the book's folder, `rules/dnd5e/homebrew/` | Works today: the engine reads subfolders | The book and the table are mixed; an update of the book has to step around it; one book cannot serve two tables |
| The command line lists the folders, `myrpg rules/dnd5e tables/friday/rules borin.yml` | No new file | Every command repeats it; easy to forget the table and print a sheet without its homebrew |
| **A table folder with a one-line `table.yml` that names its book** | `myrpg tables/friday party/borin.yml` and `myrpg studio tables/friday` both just work; one book, many tables | One more small file to document |

**Lean: the table folder with `table.yml`.** A path to the book is enough for now:

```yaml
# tables/friday/table.yml
book: ../../rules/dnd5e
```

Naming the book's *version* (a commit, or a version the book declares) matters once tables are shared outside this repository.
Decide it then; reach turned round already tells a table which of its names a new version of the book renamed or cut.

### D5. Who keeps the sample characters, and how many?

| | For | Against |
|---|---|---|
| Only the DM's party | Real characters | A change to the Druid is invisible on a party of a fighter, a cleric and a rogue |
| Throwaway stand-ins the tool builds around a changed layer | Covers anything, on demand | Heuristic code, proven on two cases; borrows typed-in values; one more idea to explain |
| **A small party kept with the book, `characters/dnd5e/`, plus each table's own** | Covers the book once, for the author, the tests, `myrpg diff` and the studio alike | Someone writes 8 to 12 character files, and renames must fix them (the language server does) |

**Lean: grow `characters/dnd5e` from 1 character to about 10**, chosen so every class appears at a level where its subclass has
joined, with a finesse fighter and a multiclass among them. Stand-ins come later, only if reach and this party leave gaps in practice.

### Smaller decisions, with my lean

| # | Decision | Options | Lean |
|---|---|---|---|
| D6 | After the cheap steps, which door first? | The studio's home, or the language server | The studio's home: seeing and debugging is what you asked for, and the schema covers basic typing meanwhile. **Swap them if next month is mostly writing rules** |
| D7 | What is the studio built with? | Local web app, desktop app, VS Code webviews, the engine in the browser (WebAssembly) | A local web app, `myrpg studio`: ASP.NET Core minimal API on the engine, plain JavaScript, CodeMirror bundled once (139 KB). WebAssembly later, for a link players can open |
| D8 | What may the studio write? | Views only; text edits at a span; block gestures; forms | Text edits at a span: a table file, "New layer like this", "Give it to". Forms maybe later for the three commonest things, always with "Open as YAML" |
| D9 | How is the sheet laid out on the home screen? | As the console prints it, with filters; a layout per game | As the console prints it, with filters (changed, in this trace, pinned). The per-game question stays set aside unless the prototype says the diff cannot be read without it |
| D10 | Which notes, and where are they silenced? | Many opinions; a few patterns | Four notes from the book's own patterns: a layer unlike all its siblings, a group one layer joins and nothing offers, a level that does not require the one before when all others do, "words only". Silenced in the studio's settings |
| D11 | Every mistake at once? | One per run (today); one per file; all | One per file first: almost free once each file is read on its own. All at once later (2 to 4 days, it changes how the loader fails) |
| D12 | Should the engine keep the rules that did not apply? | No; yes | Yes, in step 8: "why is Borin not slowed by his chain mail?" has no answer today, and it is game-neutral |
| D13 | A picture of the book? | A whole map; small pictures around one thing; none | No whole map. Lists first; a ladder of a layer's levels with the parts that wait for them, later, if checking wiring by eye stays slow |
| D14 | How does a DM who is not you get it? | `dotnet tool install`; one 50 MB file; a hosted page | The dotnet tool for you; a single file when a second DM appears (Windows will warn about an unsigned file) |

---

## 6. Roadmap, cheapest value first

Each step is useful on its own. Engine numbers refer to the table in `research/engine.md`, section 5.
Every engine item is about files, places, mistakes and steps: none brings D&D into C#, and all are additive.

| Step | What you get | What the engine needs | Size |
|---|---|---|---|
| **1. Three engine fixes** | No stack trace on a half-typed file (a live bug: an unclosed `[` followed by a line crashes the loader); mistakes carry their file, line and column; a character's stack is public | #1 the crash fix, #2 `File`, `Line`, `Column` on the mistake, #4 `Character.Stack` public | ½ to 1 day |
| **2. A JSON Schema** for rule files and character files | In VS Code or Zed, today: a wrong key is marked as you type, every keyword has its help on hover in the words of `docs/rule-files.md`, keys complete. The spike passed all 48 rule files and caught 8 of 9 typos. A test keeps it in step with the keywords | none | ½ to 1 day |
| **3. `myrpg diff`, and a party for the book** | The before and after of every sample character between two versions of the rules, explained by cause; changed layers nobody has; reach gained and lost. For pull requests, engine changes and the DM in a console. It is the harness the studio shows | the list of layers made public (the first hour of #3), for reach; the rest is the public API | 1 to 2 days, plus ½ day of characters |
| **4. Studio, slice 1: the home, read only** | `myrpg studio rules/dnd5e characters/dnd5e`: the party, the stack, the sheet, the why-tree (with the branch a formula took), "what if" (add a level, compare the options of an open choice), and the before and after of every save, made in any editor | step 1 | 1 to 2 weeks |
| **5. The engine reads texts and tables** | Unsaved texts and a table folder on top of a book; a step knows its rule and line; lists of layers, groups and values; reach in public | #6 `Rulebook.Load(files)`, #7 a step keeps its rule, #3 lists and `WhereIs`, reach; the console reads `table.yml` (D4) | 2 to 3 days |
| **6. Studio, slice 2: try a change** | The table folder; an editor on a table file; "New layer like this"; "Give it to"; the party live as you type; "where it shows up"; the peek at a step's line; the engine's mistake at its line with the last good sheet greyed; the four notes | step 5 | 1 to 2 weeks |
| **7. The index and the language server** | In VS Code: the engine's mistakes at their line, F12, Shift F12 by meaning, rename by meaning (character files too), hover with a sample character's steps. In the studio: `Ctrl K` and "in the rules". In `myrpg diff`: wires added and cut | #9 and #10 the index with places, one mistake per file | index 1 to 2 days; server and extension 3 to 5 days |
| **8. Why not** | "Did not apply, because..." in the trace; a check worked out part by part; why a choice is still open ("you have Bless already: Life Domain with Cleric 1 brings it") | #12 the rules that gave nothing, #16 the formula of a check, #5 a public way to read a sheet, a reason per pick that does not fit | about 1 week of engine, 1 week of studio |
| **9. House rules in the rule files** | The DM changes a number the book wrote, from the table, in YAML the console reads | the keyword of D3, after its design pass | a design pass, then 2 to 4 days |
| Later, once the rest is used | Every mistake at once (#11); a sheet that survives a mistake (#13); stand-ins; ladders pinned as tests; the pass inspector (#14); a ladder picture; the engine in a page for players; a single-file download | | |

Steps 1 to 3 together are under a week, and each one helps you tonight's way of working too: agents writing rules get
a schema, a `myrpg check` that does not crash, and a `myrpg diff` that shows what their pull request did to real characters.
Steps 1 to 8 are about 6 to 9 weeks of full-time work.

```
  week  1        2  3        4        5  6        7  8        9 ...
        [1][2][3][ 4: home ][5][ 6: try a change ][ 7: LSP ][ 8: why not ][ 9 ]
        \_______/
        useful alone, in days
```

---

## 7. The prototype for one night

### The riskiest idea

> A game-neutral before and after of whole sheets on a party, explained by its cause and helped by reach,
> is enough for a DM to judge any change, without anyone designing a sheet layout for the game.

It is the riskiest because the whole home stands on it, and because every worry the judges raised meets there:

- **Big changes may drown.** Change `Proficiency` and some thirty values move on every character.
- **Words-only changes move nothing.** 309 of the 320 layers in `spells/` change no number of their own.
- **A change nobody in the party has shows nothing**, and "no change" reads like "no effect".
- **A flat list of 101 values may not be readable**, which would pull the set-aside layout question back onto the table.

The rest of the roadmap is known engineering: the spikes already ran a language server, a local web app and the engine in a browser,
and measured the costs. This one is a question about whether the output reads well, and only real cases answer it.

### What to build tonight

`partydiff`: a throwaway .NET 10 console program in the scratch folder. It references the engine DLLs the repository already built,
as the research probe does, and changes nothing in `C:\Code\MyRpg`. It reaches the one private thing it needs, the list of layers
(for reach), by reflection, as the probe did; the product gets it from step 3 of the roadmap instead. Next to it, one static HTML page per case, rendered to PNG with headless Edge at 1440 by 900.

For a rulebook before and after a change, and a party of four (Borin, Sister Maren, Pip, Ilwen, from the concept runs), it prints:

```
  per character     the values that changed, grouped by cause: first the step that changed (a new step, a step gone,
                    an amount changed), then the values that moved only because they read it, folded with a count;
                    lines of text that changed; features added or gone; checks; open choices whose options changed;
                    "no change" as a line of its own; a file that no longer loads, with the engine's message
  for the rulebook  the layers the change touched that nobody in the party has; for each, the choices that could offer it
                    before and after (reach gained and lost); the words of a changed layer whose numbers moved and whose
                    text did not
```

### The cases, each with the surprise it must show

| # | Change | What must be seen at a glance |
|---|---|---|
| 1 | Gauntlets of the Brawler, a new table item given to everyone | Pip's rapier: the same, and the branch `FinesseAttack` took |
| 2 | Chain Mail gives 17, not 16 (`armor.yml`, line 84) | AC +1 on Borin and Maren; Pip and Ilwen: no change |
| 3 | Proficiency starts at 3, not 2 (`base.yml`, line 40) | The big one: one cause, then "and N values that read Proficiency", folded |
| 4 | Frost Spark, copied from Fire Bolt | No number moves; reach: Wizard 1, High Elf, Pact of the Tome, and Sorcerer 1 lost; Ilwen's two open choices offer 15, not 14 |
| 5 | Circle of the Land with Druid 2 adds 2 cantrips, not 1 | Nobody has it, said loudly; where it is offered (Druid 2, Druid Circle); "Bonus Cantrip" still says "one more" |
| 6 | `groups: Fighting Styl` in `fighting-styles.yml`, line 11 (the rules load with no mistake today) | Borin's file no longer loads, in the engine's words (checked tonight: `fighter.yml, line 27: Fighter 1 does not offer 'Defense Fighting Style' for Fighting Style.`); reach lost: Fighter 1 and Champion with Fighter 10; Paladin 2 and Ranger 2, which name it, still offer it |
| 7 | Max Hit Points, the add-only house rule with parts | Borin HP 44 -> 60, with both lines that give his first level's die in the steps; Pip: no change |
| 8 | On `rules/couriers`: River Folk get 2 Charm, not 1 | Works with no D&D word in the tool; the courier (Hill Folk) does not change; reach: Base, Homeland |

### Pass or fail, written before building

1. In every case, the surprise of the table above is in the first 12 lines of the text and on the first screen of the page.
2. Case 3 fits in 15 lines or fewer per character once folded.
3. Cases 4, 5 and 6 never print a bare "no change" for the change as a whole.
4. Every number matches what `myrpg` prints for the same character on the same rules.
5. Reading both rulebooks, replaying four characters, comparing and computing reach takes under 300 ms once warm.
6. The tool's code holds no D&D word (checked with a search), and case 8 runs unchanged.

If 2 fails, the diff cannot be read without some grouping of values chosen per game. That would bring the set-aside question
back to you with evidence, instead of me designing it. If 1 or 3 fail, the home needs more than a diff, and the roadmap changes before
step 4, not after.

### What it does not do

No editor, no server, no studio shell, no language server, no stand-ins, no engine change, no sheet layout.
It does not test whether a DM who has never seen YAML can write the nine lines of the gauntlets: that needs a real DM in front of
step 6, not a night.

---

## 8. Risks to watch

| Risk | Where it bites | What keeps it small |
|---|---|---|
| The sheet's flat list pulls back the per-game question | The home screen: 101 values for Borin | The console's layout plus filters; the prototype measures it; if it is needed, it comes back to you as a question |
| Big changes make unreadable diffs | Any change to a value many rules read | Grouped by cause, folded with a count; tested by case 3 |
| The studio grows into a worse VS Code | Every request for "just one more editor feature" | A rule: rename, find and replace, tabs live in VS Code; the studio has "Open in VS Code" |
| A second description of the language drifts | The JSON Schema, the notes, hover help | A test checks the schema against `Keywords.cs` and every shipped file; notes come only from the book's patterns; hover reads `docs/rule-files.md` |
| A format only the studio knows | House rules (D3) | Changes live in rule files; the console reads everything the studio reads |
| A party sees only its own layers | A change to a class nobody plays | Reach, "nobody has it" said loudly, and a book party that covers every class (D5) |
| Words-only content | Most of what a book grows by | The studio says "words only" and never shows a green "no conflict": the engine judges numbers, the DM judges words |
| The DM still meets YAML | Step 6 | "New layer like this", hover that explains a value in the author's own comments, the party before Save; a usability test with a real DM before forms are considered |

---

## 9. Sources

- Research: `research/engine.md`, `research/people.md`, `research/prior-art.md`, `research/tech.md` (with its spikes in `research/spikes`).
- Concepts: `concepts/sheet-first/concept.md`, `concepts/editor-first/concept.md`, `concepts/map-first/concept.md`, and their mockups.
- The three judges' scores and verdicts (people, engineering, other games and scale).
- The project at this branch: `README.md`, `docs/rule-files.md`, `rules/dnd5e/README.md`, `rules/dnd5e/base.yml`,
  `classes/cleric.yml`, `classes/life-domain.yml`, `classes/circle-of-the-land.yml`, `equipment/armor.yml`, `equipment/weapons.yml`,
  `spells/cantrips.yml`, `spells/1st-level.yml`, `fighting-styles.yml`, `rules/couriers`, and `src/MyRpg.Core`, `src/MyRpg.Rules`
  (`Rulebook.CanOffer` at line 74, the private `Character.Stack` at line 275, `YamlFile` catching only `YamlException`).
- Counts taken tonight: 53 rule files, 8,542 lines; 320 layers in `spells/`, of which 11 bring `Cantrip Dice` and the other 309 change
  no number of their own. No engine code changed between `6bcab97` and this branch.
