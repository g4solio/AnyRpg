# Using the engine from code

The engine is a C# library. This page shows what a program does with it: load a rulebook, keep a character,
read its sheet and handle mistakes. A rulebook is a folder of YAML rule files, and each file holds layers: a race, a class level, an item.
A character keeps what the player decided: its layers, the numbers typed in, the choices answered. Its sheet is worked out from them.
[How a sheet is worked out](https://github.com/g4solio/AnyRpg/wiki/How-a-sheet-is-worked-out) has the model behind it,
and the [Glossary](https://github.com/g4solio/AnyRpg/wiki/Glossary) has the words.

## Build and test

You need git and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
git clone https://github.com/g4solio/AnyRpg.git
cd AnyRpg
dotnet test
```

Every test passes. They work out sheets from made-up rules and from the rulebooks of the repository as they ship.

## A first program

There is no NuGet package yet: a program references the project.
Next to the `AnyRpg` folder, make a console program and reference `AnyRpg.Rules`, which references `AnyRpg.Core`:

```
cd ..
dotnet new console -o MySheet
cd MySheet
dotnet add reference ../AnyRpg/src/AnyRpg.Rules/AnyRpg.Rules.csproj
```

Replace the content of `Program.cs` with:

```csharp
using AnyRpg.Core;
using AnyRpg.Rules;

var rules = Rulebook.Load(args.Length > 0 ? args[0] : "../AnyRpg/rules/dnd5e");

var monk = new Character(rules.Layer("Base"));
monk.Set("Dexterity", 16);
monk.Set("Wisdom", 14);
monk.Choose(monk.OpenChoices.Single(), rules.Layer("Monk as first class"));
monk.Add(rules.Layer("Monk 1"));

foreach (var value in new[] { "AC", "ArmorBase" })
{
    Console.WriteLine($"{value} {monk.Sheet[value]}");
    foreach (var step in monk.Sheet.Explain(value))
        Console.WriteLine($"  {step.Source}: {step.Operation} {step.Amount}, reads {string.Join(", ", step.Reads)}");
}

foreach (var choice in monk.OpenChoices)
    Console.WriteLine($"Still to choose: {choice.Name}, for {choice.AskedBy}");
```

`dotnet run`, from the `MySheet` folder, prints:

<!-- printed by: dotnet run, in MySheet, with the Program.cs above -->
```
AC 15
  Base: Creature: Add 15, reads ArmorBase
ArmorBase 15
  Base: Creature: AtLeast 13, reads WearingArmor, DexterityMod
  Monk 1: AtLeast 15, reads WearingArmor, WieldingShield, BarbarianUnarmoredDefenseFirst, DexterityMod, WisdomMod
Still to choose: Skills, for Monk as first class
Still to choose: Tool or Instrument, for Monk as first class
```

`../AnyRpg/rules/dnd5e` starts from the folder the program runs in: `MySheet`, with `dotnet run`.
An IDE often runs it in `bin/Debug/net10.0`, where that path leads nowhere:
there, give the full path of `rules/dnd5e` as the first argument of the program.

### What happened

- `Rulebook.Load` read every rule file of `rules/dnd5e`. A mistake in a file would stop it here, with the file and the line.
- The character starts from the layer `Base`, which says where every value starts. `Set` types in two scores.
- `Base` asks which class the character starts with. `OpenChoices` holds that question, and `Choose` answers it.
- `Add` gives the character `Monk 1`, the first level of the Monk.
- Reading `Sheet` works the sheet out, and `Explain` gives the steps of a value.
  `Creature`, which `Base` brings, adds ArmorBase to AC, and raises ArmorBase to at least 13. `Monk 1` raises it to at least 15, reading `WisdomMod` too,
  and `BarbarianUnarmoredDefenseFirst`, 1 only when a character who is a barbarian and a monk says the Barbarian's Unarmored Defense came first.
  The higher counts: AC is 15.
- `Monk as first class` asks for two skills and a tool or instrument, so two choices are still open. The sheet is worked out all the same.

## The projects

| Project | What it holds | References |
|---|---|---|
| `AnyRpg.Core` | The engine: `Character`, `Layer`, `Sheet`, `SheetEngine` and `MistakeException`. It knows no YAML. | nothing |
| `AnyRpg.Rules` | `Rulebook`, which reads rule files into layers, and `CharacterFile`, which writes and reads a character. | `AnyRpg.Core`, YamlDotNet, NCalc |
| `AnyRpg.Cli` | `anyrpg`, the console program that prints the sheet of a character file. | `AnyRpg.Rules` |

Each project has the namespace of its name. The console program is one file,
[Program.cs](../src/AnyRpg.Cli/Program.cs), and it uses only what this page shows.

## Load the rules once

From here on, run the program from the `AnyRpg` folder with `dotnet run --project ../MySheet`, so its paths start there.

```csharp
var rules = Rulebook.Load("rules/dnd5e");

var tiny = Rulebook.Parse("""
    name: Base
    sheet:
      Luck: 3
    """);
```

| Member | What it does |
|---|---|
| `Rulebook.Load(folder)` | Reads every `.yml` and `.yaml` file of the folder and of its subfolders. A second argument, `read`, gives the text of a file from its whole path: a program with a newer text than the disk, like an editor with a file not saved yet, hands it in there. A third, `unsaved`, lists the whole paths of rule files that are on no disk yet, to read with the others: `read` gives their text. It is for a program that is about to make a rule file, and reads the rules with it first. A file listed that would not be read, as it is in none of the folders or does not end in `.yml` or `.yaml`, is an `ArgumentException`. |
| `Rulebook.Parse(yaml)` | Reads rules held in a string. |
| `Rulebook.Folders(folder)` | The folders whose rule files `Load` reads, each by its whole path: the folder itself, or, for [the folder of a table](rule-files.md#the-folder-of-a-table), the book the table plays and then the rules of its own. A program that follows the files of a rulebook follows these: the book of a table is outside the folder given. It takes `read` as `Load` does, for the `table.yml`, and throws a `RuleFileException` when that file has a mistake. |
| `Rulebook.RulesOfATable` | The name of the folder a table keeps the rules of its own in, next to its `table.yml`: `rules`. |
| `Rulebook.LayerLike(yaml, layer, name)` | The text of a new layer that says what a layer of a rule file says, under another name, and the line of that text its name is at: for a tool that makes a layer from a close one. It is what the file writes from the first word of the layer to the next layer, the comments inside it too, and not those above it. A fourth argument, `note`, is a line to say above it as a comment, like where it was copied from. The text is read back before it is given: but for the name, it says what the layer says. `null` for a layer the text does not write whole, like a level or a part. |
| `Rulebook.BookOf(folder)` | The folder the `table.yml` of a table names as its book, by its whole path, whether or not a rulebook can be read there. `null` for a folder that is no table. A program that follows the files of a table follows this folder too: a book that is made later, or mended, is then seen when it is. It takes `read` and throws as `Folders` does, for a file that names no folder. |
| `Rulebook.Mistakes(folder)` | The first mistake of each rule file of the folder, as a list of `RuleFileException`, where `Load` stops at the first of all. Empty when `Load` reads the folder. It is what `anyrpg check` prints. It takes `read` and `unsaved` as `Load` does. |
| `rules.Layer(name)` | The layer of that name. A `KeyNotFoundException` if there is none. |
| `rules.Layers` | Every layer of the rules, in no order: those `rules.Layer(name)` answers. Each level is one, under a name of its own. A part is not: it is in the `Parts` of the layer that writes it. For a program that looks for a layer by something else than its name, like the `At` it is written at. |
| `rules.Starts(value)` | Where the rules [start a value](rule-files.md#where-a-value-starts): the `Place` of every bare formula and `at_least` that is for it, and of every `counts` that names it, in whichever layer. Each place once, in no order. Empty for a name that is no value. |
| `rules.Options(choice)` | The layers a choice offers, in any of its ways, each once. |
| `rules.Options(way)` | The layers one way of a choice offers. |

- `Load` and `Mistakes` take [the folder of a table](rule-files.md#the-folder-of-a-table) as they take a rulebook folder:
  `Rulebook.Load("tables/friday")` reads the book the table names and then the rules of the table.
  A rule file is named by its path from the folder given, also in a `Place`: `rules/gauntlets.yml` for a file of the table,
  and `../../rules/dnd5e/races/dwarf.yml` for a file of the book. So `Path.GetFullPath(place.File, Path.GetFullPath(folder))` is the file.
- Loading `rules/dnd5e` takes a few tenths of a second, and working a sheet out again after a change a few milliseconds.
  So load a rulebook once and keep it. It does not change once loaded, so threads can share it.
- A rulebook gives a layer by its name, the layers a choice offers, and the list of all its layers.

## Make a character

```csharp
var monk = new Character(rules.Layer("Base"));
monk.Describe("Name", "Wen of the Quiet Hand");
monk.Set("Dexterity", 16);
monk.Set("Wisdom", 14);
monk.Add(rules.Layer("Monk 1"));
monk.Add(rules.Layer("Leather Armor"));
monk.Remove(rules.Layer("Leather Armor"));
```

| Member | What it does |
|---|---|
| `new Character(baseLayer)` | A character with nothing but the base layer, which says where every value starts. |
| `Set(value, amount)` | Types in a number, like an ability score. |
| `Describe(name, text)` | Writes a text about the character, like its name. No rule reads it. |
| `Add(layer)` | Gives the character a layer: a race, a class level, an item. |
| `Remove(layer)` | Takes off the last layer of that name that `Add` gave, with the answers to its choices. |
| `BaseLayer`, `About`, `Entered`, `Layers` | What the members above keep: the base layer, the texts of `Describe`, the numbers of `Set`, the layers of `Add`. |
| `Stack()` | Every layer the character has, in the order [the sheet is worked out from](rule-files.md#the-sheet-is-worked-out-from-the-layers): the base layer, the numbers typed in, then each layer of `Layers`. After a layer comes what came with it, brought or picked, and then the parts that waited for it. |

`Set`:

- The number adds to where the base layer starts the value. `Creature`, which `Base` brings, starts `Dexterity` at 0, so the sheet has 16.
- Setting the value again replaces the number.
- A name that is empty or only spaces is refused with an `ArgumentException`. So are infinity and not-a-number.
- Any other name is taken. But a character file refuses a value no layer of the rule files gives, as most likely a typo:

```csharp
var lucky = new Character(rules.Layer("Base"));
lucky.Set("Luck", 3);
CharacterFile.Read(CharacterFile.Write(lucky), rules);  // throws: character, line 3: no layer defines 'Luck'.
```

So a value that only a rule written in C# reads, or that is only shown, needs its line in a layer of the rule files, like `Luck: 0`.

`Describe` again replaces the text, and an empty text takes it away.
`Add` refuses a layer the character has already, added or picked, unless the layer [stacks](https://github.com/g4solio/AnyRpg/wiki/Glossary).
It takes a layer that another one [brought](https://github.com/g4solio/AnyRpg/wiki/Glossary): the character has it once all the same.
`Remove` does not take off a picked layer: answer its choice again.

## Answer choices

Take a choice from the character, with `OpenChoices` or `Choices`. Never take it from `layer.Choices`:
a layer holds a choice as its rule file writes it, without what the layers of the character add to its groups with `adds_to`.
For `cleric`, a character with `Cleric 1`:

```csharp
var fromCharacter = cleric.Choices.First(choice => choice.Name == "Spells");
var fromLayer = rules.Layer("Cleric 1").Choices.First(choice => choice.Name == "Spells");

rules.Options(fromCharacter).Count();  // 15
rules.Options(fromLayer).Count();      // 0
```

| Member | What it does |
|---|---|
| `Choices` | Every choice the layers of the character ask, answered or not, as a list made when it is read. |
| `OpenChoices` | The choices to answer: those not answered yet, and those whose answer no longer fits. |
| `PicksAsked(choice, way)` | How many layers a way asks for now. It can follow the sheet, like one more for each level. |
| `Choose(choice, picks)` | Answers the choice with the layers picked. Choosing again replaces the answer. |
| `Picks(choice)` | The layers picked for the choice so far. Empty if it was never answered. |
| `CanPick(choice, layer)` | Whether the layer can be picked for the choice without the character having it twice. `Choose` refuses any other. |

A `Choice` has a `Name`, a `Source`, which is the layer that asks it, and `Ways`, its [ways](https://github.com/g4solio/AnyRpg/wiki/Glossary) to answer it: most often one.
Two layers can ask choices of one name, like the Ability Score Improvement of Monk 4 and of Monk 8: the `Source` tells them apart.
Each copy of a layer that [stacks](rule-files.md#each-copy-answers-its-own-choices)
asks its own choices, with its own answers: their `Copy` tells them apart, from 0.
`AskedBy` names the layer that asks as messages do: `Boon`, and `Boon (2)` for the second copy.
A `Way` has `From`, the names of the layers and groups it offers, and `Pick`, the formula behind `PicksAsked`.
Call `PicksAsked`, not `Pick`: it works the sheet out first, and refuses a number that is not whole or is below 0.

A loop that asks the player until no choice is open:

```csharp
while (monk.OpenChoices.FirstOrDefault() is { } choice)
{
    var way = choice.Ways[0];
    var options = rules.Options(way).ToList();

    Console.WriteLine($"{choice.Name}, for {choice.AskedBy}: pick {monk.PicksAsked(choice, way)} of");
    for (var i = 0; i < options.Count; i++)
        Console.WriteLine($"  {i + 1}. {options[i].Name}");

    var numbers = Console.ReadLine()!.Split(',');
    monk.Choose(choice, numbers.Select(number => options[int.Parse(number) - 1]).ToArray());
}
```

- It offers the first way only. The others are in `choice.Ways`.
- A pick can ask a choice of its own, and `OpenChoices` is a list made when it is read. So the loop reads it again after each answer.
- `Choose` refuses an answer that does not fit with an `ArgumentException`, which the loop does not catch.
  Its message is written for the player, so a program can show it and ask again: `Monk as first class asks for 2 Skills, not 1.`
- A choice left open stops nothing: the sheet is worked out without it.

When an answer fits is in [Choices](rule-files.md#choices)
and [More than one way to answer](rule-files.md#more-than-one-way-to-answer).

## Read the sheet

```csharp
using System.Globalization;

var fighter = CharacterFile.Load("characters/dnd5e/fighter.yml", rules);
fighter.Add(rules.Layer("Longsword"));
var sheet = fighter.Sheet;

foreach (var step in sheet.Explain("AC"))
    Console.WriteLine($"{step.Source}: {step.Operation} {step.Amount.ToString(CultureInfo.InvariantCulture)}");

var properties = sheet.About["Longsword"]["Properties"];  // Versatile (1d10)
```

<!-- printed by: the code above, run from the AnyRpg folder -->
```
Base: Creature: Add 16
Fighter 1: Defense Fighting Style: Add 1
```

| Member | What it gives |
|---|---|
| `sheet[value]` | The number. A `KeyNotFoundException` if no layer gives the value. |
| `sheet.Defines(value)` | Whether a layer gives the value. A value that a class gives from some level on is not there before it. |
| `sheet.Values` | The names of the values, in the order the layers first give them. |
| `sheet.Explain(value)` | The steps of the value, in the order they are applied: `Source`, `Operation`, `Amount`, `Reads` and `At`. Empty if no layer gives the value. |
| `sheet.Features` | What the character can do: `Name`, `Description`, `Source` and `At`. The formulas of a description are worked out: the fighter can `regain 1d10 + 4 hit points`. A feature whose `if` is false is not listed. |
| `sheet.FailedChecks` | The checks that fail, then each layer that a layer of the character requires and the character lacks, and each list it needs one of: `Name`, `Source` and `At`. |
| `sheet.About` | The facts of each layer of the character that has any, by the name of the layer. |

- A value is a `double`, and so is the `Amount` of a step. Print them with `CultureInfo.InvariantCulture`, as `anyrpg` does,
  so that 1.5 is `1.5` on every machine.
- `Operation.Add`, `AtLeast`, `AtMost` and `Times` are `add`, `at_least`, `at_most` and `times` in a rule file:
  see [Operations](rule-files.md#operations).
  The `UpTo` of a step is the cap of an add, its [`up_to`](rule-files.md#adding-up-to-a-cap),
  and its `Round` says how a `times` [rounds](rule-files.md#multiplying-a-value) the value.
  Both are null on a step that has none.
  An [unlimited](rule-files.md#an-unlimited-amount) amount is `double.PositiveInfinity`.
- The `Source` of a step of a picked or brought layer names the layer it came with too: `Fighter 1: Defense Fighting Style`.
- The `At` of a step is where its rule is written: `At.File`, the rule file by the name a mistake gives it, and `At.Line`.
  It prints as a mistake starts, `equipment/armor.yml, line 265`. It is null for a number typed in with `Set`,
  and for a rule made in C# that says no place.
- A step keeps no formula. The line that gave it is among the `Rules` of the layers of `character.Stack()`:
  of the layer with the `Source` of the step, the `FormulaRule` with its `Value` and its `At`. The layer is asked too,
  since a file can write two layers on one line. The line prints as a mistake words a line, `AC: add 1 if WearingArmor == 1`,
  and its `Names` are the values the line names, in its formula, after `up_to` and after `if`, whichever branch names them.
  A formula reads only the branch it takes, so the names that are not in the `Reads` of the step are of a branch it did not take.
- A feature, a check and a choice say where they are written the same way, with an `At` of their own: the line of their name.
  A layer the character lacks, listed with the checks that fail, says none.
- A layer says where it is written too: each layer of `character.Stack()` has an `At`, the line of its name.
  A level is where its number is written, and a part where the layer it waits for is named. A level the file skips says the line of the name of them all.
  `At` is null for the numbers typed in, the layer named `Player`, and for a layer made in C# that says no place.
  A layer that came with another says which with `CameWith`, and its `Source` names both: `Dwarf: Hill Dwarf`.
  The `Source` of a feature or of a check is the layer alone, as `sheet.About` names it.
  A number typed in has the `Source` `Player`, which is `Character.Player`.
- `anyrpg` prints a failed check as `Name (Source)`: `Strength is at most its maximum (Base)`, or `Requires Squire (Knight)`.
- A character works its sheet out the first time it is read after a change, and keeps it until the next
  `Set`, `Add`, `Remove`, `Choose` or `Restore`. Do not share one character between threads.

## Keep a character

```csharp
File.WriteAllText("monk.yml", CharacterFile.Write(monk));

var again = CharacterFile.Load("monk.yml", rules);
```

`CharacterFile.Write` writes what the player decided, and nothing the rules work out.
For the Monk of this page, once the loop above has picked its first class, two skills and an instrument:

<!-- printed by: CharacterFile.Write(monk), with the Monk of this page, once the loop picked Monk as first class, then Acrobatics Proficiency and Stealth Proficiency, then Flute Proficiency -->
```yaml
base: Base
about:
  Name: Wen of the Quiet Hand
values:
  Dexterity: 16
  Wisdom: 14
layers:
  - Monk 1
picks:
  Base:
    First Class: Monk as first class
  Monk as first class:
    Skills:
      - Acrobatics Proficiency
      - Stealth Proficiency
    Tool or Instrument: Flute Proficiency
```

| Member | What it does |
|---|---|
| `CharacterFile.Write(character)` | The character as text. |
| `CharacterFile.Load(file, rules)` | The character back from its file, with the layers of the rulebook. |
| `CharacterFile.Read(yaml, rules)` | The same, from a string. |
| `Rulebook.LayerRaising(name, layer, value, atLeast)` | The text of a new layer that raises a value for a character that has another layer, and the line of that text the value is at: for a tool that writes the house rule of a table. It is one part that waits for the other layer, with one line that says the value is at least the amount. It raises and does not lower: of all that say `at_least`, the highest wins. A fifth argument, `note`, is a line to say above it as a comment. `null` for a name of spaces, a number with no end, or a note whose second line would have the text say more. |
| `Rulebook.LayerBringing(yaml, layer, brought)` | The text of a rule file where a layer brings one more layer, and the line the name of that one is written at. Only the name is added: on a line of its own under the name of a layer that brings none, and after the last of those it brings. `null` for a layer the text does not write whole, like a level or a part, and where one name cannot be added, like a list that has something else than names. It reads no rulebook: `Load` says whether there is such a layer to bring. |
| `Rulebook.SameFile(one, other)` | Whether two paths are one file to the rules, however each is spelled: for a `read` that has a newer text of one file, to tell that file as `Load` does. |
| `CharacterFile.WithLayer(yaml, layer)` | The text of a character file with one more layer at the end of its `layers`, and the line it is written at. Only that line is added: the comments and the spacing of the text stay. `null` when the layers are written in a way one line cannot be added to. It reads no rulebook: `Read` says whether the character can have the layer. |
| `character.Restore(choice, picks)` | Puts back a saved answer. Unlike `Choose`, it takes one that no longer fits: `OpenChoices` then lists its choice. |

- The file keeps no sheet. A character read from it has the layers of the rulebook given to `Load` or `Read`,
  and works its sheet out from them when the sheet is first read: change a rule, load the rules and the file again,
  and every saved character follows.
- Keep the file out of the rulebook folder: `Rulebook.Load` reads every `.yml` and `.yaml` file there as rules.
  Of the folder of a table it reads only the folder `rules`, so the characters of a table can be kept next to it.
- [Character files](rule-files.md#character-files) describes the file.

## Handle mistakes

Put the whole work in one `try`:

```csharp
try
{
    var rules = Rulebook.Load("rules/dnd5e");
    var monk = CharacterFile.Load("monk.yml", rules);

    Console.WriteLine(monk.Sheet["AC"]);
}
catch (MistakeException mistake)
{
    Console.Error.WriteLine(mistake.Message);
}
```

With `Stealh Proficiency` in `monk.yml`, it prints:

<!-- printed by: the code above, run from the AnyRpg folder, with Stealth Proficiency written Stealh Proficiency in monk.yml -->
```
monk.yml, line 15: 'Stealh Proficiency' is no layer.
```

Read `Sheet` inside the `try` too. A rule is read when the rules are loaded, but worked out only when the sheet is:
rules that load can still fail on a sheet.

Whatever is wrong in what a person wrote, the rules or a character file, comes as a `MistakeException`.
Its message is written for that person, so a program can show it as it is.
Three kinds say more, and catching `MistakeException` catches them too:

```
                       MistakeException
                               |
        +----------------------+---------------------------+
        |                      |                           |
RuleFileException   UndefinedValueException   SheetDidNotSettleException
```

A `RuleFileException` gives the parts of its `Message` apart: `FileName`, `Line` and `Problem`.
So a program that shows the file can point at the line:

```csharp
try
{
    CharacterFile.Read("base: Bse", rules);
}
catch (RuleFileException mistake)
{
    Console.WriteLine(mistake.FileName);  // character
    Console.WriteLine(mistake.Line);      // 1
    Console.WriteLine(mistake.Problem);   // 'Bse' is no layer.
}
```

Every `MistakeException` has an `At` too: where the mistake is written, when one place is to blame and the engine knows it.
For a `RuleFileException` it is its file and its line. For a mistake found while the sheet is worked out, it is the rule to look at:

| The mistake | Its `At` |
|---|---|
| A rule, a check, a feature or a choice reads a value nothing defines | The one that read it. |
| An amount or a cap is not a number | The rule that gives it. |
| Two lines round one value apart | The second, which rounds another way than the first. |
| A value comes out as no number | The first line that adds an endless amount to it. |
| The sheet does not stop changing | A line that still came to another amount in the last pass. |
| A choice asks for a number of picks that is not whole, or is below 0 | The choice. |

A message of several mistakes says the place of the first. `At` is null when the engine knows no place,
like for a rule made in C# that says none. The `Message` is the same with it or without.

Four members work the sheet out, so a mistake in the rules can show at any of them:
`Sheet`, `OpenChoices`, `PicksAsked` and `Choose`. The tables call them the four of the sheet.

| Exception | Thrown by | When |
|---|---|---|
| `RuleFileException` | `Rulebook.Load`, `Parse`, `LayerLike` and `LayerBringing`, `CharacterFile.Load`, `Read` and `WithLayer`, the four of the sheet | A mistake in a file, at a line. `Load` names the file, `Parse`, `LayerLike` and `LayerBringing` name `rules`, and `Read` and `WithLayer` name `character`. When the sheet is worked out: a formula that can be read but not worked out, like one that puts a text where a number belongs, or that gives an endless amount without the word `unlimited`. |
| `UndefinedValueException` | the four of the sheet | A rule reads a value no layer of the character gives: `Base (AC: add 10 + Shield) reads 'Shield', which nothing defines.` The message has a line for each such read. |
| `SheetDidNotSettleException` | the four of the sheet | The sheet does not stop changing. `StillChanging` names the values. |
| `MistakeException` | the four of the sheet | A rule gives an amount or a cap that is not a number, or a value comes out as none. Two lines round one value apart. A choice asks for a number of picks that is not whole, or is below 0. |

When the engine gives up on a sheet that keeps changing is in
[Rules read each other](rule-files.md#rules-read-each-other).
[Mistakes](rule-files.md#mistakes) lists every message.

Other problems come as the usual exceptions of .NET:

| Exception | Thrown by | When |
|---|---|---|
| `IOException` | `Rulebook.Load` and `Mistakes`, `CharacterFile.Load` | A folder or a file that is not there, or cannot be read. |
| `UnauthorizedAccessException` | `Rulebook.Load` and `Mistakes`, `CharacterFile.Load` | A folder or a file the program may not open. |
| `KeyNotFoundException` | `sheet[value]`, `rules.Layer(name)` | A name that is not there. |
| `ArgumentException` | `Set`, `Describe`, `Add`, `Remove`, `Choose`, `Restore` | A change the character refuses, like a second copy of a layer that does not stack. |
| whatever it throws | the four of the sheet | A rule written in C# that fails. |

`anyrpg` catches `MistakeException`, `IOException` and `UnauthorizedAccessException`, prints the message alone,
and ends with exit code 1. Any other exception is a fault of the program, and keeps its stack trace.

## Layers written in C#

A `Layer` is a name and a list of rules, and a rule can be written in C#: for a number a formula says badly,
like one read from a table. This program gives a courier of
[rules/couriers](../rules/couriers) a layer made in C#:

```csharp
using AnyRpg.Core;
using AnyRpg.Rules;

var rules = Rulebook.Load("rules/couriers");
var parcels = new Dictionary<int, double> { [1] = 4, [2] = 5, [3] = 7, [4] = 8, [5] = 10 };

var porter = new Layer("Porter", [new TableRule("Parcels", "Grit", parcels)])
{
    Features = [new Feature("Heavy Lifter", "Carries a full load.", Source: "Porter")
    {
        Describe = sheet => $"Carries {sheet["Parcels"]} parcels.",
        Condition = sheet => sheet["Parcels"] >= 7,
    }],
};

var courier = new Character(rules.Layer("Base"));
courier.Set("Grit", 3);
courier.Add(porter);

Console.WriteLine(courier.Sheet["Parcels"]);               // 7
Console.WriteLine(courier.Sheet.Features[0].Description);  // Carries 7 parcels.

sealed record TableRule(string Value, string Key, IReadOnlyDictionary<int, double> Table) : IRule
{
    public IEnumerable<Change> Apply(SheetReader sheet) =>
        Table.TryGetValue((int)sheet[Key], out var amount) ? [new Change(Value, Operation.Add, amount)] : [];
}
```

The statements come first and the record last: C# wants them in that order.

- A rule reads the sheet through the `SheetReader` it is given, and answers with the changes it wants.
  It never writes to the sheet. What it reads shows in the `Reads` of its steps.
  `Has(value)` asks whether the sheet has a value, as [`has`](rule-files.md#whether-the-sheet-has-a-value) does in a formula.
- A rule must give the same answer for the same sheet, and must not add a value to itself.
- `ConstantRule(value, amount)` adds a fixed amount. It is how the numbers typed in reach the sheet.
- A rule can say where it is written with a property `At`, a `Place` of a file and a line. Its steps then say it too.
  Without one, they say none.
- A `Feature` takes a name, a description and its `Source`, the name of its layer: write it yourself.
  `Describe` works the description out from the settled sheet, and `Condition` says when the character has the feature.
  `Once` lists it once however many copies of its layer the character has, as [`once`](rule-files.md#a-feature-listed-once) does.
- A `Layer` holds what the keywords of a rule file say: `Requires`, `RequiresOneOf`, `Brings`, `AddsTo`, `Groups`, `Stacks`, `Choices`,
  `Features`, `Checks`, `About`, and `Parts` for its [parts](https://github.com/g4solio/AnyRpg/wiki/Glossary). `Brings` holds layers, not names.
  It can say where it is written with `At`, as a rule can.
- A layer made in C# is not in the rulebook, so a character file that names it does not load: `'Porter' is no layer.`
  Take it off before `CharacterFile.Write`, and add it again after `Load`.
- `SheetEngine.Settle(layers)` works out a sheet from a list of layers, without a character, and throws what `Sheet` throws.
  It takes the layers as they are: none that they bring, no pick and no part.
