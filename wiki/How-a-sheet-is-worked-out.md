AnyRpg never stores a sheet. It keeps what the player decided, and works the sheet out again from it every time something changes.
This page follows that work in order:

```
  the decisions  -->  a stack of layers  -->  passes, until nothing changes  -->  the sheet  -->  the checks
```

The example is the courier game of [[Your first rule file|Your-first-rule-file]], whose rule files are in
[rules/couriers](https://github.com/g4solio/AnyRpg/tree/main/rules/couriers).
A layer is anything a character can have. These are the courier's:

| Layer | What it does |
|---|---|
| Base | Grit, Wits and Charm start at 0. Stamina is 10 + Grit * 2, Load is 2 + Grit, Pace is 3, Homelands is 0. It checks that no score is above 5 and that Homelands is at most 1, and asks for a Homeland. |
| Hill Folk | A homeland: Grit +1, Pace +1, Homelands +1. |
| Pack Mule | An item: Load +4, and Pace at most 2. |

The player typed in Grit 3, Wits 2 and Charm 4, picked Hill Folk as the homeland, and took the mule.
That is all the courier keeps, as a [character file](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#character-files):

```yaml
base: Base
values:
  Grit: 3
  Wits: 2
  Charm: 4
layers:
  - Pack Mule
picks:
  Base:
    Homeland: Hill Folk
```

To print its steps in section 4, save it as `courier.yml` in the `AnyRpg` folder that [[Getting started|Getting-started]] sets up.
Not in `rules/couriers`: the program reads every file there as rules.

## 1. The stack

The decisions become a stack of layers:

```
  Base              where every value starts
  Base: Hill Folk   picked for the choice Homeland of Base
  Player            the numbers typed in: Grit 3, Wits 2, Charm 4
  Pack Mule         the layers the courier took, in the order it took them
```

The program lists steps, features and failed checks in this order.
The order changes a number in one case only: two adds with a cap on one value, as section 4 shows.
The exact order is in the reference's
[The sheet is worked out from the layers](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#the-sheet-is-worked-out-from-the-layers).

## 2. Passes

The engine works the sheet out in passes. In a pass, every rule reads the sheet of the pass before and says what it wants done,
like "add 1 to Grit" or "Pace at most 2". The engine builds a new sheet from that, and starts again until a pass changes nothing:

```
            Grit   Stamina   Load   Pace
  pass 1      4       10        6      2    Stamina and Load read Grit as 0: there is no pass before
  pass 2      4       18       10      2    now they read 4
  pass 3      4       18       10      2    nothing changed: this is the sheet
```

So a rule sees what every other rule did, wherever its layer sits: Stamina, a line of Base,
counts the Grit that Hill Folk and Player add further down the stack.

A value must not add to itself. A line like `Stamina: { add: Stamina }` is refused when the rules are read,
but a loop through another value is not. If the Pack Mule said `Wits: { add: Charm }` and `Charm: { add: Wits }`,
each would grow the other in every pass. The engine gives up and names them, and the program prints this
[mistake](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#mistakes) in place of the sheet:

<!-- printed by: anyrpg rules/couriers courier.yml, with the lines Wits: { add: Charm } and Charm: { add: Wits } added to the sheet of Pack Mule -->
```
The sheet did not settle after 20 passes. Still changing: Wits, Charm. A rule probably adds back a value it reads.
```

When the engine gives up is in [Rules read each other](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#rules-read-each-other).

## 3. Inside one value: `add`, then `at_least`, then `at_most`, then `times`

Within one value the [operations](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#operations) come in a fixed order,
whatever the order of the layers: first every `add`, then every `at_least`, then every `at_most`, then every `times`.

```
  Pace   Base             add 3       -->  3
         Base: Hill Folk  add 1       -->  4
         Pack Mule        at most 2   -->  2
```

So the mule holds the courier to 2, even if a layer taken after the mule gave Pace +1.
The program lists the steps of a value in this order too: by operation, and within one operation in the order of the stack.
An `add` with a cap, like `{ add: 1, up_to: 5 }`, comes after every `add` without one, and two of them go in the order of the stack:
see [Adding up to a cap](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#adding-up-to-a-cap).
`times` multiplies: see [Multiplying a value](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#multiplying-a-value).

## 4. Steps

The engine keeps every step of every value. Add value names after the character file,
and the program prints their steps in place of the sheet.
As in [[Getting started|Getting-started]], `anyrpg` is short for `dotnet run --project src/AnyRpg.Cli --`. From the `AnyRpg` folder:

```
anyrpg rules/couriers courier.yml Stamina Load Pace
```

<!-- printed by: anyrpg rules/couriers courier.yml Stamina Load Pace -->
```
Stamina 18
  Base  add 18  reads Grit

Load 10
  Base       add 6  reads Grit
  Pack Mule  add 4

Pace 2
  Base             add 3
  Base: Hill Folk  add 1
  Pack Mule        at most 2
```

Each line under a value is a step: the layer, the operation, the amount, and the values its rule reads.
`add 18` is `10 + Grit * 2` worked out with Grit 4.
A picked layer is named with the layer that asked for it: `Base: Hill Folk`.
In C#, `Sheet.Explain` gives the same steps, each with its `Source`, `Operation`, `Amount` and `Reads`:
see [Using the engine from code](https://github.com/g4solio/AnyRpg/blob/main/docs/using-the-engine-from-code.md).

The order of the stack changes a number in one case: two adds with a cap on one value, as each raises what the one before it left.
To see it, make a file `charms.yml` in `rules/couriers`, with a lucky charm and a saint's medal:

```yaml
name: Lucky Charm
sheet:
  Grit: { add: 1, up_to: 5 }
---
name: Saint's Medal
sheet:
  Grit: { add: 2, up_to: 8 }
```

In `courier.yml`, add `- Lucky Charm` and then `- Saint's Medal` under `- Pack Mule`.
The charm raises Grit from 4 to 5, and the medal from 5 to 7:

<!-- printed by: anyrpg rules/couriers courier.yml Grit, with rules/couriers/charms.yml as above, and Lucky Charm, then Saint's Medal, under layers in courier.yml -->
```
Grit 7
  Base             add 0
  Base: Hill Folk  add 1
  Player           add 3
  Lucky Charm      add 1 up to 5
  Saint's Medal    add 2 up to 8
```

Swap the two lines, so that the courier got the medal first. The medal raises Grit from 4 to 6, past the cap of the charm,
and the charm adds nothing:

<!-- printed by: anyrpg rules/couriers courier.yml Grit, with the two charms swapped in courier.yml -->
```
Grit 6
  Base             add 0
  Base: Hill Folk  add 1
  Player           add 3
  Saint's Medal    add 2 up to 8
  Lucky Charm      add 1 up to 5
```

Take the two lines out of `courier.yml` again, and delete `charms.yml`.

## 5. Checks stop nothing

In `courier.yml`, give the courier Grit 5. With the 1 of Hill Folk it has Grit 6, and Base asks that no score be above 5.
The program prints the sheet all the same. Here the `...` marks lines left out:

<!-- printed by: anyrpg rules/couriers courier.yml, with Grit 5 in place of 3 -->
```
Values
  Grit       6
  ...

Checks that fail
  Scores are at most 5 (Base)
```

A check reads the finished sheet, once the numbers settle, and changes none of them.
One that does not hold is listed with the layer that asks it.
A layer asks its checks only while it is on the character: a check of the Pack Mule would count only while the courier has the mule.
A layer that another [requires](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#a-layer-that-requires-another)
and the character lacks is listed here too, after the checks: a Knight without a Squire shows `Requires Squire (Knight)`.
Unlike a check, that stops something: until the Squire is there, the Knight gives nothing, no step and no feature.

## 6. Features and choices

The sheet lists the features of every layer, each with the layer that gives it: `Sure-Footed (Hill Folk)`.
A feature names its layer alone, not `Base: Hill Folk` as a step does.
Its [formulas in braces](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#features) and its `if`
are worked out last, on the finished sheet, like the checks.

A [choice](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#choices) left open adds nothing:
the sheet is worked out without the layers it would add. Take the last three lines, from `picks:` on, out of `courier.yml`:
Hill Folk no longer adds 1 to Grit, and the program lists the open choice under `Still to choose`.
