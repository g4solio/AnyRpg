# Using the engine from code

The engine is a C# library. This page shows what a program does with it: load rules, make a character,
answer its choices, read its sheet and keep it in a file. [[Getting started|Getting-started]] sets up a program that references it.

## The two projects

| Project | What it holds | Depends on |
|---|---|---|
| `MyRpg.Core` | `Character`, `Layer`, `Sheet`, and the engine that works a sheet out. | nothing |
| `MyRpg.Rules` | `Rulebook`, which reads rule files into layers, and `CharacterFile`, which writes and reads a character. | `MyRpg.Core`, YamlDotNet, NCalc |

Each project has the namespace of its name. A program references `MyRpg.Rules`; there is no NuGet package yet.

A third project, `MyRpg.Cli`, is such a program: the console program `myrpg`, which prints the sheet of a character kept in a file.
It is one file, [Program.cs](https://github.com/g4solio/MyRpg/blob/main/src/MyRpg.Cli/Program.cs),
and it uses nothing but what this page describes.

## Load the rules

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
| `Rulebook.Load(folder)` | Reads every `.yml` and `.yaml` file of the folder and of its subfolders. |
| `Rulebook.Parse(yaml)` | Reads rules held in a string. A mistake names `rules` in place of a file. |
| `rules.Layer(name)` | The layer of that name. A `KeyNotFoundException` if there is none: its message lists the known layers. |
| `rules.Options(choice)` | The layers a choice offers, in any of its ways, each once. |
| `rules.Options(way)` | The layers one way of a choice offers. |

A mistake in the rules stops `Load` and `Parse` with a `RuleFileException`, which names the file and the line.
The [reference](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#mistakes) lists the messages.

## Make a character

```csharp
var monk = new Character(rules.Layer("Base"));
monk.Describe("Name", "Wen of the Quiet Hand");
monk.Set("Dexterity", 16);
monk.Add(rules.Layer("Monk 1"));
monk.Add(rules.Layer("Leather Armor"));
monk.Remove(rules.Layer("Leather Armor"));
```

| Member | What it does |
|---|---|
| `new Character(baseLayer)` | A character with nothing but the base layer, which says where every value starts. |
| `Set(value, amount)` | A number the player types in. It adds to where the base layer starts the value. Setting it again replaces it. An `ArgumentException` for a name that is empty or only spaces, infinity or not-a-number. `Set` takes any other name, but a character file refuses a value no layer of the rule files gives: start it in a layer, like `Gold: 0`, or the character is written and cannot be read back. |
| `Describe(name, text)` | A text the player writes about the character, like its name. No rule reads it, and the sheet stays as it is. Describing again replaces the text, and a text that is empty or only spaces takes it away. Line ends are kept as `\n`. An `ArgumentException` for a name that is empty or only spaces. |
| `Add(layer)` | Gives the character a layer: a race, a class level, an item. An `ArgumentException` for a layer the character has already, added or picked, unless the layer stacks. A layer that came with another is taken, and is on the character once. |
| `Remove(layer)` | Takes off the last layer of that name that `Add` gave. An `ArgumentException` if there is none. |
| `BaseLayer` | The base layer the character was made with. |
| `About` | The texts written with `Describe`, by their name. |
| `Entered` | The numbers typed in with `Set`, by the name of the value. |
| `Layers` | The layers `Add` gave, in that order. Picked layers are not among them. |

A picked layer is not taken off with `Remove`: answer its choice again.

## Answer choices

```csharp
var firstClass = monk.OpenChoices.Single();
foreach (var option in rules.Options(firstClass))
    Console.WriteLine(option.Name);

monk.Choose(firstClass, rules.Layer("Monk as first class"));
```

| Member | What it does |
|---|---|
| `Choices` | Every choice the layers of the character ask, answered or not. |
| `OpenChoices` | The choices to answer: those not answered yet, and those whose answer no longer fits. |
| `PicksAsked(choice, way)` | How many layers a way of the choice asks for now. The number can follow the sheet. |
| `Choose(choice, picks)` | Answers a choice with the layers picked. Choosing again replaces the answer. |
| `Picks(choice)` | The layers picked for the choice so far. Empty if it was never answered. |

A `Choice` has a `Name`, a `Source`: the layer that asks it, and its `Ways` to answer it, most often one.
Two layers can ask choices of the same name, like the Ability Score Improvement of Monk 4 and of Monk 8. The `Source` tells them apart.
A `Way` has a `Pick`, which gives how many layers it asks for from the sheet, and a `From`: the names of the layers and groups it offers.

- An answer fits a choice when it fits one of its ways whole: as many layers as that way asks for now, all on offer in that way.
- `Choose` refuses with an `ArgumentException` a choice no layer of the character asks, a layer the choice does not offer,
  the same layer twice unless it stacks, a pick that leads back to the layer that asked,
  an answer that fits none of the ways: too few, too many, or a mix of two ways,
  and a layer that does not stack and that the character has already, added, held by another choice or brought by a layer.
- An answer no longer fits when it fits none of the ways as they ask now,
  or when the character has one of its layers twice: added too, or held by another choice too.
  Its picks stay on the sheet until the player answers again.
- `OpenChoices`, `PicksAsked` and `Choose` work out the sheet first, so a mistake in the rules shows there too.
- An answer is kept when the layer that asked is taken off, and counts again if the layer comes back.
- A choice left open stops nothing: the sheet is worked out without it.

## Read the sheet

```csharp
var sheet = monk.Sheet;
var ac = sheet["AC"];

foreach (var step in sheet.Explain("ArmorBase"))
    Console.WriteLine($"{step.Source}: {step.Operation} {step.Amount}, read {string.Join(", ", step.Reads)}");
```

| Member | What it gives |
|---|---|
| `sheet[value]` | The number. A `KeyNotFoundException` if no layer gives the value. |
| `sheet.Defines(value)` | Whether a layer gives the value. A value that a class gives from some level on is not there before it. |
| `sheet.Values` | The names of the values, in the order the layers first give them. |
| `sheet.Explain(value)` | The steps of the value, in the order they are applied: `Source`, `Operation`, `Amount` and `Reads`. Empty if no layer gives the value. |
| `sheet.About` | The facts about each layer that gives any, by the name of the layer: `sheet.About["Rope"]["Weight"]`. The `Source` of a feature is such a name. |
| `sheet.Features` | What the character can do: `Name`, `Description`, and `Source`, the layer that gives it. The formulas of a description are worked out: `regain 1d10 + 4 hit points`. A feature whose `if` is false is not listed. |
| `sheet.FailedChecks` | The checks the character does not keep: `Name`, and `Source`, the layer that asks it. Then a layer without one it requires: `Requires Squire`, with the layer as `Source`. |

- The sheet is worked out the first time it is read after a change, and kept until the next `Set`, `Add`, `Remove`, `Choose` or `Restore`.
- Working it out throws an `UndefinedValueException` when a rule reads a value no layer of the character gives,
  and a `SheetDidNotSettleException` when it still changes after one pass more than it has values, at least 20 passes and at most 1000. Its `StillChanging` names the values.
- The `Source` of a step of a picked layer names the layer that asked too: `Base: Monk as first class`.
  The `Source` of a feature or of a check is the name of the layer alone.
- `Character.Player` is the name of the layer of the numbers typed in, as the steps show it: `Player`.
  No layer of a rule file can have that name.

## Save and load a character

```csharp
File.WriteAllText("monk.yml", CharacterFile.Write(monk));

var again = CharacterFile.Load("monk.yml", rules);
```

| Member | What it does |
|---|---|
| `CharacterFile.Write(character)` | The character as text: its base layer, the texts about it, the numbers typed in, its layers and its picks. It writes any number typed in with `Set`, also one that no layer of the rule files gives, which `Load` and `Read` then refuse. |
| `CharacterFile.Load(file, rules)` | The character back from its file, with the layers of the rulebook. |
| `CharacterFile.Read(yaml, rules)` | The same from text held in a string. A mistake names `character` in place of a file. |
| `character.Restore(choice, picks)` | Puts back a saved answer. Unlike `Choose`, it takes one that no longer fits; `OpenChoices` then lists its choice. |

- The text holds what the player decided and no number of the sheet. The sheet is worked out again after reading,
  with the rules as they are then.
- `Load` throws a `RuleFileException` that names the file, without its folder, and the line: for a name the rulebook
  does not have, a value no layer gives, an answer to a choice no layer of the character asks, and a pick its choice can never take.
- An answer kept for a layer that was taken off is not written.
- Keep the file out of the rulebook folder: `Rulebook.Load` reads every `.yml` and `.yaml` file there as rules.
- The [reference](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#character-files) describes the file.

## Catch the mistakes

Whatever is wrong in what a person wrote, the rules or a character kept in a file, comes as a `MistakeException`.
Its message is written for that person, so a program can show it as it is:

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

```
                       MistakeException
                               |
        +----------------------+---------------------------+
        |                      |                           |
RuleFileException   UndefinedValueException   SheetDidNotSettleException
a file and a line   what read the value       the values still changing
```

Three kinds say more, and catching `MistakeException` catches them too:

| Exception | Thrown by | For |
|---|---|---|
| `RuleFileException` | `Rulebook.Load`, `Rulebook.Parse`, `CharacterFile.Load`, `CharacterFile.Read` | A mistake in a file, with its line: also a formula that calls a function that does not exist, gives a function the wrong count of numbers, or reads a value no layer of the rules gives; two layers of one name; a name that leads to no layer. `Rulebook.Load` names the file from the rulebook folder, with a `/` between folders on every machine, and `CharacterFile.Load` names it without its folder. `Parse` names `rules` and `Read` names `character`: they are given text, so the message cannot tell which file it was. |
| `RuleFileException` | `Sheet`, `OpenChoices`, `PicksAsked`, `Choose` | A formula that can be read but cannot be worked out, like one that puts a text where a number belongs. The message has the file and the line of the formula. |
| `UndefinedValueException` | `Sheet`, `OpenChoices`, `PicksAsked`, `Choose` | Rules that read a value no layer of the character gives. |
| `SheetDidNotSettleException` | `Sheet`, `OpenChoices`, `PicksAsked`, `Choose` | Rules that do not settle. Its `StillChanging` names the values. |
| `MistakeException` alone | `Sheet`, `OpenChoices`, `PicksAsked`, `Choose` | A rule that gives an amount that is not a number, or an infinite one. |
| `MistakeException` alone | `OpenChoices`, `PicksAsked`, `Choose` | A choice that asks for a number of picks that is not whole, or below 0. |

What is no mistake in what a person wrote stays an exception of .NET:

| Exception | Thrown by | For |
|---|---|---|
| `IOException`, `UnauthorizedAccessException` | `Rulebook.Load`, `CharacterFile.Load` | A folder or a file that cannot be opened. |
| `KeyNotFoundException` | `sheet[value]`, `rules.Layer(name)` | A name that is not there. |
| `ArgumentException` | `Set`, `Describe`, `Remove`, `Choose`, `Restore` | A change the character refuses. |
| Whatever it throws | `Sheet`, `OpenChoices`, `PicksAsked`, `Choose` | A rule written in C# that fails. |

- A rule is read when the rules are loaded, but worked out only when the sheet is.
  So `Load` passing does not mean the sheet will: read `Sheet` inside the same `try`.
- `OpenChoices` is worked out when it is read, so a mistake shows there, never while it is walked.
  It does not follow the character after that: read it again after `Choose`.
- The console program catches `MistakeException`, and the two for a folder or a file that cannot be opened,
  and prints the message. Any other exception is a fault of the program, and keeps its stack trace.

## Layers written in C#

A `Layer` is a name and a list of rules, and a rule can be written in C#. That is for a number a formula says badly,
like one read from a table:

```csharp
sealed record TableRule(string Value, string Key, IReadOnlyDictionary<int, double> Table) : IRule
{
    public IEnumerable<Change> Apply(SheetReader sheet) =>
        Table.TryGetValue((int)sheet[Key], out var amount) ? [new Change(Value, Operation.Add, amount)] : [];
}
```

```csharp
var parcels = new Dictionary<int, double> { [1] = 4, [2] = 5, [3] = 7, [4] = 8, [5] = 10 };

var sheet = SheetEngine.Settle([
    new Layer("Base", [new ConstantRule("Grit", 3)]),
    new Layer("Parcels", [new TableRule("Parcels", "Grit", parcels)]),
]);

var load = sheet["Parcels"];  // 7
```

- A rule reads the sheet through the `SheetReader` it is given, and answers with the changes it wants.
  It never writes to the sheet. What it reads shows in the `Reads` of its steps.
- A rule must give the same answer for the same sheet, and must not add a value to itself.
- `ConstantRule(value, amount)` adds a fixed amount: it is how the numbers typed in reach the sheet.
- A rule written in C# can read a value no rule file gives, but a character file refuses a number typed in
  for such a value. When the player types it in, start it in a layer of the rule files too, like `Luck: 0`.
- A `Feature` of a layer made in C# can follow the sheet too: give it `Describe`, which gets the settled sheet
  and answers with the description. Without it the description stays as it is.
- A `Feature` can hold only at times: give it `Condition`, which gets the settled sheet and answers yes or no.
  The sheet lists the feature only while the answer is yes. Without it the feature always holds.
- A `Layer` names the layers it needs in `Requires`, as `requires` does in a rule file.
  The sheet lists one that is missing with the failed checks.
- A `Layer` holds the layers that come with it in `Brings`, as `brings` does in a rule file.
  They are layers, not names: `new Layer("Climbing Kit", []) { Brings = [rope] }`.
- A `Layer` adds to groups with `AddsTo`, as `adds_to` does in a rule file: names of layers and groups, by group.
  `Character.Choices` gives each choice with what the layers of the character add to the groups it offers.
- `SheetEngine.Settle(layers)` works out a sheet from a list of layers, without a character.
  A layer made in C# can also be given to a character with `Add`.
