# Map first: the rulebook as a map you zoom into

One of the concepts for the rulebook environment. This one takes the user's first idea as far as it honestly goes:
**the big picture is the home**. You open a rulebook and you see a map of it. You zoom from the whole game to one file,
to one layer, and the YAML of whatever you pick opens beside it. The DM makes and tweaks things on the blocks where that is safe,
and in the YAML everywhere else.

Pictures: [mockup.png](mockup.png) (the main screen: the Cleric, with Sister Maren on it),
[mockup-2.png](mockup-2.png) (the whole game, while a DM makes a new cantrip). Both come from [mockup.html](mockup.html)
(`mockup.html` and `mockup.html#atlas`). Every name, line and number in them is real: the YAML is `rules/dnd5e` at `6bcab97`,
the sheets are what the console prints. The sample characters and the homebrew used are in [data](data) and [work](work).

**A note on the commit.** The research and the pictures measured `6bcab97`: 45 files, 299 layers. During the night the rules task
landed `0a4f0ac`, which adds the 246 spells of levels 2 to 9: now 53 files and 545 layers, and the lines of `cleric.yml` after line 46
move down by one. On the map that commit is a good test of the idea: the Spells district grows from 2 files to 10, the Cleric Spell List
tray holds 9 inner trays instead of 1, and rungs 3, 5, 7, 9, 11, 13, 15 and 17 of the Cleric each get one violet `adds_to` wire to the
tray of the spell level they open. That is exactly the "which level opens what" picture the ladder exists for. The numbers below are
the ones of `6bcab97`, so that they match the pictures.

## In one paragraph

A rulebook is wired across files, and every wire is written at one end only. `Cleric 1` says `from: Cleric Spell List`;
`Bless` says `groups: [1st-Level Cleric Spell, ...]`; `Cleric 1` also says `adds_to: Cleric Spell List: 1st-Level Cleric Spell`.
No file shows the three together, and the D&D rulebook has 1,043 such wires between 595 layers and parts.
A map is the one place where **both ends of a wire are on screen at once**. So the map is the home: a few hundred blocks,
folded so that a screen never holds more than about sixty, laid out from the author's own folders and files so it never
jumps around, with four lenses on top (a character, a value, the problems, the changes). The YAML is never more than one click away,
and it stays the only truth: every block is drawn from it, and every edit made on a block is a small, visible change to its text.

## The idea in one picture

```
  zoom stop        what a block is            what you see                                  how many on screen
  ---------        ----------------           ---------------------------------------       ------------------
  1  Game          a file                     folders as regions, files as tiles,          45 tiles, 9 regions
                                              the wires between files, added up

  2  File          a layer                    one file and everything it touches:          30 to 60 blocks
                   (a class is one ladder)    levels as a ladder, groups as trays,
                                              choices as sockets, parts snapped to rungs

  3  Layer         a line                     one layer opened: its sheet lines,           one card
                                              checks, choices, features, its wires

  beside, always   the YAML                   the lines of the block you picked,           one editor
                                              with the values of a character inline
```

You move between the stops by zooming (scroll, or click a tile), by the breadcrumb (`Game > classes > cleric.yml > Cleric 1`),
or by name (`Ctrl+P`, then `Life Domain`). The map is never one huge canvas: each stop has its own size,
which is what the prior art says works (articy's nested flow) and what fails (Obsidian's global graph, Twine's map at scale).

## What the map draws, and what it never draws

### The shapes

```
  +- Cleric --------------+        a layer written level by level is ONE block: a ladder.
  | 1  Spellcasting      o|---->   each rung is a level ("Cleric 1"). The 19 lines "requires: Cleric N-1"
  | 2  Channel Divinity   |        are folded into one tick in the header: "each level requires the one before: 19 of 19".
  | 3                     |        A rung that breaks the pattern turns red. So 228 wires of the rulebook become 12 ticks.
  +-----------------------+

  .. Divine Domain .......         a group is a tray. Its members sit inside it.
  : [Life Domain]        :         "joins" is never an arrow: it is being inside. 355 wires become 48 trays.
  ........................         A group that only adds_to fills says so in its header: "filled by adds_to".

  o-- Spells, pick ClericSpellsPrepared -->  [tray]
                                   a choice is a socket on its layer, with an indigo wire to the tray or the layers it offers.
                                   The same choice on many rungs folds into one: "Ability Score Improvement x5".

  [with Cleric 6  Blessed Healer] - - ->  rung 6
                                   a part is a card snapped to the rung it waits for: the timeline of a subclass
                                   is the shape of the picture, not something to read off a list.

  ---- brings ---->   teal         ---- adds_to ---->  violet      ---- requires ---->  slate (a ladder's own
  - - waits (with) ->  amber, dashed                                                    requires is its rail)
  rose: what the chosen character has or picked
```

All of these come from keywords alone: `levels`, `requires`, `groups`, `choose`/`from`, `with`, `brings`, `adds_to`.
The map knows no "class", no "subclass", no "spell". One rule decides where files sit at the Game stop:
**a file whose parts all wait for the levels of another file is docked to it**. That is why `life-domain.yml` sits on `cleric.yml`
and `champion.yml` on `fighter.yml`, and why the couriers have no docked file at all.

### What it never draws, because it would lie

The research found four places where boxes and arrows lie about this engine. The map keeps clear of all four:

| A picture would suggest | The engine does | So the map |
|---|---|---|
| Blocks in a pile: the top one covers the ones below | The order changes no number. Every `add`, then every `at_least`, then every `at_most`, again until nothing changes | never draws the stack as a pile, and nothing on it can be dragged to "change priority" |
| Arrows from Base to race to class to sheet: one pass, left to right | Rules read each other in passes until the sheet settles | draws no flow of values at all. Values are a lens (they light blocks up), not wires |
| Bars that add up to AC | `at_least`: the best one that applies wins, the others lose | shows "at least" on each block the value lens lights, with the line "the best one that applies wins" |
| A "Longsword line" box you can drop "2d6 fire" on | A feature is one text the layer owns, with formulas that read values | draws a feature as a sealed box with its hooks: the values its formulas read |

## The screens

### 1. The game

Where the map opens on a rulebook you have not opened before. Folders are regions, files are tiles, and the wires
between files are added up into a few thick lines with a count. The numbers are the real ones for `rules/dnd5e`.

```
+- Game: rules/dnd5e  45 files, 299 layers, loaded in 31 ms ------------------------------------------------+
|                                                                                                           |
|  (root)                            classes/   12 files, each with the file that waits for its levels      |
|  +----------+  choose First Class  +---------------------+ +--------------------+ +-------------------+  |
|  | base.yml |--------------------->| barbarian [berserk.]| | bard      [lore]   | | cleric  [life]    |  |
|  | * Base   |   12 layers offered  | druid     [land]    | | fighter   [champ.] | | monk    [open h.] |  |
|  +----------+                      | paladin   [devot.]  | | ranger    [hunter] | | rogue   [thief]   |  |
|       |                            | sorcerer  [dracon.] | | warlock   [fiend]  | | wizard  [evoc.]   |  |
|       | brings Weapon Attacks      +----------+----------+ +---------+----------+ +---------+---------+  |
|       v                                       |                      |                      |            |
|  equipment/                         offers    |   83 to skills       |  63 to abilities     |  brings    |
|  [weapons 38] [armor 13]                      |   10 to fighting     |  63 to feats         |  42 to     |
|                                               v      styles          v                      v  weapon    |
|  races/   9 files                  [skills 37] [fighting-styles 6] [abilities 6] [feats 1]    profs. 23  |
|  [dwarf 2] [elf 2] [human 1] ...                                                                          |
|  backgrounds/  [acolyte 1]         spells/  [cantrips 25] [1st-level 49]    reached through 8 spell lists |
|                                    spell-slots.yml  follows CasterLevel     brought by 7 classes          |
+-----------------------------------------------------------------------------------------------------------+
   [lore] is docked to bard: every part of college-of-lore.yml waits for a level of bard.yml.
   A tile shows its layers; its colour bar shows how many change numbers and how many are words only.
```

A tile is something to click, not to read: it opens the File stop on that file. Hover gives its outline
(`classes/cleric.yml: Cleric as first class, Cleric (20 levels)`).

### 2. A file and its neighbours: the main screen

This is [mockup.png](mockup.png), drawn here in ASCII. The file is `classes/cleric.yml`; around it, everything it touches
one wire away; the Character lens is on Sister Maren, a Hill Dwarf Life cleric of level 2 in chain mail with a shield and a mace,
every choice answered ([data/maren.yml](data/maren.yml), her sheet in [data/maren-sheet.txt](data/maren-sheet.txt): AC 18, HP 21,
spell save DC 13). The ASCII below keeps the layout simple; the mockup puts the ladder in the middle, the dock of Life Domain to its right,
and the trays it fills beyond that, so that every wire runs one way.

```
 Game > classes > cleric.yml      Lens: Structure | Character: Sister Maren | Value | Problems 0 | Changes 0
+--------------------------------------------------------------------------------+--------------------------------+
| .. Divine Domain . group, 1 .   +- Cleric ------------------+    .. Cleric Cantrip . 7 ..  | classes/cleric.yml     |
| : +- Life Domain ---------+ :   | 20 levels                 |    : Guidance  Light  ...  : |  33   1:               |
| : | with Cleric 1        *| :   | counts Level, ClericLevel,|--->:........................: |  34     brings: Spell..|
| : | brings Bless,         |-:-->| CasterLevel               |    .. Cleric Spell List ....  |  35     sheet:         |
| : |   Cure Wounds         | :   | requires the one before:  |--->: filled by adds_to     :  |  ...                   |
| : | Bonus Proficiency     | :   | 19 of 19                  |-+->: .1st-Level Cleric Sp.: :  |  41       ClericSpell..|
| : | Disciple of Life      | :<--o 1 * Spellcasting         o | : : Bane  (Bless)*      : :  |       = 13             |
| : +-----------------------+ :   |     Divine Domain        o-+ : : Command (Cure W.)*  : :  |  ...                   |
| :  with Cleric 2  Preserve   -->| 2  Channel Divinity, Turn U.|  : : ... 15 spells       : :  |  50     choose:        |
| :  with Cleric 6  Blessed H. -->| 4  ASI   ClericCantrips >= 4o=+  ........................   |  51       Cantrips:    |
| :  with Cleric 8  Div. Str.  -->| 5  Destroy Undead          | |                           |    3 picked            |
| :  with Cleric 14 Strike x2  -->| ...                        | +==> Ability Score          |  ...                   |
| :  with Cleric 17 Supreme H. -->| 20 Divine Intervention     |      Improvement x5         |                        |
| ............................    +----------------------------+      [Ability Increase 6] [Feat 1]                     |
+--------------------------------------------------------------------------------+--------------------------------+
| Sister Maren: stack, 50 layers | the sheet, as the console prints it | 6 choices, all answered; next: Cleric 3   |
+------------------------------------------------------------------------------------------------------------------+
   * on Sister Maren          (Bless)* brought, not picked: Life Domain with Cleric 1 brings it
```

What the picture says at a glance, that no single file says:

- Life Domain's parts sit at **1, 2, 6, 8, 14 and 17**, next to the rungs they wait for. The book's table can be held next to it.
- `Spells` of Cleric 1 offers a tray **that Cleric 1 itself fills** with `adds_to` (the indigo and the violet wire end in the same tray).
- Five rungs ask the same choice; it is drawn once, `x5`.
- Bless and Cure Wounds are in the tray `Spells` offers, **and** brought by Life Domain (teal chips). On Maren that means a pick of Bless is refused (story P2 below).
- Maren is on rungs 1 and 2; rung 3 says "next for Maren"; rungs 4 to 20 are plain. The parts that wait for them say "waits".
- The drawer under the map lists the wires of the picked block with their file and line: Cleric 1 has 3 coming in
  (needed by `Cleric as first class` and `Cleric 2`, waited for by `Life Domain with Cleric 1`) and 5 going out
  (brings Spell Slots, adds to Cleric Spell List, offers three trays). Nothing brings or offers Cleric 1: the player adds it.
  That last line is worth having: a layer nothing reaches is an **entry point** (every class level, every race, Acolyte, Shield, Raging),
  and a layer the author meant to be reached that shows up as one is a bug.

Every block is a link: click `with Cleric 2` and the YAML panel jumps to `life-domain.yml`, line 14.

### 3. One layer

Zoom into a block, or double-click it, and it opens as a card. Formulas stay text: a formula drawn as nested blocks is a dozen boxes for one line.

```
+- Cleric 1 ----------------------------------------- level 1 of Cleric, classes/cleric.yml, line 33 -+
|  brings    Spell Slots ------------------------------------------------------>  [Spell Slots]       |
|  adds_to   Cleric Spell List  <-  1st-Level Cleric Spell (15 layers)                                |
|                                                                        Sister Maren                  |
|  sheet     Classes               add   1                                  1                          |
|            CasterClasses         add   1                                  1                          |
|            HP                    add   5 * ClericLevel                    10                         |
|            ClericSpellSaveDC     add   8 + Proficiency + WisdomMod        13                         |
|            ClericSpellAttack     add   Proficiency + WisdomMod            5                          |
|            ClericSpellsPrepared  add   max(1, WisdomMod + ClericLevel)    5                          |
|            ClericCantrips        at least 3                               3                          |
|                                                                                                      |
|  checks    Cleric with another class needs Wisdom 13                      holds                      |
|                                                                                                      |
|  choose    Cantrips       pick ClericCantrips        from Cleric Cantrip (7)       3 of 3 picked     |
|            Divine Domain  pick 1                     from Divine Domain (1)        Life Domain       |
|            Spells         pick ClericSpellsPrepared  from Cleric Spell List (15)   5 of 5 picked     |
|                                                                                                      |
|  features  Spellcasting   a text with 4 hooks: ClericSpellSaveDC, ClericSpellAttack,                 |
|                           ClericCantrips, ClericSpellsPrepared                                       |
|            Divine Domain  words only                                                                 |
|                                                                                                      |
|  waited for by   Life Domain with Cleric 1                                                           |
|  values it gives, read elsewhere   ClericSpellSaveDC: Spellcasting (Cleric 1), Turn Undead (Cleric 2)|
+------------------------------------------------------------------------------------------------------+
```

The card is the layer as the engine reads it: the same seven lines as the YAML, in the engine's words
("add", "at least", "pick ... from"), with the value each line gives on the chosen character. It is the bridge between a block and its YAML.

### 4. The YAML beside

Always on the right, always the real file. It follows the map, and the map follows it:

- Pick a block, and the editor shows its lines, with the block's span marked in the gutter.
- Move the cursor in the editor, and the map re-centres on the layer under it ("follow cursor"). An author who writes in the YAML
  sees the map keep up, without touching it.
- Inline, in grey: the value of each line on the chosen character (`= 13`), the state of each choice (`3 · 3 picked`),
  and, above a value, who reads it (`read by 2 features: Spellcasting, Turn Undead`).
- Hover a name: what it is (layer, group, value, choice), where it is defined, and its references. `Ctrl+click`: go to it.
- Save (or pause for 300 ms), and the whole rulebook is read again: 20 to 48 ms warm, about 66 ms with the party's sheets
  worked out again. The map redraws from the new text.

The editor is CodeMirror in the browser, fed by the same core as everything else (see [tech.md](../../research/tech.md)).
An author who would rather stay in VS Code gets the same core there through the language server, and the map in VS Code's Simple Browser.

### 5. Lenses

A lens colours the map without changing its shape. One is on at a time, besides Structure.

**Character.** Pick a sample character of the party. The blocks it has light up, the rest dim, the sockets show its answers
and what is still open. The stack itself (50 layers for Maren at Cleric 2, 16 of them the parts of Spell Slots) is a list in the drawer,
in the engine's order, never a pile on the map.

```
  Spells   o-- pick ClericSpellsPrepared --> [Cleric Spell List]        5 of 5 picked, 2 brought
  Bless      (in the tray, teal)          <- brought by Life Domain with Cleric 1: Maren has it already
```

**Value.** Type a value. Every block that gives it glows with its operation, every block that reads it shows a dot.
At the Game stop this is "who else raises `ArmorBase`" (story A5):

```
 Value: ArmorBase   16 lines give it, 1 reads it. Every line is "at least": the best one that applies wins.

   base.yml          classes/barbarian.yml   classes/monk.yml        classes/draconic-...    equipment/armor.yml
   +-------------+   +-----------------+     +-----------------+     +-----------------+     +--------------------+
   | Base        |   | Barbarian 1     |     | Monk 1          |     | Draconic        |     | 12 armors          |
   | at least    |   | at least        |     | at least        |     | Bloodline with  |     | at least           |
   | 10 + Dex    |   | 10 + Dex + Con  |     | 10 + Dex + Wis  |     | Sorcerer 1      |     | 11 + Dex ... 18    |
   | if no armor |   | if no armor     |     | if no armor and |     | at least        |     |                    |
   | o AC reads  |   |                 |     | no shield       |     | 13 + Dex        |     |                    |
   +-------------+   +-----------------+     +-----------------+     +-----------------+     +--------------------+
   everything else is dimmed
```

**Problems.** The engine's mistakes, drawn where they are. A wire to a name that is no layer ends in an X (Twine's idea);
the message is the engine's own, with its file and line. And hints for what loads fine and is probably wrong,
which only a picture makes obvious:

```
  Fighter 1  o-- Fighting Style, pick 1 --X   'Fighting Style' is no layer and no group.
                                              classes/fighter.yml, line 46          (an error: the rulebook does not load)

  .. Fighting Styl . group, 1 .               Nothing offers this group, and one layer joins it.     (a hint)
  : [Defense Fighting Style]  :               Most likely a typo in fighting-styles.yml, line 11.
  .............................               Fighter 1 offers 5 fighting styles now, not 6.
```

The second one is the case the research found to be silent today: `groups: Fighting Styl` loads, and drops a layer from a choice.
On the map it is a tray with no wire into it.

**Changes.** What changed since the last commit (or between two commits), as wires, not lines:

```
  Changes since main                                      2 files
  + Frost Spark              joins Wizard Cantrip         now offered by Wizard 1 / Cantrips,
                                                          High Elf / Cantrip, Pact of the Tome / Cantrips
  - Defense Fighting Style   leaves Fighting Style        no longer offered by Fighter 1, Champion with Fighter 10
```

A reviewer of a pull request reads a YAML diff line by line; one changed word in `groups:` can cut a layer out of three choices.
The Changes lens shows that as a red wire. No other view of a rulebook shows it.

### 6. Editing on the blocks

The DM's edits happen on the blocks where that is safe, and the YAML everywhere else.
"Safe" here has a precise meaning: **the edit changes the text at one known place and nothing else**, so the author's comments,
the `{ add: 2 }` short forms and the blank lines all stay. (A YAML library that reads and writes the file back drops all 22 comment lines
of `base.yml`; the research measured it.) There are five gestures, and every one shows what it will write before it writes it:

| Gesture | On the map | What it writes |
|---|---|---|
| **New layer like this one** | right-click a block | a copy of the layer, renamed, at the end of the DM's file in `homebrew/`. Nothing else is touched |
| **Put in a group, take out** | drag a chip onto a tray, or off it | one name added to, or taken from, that layer's `groups:` line |
| **Change an amount** | click the amount on a row of a card | the amount only: `{ add: 2 }` becomes `{ add: 4 }` |
| **Add a line** | `+ value` on a card: pick a value, an operation, an amount, an `if` | one line under `sheet:`, in the short form the file already uses |
| **Wire a choice** | drag a socket to a tray or to chips; change its `pick` | the `from:` and `pick:` of that choice |

Plus **rename**, on any name: it knows the kind of name (layer, group, choice, value), lists every line it will touch,
character files included, and touches only those.

Never on the blocks: reordering (the order changes no number), formulas as blocks, deleting a layer that other layers name
(the map shows who names it first), moving a level. For all of those, the YAML.

Every gesture ends in the same small panel before anything is saved:

```
  This writes                                                What it changes for your party
  homebrew/items.yml  (new file, 6 lines)                    Borin Flintbeard   MeleeAttack 4 -> 5, Unarmed Strike +6 -> +7 to hit
  + name: Gauntlets of the Brawler                           Sister Maren       MeleeAttack 2 -> 3, Mace +4 -> +5 to hit
  + sheet:                                                   Elowen             MeleeAttack -1 -> 0, Unarmed Strike +1 -> +2
  +   MeleeAttack: { add: 1 }                                                   Dagger: no change (+5). A finesse weapon uses
  + features:                                                                   Dexterity, and the +1 rides on MeleeAttack.
  +   Gauntlets of the Brawler: +1 to hit with melee weapons.
                                                  [ Open in YAML ]  [ Cancel ]  [ Write it ]
```

(Those party lines are the console's real output for the three sample characters, before and after.)

**Where a DM's edit goes.** New layers go to `homebrew/`, a subfolder of the rulebook that the tool marks "yours":
the engine reads subfolders today, so nothing changes in the engine. An edit to one of the author's blocks
(gesture 3 on `Chain Mail`, say) is allowed, and marked: the block gets an amber "changed from the book" badge,
the change is listed under "Your changes to the book", and one click puts the line back. That keeps a fork visible;
it does not make it go away. Whether the engine should let one file change a layer of another is the open question the research
already raised, and this concept does not answer it.

## How each person works in it

Every story is real: real names, and, where a number is given, the console's output on the real rules or a copy in [work](work).

### The rule author

**"Is Aura of Devotion at Paladin 7, and not at 8?"** (A2)
`Ctrl+P`, `paladin`, Enter. The File stop shows the Paladin ladder, and Oath of Devotion's parts snapped to rungs 3, 7, 15 and 20,
with the Sacred Oath socket on rung 3 wired to the tray that holds the oath. A part written for `Paladin 8` sits on rung 8.
The author holds the book's table next to the ladder. Nothing to read, nothing to run.

**"I want to rename the group Fighting Style."** (A3, A4)
Click the tray header `Fighting Style`. The map shows its 6 members, the 2 sockets wired to it (`Fighter 1`, `Champion with Fighter 10`),
and a dotted note: "Paladin 2 and Ranger 2 name 4 of its members one by one, not the group". Rename on the tray: the preview lists 8 lines
(6 `groups:` lines in `fighting-styles.yml`, `fighter.yml` line 46, `champion.yml` line 28), and says that the choice `Fighting Style`
and the feature `Fighting Style` are other names and stay. No character file changes: a pick names a layer, not a group.
Renaming the **choice** instead would list `characters/dnd5e/fighter.yml`, line 27, too: the research showed that one breaks silently today.

**"Who else raises ArmorBase?"** (A5)
Value lens, `ArmorBase`. At the Game stop, five tiles glow: `base.yml`, `barbarian.yml`, `monk.yml`, `draconic-bloodline.yml`, `armor.yml`:
16 lines, every one "at least". Click the Draconic Bloodline tile, then its block: the YAML opens at `draconic-bloodline.yml`, line 11.
The README's known gap ("the rules keep the Unarmored Defense the character got first, the sheet keeps the better one") is now
a picture the author looks at on purpose.

**"I'm writing the Oath of the Ancients."**
The author types in the YAML panel (or in VS Code, with the map in a side tab). On every save the oath's parts appear and snap to
their Paladin rungs. A typo, `Paladn 7`, leaves that part floating beside the ladder with a red X and the engine's message:
`Oath of the Ancients has a part with 'Paladn 7', which is no layer.` With the engine collecting every mistake (see below),
three typos are three X's at once, not three rounds.

### The DM

**"A cantrip for my table: Frost Spark."** (D3) This is [mockup-2.png](mockup-2.png).
At the Game stop, right-click `Fire Bolt` (inside `spells/cantrips.yml`), "New layer like this one". A form opens beside the map with
the copy: name, file (`homebrew/frost-spark.yml`, yours), groups, what it brings, its facts, its words. The DM renames it, drops
`Sorcerer Cantrip` from its groups, changes the range and the words. While they type, the map draws the **reach**: Frost Spark joins
`Wizard Cantrip`, which three choices offer, in three files:

```
  Frost Spark --joins--> [Wizard Cantrip] <--Cantrips, pick WizardCantrips-- Wizard 1          classes/wizard.yml
                                          <--Cantrip, pick 1---------------- High Elf          races/elf.yml
                                          <--Cantrips, pick 3--------------- Pact of the Tome  classes/warlock.yml
```

The High Elf is the surprise: a race offers the wizard list. The fourth row is the near miss, drawn dashed: Fire Bolt was also in
`Sorcerer Cantrip`, so "Cantrips of Sorcerer 1: not offered", with a button to put it back. The panel says what it does to the party,
and says it plainly: "Ilwen, High Elf, Wizard 1: Cantrips, for Wizard 1: pick 3 of 15 (was 14); Cantrip, for High Elf: pick 1 of 15 (was 14).
Sister Maren, Borin: no change." And one honest line, because the map cannot judge it: "Words only. Frost Spark changes no number.
Whether 1d6 cold is fair is yours to judge."
(The console agrees: with [frost-spark.yml](data/dnd5e-home/homebrew/frost-spark.yml) in a copy of the rules, Ilwen's two open choices
list 15 cantrips instead of 14, and Maren's and Borin's sheets do not change: [data/ilwen-before.txt](data/ilwen-before.txt),
[data/ilwen-home.txt](data/ilwen-home.txt).) "Done" keeps the file; nothing of the author's changes.

**"Gauntlets of the Brawler: +1 to hit with melee weapons."** (D2)
"New layer" from the toolbox, then `+ value` on its card. The value picker is the value lens in a list: typing `attack` offers
`MeleeAttack` (read by 22 lines), `FinesseAttack`, `RangedAttack`, `MonkWeaponAttack`, each with what reads it. The DM picks `MeleeAttack`,
`add`, `1`. The panel above shows the party: Borin +6 to +7, Maren's mace +4 to +5, and Elowen's dagger **unchanged** at +5
(Elowen is the High Elf wizard of the first run, in [work/party](work/party)),
because a finesse weapon takes Dexterity when it is better. The words said "melee weapons"; the numbers say "melee weapons used with Strength".
The DM sees it before the table does, and decides.

**"At our table every level gives the whole hit die."** (D5)
Value lens, `HP`: 27 lines in 15 files give it. The two in `fighter.yml` that matter are `HP: 4` in `Fighter as first class` and
`HP: 6 * FighterLevel` in `Fighter 1`. Gesture 3 on each: `0` and `10 * FighterLevel`. The blocks turn amber ("changed from the book"),
and the party drawer shows Borin's `HP 44 -> 56` (checked on a copy). For every class it is 24 amber blocks in 12 files: the map makes
the size of the fork visible before the DM commits to it. The add-only way, a layer with a part `with` each class's first level,
can be made with "New layer" and drawn the same way; the research showed it is easy to get wrong at level 1, and the party drawer shows that too.

**"A Flame Tongue: 2d6 fire on any sword."** (D1)
Drag a note onto the `Longsword` block's feature, and the map refuses, with a reason: "This line is one text that Longsword owns.
It reads 5 values: MeleeAttack, LongswordProficiency, Proficiency, MeleeDamage, OneHandedDamage. Another layer can raise those, and
cannot add words or dice to the line." Then two ways out: "New layer like Longsword" (a copy with its own line), or a note to the author
that the rulebook has no value for extra dice. The ceiling belongs to the rulebook; the map makes it visible instead of letting the DM fight it.

### The player

The map is not the player's home, and this concept does not pretend it is. The player gets two things from it.

**"I picked four spells and it still says pick 4."** (P2)
Character lens on Maren at Cleric 1, after she picked Bless, Healing Word, Shield of Faith and Guiding Bolt. The `Spells` socket is still amber: "open: 4 asked, 3 fit". In the tray, Bless is teal, and the teal wire
from `Life Domain with Cleric 1` lands on it: "You have Bless already: Life Domain with Cleric 1 brings it. Pick another."
Here the answer **is** a wire, which is why the map does it well.

**"Why is my AC 18?"** (P1)
The map is the wrong picture for this, and it hands over: click `AC` in the drawer, and the explain tree opens there
(`Base add ArmorBase 16`, `Chain Mail at least 16` wins, `Base at least 10 + DexterityMod` did not apply, `Shield add 2`).
The map only lights the three blocks involved, so the player sees where each line lives.

**"What do I get at Cleric 3?"** (P4)
Rung 3 is marked "next for Maren". Hover it with the Character lens on: "Level 2 -> 3, HP 21 -> 30, ClericSpellsPrepared 5 -> 6,
SpellSlots1 3 -> 4, SpellSlots2 new: 2, Preserve Life heals 10 -> 15; Spells opens again: pick 6, 5 picked."
(The console, on [data/maren-3.yml](data/maren-3.yml): [data/maren-3-sheet.txt](data/maren-3-sheet.txt).)
The rung is the natural place to ask "next". But see weakness 8: at `6bcab97` rung 3 itself writes nothing, and the answer comes
from working the sheet out again, not from the picture.

### The engine developer

**"Does the map make sense without D&D?"** (E5)
Open `rules/couriers`. The Game stop draws three tiles. The File stop on `base.yml`:

```
  +- Base ----------------------------+      .. Homeland . group, 2 .........
  | Grit 0, Wits 0, Charm 0           |      : [Hill Folk]   [River Folk]   :
  | Stamina, Load, Pace               |      :...............................:
  | check: Scores are at most 5       |                 ^
  | Homeland, pick 1                o-+-----------------+
  +-----------------------------------+

  [Pack Mule]   gear.yml   no wire in or out: the player adds it
```

No ladder, no docked file, no trays of spells: every shape comes from a keyword the couriers use. This is the test for every view
the map gets: if it needs a D&D word to make sense on the couriers, it is in the wrong place.

**"Did my engine change move any sheet?"** (E4)
The Changes lens in its "engine" mode replays every sample character before and after, and lights the blocks whose steps moved.
The useful output is the list ("fighter.yml: AC 17 -> 18"); the map only adds where. Honest: for this job, map first adds little.

**"The sheet did not settle."** (E2)
Not a map job. A loop of values (`HP` reads `HP`) is drawn in the explain drawer as a small cycle of values, not on the layer map,
whose wires are layers, not values.

### How many of the twenty stories the map answers

The research wrote down twenty stories ([people.md](../../research/people.md)). Scored honestly against this concept:

| | Stories | What it means |
|---|---|---|
| **The map is the answer** (4) | A2 parts at the right level, A4 rename everywhere, A5 who else raises ArmorBase, D3 where a new cantrip shows up | the answer is a picture of wires, both ends on screen |
| **The map helps, the answer is elsewhere** (9) | A1, A3, D1, D2, D4, D5, P2, P4, E5 | the map says where to look, or why something cannot be done; a drawer, a panel or the YAML finishes the job |
| **The map is a detour** (7) | P1, P3, P5 (why this number, which is better), E1, E2, E3, E4 (keywords, loops, wrong numbers, engine changes) | the answer is a tree of values, a sheet compared, or a list; the map only lights where the lines live |

Four homes out of twenty is the honest size of "map first". It is the right home for the people who wire rules (an author checking
a subclass, a DM adding a thing and asking where it lands), and the wrong home for the people who ask about numbers. That is why
the lean below keeps the map as the home when a rulebook opens and lets each person drag the split their way.

## What it needs from the engine

All of it is game-neutral: it speaks of files, positions, layers, groups, choices and values. Numbers refer to the table in
[engine.md](../../research/engine.md).

| Need | Why the map needs it | Engine work | Must have for |
|---|---|---|---|
| Never crash on half-typed YAML (#1) | The map redraws while the author types | XS | slice 1 |
| A mistake as data, with file, line, column (#2) | An X at the right wire | XS | slice 1 |
| Lists of layers, groups, values, with where each is written (#3) | Every block on the map | S | slice 1 |
| **An index with spans** (#9, made stronger) | Every block knows its exact text: the start and end of each document, level, part, sheet line, choice, way, feature and check. The map is drawn from it, and every gesture edits at a span from it | M | slice 1 |
| **Where each layer comes from** | `Cleric 4` is level 4 of the document `Cleric`; `Life Domain with Cleric 2` is a part of `Life Domain`. The folds (ladder, snapped parts) need it said, not guessed | S, part of the index | slice 1 |
| The laid-out stack of a character (#4) | The Character lens; a stack entry like `Cleric 1: Life Domain` must map to the block `Life Domain` | XS | slice 2 |
| **What a choice could ever offer** | The reach: every layer a way can offer through its groups and every `adds_to` of the rulebook, and the other way round, who could offer this layer. The engine already works this out to refuse "a pick its choice can never take" in a character file; it only has to say it | S | slice 3 |
| Every mistake of a load, not the first (#11) | Three typos are three X's on the map at once | M-L | slice 3 |
| Read rules from texts, not a folder (#6) | A gesture's preview: the rulebook with the edit, before it is written | S | slice 4 |
| **Why a pick does not fit** | "Bless: you have it already, Life Domain with Cleric 1 brings it" | S-M | slice 2 |
| The trace with its formula and place (#7), steps that did not apply (#12) | The explain drawer the map hands over to | S, M | slice 2 |

What the tool does on its own, with no engine change: the layout, the folds, the docking, the comparison of two indexes
(the Changes lens), the party ripple (two sheets compared), and the text edits at a span.

## Pros and cons

| For | Against |
|---|---|
| It shows the half of every wire that no file shows. Both ends on one screen is the one thing a text editor cannot give. | It is the most expensive concept to build and to keep: layout, drawing, interaction and an accessible equivalent. |
| "Where does this show up" and "what does this reach" are pictures, not queries (D3, A4, P2). | The most frequent question at a table, "why is this number what it is", is not a map question. The map hands it to a drawer. |
| Folds turn repetition into shapes, and make what breaks the pattern stand out: a red rung, a part on the wrong rung, a tray with no wire in. | Authors spend their hours in text. For them a map home is a detour; most will keep it narrow, beside the YAML. |
| A DM or a new author sees the skeleton of a whole game in one screen, and learns it by looking. | A third of the rulebook is words only (106 of 299 layers). A map of 49 spells is 49 chips that look the same; a table says more. |
| Pull requests get a structural diff: a wire added or cut, which a line diff hides. | Two places to edit, blocks and YAML, need discipline to keep the YAML the only truth. |
| The DM edits on blocks with five small gestures that cannot break the author's text. | The folds encode what the engine does (a ladder, a docked file) in the tool. When the engine changes, the folds can drift. |
| Game-neutral by construction: the shapes come from keywords. The couriers check proves it. | A spatial interface is hard with a keyboard or a screen reader. The map needs a list that says the same, which is extra work. |

## Where it is weak, said plainly

1. **It does not explain numbers.** "Why is AC 18" is a tree of values, and the map is a picture of layers. This concept answers it in a drawer,
   which is the same drawer the other concepts put at the centre. If the people who come most are players, the map is the wrong home.
2. **It is a detour for the author.** The author writes YAML for hours. The map is where they check, not where they live.
   "Follow cursor" makes it cheap to keep open; it does not make it the home for them. Honestly, for the author the home is the YAML,
   with the map beside it.
3. **Words-only content is flat on a map.** Spells, metamagic options, dragon ancestors: chips in a tray. This concept turns a big tray into a table
   (rows the layers, columns their facts and groups) at the File stop, which concedes the point: for uniform content, a table beats a map.
4. **Scale.** The whole SRD is about four times this rulebook. Trays of 300 spells become tables; the Game stop with 180 tiles needs regions
   that fold. The zoom stops keep each screen readable, but the Game stop is the first to degrade.
5. **Layout stability.** People remember where things are on a map. A new layer pushes its neighbours. The layout follows the author's order
   (folders, files, documents in file order, levels by number), so it moves only where the files moved, but it does move.
6. **Cost.** Six to eight weeks of front end after the engine core, against two to four for a text-first tool with panels.
   The ladder, the tray and the socket are custom drawing; a generic graph library lays out the neighbourhood, not those.
7. **It cannot show the engine's real flow.** Passes until the sheet settles have no honest picture on a map of layers. It does not try,
   which is right, and means the developer gets little from it.
8. **A rung shows what its level writes, not what reaching it changes.** At `6bcab97` the rung `Cleric 3` writes one line, `requires: Cleric 2`,
   so the ladder draws it as empty ("only needs Cleric 2"). Yet taking it moves nine numbers on Maren: HP, ClericSpellsPrepared, both
   spell slot rows, Preserve Life, all through `counts` and formulas that read `ClericLevel` and `CasterLevel` elsewhere. A map of what is
   written cannot show that; only working the sheet out can. The fix is the hover of story P4 (a sheet diff, not a picture), and it is
   a reminder that for numbers the map always hands over.
9. **One mistake, no map.** Today the engine stops at the first mistake and gives no rulebook at all (#11, #13). A map drawn from the engine
   goes blank while the author types `groups: [Wizard Cantrip` and has not closed the bracket. Until the engine collects every mistake
   and still returns what it could read, the map has to keep showing the last rulebook that loaded, greyed, with the mistake on top.
   That is workable, and it is a real dependency: this concept needs #1, #2 and #11 more than any other.

## Decisions, with pros and cons

### Is the map the home, or a panel?

| | For | Against |
|---|---|---|
| **The map is the home** (this concept) | The wiring is always in view. The DM and the newcomer start with the shape of the game | The author pays a click to get to the text; the player starts on a picture they do not need |
| The map is a panel beside the YAML | Cheap for the author; the YAML stays central | The DM opens a code editor first; the big picture becomes something you go to, and people forget to |
| **Lean:** the map is the home **when the rulebook opens**, and the split remembers what each person did last. The author drags the YAML wide and the map narrow, once. The DM never needs to. | | |

### How is the map laid out?

| | For | Against |
|---|---|---|
| **From the author's structure** (folders, files, documents, levels in order) | Stable, predictable, and it teaches the files | It is only as clear as the folders are |
| Force-directed (physics) | Shows clusters nobody planned | Moves on every change; hairball at 595 nodes |
| Placed by hand, saved | Spatial memory the author controls | Twine's lesson: a wall of boxes past a few hundred, and the positions are one more thing to keep |
| **Lean:** from structure for the Game and File stops; a layered layout (a library like elkjs or dagre) only for the neighbourhood around one block. Nothing placed by hand. | | |

### How much can be edited on the blocks?

| | For | Against |
|---|---|---|
| Nothing: blocks are views that click to the YAML | Cheapest; one place to edit | The DM must learn YAML for a +1 |
| **Five gestures, each a text edit at a span, shown first** | Safe; covers making items, spells, feats, small tweaks | Each gesture is real work; people will ask for a sixth |
| Full editing on blocks (a node editor) | Everything without YAML | Formulas as blocks, comments lost, the YAML stops being readable: what Blueprints and D&D Beyond forms paid for |
| **Lean:** five gestures. Anything else opens the YAML at the right line. | | |

### Where do a DM's edits go?

| | For | Against |
|---|---|---|
| Into the author's files | Simple; works today | Every update of the rulebook is merged by hand; nobody can tell the table's rules from the book's |
| **New layers in `homebrew/`, edits to the author's blocks kept visible as patches** | Works with today's engine; the table's rules are one folder; every fork is in view and can be undone | A patch is still a fork |
| A rulebook of the table that changes layers of another one | Every tweak is add-only | A new idea in the rule files and engine work; "where does this number come from" gets harder |
| **Lean:** the middle row now, and decide the last one after DMs have used it. | | |

### What draws the map?

| | For | Against |
|---|---|---|
| **HTML and SVG** | Sharp text, selectable, styleable, accessible; enough for the 60 blocks a stop shows | Slow past a few thousand elements, which the stops never reach |
| Canvas or WebGL | Thousands of nodes | Text and accessibility done by hand; nothing here needs thousands |
| **Lean:** HTML and SVG. | | |

## Cost and slices

After the engine core that every concept needs (a crash fix, mistakes as data, the index with spans, reading from texts: about a week):

| Slice | What it gives | Cost |
|---|---|---|
| 1 | The Game and File stops, read only: tiles, ladders, trays, sockets, snapped parts; click a block, the YAML beside at its line | 2-3 weeks |
| 2 | The Character lens with the stack and open sockets; the Value lens; the explain drawer | 1-1.5 weeks |
| 3 | The Problems lens (X on wires, hints) and the Changes lens (structural diff, reach) | 1 week |
| 4 | The five gestures with "this writes" and the party ripple; `homebrew/`; rename | 2 weeks |

So six to eight weeks for the whole concept. Slice 1 alone is already useful to an author checking wiring (A2, D3), and slice 3's
structural diff is useful in pull requests on its own.

## If another concept wins: what to keep from this one

Even as a panel, four pieces of this concept earn their place:

- **The ladder with snapped parts.** One block per layer with levels, its subclass parts on the rungs. It answers A2 at a glance and folds 228 `requires`.
- **Reach.** "Who could offer this layer", through groups and `adds_to`, before it is written. The DM's first question about anything new.
- **The structural diff.** Wires added and cut between two commits. A reviewer cannot see `groups: Fighting Styl` in a line diff.
- **The tray with no wire in.** The one hint that catches the silent typo in `groups:`.

## Files

- [mockup.html](mockup.html): the two screens, self-contained (no file outside it). `mockup.html` is the File stop on `cleric.yml` with Sister Maren;
  `mockup.html#atlas` is the Game stop with the reach of Frost Spark. The zoom buttons Game and File switch between them.
- [mockup.png](mockup.png), [mockup-2.png](mockup-2.png): the two screens at 1440 by 900, from headless Edge.
- [data](data): what the second pass ran on. `maren.yml` (Sister Maren, Cleric 2, every choice answered) and her sheet and steps;
  `maren-3.yml` and its sheet (the "next" of story P4); `ilwen.yml` (a High Elf wizard 1 with her cantrips open);
  `dnd5e-home` (a copy of `rules/dnd5e` at `6bcab97` with `homebrew/frost-spark.yml`) and Ilwen's sheet without and with it.
- [work/party](work/party): the sample characters of the first pass: `borin.yml` (the repository's fighter), `maren.yml` (the research's cleric, level 1), `elowen.yml` (a High Elf wizard 1).
- [work/dnd5e-home/homebrew/spells.yml](work/dnd5e-home/homebrew/spells.yml): Frost Spark, in a copy of the rules; `work/*-before.txt` and `*-after.txt` are the console's output without and with it.
- `work/dnd5e-gaunt`, `work/g-*.txt`: the Gauntlets of the Brawler and the party before and after. `work/dnd5e-maxhp`: the hit-die patch on the Fighter.
- `work/stackprobe`: a ten-line program that prints a character's laid-out stack (by reflection, as the research's probe does);
  Maren at Cleric 2 has 50 layers.
