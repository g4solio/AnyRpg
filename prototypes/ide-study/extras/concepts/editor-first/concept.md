# Editor first: the YAML is the home

A concept for the rulebook environment, seen from one angle: **the place where you work is a real code editor,
open on the rule files**, and everything else (the big picture, the sheet, the "why") sits beside the text and answers
for the line under the cursor.

Everything here uses the real `rules/dnd5e` at commit `6bcab97`. The numbers in the examples come from the console
program, run on the real rulebook or on a copy of it in the scratch folder. Nothing in `C:\Code\MyRpg` was changed.
[What is real in the mockups](#what-is-real-in-the-mockups) says which parts were made up for them.

![The main screen: writing the Cleric](mockup.png)

## The idea in a paragraph

The rulebook stays what it is: a folder of YAML files in git, written for people, with their comments.
The tool is an editor that understands those files as well as the engine does, because it **is** the engine.
Every time you stop typing, it reads the whole rulebook again (about 30 ms) and replays a character you chose
(about 2 ms). So each line can tell you, in grey at its end, what it just did to that character
(`HP: 5 * ClericLevel` ... `+10 -> HP 21`). A mistake is underlined where it is, with the engine's own words.
Every name is a link: go to where it is written, list everywhere it is used, rename it everywhere it is meant.
Three panels beside the text give the big picture without leaving it: the **outline** of the file, a small **graph of what is
around** the layer or value under the cursor, and the live **sheet** of the chosen character. A panel at the bottom holds the
**problems**, the **references**, what a change does to **the party**, and the **trace** of a number.
Pictures are never a second place to edit: they are views that click back to a line.

## In one screen

- **For the rule author this is the right home.** They already live in the YAML. What they lack is not a picture,
  it is the engine's knowledge at the line: mistakes as they type, names that are links, what a line does.
- **The big picture comes in small pieces, next to the text**: the outline, the neighbourhood of one thing, the sheet,
  the party. There is no map of the whole rulebook. That is this concept's biggest gap, on purpose and not for free.
- **For the DM it works if the first door is not a blank file**: "New layer like Shield", completion that explains each value,
  and the Party tab that shows what the change does to Borin, Maren and Pip before Friday. They still read YAML.
- **For the player it is the wrong home.** What they need (why is my AC 18?) is the Trace panel, which this concept has,
  inside a tool they would never open. A "sheet only" page is the patch.
- **Almost everything it shows needs engine work first**, all of it game-neutral: never crash on half-typed YAML, mistakes
  as data, every mistake at once, an index of names with places, steps that keep their line, rules that did not apply.
  The first slice (a schema and a language server in VS Code) is useful within a week or two.

---

## Contents

1. [The screens](#the-screens)
2. [The parts of the editor, one by one](#the-parts-of-the-editor-one-by-one)
3. [How each person does their top jobs](#how-each-person-does-their-top-jobs)
4. [Challenging the ideas](#challenging-the-ideas)
5. [What it needs from the engine](#what-it-needs-from-the-engine)
6. [Decisions to make, with pros and cons](#decisions-to-make-with-pros-and-cons)
7. [Pros and cons, and where it is weak](#pros-and-cons-and-where-it-is-weak)
8. [An order to build it in](#an-order-to-build-it-in)
9. [What is real in the mockups](#what-is-real-in-the-mockups)

---

## The screens

There is one window. What changes from job to job is what the panels show. The layout:

```
+------------------------------------------------------------------------------------------------+
|  MyRpg Studio   [ Go to a layer, group, value, choice or file   Ctrl P ]   (SM) Sister Maren v   |
+----+--------------+-------------------------------------------------+--------------------------+
|    | RULEBOOK     | tabs: rule files, and character files           | AROUND                   |
|  a |  the files   |-------------------------------------------------|  the layer or the value  |
|  c |              |                                                 |  under the cursor,       |
|  t | PARTY        |  THE YAML, as written, with                     |  one or two hops         |
|  i |  the sample  |   ~~~  the engine's mistakes, underlined        |                          |
|  v |  characters  |   grey what the line did on the chosen          |--------------------------|
|  i |              |        character, at the end of the line        | SHEET                    |
|  t | OUTLINE      |   a small line over each layer: counts, links   |  of the chosen character,|
|  y |  the layers  |   a card on hover: what this line does          |  as the console prints   |
|    |  of the file |-------------------------------------------------|  it, live                |
|    |              | PROBLEMS | REFERENCES | PARTY | TRACE           |                          |
+----+--------------+-------------------------------------------------+--------------------------+
|  branch . mistakes . rulebook read in 41 ms          chosen character . line, column . engine   |
+------------------------------------------------------------------------------------------------+
```

It is VS Code's layout on purpose: anyone who has used a code editor knows where things are, and the shortcuts
(F12 go to definition, Shift F12 references, F2 rename, Ctrl P go to anything) mean the same here.

### Screen 1: writing (the main screen)

The author is giving the Cleric its spells of level 2. They typed two lines in level 3 of `classes/cleric.yml`,
before any spell of level 2 exists. Sister Maren, a Hill Dwarf Life cleric of level 2, is the chosen character.

```
  classes/cleric.yml                                                       SHEET  Sister Maren
                                                                           +------------------------------+
     Cleric 1 . on Sister Maren . 7 values . 1 check . 3 choices . 3 refs  | ! The rules do not load: the |
  33   1:                                                                  |   mistake in cleric.yml. This|
  34     brings: Spell Slots          Spell Slots 1, 2 count: CasterLevel 2 |   is the sheet of the last    |
  35     sheet:                                                            |   good load, 9 s ago.         |
  36       Classes: 1                 +1 -> 1                              |                              |
  40       HP: 5 * ClericLevel        +10 -> HP 21                         | Level                   2    |
  41       ClericSpellSaveDC: 8 + Proficiency + WisdomMod   = 13           | Wisdom                 17    |
  44       ClericCantrips: { at_least: 3 }                  wins: 3        | HP                     21 <- |
  46       Cleric with another class needs Wisdom 13: ...   holds          | ClericSpellSaveDC      13    |
  58         pick: ClericSpellsPrepared                     asks 5, picked 5 ...                         |
                                                                           +------------------------------+
     Cleric 3 . not on Sister Maren . Try it on her
  73   3:
  74     requires: Cleric 2
  75     adds_to:
  76       Cleric Spell List: 2nd-Level Cleric Spell     no layer and no group has this name
                              ~~~~~~~~~~~~~~~~~~~~~~
  ------------------------------------------------------------------------------------------------
  PROBLEMS
  x  cleric.yml 76:26   Cleric 3 adds '2nd-Level Cleric Spell' to Cleric Spell List, which is no layer
                        and no group.                                                         engine
                        [ Fix: start spells/2nd-level.yml with Lesser Restoration in it ]
                        [ Did you mean 1st-Level Cleric Spell, a group of 15? ]
  i  cleric.yml 56:15   Divine Domain offers a group of one layer: Life Domain.                 note
```

The message is the engine's, word for word: the console prints
`classes\cleric.yml, line 76: Cleric 3 adds '2nd-Level Cleric Spell' to Cleric Spell List, which is no layer and no group.`
The editor only puts it at its place, with a column, and offers a way out.

Mockup: [mockup.html](mockup.html) (open it; `#write` is this screen), picture [mockup.png](mockup.png).

### Screen 2: the DM's table

The DM opens their **table**, a small folder of their own that sits on top of `rules/dnd5e`. The author's files are
read only here. They made Gauntlets of the Brawler from the Shield, and are trying them on the whole party.

```
  TABLE Friday           homebrew/items.yml                                     SHEET  Pip Underbough
   homebrew/                                                                    trying + Gauntlets
     items.yml *         17  # Made with "New layer like Shield".               nothing saved to pip.yml
     spells.yml              Gauntlets of the Brawler . trying on 3 characters
  PARTY                  18  name: Gauntlets of the Brawler                     Changed 2
   Sister Maren  6       19  sheet:                                              MeleeAttack      -1 -> 0
   Borin         7       20    MeleeAttack: { add: 1 }        Pip: -1 -> 0       MonkWeaponAttack -1 -> 0
   Pip           4       21  features:                                          Read it, did not change
  RULEBOOK dnd5e         22    Gauntlets of the Brawler: +1 to hit with melee weapons.  FinesseAttack 3
   read only                                                   ..............     (took DexterityMod 3)
                            | The words and the number differ. The words say "melee weapons"; the
                            | +1 reaches only those used with Strength. On Pip, FinesseAttack takes
                            | DexterityMod, so his rapier and dagger stay at +5.
  ------------------------------------------------------------------------------------------------
  PARTY            Sister Maren          Borin Flintbeard        Pip Underbough
  MeleeAttack      2 -> 3                4 -> 5                  -1 -> 0
  FinesseAttack    2 -> 3                4 -> 5                  3  no change
  Unarmed Strike   +4 -> +5 to hit       +6 -> +7 to hit         +1 -> +2 to hit
  Mace             +4 -> +5 to hit       -                       -
  Longsword        -                     +6 -> +7 to hit         -
  Dagger           -                     +6 -> +7 to hit         +5 no change
  Rapier           -                     -                       +5 no change
                                                            [ Give it to... ]
```

Picture: [mockup-2.png](mockup-2.png) (`mockup.html#table`).

### Screen 3: why is this number what it is

Clicking `AC 18` on the sheet, or Alt-clicking a value in the text, opens the Trace at the bottom.
It is the console's `myrpg rules/dnd5e maren.yml AC`, as a tree you can open, with the lines that did **not** apply.
The definition of the winning line opens inline ("peek"), without leaving `base.yml`.

```
  base.yml                                                         | AROUND ArmorBase   on Sister Maren
      ArmorBase . 16 lines give it . read by AC . on Maren: 2 of them, Chain Mail wins
  53  ArmorBase: { at_least: 10 + DexterityMod, if: WearingArmor == 0 }   o did not apply
      +- equipment/armor.yml . Chain Mail . the line that wins ----------------+
      | 82  WearingArmor: { at_least: 1 }        -> 1                           |
      | 84  ArmorBase: { at_least: 16 }          -> 16, wins ArmorBase          |
      | 85  Speed: { add: -10, if: Strength < 13 and SlowedByHeavyArmor == 1 }  o |
      +-------------------------------------------------------------------------+
  54  AC: ArmorBase                              +16 -> AC 18
  -------------------------------------------------------------------------------------------
  TRACE   Why is AC 18 on Sister Maren?
  v AC 18
    v Base         add 16        AC: ArmorBase                    base.yml:54
      v ArmorBase 16 . the best line that applies wins
          Chain Mail  at least 16   at_least: 16                  armor.yml:84    wins
          Base        at least 10   at_least: 10 + DexterityMod   base.yml:53     o did not apply
              if WearingArmor == 0  ->  1 == 0  ->  false   WearingArmor is 1 (Chain Mail)
          14 more lines give ArmorBase: Monk 1, Barbarian 1, Draconic Bloodline with Sorcerer 1
          and 11 armors. None is on her.
      Shield       add 2         AC: { add: 2 }                   armor.yml:113
                                                       [ Pin AC ] [ Copy as test ] [ Explain on Borin ]
```

Today the console prints only the steps that applied:

```
AC 18
  Base    add 16  reads ArmorBase
  Shield  add 2

ArmorBase 16
  Chain Mail  at least 16
```

Picture: [mockup-3.png](mockup-3.png) (`mockup.html#debug`).

### Screen 4: rename by meaning

The author wants the group `Fighting Style` called `Combat Style`. A text search finds 30 lines in 5 files.
They name five different things, and only one of them is the group.

```
  SEARCH  [ Fighting Style ]             classes/fighter.yml
  ( as text: 30 lines )                   43      choose:
  ( by meaning: 5 things )                44        Fighting Style:         a choice . Borin picked Defense
                                          45          pick: 1
  GROUP    Fighting Style            8    46          from: Fighting Style|
           6 layers join it,                          +--------------------------------------------+
           2 choices offer it                         | Rename the group Fighting Style, not the   |
  CHOICE   Fighting Style            3                | choice or the feature                      |
           Fighter 1, Paladin 2,                      | [ Combat Style|                          ] |
           Ranger 2; Borin answers one                | 8 lines in 3 files . no character file     |
  FEATURE  Fighting Style            3                +--------------------------------------------+
  CHOICE   Additional Fighting Style 2    48        Fighting Style: You adopt one style ...   (a feature)
  LAYERS   ... Fighting Style       14
  ---------------------------------------------------------------------------------------------
  RENAME PREVIEW   Fighting Style -> Combat Style                    [ Rename 8 lines ] [ Cancel ]
    fighting-styles.yml   4 11 20 27 32 39   groups: Fighting Style -> Combat Style
    classes/fighter.yml   46                 from:   Fighting Style -> Combat Style
    classes/champion.yml  28                 from:   Fighting Style -> Combat Style
    Left as they are: 22 lines that say "Fighting Style" and name something else.

  PARTY, WITH THE RENAME (replayed before you apply)
    Borin Flintbeard   loads, sheet unchanged. His file answers "Fighting Style of Fighter 1":
                       the name of the choice, not of the group, so it stays as it is.
    Sister Maren, Pip Underbough   load, unchanged.
```

Picture: [mockup-4.png](mockup-4.png) (`mockup.html#rename`).

### The same, inside VS Code (no studio at all)

The text features do not need the studio. A language server gives them to VS Code, Zed or Neovim:

```
  VS Code, classes/cleric.yml
  ----------------------------------------------------------------------------------------
     Cleric 1 . 7 values . 1 check . 3 choices . 3 references              <- code lens
  40       HP: 5 * ClericLevel                      +10 -> HP 21 (Sister Maren)  <- inlay
  76       Cleric Spell List: 2nd-Level Cleric Spell                        <- squiggle
                              ~~~~~~~~~~~~~~~~~~~~~~
  hover, F12, Shift F12, F2: the same answers as in the studio
  ----------------------------------------------------------------------------------------
  The panels (Around, Sheet, Party, Trace) are the studio's page, opened in VS Code's
  Simple Browser tab next to the text. No second front end to build.
```

---

## The parts of the editor, one by one

Each part with what it answers, a before and after, and what it costs.

### Mistakes while you type (lint)

**Before.** Save, run the console, read one message, fix, run again. Three typos in three files take three runs,
and they come in the engine's order, not the files' order (measured in the engine research):

```
  round 1: races\dwarf.yml, line 8: unknown key 'ad'; expected one of: add, at_least, at_most, if.
  round 2: classes\cleric.yml, line 8: Cleric as first class requires 'Clerc 1', which is no layer.
  round 3: base.yml, line 41: 'DexterityMd' reads 'DexterityMd', which no layer defines.
```

**After.** 300 ms after the last key, all three are underlined at once, in their files, with the same words.
The Problems list has each, a click away.

```
  races/dwarf.yml 8:19       unknown key 'ad'; expected one of: add, at_least, at_most, if.
  classes/cleric.yml 8:11    Cleric as first class requires 'Clerc 1', which is no layer.
                             [ Did you mean Cleric 1? ]
  base.yml 41:15             'DexterityMd' reads 'DexterityMd', which no layer defines.
                             [ Did you mean DexterityMod? ]
```

**Two kinds of problem, never mixed:**

| Kind | Who says it | Example | Stops the rules loading? |
|---|---|---|---|
| **Mistake** (red) | The engine, in its own words, from `docs/rule-files.md` | `Rogue offers 'Stelth Training' for Skills, which is no layer and no group.` | yes |
| **Note** (blue) | The studio, from the rulebook's own patterns, never from D&D | `Divine Domain offers a group of one layer: Life Domain.` | no |

The notes worth having, all game-neutral (they come from the people research):

- A layer that differs from all its siblings: 37 of 37 weapons add 1 to `Weapons`; a homebrew weapon that does not gets a note.
- 228 levels require the level before; one that does not gets a note.
- A group that one layer joins and no choice offers: most likely a typo (`groups: Fighting Styl`).
- A feature whose words and numbers point at different things, when the tool can tell (the Gauntlets, below).
- A layer that changes no number: "words only", said as information. 106 of the 299 layers written are words only.
- A group of one layer offered by a choice: the player has one answer (`Divine Domain`, `Dwarf Subrace`).

A note can be silenced on one line with a comment the studio writes, so the rule file says why:
`# studio: one domain in the SRD`.

**Half-typed text never crashes.** Today an unclosed `[` followed by a line crashes the loader (11 of 44 half-typed texts
did, in the engine research). In an editor the text is half typed most of the time, so this is the first fix.

### What a line did, at the end of the line (inlays)

Grey text after a line says what it did on the chosen character. Only for the layer under the cursor, by default:
the whole file in grey is noise.

```
  sheet:
    Classes: 1                                 +1 -> 1
    HP: 5 * ClericLevel                        +10 -> HP 21
    ClericSpellSaveDC: 8 + Proficiency + WisdomMod      = 13
    ClericCantrips: { at_least: 3 }            wins: 3
  checks:
    Cleric with another class needs Wisdom 13: Classes <= 1 or Wisdom >= 13      holds
  choose:
    Spells:
      pick: ClericSpellsPrepared               asks 5 . picked 5
```

A line that did nothing says so, and why:

```
  ArmorBase: { at_least: 10 + DexterityMod, if: WearingArmor == 0 }    o did not apply
  Speed: { add: -10, if: Strength < 13 and SlowedByHeavyArmor == 1 }   o did not apply
```

The second is the answer to "why is Maren not slowed by her chain mail?", which the trace cannot give today:
a rule whose `if` is false leaves no step.

### A small line over each layer (code lens)

```
     Cleric 1 . on Sister Maren . 7 values . 1 check . 3 choices . 2 features . 3 references
  33   1:
     ...
     Cleric 3 . not on Sister Maren . Try it on her
  73   3:
```

Each piece is a link: "3 references" opens them, "Try it on her" adds the layer to a copy of the character and shows
the difference. On Maren, with a first spell of level 2 in the rulebook (tried on a copy):

```
  Cleric 3 on Sister Maren (a copy; maren.yml does not change)
    Level                    2 -> 3
    HP                      21 -> 30
    ClericSpellsPrepared     5 -> 6
    SpellSlots1              3 -> 4
    SpellSlots2                   2   new
    Still to choose
      Spells, for Cleric 1: pick 6, 5 picked          16 options: Lesser Restoration is new
```

### Hover: what this line does

Hover a value, a keyword or a name. For a value in a rule, the card answers three questions in this order:
what this line does, what it does on the chosen character, and where the rest of the number comes from.

```
  HP: 5 * ClericLevel
  ^^
  +---------------------------------------------------------------------+
  | HP  a value                         27 layers give it . none reads it|
  | This line, in Cleric 1     add 5 * ClericLevel                       |
  | On Sister Maren            +10, because ClericLevel is 2             |
  |---------------------------------------------------------------------|
  | HP is 21 on Sister Maren. Her four lines that give it:              |
  |   Base                          +6   ConstitutionMod * Level  base.yml:47
  |   Base: Cleric as first class   +3   3                        cleric.yml:14
  | > Cleric 1                     +10   5 * ClericLevel          this line
  |   Dwarf: Hill Dwarf             +2   Level                    dwarf.yml:29
  |---------------------------------------------------------------------|
  | add  Adds the amount. A bare formula is short for add.              |
  |      Rule files > Operations                                         |
  |---------------------------------------------------------------------|
  | 27 references   Explain on Maren   Pin to sheet                     |
  +---------------------------------------------------------------------+
```

The help for a keyword comes from `docs/rule-files.md`, which stays the one place it is written.
On a keyword alone (`at_least`, `follows`, `with`) the card is only that help, and an example from the rulebook.

### Go to definition, and peek

F12 on any name goes to where it is written. That is not always obvious in this rulebook:

| F12 on | Goes to |
|---|---|
| `requires: Cleric 1` | `classes/cleric.yml`, line 33, the `1:` of `name: Cleric` (a level is a layer) |
| `brings: Spell Slots` | `spell-slots.yml`, line 4 |
| `from: Divine Domain` | the group: a list of the layers that join it (here one, `Life Domain`) |
| `ClericLevel` in a formula | `counts: [Level, ClericLevel, CasterLevel]` in `cleric.yml`, line 31: no line of any `sheet` gives it |
| `Life Domain with Cleric 1` in a trace | `classes/life-domain.yml`, line 7, the part under `with` |

Alt F12 opens it inline (a "peek"), as in screen 3, so the author never loses their place.

### References, by meaning

Shift F12 lists every place a name is used, sorted by **what the place does with it**. A plain text search cannot,
because one name can be five things.

```
  ArmorBase                                               16 give it . 1 reads it
  gives   Base                                at least 10 + DexterityMod                    if WearingArmor == 0
          Monk 1                              at least 10 + DexterityMod + WisdomMod        if WearingArmor == 0 and ...
          Barbarian 1                         at least 10 + DexterityMod + ConstitutionMod  if WearingArmor == 0
          Draconic Bloodline with Sorcerer 1  at least 13 + DexterityMod                    if WearingArmor == 0
          12 armors: Padded Armor ... Plate Armor     at least 11 + DexterityMod ... 18
  reads   Base                                AC: ArmorBase
  -------------------------------------------------------------------------------------------
  Every line that gives it is at_least: the best one that applies wins.
```

The last line the studio can say from the operations alone, knowing nothing of armor.

The kinds of place, for every name in the rulebook:

| A name is | The places that use it |
|---|---|
| a value | gives (`add`, `at_least`, `at_most`, a bare formula, `counts`), reads (a formula, an `if`, a check, a `pick`, a `{ }` in a description), follows |
| a layer | is written, requires, brings, waits for (`with`), is offered by name in `from`, is added by `adds_to`, is named in a character file |
| a group | is joined (`groups`), is offered (`from`), is added to (`adds_to`), is added |
| a choice | is asked (`choose`), is answered in a character file (`picks`) |
| a feature | is written; a feature is named by nothing else |

"Where will my new layer show up?" is references two hops deep: the layer joins a group, choices offer the group.
For a homebrew cantrip in `Wizard Cantrip`:

```
  Frost Spark  -- joins -->  Wizard Cantrip
                                +-- offered by Wizard 1, Cantrips               classes/wizard.yml:60
                                +-- offered by High Elf, Cantrip                races/elf.yml:32
                                +-- offered by Pact of the Tome, among 6 groups  classes/warlock.yml:271
```

### Rename, by meaning

F2 on a name renames **that thing**: the group, or the choice, or the layer, never every line that happens to spell it.
The preview lists each line, and the studio replays every character of the party on the renamed text before it
writes anything (screen 4).

Rename the **choice** instead, and a character file has to change too, or it stops loading.
On a copy, with only the rule file changed, the console says:

```
fighter.yml, line 27: no layer of the character asks for Fighting Style of Fighter 1.
```

So the rename preview for the choice lists line 27 of `characters/dnd5e/fighter.yml` with the rule line, and changes both.
A rename writes text only where the name is: comments, blank lines and `{ add: 2 }` stay exactly as they were.

### Completion

Typing offers what can go there, with what it is:

```
  sheet:
    Mel|
       +-----------------------------------------------------------------+
       | MeleeAttack               Weapon Attacks . read by 22           |
       | MeleeDamage               Weapon Attacks, Raging . read by 22   |
       | MartialMeleeProficiency   Weapon Attacks, Pact of the Blade . 18|
       +-----------------------------------------------------------------+
       What a weapon adds to its attack and its damage, by kind, before the
       proficiency bonus. A melee weapon: Strength.          weapons.yml:22
```

The explanation under the list is the author's own comment over the line that starts the value.
The comments of this rulebook are good, and this is where a DM reads them.
Keys are completed from the keywords of the place (under a line of `sheet`: `add`, `at_least`, `at_most`, `if`),
and layer and group names after `requires`, `brings`, `from`, `groups`, `adds_to` and `with`.

### The outline

The layers of the file, and its levels, with what each one does in a few words. Two things make it more than a list:

- **What repeats across levels is folded into one row.** The Cleric's numbers that grow, which the author checks
  against the table of the book, read in one glance instead of across 192 lines:

  ```
  THE SAME AT SEVERAL LEVELS
    Ability Score Improvement        4  8  12  16  19
    ClericCantrips        3 > 4 > 5  1  4  10
    ChannelDivinityUses   1 > 2 > 3  2  6  18
    DestroyUndeadCR       1/2 > 4    5  8  11  14  17
    requires the level before        2 to 20
  ```

- **A file with one long layer is cut by the author's comments.** `base.yml` is one layer of 81 values; its outline is
  its comments: "Entered by the player", "Every way to work out the armor class...", "Saving throws", "Skills".

### Around: the graph under the cursor

A small graph of the layer, group or value under the cursor, one hop out by default, two on demand.
It follows the cursor, like the outline. It is the "local graph" of a notes app, not a map of the rulebook:

```
                                                 +-> brings   Spell Slots (follows CasterLevel)
  Cleric as first class --requires-+             +-> offers   Cleric Cantrip    a group of 7, she picked 3
  Cleric 2 -------------requires---+--> Cleric 1 +-> offers   Divine Domain     a group of 1: Life Domain
  Life Domain -------waits for-----+             +-> adds to  Cleric Spell List
                                                      + 1st-Level Cleric Spell (15)       from Cleric 1
                                                      x 2nd-Level Cleric Spell, no such name   from Cleric 3
```

What it draws, on purpose:

- A broken name is drawn broken, where it is (the `x`), as Twine draws a link to nowhere.
- For a value, who **wins**: `ArmorBase` draws Chain Mail as the winner and Base as "did not apply", never a sum.
- Order is never drawn as priority: the order of layers changes no number, and the graph never stacks them.

### The sheet, live

The sheet of the chosen character, worked out by the real engine after every pause in typing, as the console prints it.
Three filters: **this file** (the values the open file gives or reads, 17 for `cleric.yml` on Maren),
**pinned**, **all** (110 values for Maren). The value of the line under the cursor is lit.

What the sheet shows is not designed here: which values a game's sheet shows, and how, is a question for each game,
set aside for now. The panel prints what the console prints.

When the rules stop loading (a mistake is being typed), the panel keeps the **last good sheet**, with a banner that says so.
This is the honest cheap version; a sheet that survives a mistake needs engine work (see below).

### The bottom panel

| Tab | What it shows |
|---|---|
| Problems | Mistakes and notes of the whole rulebook, and of the party's character files |
| References | The last Shift F12, by meaning; a rename preview |
| Party | What the unsaved change does to every character of the party: values, lines of features, checks, choices that open |
| Trace | Why a number is what it is, with the lines that did not apply, and the branch a formula took |

The Party tab is the most important tab for everyone but the author typing a single layer: it answers "what does this change?",
which 8 of the 20 stories in the people research needed.

---

## How each person does their top jobs

Short walk-throughs. "Studio" is the app; most steps work in VS Code too, without the panels.

### The rule author

**"Give the Cleric its spells of level 2."** (Screen 1.)

1. In `classes/cleric.yml`, level 3, type `adds_to:` and `Cleric Spell List: 2nd-Level Cleric Spell`.
2. 300 ms later the name is underlined: `... which is no layer and no group.` The sheet panel keeps Maren's last good sheet.
3. Pick the fix "Start `spells/2nd-level.yml` with Lesser Restoration in it". The studio writes a new file with one layer
   shaped like the spells of level 1, the group filled in, the facts left for the author:
   ```yaml
   # The spells of level 2 of the System Reference Document 5.1, one layer each, in alphabetical order.
   name: Lesser Restoration
   groups: [2nd-Level Cleric Spell]
   about:
     Level: 2
     School: Abjuration
     Casting Time: 1 action
     Range: Touch
     Components: V, S
     Duration: Instantaneous
   features:
     Lesser Restoration: You touch a creature and end one disease or one condition on it. ...
   ```
4. The underline goes. Over level 3 the lens says "not on Sister Maren . Try it on her". One click shows HP 21 to 30,
   a second slot level, and the Spells choice open again with 16 options, Lesser Restoration new.

**"Is every number at its level, as in the book?"**

1. Open `classes/cleric.yml`. The outline's "The same at several levels" lists the numbers that grow and where.
2. Compare with the book's table: `ChannelDivinityUses` 1 at 2, 2 at 6, 3 at 18. Done, without scrolling.
3. For a whole table level by level, the command "Levels of Cleric on Maren" opens a tab with one row per level,
   worked out by adding the next level to a copy. (This view is better done in a concept with tables at its centre;
   here it is a tab, not a home.)

**"Rename the group Fighting Style."** (Screen 4.)

1. F2 on `from: Fighting Style` in `classes/fighter.yml`, line 46. The box says what kind of name it is: the group.
2. Type `Combat Style`. The preview lists 8 lines in 3 files, and the 22 lines that spell the same words and stay.
3. The Party check shows Borin's file is not touched: it answers the choice of that name, not the group.
4. Rename. The note in the Around graph stays worth reading: Paladin 2 and Ranger 2 name four styles one by one,
   so a new style in the group reaches only the Fighter and the Champion.

**"Who else gives ArmorBase, before I add Draconic Resilience?"**

1. Shift F12 on `ArmorBase`. The references say 16 lines give it and every one is `at_least`.
2. The author sees that a sorcerer who is also a monk keeps the better of the two, which the rulebook's README
   already lists as a known gap. They decide with open eyes.

### The DM

The DM knows the game and barely knows the keywords. They add to the author's rulebook, never edit it,
and come to see what a change does to their party.

**"Make Gauntlets of the Brawler: +1 to hit with melee weapons."** (Screen 2.)

1. Open the table `Friday`. The author's `rules/dnd5e` is there, read only; the table's own folder is `homebrew/`.
2. Ctrl P, `Shield`, then "New layer like this one". The studio copies the Shield into `homebrew/items.yml`
   with a comment that says where it came from, and puts the cursor on the name:
   ```yaml
   # Made with "New layer like Shield".
   name: Gauntlets of the Brawler
   sheet:
     MeleeAttack: { add: 1 }
   features:
     Gauntlets of the Brawler: +1 to hit with melee weapons.
   ```
   They changed one line, with completion explaining `MeleeAttack` in the author's words.
3. The layer is tried on the whole party at once, saved nowhere. The Party tab shows Borin `+6 -> +7` on his longsword,
   Maren `+4 -> +5` on her mace, and Pip: unarmed strike `+1 -> +2`, rapier and dagger unchanged.
4. The note under the feature says why: Pip's rapier takes Dexterity, and the +1 rides on Strength.
   The DM decides whether the words or the number are what they meant.
5. "Give it to..." Borin: one line added to `layers` in Borin's file.

**"Where will my new cantrip show up?"**

1. Write it as "New layer like Fire Bolt": it joins `Wizard Cantrip`.
2. The lens over the layer says "offered by 3 choices"; the Around graph draws them: Wizard 1, the High Elf, the Pact of the Tome.
   The High Elf is the surprise, and it is right by the book.

**"At our table every level gives the whole hit die."** The honest case.

1. The DM writes the natural thing in `homebrew/house-rules.yml`:
   ```yaml
   name: Max Hit Points
   sheet:
     HP: { add: 3 * ClericLevel + 4 * FighterLevel }
   ```
2. It loads. The Party tab does not: on Borin, `Max Hit Points (HP: add 3 * ClericLevel + 4 * FighterLevel) reads 'ClericLevel', which nothing defines.`
3. The quick fix rewrites it as parts that wait for each class (`with: Cleric 1: ...`, `Fighter 1: ...`), which works add-only.
   The Party tab then shows `HP 14 -> 18` on a fighter of level 1, which is wrong: the first level already gives the whole die.
4. The studio can show this. It cannot make it easy: changing what the author wrote is a fork today, or a patch the studio keeps
   next to the table. Whether a file may change a layer of another file is a question for the engine, not for the editor.

### The player

**"Why is my AC 18? Why doesn't my Dexterity count?"** (Screen 3.)

1. Open `maren.yml` in the studio; the sheet panel shows her sheet. Click `AC 18`.
2. The Trace opens: Base adds `ArmorBase`, Chain Mail wins it with 16, Base's own line did not apply because
   `WearingArmor == 0` is false, the Shield adds 2. Each line clicks to its file.

The honest part: a player does not want an editor around their sheet. The same Trace and sheet can be served alone,
as a page (`myrpg studio --sheet maren.yml`), with no file tree and no YAML. That page is the player's tool;
the editor is not.

**"I picked four spells and it still says pick 4."**

The character file is linted like a rule file. In `maren.yml`, on the line of her spells:

```yaml
picks:
  Cleric 1:
    Spells: [Bless, Healing Word, Shield of Faith, Guiding Bolt]
                                     ~~~~~ you have Bless already: Life Domain with Cleric 1 brings it. Pick another.
```

Saying **why** an answer does not fit is engine work (the engine knows that it does not, not why).

### The engine developer

**"I'm adding a keyword. How does the YAML read?"**

1. Open a scratch file in the studio. It is read with the real `rules/dnd5e`, never saved into it.
2. Write the candidate shapes side by side; the sheet panel and the problems follow each one.
3. Hover shows the keyword's section of `docs/rule-files.md`; the JSON schema gets the keyword in the same pull request,
   and a test checks the two agree.

**"A player says their number is wrong."**

1. Open their character file. Click the number. The Trace shows the steps, and the lines that did not apply.
2. "Copy as test" writes the character, the value and the steps as a test in the style of the D&D tests in `tests/`.

**"Did my engine change move any sheet?"**

The Party tab compares sheets before and after a change of the **rules**. A change of the **engine** is a different
before and after (two builds), which a running studio does not hold. That job is better as a console command,
`myrpg diff`, over the party folder, whose output a pull request can show. The studio shows the same diff when it is given one.

### The fifth person: who reviews a change

A pull request of rule files is a YAML diff. The most useful thing for the reviewer is the Party tab as text:
"these sample characters changed like this". The same `myrpg diff` gives it to a pull request comment.

---

## Challenging the ideas

### "Go down to the single YAML if necessary"

For the author it is the other way round. **The YAML is where they live, and the views are where they go to check.**
The YAML is the right level for what an author does most: formulas, prose, comments, copying a layer to make another,
and the precision of `Speed: { add: -10, if: Strength < 13 and SlowedByHeavyArmor == 1 }`. It is the wrong level for
"where is this wired?" and "what does this change?", and those questions are answered next to the text, not instead of it.

For the DM and the player the original phrasing is right: the YAML should be one click away, never the start.
This concept starts the DM at a file anyway, and that is its main weakness (see below).

### "A layered, blockish way to see the big picture"

The big picture is three different pictures, and an editor can hold each of them small:

| Picture | Answers | In this concept |
|---|---|---|
| The map of the rulebook: layers, groups, choices | how is the game wired? | the Around graph, one or two hops around the cursor |
| The stack of a character: which layers, in which order | how is she built? | the Stack section of the sheet panel |
| The tree of a number | where does 18 come from? | the Trace tab |

Blocks are drawn only where they tell the truth: they never stack to look like priority (the order changes no number),
never sum `at_least` lines (the best one wins), never let a DM drop "2d6 fire" onto a weapon's line of text.
None of the pictures edits. A picture that edits has to write YAML, and writing YAML back through a library
loses the comments (`base.yml` keeps 0 of its 22 comment lines through YamlDotNet). In a project where readable YAML
is the first rule, that is a deal breaker.

### "Maybe a linter, search and references"

- **The linter already exists: it is the engine.** It is strict, and its messages are good. What is missing is all of them
  at once, while typing, at a column. Do not write a second set of rules; add notes only for what loads fine and is
  probably wrong, from the rulebook's own patterns.
- **Search that matters is search by meaning.** Text search finds "Fighting Style" in 30 lines; those are five different things.
- **References are the big picture of an editor.** "Who gives ArmorBase", "who offers Bless", "where does my cantrip show up"
  are reference questions. Of the three ideas, references matter most.

### "This is where the DM tweaks stuff and creates new rules and items?"

**Creating, yes.** An item, a spell, a feat is a new layer in the table's folder. Groups wire it in without touching the
author's files. What the DM needs is a template to start from, completion that explains, and the Party tab.

**Tweaking, only half.** Changing what the author wrote (the Shield's `+2`, a hit die) edits the author's file.
The studio can keep such an edit as a visible patch next to the table, so it survives a new version of the rulebook
and shows what the table changed. But a DM who must think in patches is not having an easy time. The real answer
(may a layer change another file's layer?) belongs to the rule files, and is an open question.

---

## What it needs from the engine

Every item is about files, places, mistakes and traces. None brings D&D into the C# engine.
The numbers in the first column are the ones of the engine research (`research/engine.md`), which measured each.

| # | The editor needs | Because of | Today | Change | Cost |
|---|---|---|---|---|---|
| 1 | Never crash on half-typed YAML | everything: the text is half typed most of the time | an unclosed `[` throws `InvalidOperationException` | `YamlFile.Documents` turns anything the YAML reader throws into a mistake at its line | XS, a bug fix |
| 2 | A mistake as data: file, line, column | underlines at the right place | file and line only inside the text | `File`, `Line`, `Column` on the exception | XS |
| 6 | Read the editor's unsaved texts | lint as you type, trying a change on the party | `Rulebook.Load(folder)` | `Rulebook.Load(files)`, a list of name and text | S |
| 11 | Every mistake at once | lint as you type | stops at the first | `Rulebook.Check(files)` returns the list; one per file comes almost free | M-L |
| 9, 10, 3 | An index: every name, its kind, what each place does with it, file, line, column | go to definition, references, rename, completion, outline, Around | the reader keeps most of it privately, then drops it | keep it, public, in `MyRpg.Rules` | M |
| 7 | A step keeps its rule: formula, file, line | inlays, the hover's table, trace lines that click | a step has the amount and the reads | one property on `Step`; `Formula` gives its text and place | S |
| 12 | The rules that were asked and gave nothing | "did not apply", the why-not trace | no step at all | the last pass keeps them, with what their `if` read | M |
| 5 | Work a formula out on a sheet | stepping through an `if`, watches | `SheetReader` cannot be made outside | a public way to read a sheet | XS |
| 4 | The laid-out stack of a character | the Stack section | private | `Character.Stack` public | XS |
| 13 | A sheet that survives a mistake | the sheet panel while typing | one bad formula and there is no sheet | `TrySheet`: the sheet as far as it goes, and the mistakes | M |
| 16 | The formula of a check and of a feature's `if` | hover and inlays on checks | a delegate | keep the formula next to it | S |
| new | Why an answer does not fit a choice | the player's "still says pick 4" | the engine knows it does not, not why | a reason per pick | S-M |
| 15 | The keywords as a JSON schema | keys and help in VS Code with no server | none | a hand-written file and a test against drift | S |
| 18 | Rename that changes character files | rename of a choice or a layer | nothing | the index, plus text edits at the node's place | M, tooling |

Not needed: reloading one file alone. The whole rulebook reads again in 20 to 48 ms, and an edit, a reload and a
replayed sheet take about 66 ms; a rulebook ten times bigger would still be fast enough.

One rule for every tool that writes: **change the text at the node's place, never rewrite a file.**
"New layer like" appends a new layer at the end of a file; a rename changes the characters of the name;
nothing goes through a YAML library's writer.

### How the editor reaches the engine

One core in `MyRpg.Rules` (check the texts, keep the index), and on top of it one **language server**, a small
.NET program that speaks the protocol every editor speaks. The research spike ran one in 240 lines on the real
`cleric.yml`: go to definition across files, the engine's mistake shown 140 to 160 ms after a change, a hover with the
steps of a sample character.

```
  VS Code / Zed / Neovim  ---+
                             +---  language server (.NET)  ---  MyRpg.Rules core  ---  MyRpg.Core
  MyRpg Studio (browser)  ---+         the same answers           check, index          the sheet
     CodeMirror 6, 139 KB              everywhere
     + the panels
```

The studio is `myrpg studio rules/dnd5e`: a local web server on the real engine, and a page with CodeMirror 6
(bundled once, 139 KB compressed, no build step in the app). Its marks, hovers and completions come from the same
language server, so VS Code and the studio can never disagree.

---

## Decisions to make, with pros and cons

### 1. Its own studio, VS Code only, or both?

| | Pros | Cons |
|---|---|---|
| **VS Code (and Zed) only, through the language server** | Least to build: 3 to 5 days on the core. The author keeps their editor, git, search, themes. | No panels except a page in the Simple Browser. A DM must install a code editor. |
| Its own studio only | One product, its panels designed in. A DM double-clicks one file. | Weeks of editor shell (tabs, panels, shortcuts) that VS Code already has. Authors give up their editor. |
| **Both, on one language server** | Each person in the right place; one set of answers. | Two front doors to keep; the panels exist only in the studio. |

**Lean: both, in that order.** The language server first, because it is cheap and the author benefits at once.
The studio second, as the place for the panels and for the DM.

### 2. Whose values show in the grey text?

| | Pros | Cons |
|---|---|---|
| **One chosen character** at a time (Maren) | Concrete numbers, readable; matches how Inky keeps one playthrough | A change that does nothing on Maren looks like it does nothing |
| No character: only rulebook counts | Never misleading | Abstract: "27 layers give HP" says less than "+10 -> HP 21" |
| Every character of the party, side by side | Complete | No room on a line |

**Lean: one chosen character in the text, the whole party in the Party tab.** The Party tab is not optional:
it is what keeps the grey text honest.

### 3. How much grey text?

Values on every line of a 192-line file is noise. **Lean: the layer under the cursor** (the default in the mockup),
with "all" and "off" one click away.

### 4. What does the sheet panel show while the rules do not load?

| | Pros | Cons |
|---|---|---|
| **The last good sheet, with a banner** | Free today | Stale while you type a long change |
| The sheet as far as it goes, the broken line marked | Live, and shows exactly what broke | Engine work (item 13), and a new idea to document |
| Nothing until it loads | Simple | The panel blinks out on every typo |

**Lean: the last good sheet first; the partial sheet when the debugger matters.**

### 5. Where do sample characters live?

They are the party for the DM, the test cases for the author and the corpus for the developer. They cannot sit inside
the rulebook folder, where every `.yml` is read as a rule. **Lean: a folder next to it, `characters/dnd5e`, which the studio
opens with the rulebook.** Today it holds one character, Borin.

### 6. House rules: add-only, or patches?

| | Pros | Cons |
|---|---|---|
| **Add-only: a table folder on top** | The author's files never change; a new version of the rulebook just works | Some tweaks become awkward (the max hit points) or impossible |
| Patches kept by the studio | Every tweak possible, and visible as a list | A second idea next to the rule files; the patch can stop applying after an update |
| A keyword to change another file's layer | Every tweak in plain rule files | Engine work, and "where does this number come from" gets harder |

**Lean: add-only first, patches shown honestly when an edit is the only way; decide on a keyword after real DMs try it.**

### 7. Which notes are on by default?

Every note is a small opinion. **Lean: only those that come from the rulebook's own patterns** (a sibling that differs,
a group joined once and never offered, a level that does not require the one before), and "words only" as information.
Never a note that needs to know D&D.

---

## Pros and cons, and where it is weak

### What is strong

- **The source stays the source.** Nothing writes YAML but text edits at the name's place. No picture can drift from the files,
  and every change ends as a git diff a person can review.
- **It meets the author where they are.** They already write YAML in an editor. This gives them the engine's knowledge
  at the line, without asking them to move.
- **Text is better where most of the rulebook is.** Formulas with branches, weapons' lines of text with formulas in braces,
  49 spells of prose, comments that carry the intent. Text shows all of them as they are.
- **References answer most big-picture questions** (7 of the 20 stories), and they work in any editor that speaks the protocol.
- **It is the cheapest to start.** A schema in a day, a language server in a week on the core: useful before any studio exists.
- **It is familiar.** F12, Shift F12, F2 and Ctrl P mean what they mean everywhere. Nothing to learn but the rule files.
- **It stays game-neutral by construction.** Every hint comes from the engine's words: layers, values, groups, choices.
  The test for every view: does it make sense on `rules/couriers`, which has no classes and no levels? Every part above does.

### Where it is weak

- **The DM's first screen is a file.** "New layer like", completion and the Party tab soften it, but a DM who has never
  seen YAML still has to read `MeleeAttack: { add: 1 }`. A concept that starts the DM at the party, or at a form, serves
  them better. This one serves them second.
- **The player has no reason to open it.** Their need is the Trace and the sheet, which must be served as a page of their own.
- **There is no map of the whole rulebook.** The file tree is the author's folder layout, not the game's shape:
  12 classes, their subclasses, 9 races, 37 weapons. Someone new to `rules/dnd5e` has no overview here beyond Ctrl P
  and the README. The Around graph is deliberately small. A concept with a map at its centre beats this one at
  "show me the game".
- **Many alike things are read one at a time.** 37 weapons and 49 spells are a table, and the YAML shows them as
  457 and 595 lines. A read-only table view of a group would help, and it is not what an editor is good at.
- **The screen is crowded.** Editor, three side panels and a bottom panel need 1440 pixels. On a laptop the panels must
  fold away, and what folds first decides who the tool is for.
- **Most of the magic waits for the engine.** Without "every mistake at once" (M-L) the linter shows one mistake per file,
  or one per run, and an editor that does that feels broken. Without "rules that gave no step" (M) there is no "did not apply".
- **The grey text shows one character.** A change that breaks Pip is silent on Maren. The Party tab fixes it only if the party
  covers enough: a druid change shows on nobody in a party of a cleric, a fighter and a rogue.
- **Building an editor shell is real work.** CodeMirror gives the text editing; tabs, panels, shortcuts, find and replace,
  settings are still weeks, and the risk is a studio that is a worse VS Code. The language-server-first order limits that risk.
- **Two scopes in one hover.** "27 layers give HP" is about the rulebook; "21 on Sister Maren" is about one character.
  The card must say which is which on every line, or it confuses.

### In one table

| | Rule author | DM | Player | Developer |
|---|---|---|---|---|
| Fit | very good: their home, made smarter | fair: works through templates and the Party tab, still YAML | poor in the editor; good as a sheet page | good: scratch file, Copy as test, the Trace |
| Their first question | Is it right? Mistakes, references, notes | What does this change? Party tab | Why is it like this? Trace | What did I break? Party, or `myrpg diff` |

---

## An order to build it in

Each slice is useful on its own, and none needs the next.

| Slice | What | Cost | Who gets what |
|---|---|---|---|
| 0 | Engine fixes 1 and 2 (no crash on half-typed YAML; mistakes as data). A JSON schema for rule and character files. | 1-2 days | Authors in VS Code: keys checked and completed, keyword help on hover |
| 1 | The core in `MyRpg.Rules`: read texts, one mistake per file, the index. A language server and a small VS Code extension. | 1-2 weeks | Squiggles from the engine, F12, Shift F12 by meaning, hover with the chosen character's steps |
| 2 | `myrpg studio`: CodeMirror, Problems, the sheet panel (last good sheet), the Party tab (sheets compared by the tool) | 1-2 weeks | The DM can try a change on the party; everyone sees the sheet move as they type |
| 3 | Steps that keep their rule (7), rules that gave no step (12): inlays, the Trace with "did not apply", the Around graph, the outline's folding | 1-2 weeks | The debugger: why, and why not |
| 4 | The DM's table: a folder on top, read-only author files, "New layer like", "Give it to"; rename by meaning with the party replayed | 1 week | Homebrew without forking; safe renames |
| 5 | Every mistake at once (11), a sheet that survives a mistake (13), why a pick does not fit | 1-2 weeks | The linter feels finished; the player's "still says pick 4" |

The first slice is worth doing whatever concept is chosen: every concept needs the core, and every author gets the editor features.

---

## What is real in the mockups

[mockup.html](mockup.html) is one self-contained page with four states: `#write` (mockup.png), `#table` (mockup-2.png),
`#debug` (mockup-3.png) and `#rename` (mockup-4.png). Its YAML is pasted from the real files when the page is built,
and coloured by a small highlighter that knows the keywords of `docs/rule-files.md`.

| In the mockups | Where it comes from |
|---|---|
| `base.yml`, `classes/fighter.yml`, `classes/cleric.yml`, Chain Mail of `equipment/armor.yml` | the real files, line for line |
| The two lines at level 3 of `cleric.yml` (`adds_to` ... `2nd-Level Cleric Spell`) | typed on a copy; the mistake message is the engine's, from the console on that copy |
| `spells/2nd-level.yml` with Lesser Restoration | written on a copy, to get the real numbers of "Try it on her" |
| Borin Flintbeard | `characters/dnd5e/fighter.yml`, as it is |
| Sister Maren (Hill Dwarf Life cleric 2, chain mail, shield, mace) and Pip Underbough (Lightfoot Halfling rogue 1) | character files made for the mockup, worked out by the real console |
| `homebrew/items.yml`: Ring of Protection, Gauntlets of the Brawler | made for the mockup on a copy; every number in the Party tab comes from the console with and without them |
| Sheet values, steps, read counts, group sizes, line numbers | the console and the engine research's export of the rulebook |
| "did not apply", "words and the number differ", "the best line wins" | worked out by hand from the rules, as the engine would say them once it keeps the rules that gave no step (item 12) |
| Notes such as "a group of one layer" | the rule as stated in this concept; no tool computes them yet |
| Timings in the status bar (41 ms) | the order of magnitude measured in the research, not a live number |

The source of the page, the YAML it pastes in and the script that builds it are in `data/` and `work/` next to this file:
`data/mockup.src.html`, `data/src-*.yml`, `work/build.mjs`. The pictures were taken with headless Edge at 1440 by 900.
