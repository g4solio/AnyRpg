# AnyRpg

AnyRpg works out a character sheet from the rules of a game and the decisions of a player.
The rules are plain YAML files. The engine is written in C#, and knows no game of its own.

## How rules look

A race, a class level, a feat or an item is a **layer**. This is part of the Dwarf,
from [rules/dnd5e/races/dwarf.yml](rules/dnd5e/races/dwarf.yml):

<!-- copied from: rules/dnd5e/races/dwarf.yml, some lines of the Dwarf -->
```yaml
name: Dwarf
sheet:
  Constitution: { add: 2 }
  Speed: { add: 25 }
```

Each line under `sheet` names a value and says what to do to it.

A character is a stack of layers, and the base layer comes first: it says where each value starts, itself or with the layers it brings.
The D&D base layer brings `Creature`, what a character and a monster both have. This is part of it, from [rules/dnd5e/creature.yml](rules/dnd5e/creature.yml):

<!-- copied from: rules/dnd5e/creature.yml, some lines of Creature -->
```yaml
name: Creature
sheet:
  Constitution: 0
  ConstitutionMod: floor((Constitution - 10) / 2)
```

A line with only a number or a formula adds it. So a player who types in Constitution 14 and takes the Dwarf
gets a Constitution of 0 + 14 + 2 = 16, and a ConstitutionMod of 3.

## Print a sheet

You need a copy of this repository and the [.NET 10 SDK](https://dotnet.microsoft.com/download).
[Getting started](https://github.com/g4solio/AnyRpg/wiki/Getting-started) shows how to get both.
From the repository folder, run:

```
dotnet run --project src/AnyRpg.Cli -- rules/dnd5e characters/dnd5e/fighter.yml
```

`--` hands the rest of the line to the program: a rulebook, which is a folder of rule files, then a [character file](docs/rule-files.md#character-files).
From here on, and in the wiki, `anyrpg` stands for `dotnet run --project src/AnyRpg.Cli --`.

The character is Borin, a dwarf fighter of level 4. Here `...` stands for the lines left out:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml -->
```
About
  Name  Borin Flintbeard

Values
  ...
  Speed                              25
  Darkvision                         60
  ...
  AC                                 17
  ...

Features
  ...
  Unarmed Strike (Unarmed Strike)
    +6 to hit, 5 bludgeoning damage.
  ...

Still to choose
  Skills, for Fighter as first class: pick 2 of
    Acrobatics Proficiency
    ...
```

Add value names at the end of the command to see where they come from, like `anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC ArmorBase`:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC ArmorBase -->
```
AC 17
  Base: Creature                     add 16  reads ArmorBase
  Fighter 1: Defense Fighting Style  add 1   reads WearingArmor

ArmorBase 16
  Chain Mail  at least 16
```

So AC is 16 from the chain mail, and 1 more from the Defense fighting style.
`Base: Creature` is the layer `Creature`, which `Base` brings.

## Change a rule

The program never changes a file. To change a rule, edit its file and run the program again.
Say the dwarves at your table are quick on their feet.
In [rules/dnd5e/races/dwarf.yml](rules/dnd5e/races/dwarf.yml), add one line to the Dwarf, under `Speed`. This part of the Dwarf then reads:

<!-- copied from: rules/dnd5e/races/dwarf.yml, some lines of the Dwarf, with the new line -->
```yaml
name: Dwarf
sheet:
  Constitution: { add: 2 }
  Speed: { add: 25 }
  Initiative: { add: 1 }
```

Before, `anyrpg rules/dnd5e characters/dnd5e/fighter.yml Initiative` printed:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml Initiative -->
```
Initiative 1
  Base: Creature  add 1  reads DexterityMod
```

Now it prints:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml Initiative, after adding "Initiative: { add: 1 }" under "Speed: { add: 25 }" in rules/dnd5e/races/dwarf.yml -->
```
Initiative 2
  Base: Creature  add 1  reads DexterityMod
  Dwarf           add 1
```

Take the line out again: [Change a rule](https://github.com/g4solio/AnyRpg/wiki/Change-a-rule) starts from the Dwarf as it ships,
makes this same change, and goes on to a new subrace, a magic item and the house rules of a table.

## Where to go

- **You play or run a game**: [Getting started](https://github.com/g4solio/AnyRpg/wiki/Getting-started)
  explains the sheet above and changes the character. Then [Change a rule](https://github.com/g4solio/AnyRpg/wiki/Change-a-rule)
  puts a house rule or a homebrew item on the sheet, with no C#.
- **You write the rules of a game**: [Your first rule file](https://github.com/g4solio/AnyRpg/wiki/Your-first-rule-file)
  writes a tiny game from nothing, and [Writing a class](https://github.com/g4solio/AnyRpg/wiki/Writing-a-class) gives it levels.
  The [rule file reference](docs/rule-files.md) says exactly what every keyword, like `sheet` or `add`, does.
  While you write, [the studio](docs/the-studio.md) is a window with the sheets of your characters. It follows each save, and marks what the save changed, down to the step of a value. Each step of a value says the file and the line it is written at, and so does each layer of a character, and each feature, choice and check. A click on it, or on a mistake with a place to go to, opens the file there in your editor, [when the studio finds one](docs/the-studio.md#opening-a-place-in-your-editor). Under each step a rule file gave is the line that gave it, with the values the line names and did not read. It tries options of a choice, one more level or any other layer on a sheet, [before you write them](docs/the-studio.md#it-tries-an-option-of-a-choice), and it finds a character, a value or a layer by name with `Ctrl K`.
  In Zed, [`anyrpg lsp`](docs/rule-files.md#the-mistakes-the-engine-finds) marks what `anyrpg check` finds as you type it, goes from the name of a layer to where the layer is written and from the name of a value to where the value starts, lists who uses the name, renames it wherever it is used, and shows what it is at the mouse.
- **You write C#**: [Using the engine from code](docs/using-the-engine-from-code.md)
  loads a rulebook, keeps a character, reads its sheet and handles mistakes.

The [wiki home](https://github.com/g4solio/AnyRpg/wiki) leads to every page.

## What is here

| Folder | What it holds |
|---|---|
| [src/AnyRpg.Core](src/AnyRpg.Core) | The engine: characters, layers, and the sheet worked out from them. No dependencies. |
| [src/AnyRpg.Rules](src/AnyRpg.Rules) | Reads rule files into layers, and writes and reads a character as a file, with YamlDotNet and NCalc. |
| [src/AnyRpg.Cli](src/AnyRpg.Cli) | The console program `anyrpg`: it prints the sheet of a character kept in a file, with [`check`](docs/rule-files.md#checking-a-rulebook) it says whether a rulebook and its characters have a mistake, and with [`diff`](docs/rule-files.md#comparing-two-rulebooks) what a change to the rules does to their sheets. |
| [src/AnyRpg.Studio](src/AnyRpg.Studio) | [The studio](docs/the-studio.md), the program `anyrpg-studio`: a window with the characters, the layers and the sheet of the one picked and the steps behind a value, each with the file and the line it is written at, that reads the files again when one is saved, and marks what the save changed. Drawn with Avalonia. |
| [rules/dnd5e](rules/dnd5e) | The D&D 5e rulebook, from the SRD 5.1. Its [README](rules/dnd5e/README.md) says what it holds. |
| [rules/couriers](rules/couriers) | The courier game: a tiny rulebook made up for the wiki tutorials, with nothing of D&D in it. |
| [characters/dnd5e](characters/dnd5e) | Character files for the D&D rules: Borin, the fighter above, and the three who travel with him, a cleric, a rogue and a wizard. In [monsters](characters/dnd5e/monsters), a file for each monster of the rules. |
| [tables/friday](tables/friday) | A table that plays the D&D rulebook with rules of its own: a magic item, a house rule, and Borin as that table plays him. [The folder of a table](docs/rule-files.md#the-folder-of-a-table) says how it is read. |
| [schemas](schemas) | A JSON Schema for rule files, one for character files and one for the file of a table, so an editor [marks a wrong key as it is typed](docs/rule-files.md#mistakes-as-you-type). [.zed/settings.json](.zed/settings.json) gives them to Zed. |
| [editors/zed](editors/zed) | The Zed extension that starts `anyrpg lsp`, so the mistakes the engine finds are [marked as they are typed](docs/rule-files.md#the-mistakes-the-engine-finds), the name of a layer goes to where the layer is written, the name of a value to where the value starts, and every line that uses the name is listed. |
| [tests/AnyRpg.Tests](tests/AnyRpg.Tests) | The tests of the engine, of the console program, of the studio, of both rulebooks as they ship, of the schemas, and of the printouts in the docs. |
| [docs](docs) | The [rule file reference](docs/rule-files.md), the [C# guide](docs/using-the-engine-from-code.md), [the studio](docs/the-studio.md), and [how the docs are written](docs/writing-the-docs.md). |
| [wiki](wiki) | The pages of the [wiki](https://github.com/g4solio/AnyRpg/wiki), written here and published from here. |

## Build and test

From the repository folder, `dotnet test` builds everything and runs every test.

AnyRpg began as a fork of [MyDnD](https://github.com/enrico9034/MyDnD).

AnyRpg is under the [MIT licence](LICENSE).
The D&D rules in `rules/dnd5e` include material from the System Reference Document 5.1,
which is under the Creative Commons Attribution 4.0 licence: see [their README](rules/dnd5e/README.md).
