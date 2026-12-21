Most games give a character levels: a class, a rank, a calling that grows.
This page adds one to the courier game of [[Your first rule file|Your-first-rule-file]]: the **Rider**, written level by level.

## What you will make, and what you need

```
  Rider 1   Saddle-Born. More Stamina while the courier travels light.
  Rider 2   Pace +1, and a route to pick: Coast Road or High Pass.
  Rider 3   Only after Rider 2. High Pass gives more from here on.
```

You need the files that Your first rule file leaves in `mine`. The Rider goes in one new file, `mine/couriers/callings.yml`,
and the three rule files you have do not change. As there, run every command from the `AnyRpg` folder,
and `anyrpg` is short for `dotnet run --project src/AnyRpg.Cli --`.

<!-- The rulebook of this page is rules/couriers, plus mine/couriers/callings.yml as each section leaves it. -->

## 1. Levels and counts

Make `mine/couriers/callings.yml`:

```yaml
# The callings a courier can follow, level by level.
name: Rider
counts: RiderLevel
levels:
  1:
    features:
      Saddle-Born: You can sleep in the saddle.
  2:
    sheet:
      Pace: { add: 1 }
  3:
```

- [`levels`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#levels) makes a layer of each level,
  named after it: `Rider 1`, `Rider 2`, `Rider 3`. Under each level go `sheet`, `features`, and the `requires` and `choose`
  of sections 2 and 4. The `with` of section 5 goes on a layer, not in a level.
- `counts` names the value that every level adds 1 to. `RiderLevel` is your name for it: the engine has no level of its own.
- A level can be empty, like `3:` for now.

A courier takes a level like any other layer. In `mine/courier.yml`, add the line `layers: [Rider 1, Rider 2]` above `picks:`.
Run `anyrpg mine/couriers mine/courier.yml RiderLevel`:

<!-- printed by: anyrpg mine/couriers mine/courier.yml RiderLevel -->
```
RiderLevel 2
  Rider 1  add 1
  Rider 2  add 1
```

Each level is a layer of its own, and each adds 1. Run it without `RiderLevel` at the end: the sheet has `RiderLevel 2`
under `Values`, Pace is 5, and `Saddle-Born (Rider 1)` joins the features.

A courier with no Rider level has no `RiderLevel` at all. That is fine while only the Rider reads it.
If `Base` read it too, as in `Pace: 3 + RiderLevel`, that courier would get a message and no sheet,
unless `Base` started it at 0 first: `RiderLevel: 0`.

## 2. A level that needs the one before

The engine does not put levels in order: a courier can have `Rider 3` without `Rider 2`.
A level that needs the one before says so, with
[`requires`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#a-layer-that-requires-another).
Levels 2 and 3 become:

```yaml
  2:
    requires: Rider 1
    sheet:
      Pace: { add: 1 }
  3:
    requires: Rider 2
```

Try it: in `mine/courier.yml`, make the line `layers: [Rider 1, Rider 3]`, and run. The sheet is printed all the same, and ends with:

<!-- printed by: anyrpg mine/couriers mine/courier.yml (its last lines) -->
```
Checks that fail
  Requires Rider 2 (Rider 3)
```

The courier keeps Rider 3, but Rider 3 gives nothing without Rider 2: it adds nothing to `RiderLevel`, which is 1,
and the sheet says what is wrong.
Make the line `layers: [Rider 1, Rider 2]` again.

## 3. A feature that follows the sheet

A Rider who travels light rides longer. Level 1 becomes:

```yaml
  1:
    sheet:
      Stamina: { add: RiderLevel, if: Load <= 6 }
    features:
      Saddle-Born: You can sleep in the saddle.
      Travel Light:
        text: With 6 parcels or fewer, your Stamina grows by {RiderLevel}.
        if: Load <= 6
```

- In the words of a feature, [a formula in braces](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#features),
  like `{RiderLevel}`, is worked out on the finished sheet and written in its place.
- An [`if`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#conditions) on a line of `sheet` says when the line counts.
  [On a feature](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#a-feature-that-holds-only-at-times)
  it says when the courier has the feature, and the words go under `text`.
  Give both the same `if`, so that the number and the words agree.

Run it. Load is 6, so the line and the feature both hold:

<!-- printed by: anyrpg mine/couriers mine/courier.yml -->
```
Values
  Grit        4
  Wits        2
  Charm       4
  Stamina     20
  Load        6
  Pace        5
  Homelands   1
  RiderLevel  2

Features
  Sure-Footed (Hill Folk)
    Steep paths do not slow you down.
  Saddle-Born (Rider 1)
    You can sleep in the saddle.
  Travel Light (Rider 1)
    With 6 parcels or fewer, your Stamina grows by 2.
```

Stamina is 18 and 2 more, and Travel Light says 2. Level 1 holds both, yet reads 2, not 1:
it reads `RiderLevel` once every level has added to it, Rider 2 too.

Now put the mule on: make the line `layers: [Rider 1, Rider 2, Pack Mule]`. Load is 10, so neither holds.
Run it, and `Travel Light` is gone from the features. Run `anyrpg mine/couriers mine/courier.yml Stamina`, and Rider 1 adds nothing:

<!-- printed by: anyrpg mine/couriers mine/courier.yml Stamina -->
```
Stamina 18
  Base  add 18  reads Grit
```

Take the mule off again: `layers: [Rider 1, Rider 2]`.

## 4. A choice at a level

At level 2 a Rider picks a route to know well. A level asks a [choice](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#choices)
like any layer. Level 2 becomes:

```yaml
  2:
    requires: Rider 1
    sheet:
      Pace: { add: 1 }
    choose:
      Route:
        pick: 1
        from: Route
```

The routes go at the end of `callings.yml`, in the group `Route`:

```yaml
---
name: Coast Road
groups: Route
features:
  Harbour Friends: Every harbour master knows your name.
---
name: High Pass
groups: Route
features:
  Goat Tracks: You know the short ways over the mountains.
```

Run it, and the sheet ends with the open choice:

<!-- printed by: anyrpg mine/couriers mine/courier.yml (its last lines) -->
```
Still to choose
  Route, for Rider 2: pick 1 of
    Coast Road
    High Pass
```

The level asks, so the answer goes under its name, `Rider 2`. In `mine/courier.yml`, `picks` becomes:

```yaml
picks:
  Base:
    Homeland: Hill Folk
  Rider 2:
    Route: High Pass
```

Run it: `Still to choose` is gone, and the features end with `Goat Tracks (High Pass)`.

## 5. Parts that wait

High Pass should give more once the courier is a Rider 3. Under
[`with`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#parts-that-wait-for-another-layer),
a layer keeps a part that waits for another layer. Add one to High Pass, at the end of `callings.yml`:

```yaml
with:
  Rider 3:
    sheet:
      Pace: { add: 1 }
    features:
      Snow Rider: Snow does not slow you down.
```

```
  the courier has              High Pass gives
  Rider 1, Rider 2             Goat Tracks
  Rider 1, Rider 2, Rider 3    Goat Tracks, and its part with Rider 3: Pace +1, Snow Rider
```

Run it: nothing changes, since the courier has no Rider 3. Now make the line `layers: [Rider 1, Rider 2, Rider 3]`,
and run `anyrpg mine/couriers mine/courier.yml Pace`:

<!-- printed by: anyrpg mine/couriers mine/courier.yml Pace -->
```
Pace 6
  Base                    add 3
  Base: Hill Folk         add 1
  Rider 2                 add 1
  High Pass with Rider 3  add 1
```

The part has joined, and its step names it: `High Pass with Rider 3`. The whole sheet has `RiderLevel 3`,
Travel Light says 3, and the features end with `Snow Rider (High Pass with Rider 3)`.
This is how a subclass is written: picked once, at one level, and growing with the levels after it.

## What you wrote, and where next

```
  levels, counts     Rider 1 to Rider 3, and RiderLevel to count them
  requires           each level after the first needs the one before
  if, text, braces   Travel Light, which follows Load and RiderLevel
  choose             a route to pick at Rider 2
  with               a part of High Pass that waits for Rider 3
```

What this calling did not need, in the [rule file reference](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md):

- [`follows`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#levels-that-follow-a-value): levels nobody adds, read off a value, like pay by rank.
- [`brings`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#layers-that-come-with-another): layers that come with another, like a horse with Rider 1.
- [`stacks`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#having-the-same-layer-more-than-once): a layer a character can have more than once.
- [`adds_to`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#a-group-a-layer-adds-to): a level that puts more on offer, like a third route at Rider 3.
- [More than one way to answer](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#more-than-one-way-to-answer):
  a choice that takes three small things, or one big one.

The [D&D classes](https://github.com/g4solio/AnyRpg/tree/main/rules/dnd5e/classes) are the same keywords on a large game.
Start with [the Fighter](https://github.com/g4solio/AnyRpg/blob/main/rules/dnd5e/classes/fighter.yml)
and its subclass, [the Champion](https://github.com/g4solio/AnyRpg/blob/main/rules/dnd5e/classes/champion.yml).
The [D&D README](https://github.com/g4solio/AnyRpg/blob/main/rules/dnd5e/README.md) says what else the D&D rules hold.

Next, [[How a sheet is worked out|How-a-sheet-is-worked-out]] follows the engine on a courier, pass by pass.
