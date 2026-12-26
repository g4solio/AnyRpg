# Sheet first: the character is the home

One concept for the rulebook environment, from one angle: **you start from a sheet**.
You open a character, ask why a number is what it is, follow the answer into the rules,
change a rule or make a homebrew item, and see the sheet before and after, as a diff.
The rulebook map and the YAML are reached from the sheet. When no sheet leads to a rule, search (Ctrl K) opens it,
and the studio builds a stand-in character to show it at work.

Every number, name and line below is real: the console program run on `rules/dnd5e` at `6bcab97`,
on copies in the scratch folder when a rule was changed. Nothing in `C:\Code\MyRpg` was changed.
[How this was checked](#how-this-was-checked) lists the files.

Pictures: [mockup.png](mockup.png) (the home screen) and [mockup-2.png](mockup-2.png) (trying a change).
Both are static HTML pages built from the console's output: [mockup.html](mockup.html), [mockup-2.html](mockup-2.html).

## In short

- **The idea.** The home screen is a character's sheet, shown as the console prints it. Click any number and a panel says
  why: the steps, the rules that did not apply and why not, and the line of YAML behind each step.
  From there you change a rule or write a new layer, nothing is saved yet, and the sheet shows what changed,
  on this character and on the rest of the party.
- **Why this angle.** The player and the DM start from a character: "why is my sheet like this?", "what does this do to my party?".
  The developer's two everyday questions, "a player says this number is wrong" and "did my engine change move a sheet?", are about characters too.
  Only the author starts from a file. And "show what changed on real characters" was the most needed thing in the research (8 of 20 stories).
- **What it is good at:** explaining a number, trying a change safely, catching surprises before the table does
  (the Gauntlets of the Brawler give Pip nothing on his rapier: see [the DM](#the-dm)).
- **Where it is weak:** a character only shows the layers it has (Borin has 22 of 544).
  A change to the Druid is invisible on a party of fighters. A **stand-in**, a throwaway character the studio builds around the changed layer,
  closes part of that gap (tried below on a Circle of the Land house rule that none of the party sees).
  But "where does my new cantrip show up?" is a question about the rulebook, not about any character.
  The concept reaches the map for those, and the map is a second-class citizen here.
- **What it needs from the engine:** the first screen works on today's public API, plus making a character's stack public.
  Its best parts, the line behind each step and "why not", need about a week of game-neutral engine work.

## The idea in a paragraph

MyRpg already keeps every number's story: `myrpg rules/dnd5e fighter.yml AC` prints the steps behind 17.
Sheet first puts that story at the centre and makes every part of it clickable.
A character is only decisions, so it can be replayed on changed rules in a couple of milliseconds:
the environment keeps a few characters loaded (a party, or a rulebook's sample characters),
re-reads the rules after every pause in typing, replays them all, and shows the difference.
The YAML stays the source, edited as text at the line a step points to. The rulebook as a whole is shown only
from something you clicked: "16 layers give ArmorBase, Borin has 2 of them".
It is a debugger whose program is the rulebook and whose test case is a character.

```
   the sheet  ---- click a number ---->  why: the steps, and the rules that did not apply
       ^                                   |
       |                                   +-- click a step --> its line of YAML  --+
       |                                   |                                         |
       |                                   +-- "in the rules" --> who else gives    |
       |                                          this value (the map, centred)      |
       |                                                                             v
       +------------ before and after, on every character of the party <---- change it
```

## The screens

Seven views, all in the same window. Two are drawn as mockups: the home (1) and trying a change (4).

### 1. Home: the sheet, and why

[mockup.png](mockup.png). Borin Flintbeard, the sample fighter of the repository, with AC clicked.

```
+-------------------------------------------------------------------------------------------------------+
| MyRpg Studio   friday-table > Borin Flintbeard      [Go to a value, a layer, a group  Ctrl K]  [Try a change]
+--------------------------+--------------------------------------------+-------------------------------+
| PARTY                    | Borin Flintbeard                           | Why   Read by   Watch         |
| > Borin Flintbeard 1 open| friday-table/party/borin.yml               |                               |
|   Sister Maren           | [1 choice open] [no check fails] [5 passes]| AC 17   2 steps, 1 did not apply
|   Pip Underbough         |                                            | + add 16   Base     base.yml:54
|                          | Sheet  Layers 22  Choices 6  Checks  History|     AC: ArmorBase             |
| LAYERS ON BORIN  22      |--------------------------------------------|   ArmorBase 16  the best wins |
| * Base          AC add 16| ! Still to choose: Skills, for Fighter as  |   v at least 16  Chain Mail   |
|   > Weapon Attacks       |   first class: pick 2 of 8   [Compare]     |       armor.yml:84      WINS  |
|   + Fighter as first cl. |                                            |   x at least 11  Base         |
| / Player     6 typed in  | Values 101   [filter]  [In the trace of AC] |       base.yml:53  DID NOT APPLY
| * Fighter 1              |  Level       4  Classes      1  FirstCl. 1 |       WearingArmor == 0 is    |
|   > Simple Weapon Prof.  |  Races       1  Backgrounds  0  Strength 18|       false: it is 1, from    |
|   > Martial Weapon Prof. |  ...                                       |       Chain Mail              |
|   + Defense Fighting St. |  [AC 17]        StrengthSavePr. 1  ...     | + add 1    Fighter 1: Defense |
|        AC add 1          |  ...                                       |     Fighting Style            |
| * Fighter 2              |                                            |     WearingArmor == 1: holds  |
| * Fighter 3              | Features 18                                |   16 + 1 = 17                 |
|   + Champion             |  Unarmed Strike   +6 to hit, 5 bludgeoning |-------------------------------|
|     ... Champion with F3 |  Second Wind      regain 1d10 + 4 ...      | IN THE RULES                  |
| * Fighter 4              |  Defense  [AC]    +1 to AC while ...       | 16 layers give ArmorBase.     |
|   + Strength +1  x2      |  ...                                       | On Borin: Chain Mail, Base    |
| * Dwarf                  |                                            | Not: Monk 1, Barbarian 1, ... |
|   > 4 weapon prof.       |                                            |-------------------------------|
|   + Hill Dwarf           |                                            | rules/dnd5e/equipment/armor.yml
| * Chain Mail  ArmorBase  |                                            |  84  ArmorBase: { at_least: 16 }
|                          |                                            | [New layer like this] [Edit]  |
+--------------------------+--------------------------------------------+-------------------------------+
| rules/dnd5e 45 files . friday-table/homebrew 0 files . 0 mistakes . read in 31 ms . sheet in 1.4 ms   |
+-------------------------------------------------------------------------------------------------------+
   *  added by the player     +  picked for a choice     >  brought by a layer     ...  a part     /  typed in
```

Three columns, each answering one question:

| Column | Question | What it holds |
|---|---|---|
| Left | Who, and what are they made of? | The party, and the **stack** of the chosen character: the 22 layers the sheet is built from, each marked by how it came (added, picked, brought, a part). The layers that give the clicked value light up. |
| Centre | What is the sheet? | The sheet **as the console prints it**: About, every value in the order of the rules, the features with the layer that gave each, what is still to choose, the checks that fail. The studio adds only tool aids: a filter, the values in the trace of the clicked one tinted, and change marks. |
| Right | Why? | The steps of the clicked value as a tree you can open, with the rules that did not apply; who else gives this value in the rulebook; the line of YAML of the step you point at. |

The tabs above the sheet are other ways to read the same character: **Layers**, the stack as a list with what each layer gives;
**Choices**, the 6 choices with their answers and the one still open; **Checks**, the checks of his layers and whether each holds;
**History**, the before and after of every save made in this session, newest first, so "what did my last three edits do to Borin?" is one scroll.

How a game lays out its sheet (which values a player sees first, in what boxes) is the per-game question the user has set aside.
This concept does not design it. It shows the sheet the way the console does, and it works the same on the couriers.

The stack on the left is the "layered" picture, and it is an honest one: 22 rows, the real order of the engine,
the real nesting (`Fighter 3` asked for `Champion`; `Champion with Fighter 3` is its part).
It is **not draggable**. The order changes no number, so moving a layer up would promise something the engine does not do.
The panel says it once, under the trace: every add first, then every at least, then every at most.

### 2. Why, all the way down

The trace is the console's `Explain`, opened like Excel's "trace precedents": each value a step reads can be opened in place.
Two things are added to what the console prints: the rules that **did not apply**, and the **branch** a formula took.

Why is Borin not slowed by his chain mail?

```
  Speed 25
  + add 0     Base          Speed: 0                                             base.yml:48
  + add 25    Dwarf         Speed: { add: 25 }                                   races/dwarf.yml:9
  x add -10   Chain Mail    Speed: { add: -10, if: Strength < 13 and SlowedByHeavyArmor == 1 }
                                                                                 equipment/armor.yml:85
              did not apply:   Strength < 13     and   SlowedByHeavyArmor == 1
                               18 < 13   no            0 == 1   no
                                                       SlowedByHeavyArmor 0:  Base add 1, Dwarf at most 0
```

The console today prints the first two lines and nothing about the chain mail, so "why not?" has no answer.
The third line is engine work ([what it needs](#what-it-needs-from-the-engine), item 12).

The branch of a formula needs no new step: the engine already records only the values a step really read.
Pip's `FinesseAttack` step reads `StrengthMod, DexterityMod`, and Borin's reads `StrengthMod, DexterityMod, MeleeAttack`.
The panel turns that into words, part by part, like Excel's "evaluate formula":

```
  FinesseAttack 3, on Pip      if(StrengthMod >= DexterityMod, MeleeAttack, DexterityMod)
    if     StrengthMod >= DexterityMod     -1 >= 3     no
    then   MeleeAttack                     not read
    else   DexterityMod                    3           taken
```

The **Read by** tab turns the steps round: on Borin's sheet, `Proficiency` is read by 24 steps (the six saves, the eighteen skills).
The **Watch** tab works a formula of your own out on the sheet: `ArmorBase + Proficiency` is 18.

### 3. From a step to its line

Point at a step and its YAML opens below the trace, at its line, with the values of this character written beside it
(the mockup shows Chain Mail, `equipment/armor.yml`, lines 79 to 86):

```
  rules/dnd5e/equipment/armor.yml . Chain Mail                              the author's file
  79  name: Chain Mail
  80  groups: Armor
  81  sheet:
  82    WearingArmor: { at_least: 1 }
  83    WearingHeavyArmor: { at_least: 1 }
        wins on Borin: 16, over Base's 11, which did not apply
  84    ArmorBase: { at_least: 16 }
        did not apply on Borin: Strength 18 < 13 no . SlowedByHeavyArmor 0 == 1 no (Dwarf)
  85    Speed: { add: -10, if: Strength < 13 and SlowedByHeavyArmor == 1 }
  [ New layer like Chain Mail ]   [ Edit, as a patch of the table ]   [ Open in VS Code ]
```

Three ways out, on purpose:

- **New layer like Chain Mail** copies the layer into the table's homebrew file, with a new name. It writes a new file, so it reformats nothing.
- **Edit, as a patch of the table** edits the author's file in place, as text, at that line. The studio keeps it listed as the table's change
  to the author's rulebook (see [Decisions](#decisions-to-make)).
- **Open in VS Code** jumps to the same file and line in the author's editor. An author who lives in VS Code keeps it, and uses the studio as the window that answers "why".

The studio never reads a file into a YAML library and writes it back: that drops every comment (`base.yml` keeps 0 of its 22).
Every edit changes the text at the place of the node, and leaves the rest as it is.

### 4. Try a change: before and after, on the party

[mockup-2.png](mockup-2.png). The DM writes a homebrew item. Nothing is saved yet.

```
+-------------------------------------------------------------------------------------------------------+
| Trying a change. Nothing is saved yet: one new file, homebrew/items.yml.  [Discard] [Save] [Save, and give it to Borin]
+-----------------------------------+---------------------------------------+---------------------------+
| items.yml  (new)                  | BEFORE AND AFTER                      | ON THE PARTY  3 tried     |
|  3 name: Gauntlets of the Brawler | Borin Flintbeard                      |                           |
|  4 about:                         | [3 values] [1 line] [+1 feature]      | Borin       4 -> 5        |
|  5   Rarity: Uncommon             | [98 the same] [no check fails]        |  Unarmed Strike +6 -> +7  |
|  6   Attunement: No               |                                       |                           |
|  7 sheet:                         | MeleeAttack       4 -> 5  new step    | Sister Maren  2 -> 3      |
|     MeleeAttack: starts in Weapon |   from Gauntlets of the Brawler       |  Unarmed Strike +4 -> +5  |
|     Attacks, read by 2 values and | FinesseAttack     4 -> 5  reads       |  Mace           +4 -> +5  |
|     20 lines of text              |   MeleeAttack, as StrengthMod 4 >= 1  |                           |
|  8   MeleeAttack: { add: 1 }      | MonkWeaponAttack  4 -> 5  reads       | Pip Underbough  -1 -> 0   |
|  9 features:                      |   MeleeAttack, as MonkWeaponDie 0     |  Unarmed Strike +1 -> +2  |
|     words only: no rule reads it  |                                       |  ! Rapier  +5, the same   |
| 10   Gauntlets of the Brawler:    | Unarmed Strike                        |    FinesseAttack took     |
|        +1 to hit with melee ...   |  - +6 to hit, 5 bludgeoning damage.   |    DexterityMod:          |
|                                   |  + +7 to hit, 5 bludgeoning damage.   |    -1 >= 3 no -> 3        |
| TRY IT ON (a copy of each)        | + Gauntlets of the Brawler   added    |    The text says "melee   |
|  [x] Borin [x] Maren [x] Pip      |                                       |    weapons". Which one    |
| 0 mistakes . read 31 ms after the | MeleeAttack, step by step             |    you meant is yours to  |
|   last key                        |   add 4  Base: Weapon Attacks  :24    |    say.                   |
|                                   | + add 1  Gauntlets of the Brawler  :8 |                           |
+-----------------------------------+---------------------------------------+---------------------------+
```

- The left is a plain text editor on a new file of the table. Above a value it says what the value is for
  (`MeleeAttack` starts in `Weapon Attacks` and is read by 2 values and 20 lines of text); above a feature it says
  when the text changes no number ("words only").
- **Try it on** adds the layer to a copy of each character. Their files do not change.
- The centre is the diff of one character: values, lines of text, features added or gone, checks, choices.
  Each changed value says **why**, from the steps: the new step itself, or "reads MeleeAttack".
- The right is every character of the party, with what changed. One that did not change is listed as *no change*,
  so a change that reaches nobody is seen at once, and the panel offers a stand-in for it (below).

The surprise is real: the gauntlets add to `MeleeAttack`, and Pip's rapier reads `FinesseAttack`, which takes `DexterityMod`
when Dexterity is the better. The words say "melee weapons", the numbers say "melee weapons used with Strength".
The tool does not say which one is right: it shows the difference, and the DM decides. Never a green "no conflict".

**When a change reaches nobody: a stand-in.** The weak spot of this angle, met head on.
A DM rules that the Circle of the Land gives two bonus cantrips, not one: `classes/circle-of-the-land.yml`, line 9,
`DruidCantrips: { add: 1 }` becomes `{ add: 2 }`. Nobody in the party is a druid, so all three sheets stay the same.
The studio does not leave it at "no change":

```
  ON THE PARTY   3 tried . 0 changed
  Borin Flintbeard    no change
  Sister Maren        no change
  Pip Underbough      no change

  ! You changed Circle of the Land with Druid 2   (circle-of-the-land.yml, line 9)
    Nobody in the party has it.                                         [ Try it on a stand-in ]

  STAND-IN for Circle of the Land with Druid 2                          a copy, never saved unless you keep it
    typed in   the values of Sister Maren
    layers     Druid 1, Druid 2                     Druid 2 requires Druid 1
    picks      Druid 2 > Druid Circle: Circle of the Land                the choice that offers it
    open       First Class, Cantrips, Spells        left open: an open choice does not stop a sheet

    DruidCantrips            3 -> 4                 Circle of the Land with Druid 2: add 1 -> add 2
    Spellcasting (Druid 1)   You know 3 cantrips -> You know 4 cantrips
    Cantrips, for Druid 1    pick 3 -> pick 4

    The words of the layer you changed did not move:
    Bonus Cantrip            "You know one more druid cantrip. It is counted with your cantrips."
    Natural Recovery         "Once a day during a short rest, recover spell slots ..."
                                                                [ Keep it with the party ]  [ Discard ]
```

Every value and line of text above is the console's, run on a copy of the rules (`work/standin`).
The stand-in is built with no knowledge of D&D, from the wiring alone:

1. the changed layer, got the way a player gets it: picked in a choice that offers it if one does, added otherwise;
2. for a part (`X with Druid 2`), both ends: the layer it waits for (`Druid 2`) and `X`, picked in a choice that offers it;
3. what each of those `requires`, back to a layer that requires nothing (`Druid 2` requires `Druid 1`);
4. the typed-in values of a character of the party; every other choice left open.

It holds on the couriers. A house rule there, "River Folk get 2 Charm, not 1", changes nothing on the tutorial's courier, who is Hill Folk.
The stand-in (the courier's typed-in values, `Homeland: River Folk`) shows `Charm 5 -> 6`, and a check that now fails: `Scores are at most 5 (Base)`.
That is a real surprise, caught by a character nobody had made.

What it is not: a character anyone plays. It shows a changed layer at work, alone, with typed-in values borrowed from someone else.

It also caught something no diff can judge: the words of Bonus Cantrip still say "one more", while the number now says two.
A plain diff would not list them, since that text did not change. So the studio adds one rule of its own, with no D&D in it:
when a layer's numbers change, it lists that layer's own features whose text stayed the same, because those are the words most likely
to describe the number. Whether the text is now wrong is the DM's call.

*Keep it with the party* saves the stand-in next to the characters, so the next change to the Druid shows at once.

### 5. What if, and compare

The same diff, pointed at a decision the player has not made. **What if…** adds a layer or a level, or changes a typed-in value,
on a copy of the character. **Compare** puts several answers side by side.

Borin, **What if… add Fighter 5**:

```
  Level 4 -> 5     Proficiency 2 -> 3     Attacks 1 -> 2     HP 44 -> 54
  StrengthSave 6 -> 7     ConstitutionSave 5 -> 6     FighterLevel 4 -> 5
  Unarmed Strike   +6 -> +7 to hit, 5 bludgeoning damage.
  Second Wind      regain 1d10 + 4 -> 1d10 + 5 hit points
  + Extra Attack (Fighter 5)
```

Borin's open choice, **Compare the 8 options** of Skills (each option tried alone):

```
                     Athletics   Perception   Intimidation   Insight   History   Survival   ...
  Athletics            4 -> 6
  Perception                       1 -> 3
  PassivePerception               11 -> 13
  Intimidation                                  -1 -> 1
  Insight                                                    1 -> 3
  History                                                              0 -> 2
  Survival                                                                        1 -> 3
```

A level ladder is many what-ifs in a row: add the next level, write the values down, again.
Sister Maren, the Hill Dwarf Life cleric of the research, from Cleric 1 to 20 (`-`: not on the sheet yet):

```
  level  Proficiency  ClericCantrips  ChannelDivinityUses  DestroyUndeadCR  SpellSlots1  SpellSlots2  SpellSlots3  SpellSlots9  DivineStrikeDice  HP
      1            2               3                    -                -            2            -            -            -                 -   12
      2            2               3                    1                -            3            -            -            -                 -   21
      3            2               3                    1                -            4            2            -            -                 -   30
      4            2               4                    1                -            4            3            -            -                 -   39
      5            3               4                    1              0.5            4            3            2            -                 -   48
      6            3               4                    2              0.5            4            3            3            -                 -   57
      8            3               4                    2                1            4            3            3            -                 1   75
     10            4               5                    2                1            4            3            3            -                 1   93
     14            5               5                    2                3            4            3            3            -                 2  129
     17            6               5                    2                4            4            3            3            1                 2  156
     18            6               5                    3                4            4            3            3            1                 2  165
     20            6               5                    3                4            4            3            3            1                 2  183
```

It knows no class: it adds the next level of a layer written with `levels`. On the couriers it would raise `Grit` instead.
A row the author checks against the book can be pinned, and a pinned ladder is a test.

### 6. Out to the rulebook, from a value

"In the rules" under every trace is the door to the map. It always starts from what you clicked:

```
  ArmorBase in the rules                                        [ on Borin ]  [ everyone ]
  every line is "at least": the best one that applies wins

  gives  Base                                10 + DexterityMod               if WearingArmor == 0    x on Borin
         Monk 1                              10 + DexterityMod + WisdomMod   if WearingArmor == 0
                                                                               and WieldingShield == 0
         Barbarian 1                         10 + DexterityMod + ConstitutionMod   if WearingArmor == 0
         Draconic Bloodline with Sorcerer 1  13 + DexterityMod               if WearingArmor == 0
         Padded Armor, Leather Armor         11 + DexterityMod
         Studded Leather Armor               12 + DexterityMod
         Hide Armor                          12 + min(DexterityMod, 2)
         Chain Shirt                         13 + min(DexterityMod, 2)
         Scale Mail, Breastplate             14 + min(DexterityMod, 2)
         Half Plate Armor                    15 + min(DexterityMod, 2)
         Ring Mail                           14
         Chain Mail                          16                                                      v wins on Borin
         Splint Armor                        17
         Plate Armor                         18
  reads  Base                                AC: ArmorBase
```

The same door from a layer shows its neighbourhood, one or two hops out: what it is in, who offers it, what it brings, what waits for it.
There is no picture of the whole rulebook: drawn whole it is 595 boxes and 1,043 lines.

### 7. When something is wrong

A half-typed rule is normal while writing. The sheet does not vanish: it shows the last rules that were read, greyed, and the mistake at its line:

```
  homebrew/items.yml, line 8: unknown key 'ad'; expected one of: add, at_least, at_most, if.
  The sheet below is from the rules as they were 4 seconds ago.
```

That needs no engine change, only the crash fix of item 1 (today an unclosed `[` crashes the reader).
A sheet that **does not settle** is a banner too, with the engine's own words, and a door to the passes:

```
  The sheet did not settle after 20 passes. Still changing: Stamina, Load. A rule probably adds back a value it reads.
                                                                                      [ Show the passes ]
  Stamina reads Load (Saddlebags: Load / 5)  --  Load reads Stamina (Saddlebags: Stamina / 6)
```

(A made-up `Saddlebags` on the couriers, which adds each value to the other.)

## The four people

### The player

They edit no rule. They open their character and ask "why".

**"Why is my AC 17, and why doesn't my Dexterity count?"** (Borin)
1. Click `AC 17`. The trace: `Base add 16` (it reads `ArmorBase`), and `Fighter 1: Defense Fighting Style add 1`.
2. Open `ArmorBase 16`: `Chain Mail at least 16` wins. `Base at least 11` (10 + DexterityMod) **did not apply**: `WearingArmor == 0` is false.
3. On the left, `Base`, `Defense Fighting Style` and `Chain Mail` light up: those three made the number.

**"Which two skills do I take?"** The amber banner says Skills is still open. *Compare the 8 options* shows what each one moves
(Athletics 4 to 6, Perception 1 to 3 and PassivePerception 11 to 13, and so on). Pick two, and the banner goes.

**"Grappler, or Strength +1 twice, at Fighter 4?"** On the choice of Fighter 4, *Compare answers*:

```
                      Strength +1, Strength +1     Grappler
  Strength            18                           16
  StrengthMod         4                            3
  StrengthSave        6                            5
  Athletics           4                            3
  MeleeAttack         4                            3
  Unarmed Strike      +6 to hit, 5 bludgeoning     +5 to hit, 4 bludgeoning
  features                                         + Grappler: words only
```

**"What do I get at Fighter 5?"** *What if… add Fighter 5*: the diff of screen 5, before the player commits.

### The DM

They know the game and barely the keywords. They come before a session, to add things and see what it does to their party.

**"I want Gauntlets of the Brawler, +1 to hit with melee weapons."** ([mockup-2.png](mockup-2.png))
1. *Try a change*, then *New layer*. The studio opens `friday-table/homebrew/items.yml`, a new file read on top of `rules/dnd5e`.
2. Type nine lines. The hover on `MeleeAttack` says where it starts and who reads it.
3. *Try it on* the whole party. Borin and Maren gain 1 on every Strength attack. Pip gains 1 on his unarmed strike and **nothing on his rapier**,
   and the card says why, part by part.
4. Decide. Here the DM keeps it as it is ("gauntlets are for punching"), *Save, and give it to Borin*:
   the file is saved, and `- Gauntlets of the Brawler` is added under `layers:` in `borin.yml`.

**"At our table, chain mail gives 17."**
1. From Borin's AC trace, point at `Chain Mail at least 16`. The peek opens `equipment/armor.yml` at line 84.
2. *Edit, as a patch of the table*, and type `17`. Nothing is saved yet.
3. The party: Borin AC 17 to 18 and ArmorBase 16 to 17; Maren AC 18 to 19 and ArmorBase 16 to 17; Pip, no change (leather armor).
4. Save. The change is listed under the table's patches: one line of the author's file, with the old and the new text.

**"Every level gives the whole hit die."** The DM writes the add-only try of the research, a layer with parts, and gives it to the party:

```yaml
# friday-table/homebrew/house-rules.yml
name: Max Hit Points
with:
  Cleric 1:
    sheet:
      HP: 3 * ClericLevel
  Fighter 1:
    sheet:
      HP: 4 * FighterLevel
```

It loads fine. The party panel:

```
  Borin Flintbeard   HP 44 -> 60    Max Hit Points with Fighter 1   add 16   reads FighterLevel 4
  Sister Maren       HP 21 -> 27    Max Hit Points with Cleric 1    add 6    reads ClericLevel 2
  Pip Underbough     no change
```

Two surprises, both seen before the table sees them. The first level already gives the whole die (`Fighter as first class` adds 4 to HP),
so Borin should be at 56 and Maren at 24: the rule counts the first level twice. And Pip, a rogue, gets nothing: the house rule names
two classes of twelve. The *no change* on his card is the loudest thing on the screen.

**"At our table, the Circle of the Land gives two bonus cantrips."** A house rule for a class nobody in the party plays.
1. No sheet of the party leads there, so this one starts from Ctrl K: `Circle of the Land` opens at its file. Line 9, *Edit, as a patch of the table*, `add: 2`.
2. The party panel says *no change* three times, and *nobody in the party has Circle of the Land with Druid 2*.
3. *Try it on a stand-in*: `DruidCantrips 3 -> 4`, the Spellcasting line says 4 cantrips, the choice asks for 4.
   Under it, the words of the layer that did not move: Bonus Cantrip still says "one more".
4. The DM edits that text too, in the same patch, and keeps the stand-in with the party for the next time.

**"Where will my Frost Spark cantrip show up?"** Here sheet first is weak, and says so.
Tried on the party, nobody is offered it: none of them has a choice that offers `Wizard Cantrip`.
*In the rules* gives the real answer, which needs the index of item 9: `Wizard 1` (Cantrips), `High Elf` (Cantrip),
`Pact of the Tome` (Cantrips). The High Elf is the surprise, and only the map shows it.

### The rule author

They write the 45 files, in a text editor, every day. For them the studio is the second window: the one that says why, and what changed.

**"Does my Cleric match the table in the book?"** Open Sister Maren, *What if… > Ladder*, add Cleric levels to 20, pick the values.
The table of screen 5 comes out of the engine. Pin the rows checked against the book; a pinned ladder is a test,
the same thing `ClericTests.Table` is today, written by the tool instead of by hand.

**"Who else raises ArmorBase?"** Before writing Draconic Resilience, open any AC trace, then *In the rules*:
the sixteen givers of screen 6, each with its formula and its `if`. The README's known gap ("the rules keep the Unarmored Defense the
character got first, the sheet keeps the better one") is then a choice made with open eyes.

**"I typed `ad:`."** The mistake shows at its line and the sheet greys out to the last good one. Fine for a small edit.
Renaming a group across six files is not a sheet question: it is the language server's job, or the index's (item 9), with the party's
`picks` renamed too, since a rename of a choice breaks every character that answered it (`fighter.yml, line 27: no layer of the character asks for Fighting Style of Fighter 1.`).

### The engine developer

**"Did my engine change move any sheet?"** The same before-and-after view, with the rules unchanged and the engine changed:
the sample characters (`characters/dnd5e`, the couriers, the characters of the tests) worked out by the old build and the new,
and every difference listed. This needs the console to write a sheet as JSON (a day, in engine.md), so two builds can be compared.

**"A player says their number is wrong."** Open their file, click the number, read the trace. *Copy as test* writes the character,
its layers, its picks and the value as it is now, ready to paste into `tests/` and correct.

**"The sheet did not settle."** The banner of screen 7, and the pass inspector behind it (item 14).

## Does it hold on the couriers?

It has to: a view that needs a D&D word is in the wrong place. The courier of the tutorial, with the Pack Mule
(called Wren here: the tutorial gives no name):

```
  Layers on Wren               Values                         Why is Pace 2?
  * Base                       Grit 4   Wits 2   Charm 4       + add 3    Base
    + Hill Folk                Stamina 18  Load 10  Pace 2     + add 1    Base: Hill Folk
  / Player     3 typed in                                      v at most 2  Pack Mule      the lowest wins
  * Pack Mule                  Features                          3 + 1 = 4, at most 2 -> 2
                               Sure-Footed (Hill Folk)
                               Stubborn (Pack Mule)
```

Every screen works with no change: the stack, the trace, try a change, compare, the ladder (it raises `Grit`, since there are no levels),
and the stand-in (the River Folk one of screen 4, which found the failing check).

## What it needs from the engine

"Today" means with the public API at `6bcab97`. The numbers in the last column are those of `research/engine.md`, section 5.
All of it is game-neutral: layers, values, steps, choices, files and lines.

| The concept does | Today? | What the engine gives | Cost | engine.md |
|---|---|---|---|---|
| Show the sheet, the features, the open choices, the failed checks | yes | | | |
| The trace as a tree: steps, and the steps of what each read | yes: `Sheet.Explain`, `Step.Reads` | | | |
| The branch a formula took | yes: a step lists only what it read | | | |
| Diff two sheets; replay the party after a change; what if; compare; ladder | yes: `CharacterFile.Write` then `Read`, 2 ms | | | |
| Never crash on a half-typed file | no: an unclosed `[` crashes | turn anything YamlDotNet throws into a mistake | XS | 1 |
| The stack on the left | no: `Character.Stack()` is private | make it public | XS | 4 |
| Try a change without saving; the table's homebrew on top of the rulebook | no: `Load` reads one folder | `Rulebook.Load(files)`: names and texts, from several folders | S | 6 |
| A mistake at its line | only inside the message | `File`, `Line`, `Column` on the mistake | XS | 2 |
| Each part of a formula worked out (watch, "evaluate formula") | no: `SheetReader` is internal | a public way to read a sheet | XS | 5 |
| **From a step to its line** | no | the step keeps its rule: formula text, file, line | S | 7 |
| Where a layer is written | no | `Rulebook.WhereIs(name)` | S | 3 |
| **Why not**: the rules whose `if` did not hold | no | the last pass keeps them, marked, with what they read | M | 12 |
| Why a check fails, part by part | no: a check is a delegate | keep the check's formula | S | 16 |
| **Why a choice is open**: per pick, why it does not fit | no | say why an answer does not fit | M | new |
| Who else gives this value; the map from a layer; rename | no | the index of names, with file and line | M | 9, 10 |
| **A stand-in** for a changed layer nobody has | partly: a layer's `Requires` and a choice's options are public | the list of layers and where each is written, to know which layers a text edit changed and which choices offer one | S | 3 |
| The pass inspector | no | the passes, kept on demand | XS-S | 14 |
| The sheet with one bad rule left out (not the last good one) | no | `TrySheet()` | M | 13, optional |

Three of these carry the concept: **7** (a step points to its line), **12** (why not) and **why a choice is open**.
Without them, the studio is the console in a window, with a diff. With them, it is a debugger.

"Why a choice is open" is new, found here: Sister Maren picks four spells, one of them Bless, which her Life Domain already brings,
and the console says `pick 4` with no reason (people.md, P2). The engine knows the answer does not fit, not why.

## How it would be built

The technology research ([tech.md](../../research/tech.md)) recommends a local web app on the real engine, `myrpg studio`,
because it is the only option a DM can run (one file, a browser) and the engine stays in the same process at native speed.
Sheet first fits it well: every screen is a few JSON calls (the sheet, a trace, a diff, the party) and HTML.
The editor in the browser is CodeMirror, bundled once into the repository (139 KB compressed): no build step to run the app.

What it opens:

```
  myrpg studio rules/dnd5e friday-table

  rules/dnd5e/            the author's rulebook: read, edited only as a patch
  friday-table/
    homebrew/*.yml        the table's own layers, read on top of the rulebook   (needs item 6)
    party/*.yml           the characters: the home screen
```

For the author, the party is the rulebook's sample characters: `myrpg studio rules/dnd5e characters/dnd5e`.

Size is not a worry. Replaying one character after a change takes about 2 ms (engine.md), so a party of 60,
every class at five levels, replays in about 120 ms after the 30 to 50 ms it takes to read the rules again: still inside the pause after a keystroke.

A first slice, in order:

| Slice | What | Engine | Rough size |
|---|---|---|---|
| 1 | The home screen: party, stack, sheet, trace tree, diff after each save, what if, compare | items 1, 4 (a day) | 1-2 weeks |
| 2 | Into the YAML: the peek at the step's line, try a change with unsaved files, the homebrew folder, new layer like this one, stand-ins | items 2, 3, 6, 7 (2-3 days) | 1-2 weeks |
| 3 | Why not: rules that did not apply, checks part by part, why a choice is open | items 5, 12, 16, new (about a week) | 1 week |
| 4 | Out to the rulebook: in the rules, the map from a value or a layer, rename with the party's files | items 9, 10 (2 days) | 1-2 weeks |

Slice 1 works on today's engine with one small change. Its sizes are guesses, made from the spikes of the technology research.

## Pros and cons

| Pros | Cons |
|---|---|
| **The first screen answers the first question** of the player, the DM and the developer, with no picture to learn. | **A character only shows its own layers.** Borin has 22 of 544. Whatever no character of the party has is invisible until a stand-in is made for it, and a stand-in is a guess at a character, not one anyone plays. |
| **The diff is the core**, and "show what changed" was the most needed thing in the research (8 of 20 stories). | **Questions about the rulebook as a whole** (where does Frost Spark show up, rename a group, is every level of the Paladin wired) are not sheet questions. The map is there, but reached second. |
| **Surprises show before the table sees them**: the rapier the gauntlets do not reach, the first hit die counted twice, the rogue a house rule forgot, the River Folk check that now fails. | **Words only.** 106 of the 299 layers written change no number. A diff says "feature added", and cannot judge the prose. |
| **The real engine, every time.** Each number is the one the console prints. Nothing to keep in step, no fake preview. | **It leans on engine work** for its best parts: a step's line (7), why not (12), why a choice is open. About a week, all of it game-neutral. |
| **No hairball.** The rulebook is only shown from a value or a layer you clicked. | **The sheet is dense.** It is shown as the console prints it, 101 values for Borin, since a per-game layout is set aside. The filter and the trace tint help; a player-facing sheet would be friendlier. |
| **It teaches the engine** while you use it: the best one wins, order changes nothing, the rules that did not apply, the passes. | **Big changes make big diffs.** Change `Proficiency` and dozens of values move on every character. The diff must group them: the step that changed, then what reads it. |
| **Safe for a DM.** Try on copies, nothing saved until Save; homebrew in the table's own folder; the author's file only as a visible patch. | **Not the author's home.** An author writes in a text editor; for them this is the second window. Fine, but it means the author's daily tools (rename, completion) come from elsewhere: the language server. |
| **Game-neutral**: every screen works on the couriers. | **Sample characters are now part of the work.** A party has to exist, and renames must fix their files. |
| **Text stays the source.** Edits are text at a line; no file is rewritten, so the comments stay. | **Two folders loaded as one** (the rulebook and the table's homebrew) is a new idea, in the engine (item 6) and in the docs. |

## Where it is weak, said plainly, and what would help

1. **Coverage.** The sheet answers only for the layers a character has.
   *What helps:* the party is many characters, not one; "Try it on" adds a new layer to copies; after every change the studio says
   which changed layers **no character has**, and builds a **stand-in** for each (screen 4). Tried twice: the Circle of the Land cantrips,
   and River Folk on the couriers, where the stand-in found a check that fails. Stand-ins kept with the party grow, over time, into the corpus
   of sample characters the author and the developer need (every class at a few levels).
   *What does not help:* a stand-in answers "what does this layer do", not "where is it offered" or "what did I forget to wire".
   None of this makes a sheet a map.
2. **Writing a new class from scratch** starts from an empty sheet. The ladder helps once level 1 exists; the timeline of a class with the
   parts that wait for each level (people.md, A2) is a view of the rulebook, and this concept does not lead with it.
3. **Wiring.** Where a layer is offered, what a rename touches, which groups nobody offers: questions about names across files.
   They belong to the index and the language server, which this concept uses but does not centre.
4. **Prose.** For a spell, a diff is "the text changed". The engine judges numbers; the studio says so instead of implying more.
5. **Order.** The stack looks like layers in a paint program. It must never be draggable, and the panel says once that order changes no number.

## Challenging the first ideas, from this angle

- **"A layered, blockish way to see the big picture."** Here the layered picture is the character's stack: 22 rows, small, true, and useful.
  The rulebook's picture is a neighbourhood around something you clicked, never the whole. A block view of the whole rulebook is the
  part I would drop: no story in the research needed it, and drawn whole it is a hairball.
- **"Go down to the single YAML if necessary."** You do not go down: every number is one click from its line.
  The YAML is never far, and never the start for a player or a DM.
- **"A linter."** The engine is the linter for typos, and it already names the file and the line. What sheet first adds is a different kind of
  warning, the one that loads fine and is wrong: a change that reaches nobody (Pip and the whole hit die), a line that did not change where
  the words say it should (the rapier), words that did not change where the number did (Bonus Cantrip).
- **"Search and references."** Search lands on the character first ("AC, on Borin: 17, given by 3 layers"), then on the rulebook.
- **"Is this where the DM tweaks rules and creates items?"** Yes, and sheet first is the strongest shape for that job: the DM's question is
  "what does it do to my party?", and the answer is this screen. Creating is easy (a layer in the table's homebrew). Tweaking the author's
  rules is a patch, shown as one.

## Decisions to make

**Where does a table's homebrew live?**

| | Pros | Cons |
|---|---|---|
| In the rulebook, `rules/dnd5e/homebrew/` | Works today: the engine reads subfolders. | The author's folder and the table's are mixed. An update of the rulebook has to step around it. |
| **A table folder read on top**, `friday-table/homebrew/` | The author's files untouched; one rulebook, many tables; the table's folder is the DM's to keep. | Needs `Rulebook.Load` from several folders (item 6) and a line in the docs. |

*Lean:* a table folder. It is small engine work, and it keeps "the author's rulebook" and "our table" apart, which is what a DM means by house rules.

**How does a DM change a number the author wrote?**

| | Pros | Cons |
|---|---|---|
| Edit the author's file | Nothing new. | A fork: every new version of the rulebook is merged by hand. |
| **The studio keeps the edit as a patch of the table** (the old line, the new line), applied when the rules are read | The author's files untouched; the table's changes listed in one place; an update of the rulebook shows which patches no longer apply. | Tool work; a patch is text, so it can stop fitting when the author changes the same line. |
| A keyword for one file to change a layer of another | Every tweak possible in YAML. | A new idea in the rule files, and "where does this number come from" gets harder. Not needed to start. |

*Lean:* the patch, kept by the studio. Decide on a keyword only after real DMs have used patches. If one is ever designed, the YAML that reads easiest wins.

**Where do sample characters live?** Not in the rulebook folder, where every `.yml` is read as rules. *Lean:* a folder next to it, as
`characters/dnd5e` is today, opened with the rulebook. For a table, `friday-table/party/`.

## How this was checked

Scratch folder: `concepts/sheet-first/work`.

| What | How |
|---|---|
| Borin's sheet, the steps of AC, ArmorBase, Speed, HP, Strength, MeleeAttack and others | `myrpg rules/dnd5e characters/dnd5e/fighter.yml` and with value names, `work/party/borin.before.txt` |
| The stack of 22, the 6 choices, 5 passes, `Proficiency` read by 24 steps, the rule of `ArmorBase` that did not apply | the research probe, sections `stack`, `trace`, `watch`, `passes` |
| The party | `work/party/maren.yml` (Sister Maren, Cleric 2) and `pip.yml` (Pip Underbough, a Lightfoot Halfling Rogue 3 with a rapier), written for this concept; both load with no open choice |
| The gauntlets | `work/rules-after/homebrew/items.yml` in a copy of the rules; each character with and without the layer, sheets compared with `diff` (`work/party-after/*.after.txt`) |
| Chain mail at 17 | `work/rules-edit`: a copy with `armor.yml` line 84 changed, the three characters compared |
| Fighter 5, the 8 skills | copies of `borin.yml` with the level added, or with Skills answered |
| The Cleric ladder | `work/ladder/c1.yml` to `c20.yml`, Sister Maren with 1 to 20 Cleric levels, values read from each sheet |
| The settle loop | `work/couriers-loop`: the couriers with a made-up `Saddlebags` |
| The stand-ins | `work/standin`: `standin.yml` (Druid 1 and 2, Circle of the Land) on the rules and on `work/rules-circle` (line 9 changed), the party on both; `wren-river.yml` on `rules/couriers` and on `standin/couriers-river` (River Folk `Charm: { add: 2 }`) |
| Grappler against Strength +1 twice, Frost Spark | from `research/people.md` (P3, D3), which ran them |
| The whole hit die | `work/rules-maxhp` (`homebrew/house-rules.yml`, the add-only try of people.md D5) and `work/party-maxhp`: the party with `Max Hit Points` added, compared with `diff` |
| The 16 givers of ArmorBase, 20 lines that read MeleeAttack | text searches over `rules/dnd5e` |
| The mockups | `work/gen.py` builds both pages from the console output above; `work/shot.ps1` renders them with headless Edge at 1440 by 900 |
