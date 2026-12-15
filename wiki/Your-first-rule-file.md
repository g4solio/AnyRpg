# Your first rule file

This tutorial writes the rules of a tiny game from nothing: a few values, two homelands to choose from,
a rule the character must keep, and an item. It is not D&D nor any other game you know, so what you see is the engine alone.

You need the `MySheet` program of [[Getting started|Getting-started]].
Every rule file below goes in a folder `couriers` inside `MySheet`, next to `Program.cs`.

## The game

Couriers carry letters across a windy country. A courier has three scores the player picks: **Grit**, **Wits** and **Charm**.
From them come **Stamina**, how long they can ride, **Load**, how many parcels they carry,
and **Pace**, how many leagues they cover in a day.
A courier comes from the hills or from the river, and may travel with a mule.

## 1. The base layer

Every rulebook has a layer that says where every value starts. Make `couriers/base.yml`:

```yaml
# The values every courier has.
name: Base
sheet:
  # Typed in by the player.
  Grit: 0
  Wits: 0
  Charm: 0

  Stamina: 10 + Grit * 2
  Load: 2 + Grit
  Pace: 3
```

- A layer has a `name`, and under `sheet` the values it gives.
- A bare formula, like `3` or `10 + Grit * 2`, is where a value starts.
- `Stamina` and `Load` read `Grit`. Whatever changes `Grit` later, they follow.
- The number the player types in is added to where the value starts. That is why the three scores start at 0.
- `#` starts a comment.

## 2. Work out a sheet

Replace the content of `Program.cs` with:

```csharp
using MyRpg.Core;
using MyRpg.Rules;

var rules = Rulebook.Load("couriers");

var courier = new Character(rules.Layer("Base"));
courier.Set("Grit", 3);
courier.Set("Wits", 2);
courier.Set("Charm", 4);

Print(courier);

static void Print(Character character)
{
    var sheet = character.Sheet;
    foreach (var value in sheet.Values)
        Console.WriteLine($"{value} {sheet[value]}");
    foreach (var feature in sheet.Features)
        Console.WriteLine($"Feature: {feature.Name}, from {feature.Source}");
    foreach (var check in sheet.FailedChecks)
        Console.WriteLine($"Failed check: {check.Name}, asked by {check.Source}");
    foreach (var choice in character.OpenChoices)
        Console.WriteLine($"Open choice: {choice.Name}, asked by {choice.Source}");
}
```

`Print` writes every value of the sheet, then what the character can do, the checks it does not keep and the choices still open.
Run it from the `MySheet` folder:

```
dotnet run
```

```
Grit 3
Wits 2
Charm 4
Stamina 16
Load 5
Pace 3
```

## 3. A layer

A layer is anything a character can have. Make `couriers/homelands.yml` with a first homeland:

```yaml
name: Hill Folk
sheet:
  Grit: { add: 1 }
  Pace: { add: 1 }
features:
  Sure-Footed: Steep paths do not slow you down.
```

In `Program.cs`, give the courier the layer, and ask where its `Grit` comes from. The top of the file becomes:

```csharp
using MyRpg.Core;
using MyRpg.Rules;

var rules = Rulebook.Load("couriers");

var courier = new Character(rules.Layer("Base"));
courier.Set("Grit", 3);
courier.Set("Wits", 2);
courier.Set("Charm", 4);
courier.Add(rules.Layer("Hill Folk"));

Print(courier);
Explain(courier, "Grit");
```

and this function goes at the end, after `Print`:

```csharp
static void Explain(Character character, string value)
{
    Console.WriteLine($"{value}:");
    foreach (var step in character.Sheet.Explain(value))
        Console.WriteLine($"  {step.Source}: {step.Operation} {step.Amount}");
}
```

```
Grit 4
Wits 2
Charm 4
Stamina 18
Load 6
Pace 4
Feature: Sure-Footed, from Hill Folk
Grit:
  Base: Add 0
  Player: Add 3
  Hill Folk: Add 1
```

- `{ add: 1 }` adds 1 to the value. `at_least` and `at_most` are the other two operations: the mule uses one below.
- Stamina went from 16 to 18, though `Hill Folk` comes after `Base`. The engine applies the rules again and again
  until nothing changes, so every rule sees what every layer does.
- Every number keeps its steps. `Player` is the layer of the numbers typed in.

## 4. A choice

A courier comes from the hills or from the river, and the player picks. Put both homelands in a group,
and let the base layer ask for one layer of the group. `couriers/homelands.yml` becomes:

```yaml
name: Hill Folk
groups: Homeland
sheet:
  Grit: { add: 1 }
  Pace: { add: 1 }
features:
  Sure-Footed: Steep paths do not slow you down.
---
name: River Folk
groups: Homeland
sheet:
  Charm: { add: 1 }
features:
  Boatwise: You can steer any small boat.
```

A line with `---` starts the next layer of the file. `couriers/base.yml` asks for a homeland at the end:

```yaml
# The values every courier has.
name: Base
sheet:
  # Typed in by the player.
  Grit: 0
  Wits: 0
  Charm: 0

  Stamina: 10 + Grit * 2
  Load: 2 + Grit
  Pace: 3
choose:
  Homeland:
    pick: 1
    from: Homeland
```

Take the line `courier.Add(rules.Layer("Hill Folk"));` out of `Program.cs`, and run it:

```
Grit 3
Wits 2
Charm 4
Stamina 16
Load 5
Pace 3
Open choice: Homeland, asked by Base
Grit:
  Base: Add 0
  Player: Add 3
```

A choice left open stops nothing: the sheet is worked out without it. Now answer it, with these lines where the `Add` was:

```csharp
var homeland = courier.OpenChoices.Single();
foreach (var option in rules.Options(homeland))
    Console.WriteLine($"On offer for {homeland.Name}: {option.Name}");
courier.Choose(homeland, rules.Layer("Hill Folk"));
```

```
On offer for Homeland: Hill Folk
On offer for Homeland: River Folk
Grit 4
Wits 2
Charm 4
Stamina 18
Load 6
Pace 4
Feature: Sure-Footed, from Hill Folk
Grit:
  Base: Add 0
  Base: Hill Folk: Add 1
  Player: Add 3
```

- `pick` says how many layers to pick, as a number or a formula, and `from` what is on offer: a group, or the names of layers.
- A third homeland joins the choice by naming the group in its own file. The base layer does not change.
- A picked layer comes right after the layer that asked for it, here even before `Player`,
  and its steps say who asked: `Base: Hill Folk`.

## 5. A check

The game says that no score goes above 5. Say it with a check in `couriers/base.yml`:

```yaml
# The values every courier has.
name: Base
sheet:
  # Typed in by the player.
  Grit: 0
  Wits: 0
  Charm: 0

  Stamina: 10 + Grit * 2
  Load: 2 + Grit
  Pace: 3
checks:
  Scores are at most 5: Grit <= 5 and Wits <= 5 and Charm <= 5
choose:
  Homeland:
    pick: 1
    from: Homeland
```

Try it: change `courier.Set("Grit", 3);` to `courier.Set("Grit", 5);`, and run.

```
On offer for Homeland: Hill Folk
On offer for Homeland: River Folk
Grit 6
Wits 2
Charm 4
Stamina 22
Load 8
Pace 4
Feature: Sure-Footed, from Hill Folk
Failed check: Scores are at most 5, asked by Base
Grit:
  Base: Add 0
  Base: Hill Folk: Add 1
  Player: Add 5
```

The hills add 1 to the 5 typed in, and the check reads the finished sheet. It stops nothing: Grit is still 6,
and the sheet says which rule it breaks. The player and the table decide what to do about it.
Put Grit back to 3 before you go on.

## 6. An item

An item is a layer too, and it can be put down again. Make `couriers/gear.yml`:

```yaml
name: Pack Mule
sheet:
  Load: { add: 4 }
  Pace: { at_most: 2 }
features:
  Stubborn: The mule will not cross deep water.
```

In `Program.cs`, add the mule after the choice is answered, and explain `Pace` in place of `Grit`:

```csharp
courier.Choose(homeland, rules.Layer("Hill Folk"));
courier.Add(rules.Layer("Pack Mule"));

Print(courier);
Explain(courier, "Pace");
```

```
On offer for Homeland: Hill Folk
On offer for Homeland: River Folk
Grit 4
Wits 2
Charm 4
Stamina 18
Load 10
Pace 2
Feature: Sure-Footed, from Hill Folk
Feature: Stubborn, from Pack Mule
Pace:
  Base: Add 3
  Base: Hill Folk: Add 1
  Pack Mule: AtMost 2
```

`at_most` lowers the value to 2 if it is higher. It comes after every `add`, whatever the order of the layers,
so the mule holds the courier to 2 even with the +1 of the hills.

Now put the mule down: add `courier.Remove(rules.Layer("Pack Mule"));` right after the `Add`.
Load is 6 and Pace is 4 again, and Stubborn is gone from the features.

## 7. When something is wrong

Write `Grt` for `Grit` in the `Stamina` line of `couriers/base.yml`, and run. The rules cannot be read, and `Rulebook.Load` stops the program with:

```
Unhandled exception. MyRpg.Rules.RuleFileException: base.yml, line 9: '10 + Grt * 2' reads 'Grt', which no layer defines.
```

Every value a formula reads must start in a layer, so a typo in a name shows as soon as the rules are read.
That is one more reason for the three scores to start at 0: a number the player types in does not start a value.
A mistake in the shape of a file shows at the same time. Put `Grit` back, and write `ad` for `add`
in the `Grit` line of `couriers/homelands.yml`. `Rulebook.Load` stops the program again:

```
Unhandled exception. MyRpg.Rules.RuleFileException: homelands.yml, line 4: unknown key 'ad'; expected one of: add, at_least, at_most, if.
```

Put `add` back.

## What you wrote

- A base layer, where every value starts, with a check that holds for every courier.
- Two layers in a group, and a choice that offers the group.
- An item, a layer that comes and goes.
- A program that works out the sheet and shows where a number comes from.

The three files, as this page leaves them, are a rulebook of the repository:
[rules/couriers](https://github.com/g4solio/MyRpg/tree/main/rules/couriers). The tests of the engine play this page on it,
so every number printed above is one a test asserts.

## Where next

- The [rule file reference](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md) has every keyword,
  the patterns for rules that have no keyword of their own, and every mistake the engine reports.
  Some keywords this game did not need: [`levels`](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#levels),
  for a layer written level by level, like a class, [`with`](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#parts-that-wait-for-another-layer),
  for parts of a layer that wait for another layer, and [`brings`](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#layers-that-come-with-another),
  for layers that come with another.
- [[How a sheet is worked out|How-a-sheet-is-worked-out]] follows the engine step by step on this game.
- The [D&D 5e rules](https://github.com/g4solio/MyRpg/tree/main/rules/dnd5e) are a large rulebook written the same way.
