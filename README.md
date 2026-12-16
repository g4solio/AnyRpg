# MyRpg

A fork of [MyDnD](https://github.com/enrico9034/MyDnD) that is no longer tied to one game.

## Did you ever think "that's so much time wasted arranging my character sheet"?
Whether it is DnD or another RP game, that shouldn't be the case.
We think that you should spend time on things that matter, and not on checking that every rule, even the most obscure, is followed.

## The Goal
That's why we are developing MyRpg: this tool does all the heavy lifting during the creation and update of your character sheet.
Once all the rules of your preferred RPG are loaded into the system (it will be very easy: they are plain YAML files),
they will be respected and activated only when necessary.

## How rules look
A character is a stack of layers: a race, a class level, a feat, an item.
Each layer says what it adds to the sheet:

```yaml
name: Dwarf
sheet:
  Constitution: { add: 2 }
```

The base layer says where every value starts:

```yaml
name: Base
sheet:
  Constitution: 0
  ConstitutionMod: floor((Constitution - 10) / 2)
  HP: 10 + ConstitutionMod
```

Besides `add` there are `at_least` and `at_most`, for a value that is never lower or never higher than something,
and any line can have an `if`:

```yaml
name: Belt of Giant Strength
sheet:
  Strength: { at_least: 21 }
---
name: Chain Mail
sheet:
  Speed: { add: -10, if: Strength < 13 }
```

The sheet is worked out again from the layers every time something changes,
and every number can tell where it comes from.
A layer can also list features in words, ask the player to pick other layers,
and say with checks what the rules ask of the character. A class is written level by level.

[Rule files](docs/rule-files.md) describes the idea and everything a rule file can say.

## What is here

| Folder | What it holds |
|---|---|
| [src/MyRpg.Core](src/MyRpg.Core) | The engine: characters, layers, and the sheet worked out from them. No dependencies. |
| [src/MyRpg.Rules](src/MyRpg.Rules) | Reads rule files into layers, and writes and reads a character as a file, with YamlDotNet and NCalc. |
| [src/MyRpg.Cli](src/MyRpg.Cli) | The console program `myrpg`: it prints the sheet of a character kept in a file. |
| [rules/dnd5e](rules/dnd5e) | The one rulebook written so far: parts of D&D 5e from the SRD. Its [README](rules/dnd5e/README.md) says what it holds and what it does not model yet. |
| [rules/couriers](rules/couriers) | A second, tiny rulebook: the courier game of the wiki tutorial, with no classes, no levels and no ability modifiers. Its [README](rules/couriers/README.md) says what it holds. |
| [characters/dnd5e](characters/dnd5e) | A sample character for the D&D rules, kept in a file, and in [monsters](characters/dnd5e/monsters) a file for each monster of the rules. |
| [tests/MyRpg.Tests](tests/MyRpg.Tests) | The tests of the engine, of the console program, and of the D&D rules as they ship. |

## Print a sheet

With the .NET 10 SDK, from the repository folder:

```
dotnet run --project src/MyRpg.Cli -- rules/dnd5e characters/dnd5e/fighter.yml
```

The first argument is the folder of a rulebook, the second a [character file](docs/rule-files.md#character-files).
The program prints what the player wrote about the character, every value of the sheet, what the character can do,
the choices still to make and the checks that fail.
Most lines are left out here, where the `...` are:

```
About
  Name  Borin Flintbeard

Values
  Level                        4
  ...
  HP                           44
  Speed                        25
  Darkvision                   60
  AC                           17
  ...

Features
  Unarmed Strike (Weapon Attacks)
    +6 to hit, 5 bludgeoning damage.
  Hit Dice (Hit Dice)
    You have 4, one for each level. On a short rest you can spend any you have left: roll each one and add +3, and regain that many hit points. A long rest gives back spent ones, up to 2.
  Heavy Armor (Fighter as first class)
    You are proficient with heavy armor.
  Proficiencies (Fighter 1)
    Light and medium armor, and shields. Simple and martial weapons.
  ...

Still to choose
  Skills, for Fighter as first class: pick 2 of
    Acrobatics Proficiency
    ...
```

Name values after the file, and it prints the steps behind them in place of the sheet:

```
dotnet run --project src/MyRpg.Cli -- rules/dnd5e characters/dnd5e/fighter.yml AC
```

```
AC 17
  Base                               add 16  reads ArmorBase
  Fighter 1: Defense Fighting Style  add 1   reads WearingArmor
```

The program only reads: to change a character, change its file and run again.
A mistake is printed as its message alone, with no sheet, and the exit code is 1.
A mistake in how a file is written names the file and the line; a rule that reads a value nothing gives names its layer.
[Mistakes](docs/rule-files.md#mistakes) has the messages.

## Use it from C#

Reference `src/MyRpg.Rules`, which brings the engine with it.
Run from the repository folder, this works out the armor class of a first-level Monk:

```csharp
using MyRpg.Core;
using MyRpg.Rules;

var rules = Rulebook.Load("rules/dnd5e");

var monk = new Character(rules.Layer("Base"));
monk.Set("Dexterity", 16);
monk.Set("Wisdom", 14);
monk.Choose(monk.OpenChoices.Single(), rules.Layer("Monk as first class"));
monk.Add(rules.Layer("Monk 1"));

var ac = monk.Sheet["AC"];                    // 15
var steps = monk.Sheet.Explain("ArmorBase");  // Base: at least 13, Monk 1: at least 15
```

A character is kept as what the player decided, and read back with a rulebook:

```csharp
File.WriteAllText("monk.yml", CharacterFile.Write(monk));
var again = CharacterFile.Load("monk.yml", rules);
```

## Build and test
With the .NET 10 SDK:

```
dotnet test
```

## Documentation
- [Rule files](docs/rule-files.md): the ideas, every word a rule file can use, and the file a character is kept in.
- [D&D 5e rules](rules/dnd5e/README.md): what the one rulebook holds.
- The wiki is not published yet. Its first pages are drafted in [wiki](wiki), and the [wiki plan](docs/wiki-plan.md) says what comes next.
