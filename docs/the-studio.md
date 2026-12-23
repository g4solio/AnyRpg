# The studio

The studio is a window on a rulebook and its characters. You write the rule files in your editor, and the studio shows what they come to:
the characters, the sheet of the one you pick, and the steps behind a value, each with the file and the line it is written at.
It reads the files again each time you save one,
and marks what the save changed. It changes no file.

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
| cleric.yml           | About                         | AC 18                                     |
| Sister Maren         |   Name  Sister Maren          |   Base: Creature  add 16  reads ArmorBase |
|                      |                               |     creature.yml, line 42                 |
| fighter.yml          | Values                        |   Shield          add 2                   |
| Borin Flintbeard     |   [ Find a value          ]   |     equipment/armor.yml, line 265         |
|                      |   ...                         |                                           |
| monsters/goblin.yml  |   Attacks  1                  | Reads                                     |
| ...                  |   AC       18    <- clicked   |   [ ArmorBase ]                           |
|                      |   ...                         |                                           |
|                      | Features                      |                                           |
|                      |   ...                         |                                           |
+----------------------+-------------------------------+-------------------------------------------+
```

**Left, the characters.** Each has the name `anyrpg check` gives its file, like `monsters/goblin.yml` for a file in a subfolder,
and under it what its `about` says. The first one is picked when the window opens.

**Middle, the sheet** of the character picked, as `anyrpg` prints it: the same titles and the same lines.
The box under `Values` leaves on the list only the values whose name has what you type in it.

**Right, the steps** of the value you click, as `anyrpg` prints them for a value:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/cleric.yml AC -->
```
AC 18
  Base: Creature  add 16  reads ArmorBase
  Shield          add 2
```

Under each step, the window says where the step is written: the rule file, by the name a mistake gives it, and the line.
`equipment/armor.yml, line 265` is the line `AC: { add: 2 }` of the Shield. Add a line above it and save, and the window says line 266.

- A level that counts in a value says the line of its `counts`, which the file writes once for all the levels.
- The step `Player`, what the character file enters, says no place: it is written in no rule file.

Under the steps, `Reads` has a button for each value a step read. A click picks that value, so one click on `ArmorBase` says where the 16 comes from:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/cleric.yml ArmorBase -->
```
ArmorBase 16
  Chain Mail  at least 16
```

What is picked stays picked. Click another character, and the window shows the same value on its sheet:
the `AC` of each character of a party takes one click each.

## It follows the files

Save a rule file or a character file, and the window reads everything again a moment later.
Nothing is clicked, and the character and the value picked stay picked. A new character file in a folder shows too,
and so does a folder that is made after the window opened.

- **A mistake in the rules.** The top of the window has the first mistake of each rule file, as `anyrpg check` prints them.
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
- **On the sheet**, the row of a value that changed says what it was, and the row of a new value says `new`.

The marks are of one save. The next save that changes a sheet takes their place, on every character.
A save that changes no sheet, like one that adds a comment, leaves them.

**Fine print**
- When the window opens, nothing is marked.
- The sheets are compared, not the files. A rule moved to another file, with every sheet as it was, marks nothing.
- What a character file alone says is compared too: its `about`, and the picks of an answer that does not fit.
  A fact of several lines says `changed`, and not the two texts.
- Saves that come within a moment of each other are read once, and marked as one save.
- While the rules have a mistake the sheets stay as they were, so the save that mends the rules is compared with the sheets before the mistake.
  A character file with a mistake is compared the same way, with its last sheet.
  The mark it had is not on show meanwhile, and is back when the file is mended as it was.
- A character file that is new has no sheet before it, and is not marked.

## What it does not do yet

- It marks one save at a time. For the whole of a change made over many saves, [`anyrpg diff`](rule-files.md#comparing-two-rulebooks) compares two folders.
- It does not say which step of a value a save changed.
- It says where a step is written, and not where a feature, a choice or a check is.
- A click on the place of a step does not open the file. It is text, to read or to copy.
- It opens no folder from the window: it shows what it was started with.

## For whoever changes it

The window is in [src/AnyRpg.Studio](../src/AnyRpg.Studio), and it is drawn with [Avalonia](https://avaloniaui.net), light or dark as the system is.
It prints a sheet with the code of the console program, and what a save changed with the code of `anyrpg diff`,
so the two say them the same way.

[StudioTests](../tests/AnyRpg.Tests/StudioTests.cs) opens the window with no screen and picks through it, as `dotnet test` runs.
To look at the window after a change, [StudioPicture](../tests/AnyRpg.Tests/StudioPicture.cs) draws it, light and dark,
as it opens and after a save, into pictures next to the built tests:

```
dotnet test --filter Name=PicturesOfTheWindow
```

The packages of Avalonia send a record of each build to their makers.
[Directory.Build.targets](../Directory.Build.targets) turns that off for every project of the repository, and says what the record holds.
