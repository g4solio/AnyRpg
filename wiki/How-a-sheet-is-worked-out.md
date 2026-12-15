# How a sheet is worked out

MyRpg never stores a sheet. It keeps what the player decided, and works the sheet out again from it every time something changes.
This page follows that work step by step:

```
  the decisions  -->  a stack of layers  -->  passes, until nothing changes  -->  the sheet  -->  the checks
```

The example is the courier game of [[Your first rule file|Your-first-rule-file]], whose rule files are in the repository:
[rules/couriers](https://github.com/g4solio/MyRpg/tree/main/rules/couriers). These are the layers it uses here:

| Layer | What it does |
|---|---|
| Base | Grit, Wits and Charm start at 0. Stamina is 10 + Grit * 2, Load is 2 + Grit, Pace is 3. It checks that no score is above 5, and asks for a Homeland. |
| Hill Folk | A homeland: Grit +1, Pace +1. |
| Pack Mule | An item: Load +4, and Pace at most 2. |

The player typed in Grit 3, Wits 2 and Charm 4, picked Hill Folk as the homeland, and took the mule.
The exact meaning of every keyword is in the [rule file reference](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md).

## 1. The stack

The decisions become a stack of layers, always in the same order:

```
  Base           where every value starts
    Hill Folk    picked for the Homeland choice of Base
  Player         Grit 3, Wits 2, Charm 4: the numbers typed in
  Pack Mule      the layers the courier got, in the order it got them
```

- The base layer comes first.
- A picked layer comes right after the layer that asked for it, and before the next one.
  So does a layer that another [brings](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#layers-that-come-with-another).
- The numbers the player typed in are a layer too, named `Player`. Each one adds to its value.
- Then come the layers the player added, each followed by what was picked for it.
- A part of a layer that waits for another layer comes after that layer and what was picked for it.
  The couriers have none; the [reference](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#parts-that-wait-for-another-layer) shows one.

The order of the stack changes no number. It is the order in which the steps, the features and the failed checks are listed.

## 2. Passes

The engine asks every rule of every layer what it wants done, like "add 1 to Grit" or "Pace at most 2".
A rule reads the sheet of the pass before, not the one being built. From all the answers the engine builds a new sheet,
and starts again, until a pass changes nothing:

```
            Grit   Stamina   Load   Pace
  pass 1      4       10        6      2    Stamina and Load read Grit from the pass before: nothing yet, so 0
  pass 2      4       18       10      2    now they read 4
  pass 3      4       18       10      2    nothing changed: this is the sheet
```

So a rule sees what every other rule did, wherever its layer sits in the stack. Hill Folk comes after the line of Base
that reads Grit, and Stamina still follows it.

This has two costs:

- A value must not be added to itself, like `Stamina: { add: Stamina }`. Every pass would make it bigger.
  Once it has made one pass more than the sheet has values, at least 20 and at most 1000, the engine gives up,
  and names the values that keep changing. A value that only some of the passes gave counts as one too.
- A change moves one step along a chain of values in each pass. Here the chain is short: Grit, then Stamina and Load.
  A chain settles in as many passes as it has values, so it settles before the engine gives up, up to a chain of 999 values.

## 3. Inside one value

Within one value, the operations come in a fixed order, whatever the order of the layers:
first every `add`, then every `at_least`, then every `at_most`.

```
  Pace   Base              add 3        3
         Base: Hill Folk   add 1        4
         Pack Mule         at most 2    2
```

So the mule holds the courier to 2, even if a layer added after the mule gave Pace +1.

## 4. Steps

The engine keeps every step of every value. A step says which layer, which operation, which amount, and which values its rule read:

```
  Stamina   Base        add 18    read Grit
  Load      Base        add 6     read Grit
            Pack Mule   add 4
```

That is how every number tells where it comes from. A picked layer is named with the layer that asked for it:
`Base: Hill Folk`. In C#, `Sheet.Explain` returns the steps of a value
([[Using the engine from code|Using-the-engine-from-code]]).

## 5. Checks

Once the numbers settle, every check reads the finished sheet. A check that does not hold is listed, with the layer that asks it.
Nothing else happens: the numbers stay as they are.

```
  Player      Grit 5
  Hill Folk   Grit +1                      ==>   Grit 6
  Base        asks "Scores are at most 5"  ==>   failed checks: Base: Scores are at most 5
```

- A layer asks its checks only while it is on the character.
- A layer that stacks and is on the character twice asks its checks once.
- A layer that [requires](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#a-layer-that-requires-another)
  another is listed too while the other is not on the character, after the checks: `Knight: Requires Squire`.

## 6. Features and choices

The sheet lists the features of every layer, in the order of the stack, each with its layer.
A description can hold formulas in braces, like `regain 1d10 + {FighterLevel} hit points`.
They are worked out after the numbers have settled, like the checks, and change none of them.
To show a brace, write it twice: `{{` shows `{`, and `}}` shows `}`.
A feature can have an `if`, like one that asks for no armor. It is judged at the same time,
and the sheet leaves the feature out while the `if` is false.

Choices are not part of the sheet. The character keeps the answers, and knows which choices are still open.
A choice left open changes nothing: the sheet is worked out without the layers it would add.

## 7. When the sheet cannot be worked out

These mistakes stop the work. They show the first time a sheet is worked out:

- A rule, a check, or the description or the `if` of a feature reads a value that no layer of the character gives.
  The message names the layer, the rule and the value.
  A value that no layer of the rules gives, most likely a typo, is found earlier, when the rules are read.
- A rule gives an amount that is not a number, like `0 / 0`, or an infinite one, like `1 / 0`.
  The message names the layer, the rule and the value.
- The sheet does not settle: it still changes after one pass more than it has values, at least 20 passes and at most 1000. The message names the values still changing.
- A formula cannot be worked out, like one that puts a text where a number belongs.
  The message names the file and the line of the formula.
  A function given the wrong count of numbers is found earlier, when the rules are read.

Only the finished sheet is judged. The first pass reads every value as 0, and a formula that divides by one there,
or fails in another way, is no mistake if it comes out right in the end.
A formula that fails after reading a value no layer gives is reported for that read.

The [reference](https://github.com/g4solio/MyRpg/blob/main/docs/rule-files.md#mistakes) lists every message,
and the mistakes found even earlier, when the rules are read.
