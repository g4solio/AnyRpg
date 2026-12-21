This page prints the sheet of a sample D&D character, shows where its numbers come from, and changes the character.
You type a few commands and edit one text file. You do not need to know YAML or C#.

## What you need

- [git](https://git-scm.com/downloads), or the code as a ZIP: on the [repository](https://github.com/g4solio/AnyRpg), the green Code button, then Download ZIP.
- The [.NET 10 SDK](https://dotnet.microsoft.com/download), which builds and runs the program.

You type the commands in a terminal. On Windows, right-click a folder and pick Open in Terminal: it opens in that folder.
On a Mac or on Linux, open a terminal and type `cd`, a space, and the path of a folder to go into it.

To get the code, open a terminal in the folder to keep it in, and type `git clone https://github.com/g4solio/AnyRpg.git`,
then `cd AnyRpg` to go into the folder it makes.
Or unpack the ZIP, and open a terminal in `AnyRpg-main`, the folder that holds `src` and `rules`.
Type `dotnet --version` to check the SDK: the number starts with 10.

## Print a sheet

In that folder, type:

```
dotnet run --project src/AnyRpg.Cli -- rules/dnd5e characters/dnd5e/fighter.yml
```

What comes after `--` goes to the program: the rulebook, a folder of rule files, then the character file.
The first run builds the program before it prints, which takes a few seconds.
The other pages write `anyrpg` for `dotnet run --project src/AnyRpg.Cli --`, so the line above is `anyrpg rules/dnd5e characters/dnd5e/fighter.yml` there.
Type the long form all the same: `anyrpg` alone is not a command on your machine.

## Read the sheet

The character is Borin Flintbeard, a Hill Dwarf Fighter of level 4 in chain mail. Here is its sheet, with `...` where lines are left out:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml -->
```
About
  Name  Borin Flintbeard

Values
  ...
  WearingArmor                       1
  ...
  AC                                 17
  ...

Features
  ...
  Improved Critical (Champion with Fighter 3)
    Your weapon attacks score a critical hit on a roll of 19 or 20.
  ...

Still to choose
  Skills, for Fighter as first class: pick 2 of
    Acrobatics Proficiency
    Animal Handling Proficiency
    ...
```

The rules come in layers: a level of a class, a race, an armor, a skill. A character is the layers it has.
The name in brackets is the layer that gives the line. The five sections:

- `About`: what the player wrote about the character, like its name. No rule reads it.
- `Values`: every number of the sheet, with the helper numbers the rules use, like `WearingArmor`, 1 while armor is worn.
  [How the values are named](https://github.com/g4solio/AnyRpg/blob/main/rules/dnd5e/README.md#how-the-values-are-named) in the D&D README says what each one is.
- `Features`: what the character can do.
- `Still to choose`: the choices still open. A choice is a question a layer asks, answered by picking layers from a list.
- `Checks that fail`: the rules the character breaks. A section with nothing in it is left out, as this one is here.

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml HP; anyrpg rules/dnd5e characters/dnd5e/fighter.yml -->
`Fighter as first class` is what the Fighter gives only when it is the class a character starts with, like the whole hit die at level 1.
`Champion with Fighter 3` is the part of the Champion that waits for Fighter 3; other parts wait for higher levels.
The [[Glossary]] says more about both.

## Where a number comes from

Add value names at the end of the command, and the program prints the steps behind each one in place of the sheet:

```
dotnet run --project src/AnyRpg.Cli -- rules/dnd5e characters/dnd5e/fighter.yml AC ArmorBase
```

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml AC ArmorBase -->
```
AC 17
  Base: Creature                     add 16  reads ArmorBase
  Fighter 1: Defense Fighting Style  add 1   reads WearingArmor

ArmorBase 16
  Chain Mail  at least 16
```

Each line under a value is a step: the layer, the operation, the amount, and the values its rule reads.
`Base: Creature` is the layer `Creature`, which `Base` brings: what a character and a monster both have.
It adds `ArmorBase`, which `Chain Mail` raises to at least 16.
`Fighter 1: Defense Fighting Style` is the layer `Defense Fighting Style`, picked for a choice of `Fighter 1`: it adds 1 while `WearingArmor` is 1.
Write a name as `Values` prints it: `ac` gets `The sheet has no value named 'ac'.`

## Change the character

The character file holds what the player decided, and nothing the rules work out. It has five keys, the names at the left edge:

```
base: Base                <- the layer every character starts from
about:                    <- what the player wrote; no rule reads it
  Name: Borin Flintbeard
values:                   <- the numbers the player typed in
  Strength: 16
  ...
layers:                   <- the layers the character has
  - Fighter 1
  ...
picks:                    <- the answers to the choices
  ...
```

The program never changes the file. Open `characters/dnd5e/fighter.yml` in a text editor, like Notepad,
or TextEdit with Smart Quotes turned off (Edit > Substitutions). Change it, save it, and run the command again.

### Answer the open choice

The choice still open and its answer line up like this:

```
  Skills, for Fighter as first class: pick 2 of
  ^^^^^^      ^^^^^^^^^^^^^^^^^^^^^^
    |                   |
    |      picks:       v
    |        Fighter as first class:          <- the layer that asks
    +--------> Skills:                        <- the choice
                 - Athletics Proficiency      <- the layers picked, one per line
                 - Perception Proficiency
```

Under `picks`, add the four lines marked `# new`. A `#` starts a comment, which the program skips, so the marks can stay.

<!-- copied from: characters/dnd5e/fighter.yml, with the four new lines -->
```yaml
picks:
  Base:
    First Class: Fighter as first class
  Fighter as first class:         # new
    Skills:                       # new
      - Athletics Proficiency     # new
      - Perception Proficiency    # new
  Fighter 1:
    Fighting Style: Defense Fighting Style
  Fighter 3:
    Martial Archetype: Champion
  Fighter 4:
    Ability Score Improvement:
      - Strength +1
      - Strength +1
  Dwarf:
    Subrace: Hill Dwarf
    Tool Proficiency: Smith's Tools Proficiency
```

The spaces at the start of a line say what it belongs to: each indent is two spaces, never a tab.
Move the four lines two spaces left, so that `Fighter as first class:` starts at the left edge like `picks:`,
and the program reads it as a sixth key of the file:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the four new lines two spaces further left -->
```
fighter.yml, line 26: unknown key 'Fighter as first class'; expected one of: base, about, values, layers, picks.
```

Most other wrong indents get a message from the YAML reader, like `While parsing a block mapping, did not find expected key.`
The line it names can be the one after the mistake.
A tab gets `While scanning a mapping, found invalid tab as indentation.`, at the line of the tab.
[[The YAML you need|The-YAML-you-need]] says more about the spaces.

Move the four lines back, and `Still to choose` is gone, and `Athletics` goes from 4 to 6:
the Fighter is proficient in it now, and adds its proficiency bonus of 2.

### Wield a longsword and wear a shield

In these rules a weapon in hand and a shield on the arm are layers too. Under `layers`, add two lines after `- Chain Mail`:

```yaml
  - Chain Mail
  - Longsword
  - Shield
```

The sheet shows the attack, and the AC goes from 17 to 19:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the skills answered and the Longsword and Shield lines added -->
```
Values
  ...
  AC                                 19
  ...

Features
  ...
  Longsword (Longsword)
    Cost        15 gp
    Weight      3 lb
    Properties  Versatile (1d10)
    +6 to hit, 1d8+4 slashing damage.
  ...
```

To take one off, delete its line. Without the shield the AC is 17 again, and the sheet adds `Longsword in two hands`, with 1d10+4 damage.
Put the shield back.

### Break a rule

Under `values`, set `Strength` to 21 in place of 16. The base rules allow 20 at most,
and the two `Strength +1` picked at Fighter 4 add nothing past 20, so Strength stays 21. The sheet ends with:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the skills answered, the Longsword and Shield added, and Strength 21 -->
```
Checks that fail
  Strength is at most its maximum (Base)
```

A check stops nothing: the whole sheet is printed all the same, worked out with Strength 21. Put the 16 back.

### Make a typo

Write `Athletcs Proficiency` for `Athletics Proficiency`, and the program prints this line and nothing else:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the skills answered, the Longsword and Shield added, and Athletics misspelled -->
```
fighter.yml, line 30: 'Athletcs Proficiency' is no layer.
```

It names the file and the line to look at. Fix the name, and the sheet is back.

The other pages start from the fighter as it ships. Before you go on, take out the six lines you added.

## Where to keep your characters

The program reads every `.yml` and `.yaml` file in the rulebook folder as rules, subfolders included.
Put a character file in `rules/dnd5e`, and it is read as a rule file: no sheet is printed, whichever character you ask for.

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, after a copy of fighter.yml was put in rules/dnd5e -->
```
fighter.yml, line 6: this is a character file, not a rule file: keep it out of the rulebook folder.
```

Keep characters out of the rulebook folder, like the samples in `characters/dnd5e`.
To start one of your own, copy `fighter.yml`, change the copy, and give its path to the command.
[Making a character](https://github.com/g4solio/AnyRpg/blob/main/rules/dnd5e/README.md#making-a-character) in the D&D README lists what the rules offer.

## Next

- **You play or run a game**: show a house rule or a homebrew item on the sheet, in [[Change a rule|Change-a-rule]].
- **You write the rules of a game**: write a tiny game from nothing, in [[Your first rule file|Your-first-rule-file]].
- **You write C#**: use the engine from a program, in [Using the engine from code](https://github.com/g4solio/AnyRpg/blob/main/docs/using-the-engine-from-code.md).
