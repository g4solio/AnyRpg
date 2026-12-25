# The studio

The studio is a window on a rulebook and its characters. You write the rule files in your editor, and the studio shows what they come to:
the characters, the layers and the sheet of the one you pick, and the steps behind a value, each with the file and the line it is written at.
It reads the files again each time you save one,
and marks what the save changed. It shows what an option of a choice would change, before you pick it. It changes no file.

This page writes `anyrpg` for `dotnet run --project src/AnyRpg.Cli --`, and `anyrpg-studio` for `dotnet run --project src/AnyRpg.Studio --`,
both run from the repository folder.

## Start it

```
anyrpg-studio rules/dnd5e characters/dnd5e
```

It takes a rulebook folder, then the characters to show, as [`anyrpg check`](rule-files.md#checking-a-rulebook) takes them:
files, or folders, and a folder stands for the character files in it and in its subfolders.
Started with less, the window says how to start it.

## The window

With the D&D rules and the characters of the repository, and `AC` clicked on the sheet of the cleric:

```
+----------------------+-------------------------------+-------------------------------------------+
| [ Find (Ctrl K)    ] | About                         | AC 18                                     |
| cleric.yml           |   Name  Sister Maren          |   Base: Creature  add 16  reads ArmorBase |
| Sister Maren         |                               |     AC: add ArmorBase                     |
|                      | Values                        |     creature.yml, line 42                 |
| fighter.yml          |   [ Find a value          ]   |   Shield          add 2                   |
| Borin Flintbeard     |   ...                         |     AC: add 2                             |
| ...                  |   Attacks  1                  |     equipment/armor.yml, line 265         |
+----------------------+   AC       18    <- clicked   |                                           |
| Layers               |   ...                         | Reads                                     |
| + Base  36 with it   | Features                      |   [ ArmorBase ]                           |
|     base.yml, line 4 |   ...                         |                                           |
|   Player             |                               |                                           |
| ...                  |                               |                                           |
+----------------------+-------------------------------+-------------------------------------------+
```

**Left, the characters.** Each has the name `anyrpg check` gives its file, like `monsters/goblin.yml` for a file in a subfolder,
and under it what its `about` says. The first one is picked when the window opens.

**Above them, a box that finds by name.** `Ctrl K` goes to it from anywhere in the window. What you type lists, under the box,
the characters whose file or `about` has it, then the values of the sheet picked whose name has it. Small and capital letters are one:

```
[ bor                ]
character  fighter.yml
```

- A click on a row goes there: it picks the character, or it shows the steps of the value.
- `Enter` takes the first row. For another row from the keyboard, type more of its name until it is the first.
- The box is emptied once a row is taken, and by `Escape`.
- `Borin` is written in no file name: the fighter is found by the name his `about` gives him.
- The values are those of the character picked. For a value of another sheet, find the character first.

**Under them, the layers** of the character picked: what its sheet is worked out from, [in that order](rule-files.md#the-sheet-is-worked-out-from-the-layers),
each with the place it is written at. What came with a layer is folded under it. Sister Maren has 90 layers, and her list opens with 8 rows:

```
Layers
+ Base  36 with it
    base.yml, line 4
  Player
+ Cleric 1  36 with it
    classes/cleric.yml, line 34
+ Cleric 2  2 with it
    classes/cleric.yml, line 69
+ Dwarf  8 with it
    races/dwarf.yml, line 3
  Chain Mail
    equipment/armor.yml, line 186
  Shield
    equipment/armor.yml, line 256
  Mace
    equipment/weapons.yml, line 249
```

- The rows are the base layer, then `Player`, which is the numbers her file enters, then the layers her file lists.
- `8 with it` counts what came with the Dwarf: the layers it brings and those picked for its choices, and what came with those in turn.
- A part is with the layer it waited for: `Life Domain with Cleric 2` is one of the 2 of `Cleric 2`.
- A click on `+ Dwarf` unfolds them, further in. A click on `- Dwarf` folds them again:

  ```
  - Dwarf
      races/dwarf.yml, line 3
      Battleaxe Proficiency
        weapon-proficiencies.yml, line 12
      Handaxe Proficiency
        weapon-proficiencies.yml, line 32
      Light Hammer Proficiency
        weapon-proficiencies.yml, line 44
      Warhammer Proficiency
        weapon-proficiencies.yml, line 92
      Common Language
        languages.yml, line 6
      Dwarvish Language
        languages.yml, line 13
      Hill Dwarf
        races/dwarf.yml, line 32
      Mason's Tools Proficiency
        equipment/tools.yml, line 532
  ```

- What is unfolded stays unfolded, on the next character you click and after a save.
- The place of a layer is the line of its name. A level, like `Cleric 2`, is where its number is written under `levels`,
  and a part where the layer it waits for is named under `with`. A level the file skips says the line of the name of them all.
- `Player` says no place: its numbers are in the character file.
- Each layer folds what came with it. Unfolded, `Cleric 1` shows 15 rows, and one of them, `Spell Slots`, still folds its 17 levels.

**Middle, the sheet** of the character picked, as `anyrpg` prints it: the same titles and the same lines.
The box under `Values` leaves on the list only the values whose name has what you type in it.
Under `Still to choose`, each option is a button, which [tries it](#it-tries-an-option-of-a-choice).

**Right, the steps** of the value you click, as `anyrpg` prints them for a value:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/cleric.yml AC -->
```
AC 18
  Base: Creature  add 16  reads ArmorBase
  Shield          add 2
```

Under each step, the window says the line that gave it, in the words the engine has for a line: the value, what is done to it,
the formula, and the `if` when the line has one. `AC: add ArmorBase` is the line `AC: ArmorBase` of the creature.
Under that, the window says where the step is written: the rule file, by the name a mistake gives it, and the line.
`equipment/armor.yml, line 265` is the line `AC: { add: 2 }` of the Shield. Add a line above it and save, and the window says line 266.
A click on the place [opens the file at that line](#opening-a-place-in-your-editor) in your editor.

- A level that counts in a value says the line of its `counts`, which the file writes once for all the levels. It says no formula: it has none.
- The step `Player`, what the character file enters, says no place and no formula: it is written in no rule file.

A formula reads only the branch it takes. When the line names a value the step did not read, the window says so under the line:
that value is of a branch the formula did not take. Click `FinesseAttack` on the sheet of the rogue, who is nimbler than strong:

```
FinesseAttack 3
  Base: Weapon Attacks  add 3  reads StrengthMod, DexterityMod
    FinesseAttack: add if(StrengthMod >= DexterityMod, MeleeAttack, DexterityMod)
    did not read MeleeAttack
    equipment/weapons.yml, line 61
```

- The `if` took its last branch: the attack of the rogue with a finesse weapon is the `DexterityMod`, and `MeleeAttack` was never asked.
- The same goes for an `or` that holds at its first side, and an `and` that fails there: what follows is not read.
- `has(FlySpeed)` reads no value the sheet lacks, so a value that is not there is said the same way.

On the sheet, a feature, a choice still to make and a check that fails say their place the same way, each under its own lines:

```
Long Rest (Hit Dice)
  A long rest is at least 8 hours of sleep, ...
    hit-dice.yml, line 12
```

- The place is the line of the name: `Long Rest:` in `rules/dnd5e/hit-dice.yml`.
- The facts of a layer with no feature, like a rope, say no place. Neither does a layer the character lacks,
  which is listed with the checks that fail.

Under the steps, `Reads` has a button for each value a step read. A click picks that value, so one click on `ArmorBase` says where the 16 comes from:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/cleric.yml ArmorBase -->
```
ArmorBase 16
  Chain Mail  at least 16
```

What is picked stays picked. Click another character, and the window shows the same value on its sheet:
the `AC` of each character of a party takes one click each.

## Opening a place in your editor

A click on the place under a step opens the rule file at that line, and so does the place under a layer, a feature, a choice or a check.
A mistake that names its file and its line opens the same way, a rule file or a character file:
break the Shield as `AC: { ad: 2 }`, and a click on the mistake, which starts `equipment/armor.yml, line 265: unknown key 'ad'`, goes to line 265.

- With [Zed](https://zed.dev) installed and its `zed` command on the `PATH`, there is nothing to set:
  the studio runs `zed` with the file and the line. Type `zed` in a terminal to see: if it is not found there, the studio does not find it either.
- For another editor, set the variable `ANYRPG_EDITOR` to its command before you start the studio,
  with `{file}` and `{line}` where the place goes. For VS Code it is `code -g {file}:{line}`.
- With no `zed` on the `PATH` and no variable, the place is text, to read or to copy.

The fine print:

- The first word of the command is the program, and the rest is what the program takes.
  A program in a folder with a space in its name goes in quotes: `"C:\Program Files\An Editor\edit.exe" {file}:{line}`.
- The variable comes before Zed: with both, the studio runs what the variable says.
- The program is looked for in the folders of the `PATH`, unless the command names its folder.
- On Windows the program has to be a `.exe` or a `.com`. A `.cmd` or a `.bat` is not started:
  `cmd.exe` runs those, and reads a file named `a&b.yml` as two commands. The `code` of VS Code is a `.cmd` there:
  name its `Code.exe`, with its folder.
- A variable whose program is not found is said at the top of the window, and the places stay text.
- An editor that does not start is said under what you clicked.
- While the rules have a mistake, the sheets are those of before it, and so are the places on them.
  A line added above a rule since then leaves its place one line short, and the click goes where the place says.
  The mistake at the top is read from the files as they are now, and opens at its line.
- A mistake found while a sheet is worked out is of no line of the character file. A click on it opens the rule it blames:
  when two layers round one value two ways, the line of the second. Its text says the character and what is wrong, as `anyrpg check` prints it.
- A mistake that names no line stays text: a file or a folder that is not there, and a mistake of a sheet with no rule to blame.

## It follows the files

Save a rule file or a character file, and the window reads everything again a moment later.
Nothing is clicked, and the character and the value picked stay picked. A new character file in a folder shows too,
and so does a folder that is made after the window opened.

- **A mistake in the rules.** The top of the window has the first mistake of each rule file, as `anyrpg check` prints them.
  A click on one [opens it in your editor](#opening-a-place-in-your-editor).
  No sheet can be worked out meanwhile, so the sheets stay as they were read before, and the window says so.
  They follow again with the first save that has no mistake.
- **A mistake in a character file.** That character says `has a mistake` in the list, and its mistake is where its sheet would be.
  The other characters are read.
- **A folder that cannot be watched.** A system can refuse one more folder to watch.
  The window opens all the same and shows the sheets, and its top says which path it does not follow.

## It marks what a save changed

After a save, the window compares each sheet with the sheet before that save, and marks what is different.
Give the Hill Dwarf 2 hit points a level, not 1, in `rules/dnd5e/races/dwarf.yml`, and save:

```
+----------------------+--------------------------------------+
| cleric.yml           | Changed by the last save             |
| Sister Maren         |   Values                             |
| [changed]            |     HP  23, was 21                   |
|                      |   Features                           |
| fighter.yml          |     Long Rest (Hit Dice)  changed    |
| Borin Flintbeard     |                                      |
| [changed]            | Values                               |
|                      |   ...                                |
| monsters/goblin.yml  |   HP     23, was 21                  |
| ...                  |   Speed  25                          |
+----------------------+--------------------------------------+
```

- **In the list**, each character whose sheet changed says `changed`. The 30 others here say nothing: the save did not touch them.
- **At the top of the sheet** is what [`anyrpg diff`](rule-files.md#comparing-two-rulebooks) prints of that character:
  a value with its number and the number it was, and a feature, a fact or a choice with `new`, `gone` or `changed`.
  The why of a value, which `diff` prints after its numbers, is in the steps here.
- **On the sheet**, the row of a value that changed says what it was, and the row of a new value says `new`.
- **In the steps** of a value, the step that changed says what it was. Click `HP`, and the step of the Hill Dwarf is the one marked:

  ```
  HP 23
    Base                         add 6   reads ConstitutionMod, Level
    Base: Cleric as first class  add 3
    Cleric 1                     add 10  reads ClericLevel
    Dwarf: Hill Dwarf            add 4   reads Level
      was add 2
  ```

  A step the save brought says `new`. A step it took away comes after the others, and says `gone`.

The marks are of one save. The next save that changes a sheet takes their place, on every character.
A save that changes no sheet, like one that adds a comment, leaves them.

**Fine print**
- When the window opens, nothing is marked.
- The sheets are compared, not the files. A rule moved to another file, with every sheet as it was, marks nothing.
  The steps are compared when a sheet changed: a rule moved to another layer, with every sheet as it was, marks no step.
- A step is told from the others by its layer, the first thing its line says. A layer that gets another name is one step gone and one new.
- A step that reads a value the save changed is marked too: its rule is written as it was, and it comes to another number.
- What a character file alone says is compared too: its `about`, and the picks of an answer that does not fit.
  A fact of several lines says `changed`, and not the two texts.
- Saves that come within a moment of each other are read once, and marked as one save.
- While the rules have a mistake the sheets stay as they were, so the save that mends the rules is compared with the sheets before the mistake.
  A character file with a mistake is compared the same way, with its last sheet.
  The mark it had is not on show meanwhile, and is back when the file is mended as it was.
- A character file that is new has no sheet before it, and is not marked.
- The list of the layers is not marked. A layer that is new shows by what it changes on the sheet.

## It tries an option of a choice

Borin, the fighter of the repository, has two skills of his first class still to choose.
To see what one of them would do, click it on his sheet, under `Still to choose`:

```
Still to choose
A click on an option shows what it would change. No file is changed.
Skills, for Fighter as first class: pick 2 of
  Acrobatics Proficiency
  Animal Handling Proficiency
  Athletics Proficiency                                 <- clicked
  +-----------------------------------------------------+
  | What Athletics Proficiency would change             |
  |   Values                                            |
  |     AthleticsProficiency  1, was 0                  |
  |     Athletics             6, was 4                  |
  |   Still to choose                                   |
  |     Skills, for Fighter as first class  changed     |
  | No file is changed.                                 |
  +-----------------------------------------------------+
  History Proficiency
  ...
    classes/fighter.yml, line 18
```

- **The box** says what [`anyrpg diff`](rule-files.md#comparing-two-rulebooks) would print between his sheet and his sheet with the skill picked,
  in the words of the box of [the last save](#it-marks-what-a-save-changed): with the skill `Athletics` would be 6, and it is 4.
- **No file is changed**, and nothing else in the window: the values, the steps and the layers are what the files say.
  The box and the option have a tint of their own. To keep the skill, write it in his file, under [`picks`](rule-files.md#character-files).
- **One more pick.** The option joins the picks the choice has, as one more name in his file would.
  Borin has none and the choice asks for two, so with one skill it is still to make: it says `changed`, for the pick it would have.
  A choice the option would answer says `gone`.
- **A click on the option again** takes the box away. A click on another option tries that one: one option is tried at a time.
- **What is tried stays tried**, as the value picked does. After a save the box is worked out again, from the files as they are now:
  give `Athletics Proficiency` one more line in `rules/dnd5e/skills.yml`, save, and the box has it.
  Click another character with the same choice to make, and the box says what the option would change there.
- **From the keyboard**, an option is a button: `Tab` goes from one to the next, and `Enter` does what a click does.

**Fine print**
- The option is tried on a copy of the character, read from the text the window read, with the rules it read.
  So the box goes with the sheet on show: while the rules have a mistake, both are of before it.
- An option the character cannot take says so in the title of the box, `cannot be picked`, and why under it:
  one the choice has already and that does not [stack](rule-files.md#having-the-same-layer-more-than-once),
  or one that leads back to the layer that asks.
  So does an option that would leave no sheet to work out: under the title is the mistake the sheet would have.
- A layer on offer in [two ways](rule-files.md#more-than-one-way-to-answer) of a choice is one option. A click on either line tries it, and the box is under both.
- What is tried is kept by the names of the choice and of the option, until the next click on an option or until the window closes.
  A choice answered in the file is no longer on the sheet, and its box goes with it.

## What it does not do yet

- It marks one save at a time. For the whole of a change made over many saves, [`anyrpg diff`](rule-files.md#comparing-two-rulebooks) compares two folders.
- It opens no folder from the window: it shows what it was started with.
- It tries one option at a time, and only of a choice still to make. For two picks together, write the first in the character file
  and try the second: with one skill in his file, Borin's box says what the second would add, and that the choice would be made.
- It writes no pick. What an option would change is for you to see, and the character file is yours to change.

## For whoever changes it

The window is in [src/AnyRpg.Studio](../src/AnyRpg.Studio), and it is drawn with [Avalonia](https://avaloniaui.net), light or dark as the system is.
It prints a sheet with the code of the console program, and what a save changed, or what an option would change, with the code of `anyrpg diff`,
so the two say them the same way.

[StudioTests](../tests/AnyRpg.Tests/StudioTests.cs) opens the window with no screen and picks through it, as `dotnet test` runs.
To look at the window after a change, [StudioPicture](../tests/AnyRpg.Tests/StudioPicture.cs) draws it, light and dark,
as it opens, with a layer unfolded, with an option tried, after a save and after a save with a mistake, into pictures next to the built tests:

```
dotnet test --filter Name=PicturesOfTheWindow
```

The packages of Avalonia send a record of each build to their makers.
[Directory.Build.targets](../Directory.Build.targets) turns that off for every project of the repository, and says what the record holds.
