# The studio

The studio is a window on a rulebook and its characters. You write the rule files in your editor, and the studio shows what they come to:
the characters, the sheet of the one you pick, and the steps behind a value. It reads the files again each time you save one.
It changes no file.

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
|                      |                               |   Shield          add 2                   |
| fighter.yml          | Values                        |                                           |
| Borin Flintbeard     |   [ Find a value          ]   | Reads                                     |
|                      |   ...                         |   [ ArmorBase ]                           |
| monsters/goblin.yml  |   Attacks  1                  |                                           |
| ...                  |   AC       18    <- clicked   |                                           |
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

## What it does not do yet

- It does not say what a save changed. [`anyrpg diff`](rule-files.md#comparing-two-rulebooks) does, between two folders.
- It does not say the file and the line a step is written at.
- It opens no folder from the window: it shows what it was started with.

## For whoever changes it

The window is in [src/AnyRpg.Studio](../src/AnyRpg.Studio), and it is drawn with [Avalonia](https://avaloniaui.net), light or dark as the system is.
It prints a sheet with the code of the console program, so the two say a sheet the same way.

[StudioTests](../tests/AnyRpg.Tests/StudioTests.cs) opens the window with no screen and picks through it, as `dotnet test` runs.
To look at the window after a change, [StudioPicture](../tests/AnyRpg.Tests/StudioPicture.cs) draws it, light and dark, into pictures next to the built tests:

```
dotnet test --filter Name=PicturesOfTheWindow
```

The packages of Avalonia send a record of each build to their makers.
[Directory.Build.targets](../Directory.Build.targets) turns that off for every project of the repository, and says what the record holds.
