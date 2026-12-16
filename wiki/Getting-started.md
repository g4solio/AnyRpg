# Getting started

This page gets the engine running on your machine. It prints a first sheet from the D&D rules of the repository
with the console program, then works one out from a program of your own.
You need git and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

## Get the code and run the tests

```
git clone https://github.com/g4solio/MyRpg.git
cd MyRpg
dotnet test
```

Every test passes. They work out sheets from made-up rules and from the D&D rules as they ship.
The [README](https://github.com/g4solio/MyRpg#what-is-here) says what each folder holds.

## Print a sheet

The repository has a console program, `myrpg`, and a sample character for the D&D rules:
a Hill Dwarf Fighter of level 4. From the `MyRpg` folder:

```
dotnet run --project src/MyRpg.Cli -- rules/dnd5e characters/dnd5e/fighter.yml
```

The first argument is the folder of a rulebook. The second is a
[character file](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#character-files):
what the player decided, and no number of the sheet. The program works the sheet out and prints it.
Most lines are left out here, where the `...` are:

```
About
  Name  Borin Flintbeard

Values
  Level                        4
  ...
  Strength                     18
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
    Animal Handling Proficiency
    Athletics Proficiency
    History Proficiency
    Insight Proficiency
    Intimidation Proficiency
    Perception Proficiency
    Survival Proficiency
```

- `About` holds what the player wrote about the character, like its name. No rule reads it.
- `Values` holds every number of the sheet, in the order the rules first give them.
- `Features` holds what the character can do, each with the layer that gives it.
- `Still to choose` holds the choices to answer: how many layers to pick, and the layers on offer.
- `Checks that fail` holds what the rules ask and the character does not keep.
  A section with nothing in it is left out, like this one here.

### Where a number comes from

Name values after the file, and the program prints their steps in place of the sheet:

```
dotnet run --project src/MyRpg.Cli -- rules/dnd5e characters/dnd5e/fighter.yml AC HP
```

```
AC 17
  Base                               add 16  reads ArmorBase
  Fighter 1: Defense Fighting Style  add 1   reads WearingArmor

HP 44
  Base                          add 12  reads ConstitutionMod, Level
  Base: Fighter as first class  add 4
  Fighter 1                     add 24  reads FighterLevel
  Dwarf: Hill Dwarf             add 4   reads Level
```

A line is a step: the layer that asks for it, what it does, and the values its rule read.
`Fighter 1: Defense Fighting Style` is the layer picked for a choice of `Fighter 1`.

### Change the character

The program only reads. To change the character, change its file and run again.
In `characters/dnd5e/fighter.yml`, set `Strength` to 19 in place of 16. The Fighter adds 2 at level 4, and the sheet now ends with:

```
Checks that fail
  Strength is at most 20 (Base)
```

A check stops nothing: the sheet is printed all the same. Put the 16 back, and answer the open choice.
Right under the line `picks:`, add:

```yaml
  Fighter as first class:
    Skills:
      - Athletics Proficiency
      - Perception Proficiency
```

`Still to choose` is gone, `Athletics` goes from 4 to 6 and `Perception` from 1 to 3.

A mistake is printed as its message alone: the sheet is not printed, and the exit code is 1.
With `Athletcs Proficiency` in those lines:

```
fighter.yml, line 26: 'Athletcs Proficiency' is no layer.
```

The message names the character file, without its folder, and the line of the mistake.
Not every mistake has a line. A rule that reads a value nothing gives is found when the sheet is worked out,
and its message names the layer and the rule. The [reference](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#mistakes) has the messages.

## Make a program that uses the engine

The console program is one file, [Program.cs](https://github.com/g4solio/MyRpg/blob/main/src/MyRpg.Cli/Program.cs),
and it uses the engine as any program can. This part makes another one, from nothing.

There is no package to install yet: a program references the project of the engine.
Next to the `MyRpg` folder, make a console program and point it at `MyRpg.Rules`, which brings the engine with it:

```
cd ..
dotnet new console -o MySheet
cd MySheet
dotnet add reference ../MyRpg/src/MyRpg.Rules/MyRpg.Rules.csproj
```

Replace the content of `Program.cs` with:

```csharp
using MyRpg.Core;
using MyRpg.Rules;

var rules = Rulebook.Load("../MyRpg/rules/dnd5e");

var monk = new Character(rules.Layer("Base"));
monk.Set("Strength", 10);
monk.Set("Dexterity", 16);
monk.Set("Constitution", 14);
monk.Set("Intelligence", 10);
monk.Set("Wisdom", 14);
monk.Set("Charisma", 8);

monk.Choose(monk.OpenChoices.Single(), rules.Layer("Monk as first class"));
monk.Add(rules.Layer("Monk 1"));

Console.WriteLine($"AC {monk.Sheet["AC"]}, HP {monk.Sheet["HP"]}");

foreach (var step in monk.Sheet.Explain("ArmorBase"))
    Console.WriteLine($"  {step.Source}: {step.Operation} {step.Amount}");

foreach (var choice in monk.OpenChoices)
    Console.WriteLine($"Still to choose: {choice.Name}, for {choice.Source}");
```

Run it from the `MySheet` folder, so that the path to the rules is right:

```
dotnet run
```

```
AC 15, HP 10
  Base: AtLeast 13
  Monk 1: AtLeast 15
Still to choose: Skills, for Monk as first class
```

## What happened

- `Rulebook.Load` read every rule file of `rules/dnd5e`. A mistake in a file would stop it here, with the file and the line.
- The character starts from the layer `Base`, which says where every value starts. The six numbers are the ones the player typed in.
- The base layer asks for the class the character starts with. `OpenChoices` holds that question, and `Choose` answers it.
- `Monk 1`, the first level of the Monk, is a layer like any other.
- The sheet is worked out from all of that. The armor class is 15: the Monk's 10 + 3 for Dexterity + 2 for Wisdom
  beats the 10 + 3 of the base rules. `Explain` shows both steps. The hit points are the 8 of a first-level Monk, + 2 for Constitution.
- The Monk as first class asks for two skills, so a choice is still open. The sheet is worked out anyway.

## Next

- Write the rules of your own game: [[Your first rule file|Your-first-rule-file]]. It reuses this program.
- See the rest of what a program can do: [[Using the engine from code|Using-the-engine-from-code]].
