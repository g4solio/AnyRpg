# The courier game

A tiny game made up for AnyRpg. Couriers carry letters across a windy country.
The wiki tutorial [Your first rule file](https://github.com/g4solio/AnyRpg/wiki/Your-first-rule-file) writes these files from nothing, section by section,
and [How a sheet is worked out](https://github.com/g4solio/AnyRpg/wiki/How-a-sheet-is-worked-out) follows the engine on them.

It is no game you know, on purpose. It has no classes, no levels and no ability modifiers,
so what works here the engine does on its own, with nothing of D&D in it.

## What is here
- `base.yml`: the values every courier has, the checks every courier has to keep, no score above 5 and one homeland,
  and the choice of a homeland.
- `homelands.yml`: the two homelands, `Hill Folk` and `River Folk`. They share the group `Homeland`.
- `gear.yml`: the `Pack Mule`, an item. It is a layer the courier has while the mule travels with them.

## Making a courier
- Start from the layer `Base`. The player types in the three scores: `Grit`, `Wits` and `Charm`.
- Answer the choice `Homeland` of `Base`, with `Hill Folk` or `River Folk`.
- Add `Pack Mule` when the courier takes the mule, and take it off again when they leave it.

## How the values are named

| Value | What it is | How it is worked out |
|---|---|---|
| `Grit`, `Wits`, `Charm` | The three scores. | Typed in. The hills add 1 to `Grit`, the river adds 1 to `Charm`. |
| `Stamina` | How long a courier can ride. | `10 + Grit * 2` |
| `Load` | How many parcels they carry. | `2 + Grit`, and 4 more with the mule. |
| `Pace` | How many leagues they cover in a day. | 3, and 1 more for the hills. At most 2 with the mule. |
| `Homelands` | How many homelands they have. | 0, and 1 more for each homeland. |

## A courier

The courier of the tutorial, kept as a [character file](../../docs/rule-files.md#character-files):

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

```
  Grit 4   Wits 2   Charm 4   Stamina 18   Load 10   Pace 2   Homelands 1
  features: Sure-Footed, from Hill Folk; Stubborn, from Pack Mule
```

## Keeping it true
- These files are the game as the tutorial leaves it at its end, in What you wrote. Change them together with the two wiki pages.
- [CourierTests](../../tests/AnyRpg.Tests/CourierTests.cs) plays the tutorial on these files:
  the numbers the two pages print are the numbers it asserts.
