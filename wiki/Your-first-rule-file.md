This page writes the rules of a tiny game from nothing: a few values, two homelands to choose from,
two rules every courier must keep, and an item. It is no game you know, so what you see is the engine alone.
Each numbered section changes a YAML file and runs the console program. There is no C# here.

## What you will make, and what you need

You need only what [[Getting started|Getting-started]] sets up: the `AnyRpg` folder and the .NET SDK.
If YAML is new to you, read [[The YAML you need|The-YAML-you-need]] first.

The rules of a game are a rulebook: a folder of `.yml` files, its rule files. A character is one more file: what the player decided.
The console program reads both, and prints the sheet the rules work out.
Run every command from the `AnyRpg` folder. As in Getting started, `anyrpg` is short for `dotnet run --project src/AnyRpg.Cli --`:
type the long form.

```
anyrpg <rulebook folder> <character file>
```

## Where the files go

Inside the `AnyRpg` folder, make a folder `mine`, and in it a folder `couriers`. By the end they hold:

```
  mine/couriers/     the rule files: base.yml, homelands.yml, gear.yml
  mine/courier.yml   the courier: what the player decided
```

The courier stays next to `couriers`, not in it: every `.yml` file of the rulebook folder is read as a rule file.

## The game

Couriers carry letters across a windy country. A courier has three scores the player picks: **Grit**, **Wits** and **Charm**.
From them come **Stamina**, how long they can ride, **Load**, how many parcels they carry,
and **Pace**, how many leagues they cover in a day.
A courier comes from the hills or from the river, and may travel with a mule.

## 1. The base layer

The rules come in layers, and a character is the layers it has.
Every game starts from one layer, the base layer: the values every character has. Make `mine/couriers/base.yml`:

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

- A layer has a [`name`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#a-layer).
  Under [`sheet`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#values),
  each line names a value on the left, and says on the right what to do to it.
- A bare formula, like `3` or `10 + Grit * 2`, adds to the value. The base layer comes first, so that is where the value starts.
- `Stamina` and `Load` read `Grit`. Whatever changes `Grit` later, they follow.
- The number the player types in adds to where the value starts, so the three scores start at 0.
- `#` starts a comment.

## 2. Work out a sheet

Make `mine/courier.yml`, a [character file](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#character-files).
`base` names the layer the courier starts from, and `values` holds the numbers the player typed in:

```yaml
base: Base
values:
  Grit: 3
  Wits: 2
  Charm: 4
```

Run `anyrpg mine/couriers mine/courier.yml`:

<!-- printed by: anyrpg mine/couriers mine/courier.yml -->
```
Values
  Grit     3
  Wits     2
  Charm    4
  Stamina  16
  Load     5
  Pace     3
```

The program only reads. To change the courier or the rules, change a file and run again.

## 3. A layer

A layer is anything a character can have: a homeland, a skill, an item. Make `mine/couriers/homelands.yml`:

```yaml
name: Hill Folk
sheet:
  Grit: { add: 1 }
  Pace: { add: 1 }
features:
  Sure-Footed: Steep paths do not slow you down.
```

Give it to the courier: `layers` lists the layers a character has. Add the line `layers: [Hill Folk]`
at the end of `mine/courier.yml`, and run again. Grit is 4 now, Stamina 18, Load 6 and Pace 4,
and a new section, `Features`, lists Sure-Footed.

To see where a number comes from, put its name at the end of the command.
Run `anyrpg mine/couriers mine/courier.yml Grit Stamina`:

<!-- printed by: anyrpg mine/couriers mine/courier.yml Grit Stamina -->
```
Grit 4
  Base       add 0
  Player     add 3
  Hill Folk  add 1

Stamina 18
  Base  add 18  reads Grit
```

- [`{ add: 1 }`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#operations) adds 1.
  `at_least`, `at_most` and `times` are the other operations: the mule uses one in section 6.
- [`features`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#features) holds what the character can do,
  in words. The sheet prints each with the layer that gives it.
- Each line under a value is a step: the layer, the operation, the amount, and the values its rule reads.
  `Player` is the layer of the numbers typed in.
- Stamina went from 16 to 18, though Hill Folk comes after Base: the engine applies the rules again and again
  until nothing changes, so every rule sees what every layer does.

## 4. A choice

A courier comes from the hills or from the river, and the player picks. Put both homelands in a group,
and let the base layer ask for one layer of it. `mine/couriers/homelands.yml` becomes:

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

A line with `---` starts the next layer of the file. At the end of `mine/couriers/base.yml`, add:

```yaml
choose:
  Homeland:
    pick: 1
    from: Homeland
```

The homeland is picked now, not added: in `mine/courier.yml`, delete the line `layers: [Hill Folk]`, and run.
The values are those of section 2 again, and the sheet ends with:

<!-- printed by: anyrpg mine/couriers mine/courier.yml (its last lines) -->
```
Still to choose
  Homeland, for Base: pick 1 of
    Hill Folk
    River Folk
```

A choice left open stops nothing: the sheet is worked out without it. Answer it at the end of `mine/courier.yml`:

```yaml
picks:
  Base:
    Homeland: Hill Folk
```

The sheet is the one of section 3 again, with nothing left to choose. Run `anyrpg mine/couriers mine/courier.yml Grit` again:

<!-- printed by: anyrpg mine/couriers mine/courier.yml Grit -->
```
Grit 4
  Base             add 0
  Base: Hill Folk  add 1
  Player           add 3
```

- [`groups`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#groups) puts a layer in a group.
  Under [`choose`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#choices), `Homeland:` names the choice.
  `pick` says how many layers the player picks, and `from` out of what: a group, here `Homeland`, or layers by name.
- Under `picks`, the answer goes under the layer that asks, then the name of the choice.
- A picked layer comes right after the layer that asked for it, here even before `Player`.
  Its steps say who asked: `Base: Hill Folk`.
- A third homeland would join the choice by naming the group, `groups: Homeland`. `base.yml` would not change.

## 5. A check

The game says that no score goes above 5, and that a courier has one homeland.
`pick: 1` asks for one, but a second can still come under `layers`, as Hill Folk did in section 3.
So the homelands are [counted](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#flags-and-counts):
in `mine/couriers/homelands.yml`, add the line `Homelands: 1` at the end of the `sheet` of each homeland.
Then in `mine/couriers/base.yml`, between `Pace: 3` and `choose:`, add:

```yaml
  Homelands: 0
checks:
  Scores are at most 5: Grit <= 5 and Wits <= 5 and Charm <= 5
  One homeland: Homelands <= 1
```

Each line of [`checks`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#checks) is a name,
and a formula that must be true. `Homelands` starts at 0 in `Base`, and each homeland adds 1.
A homeland you write later needs the line too: without it, the check does not count that homeland.
Try it: in `mine/courier.yml`, change `Grit: 3` to `Grit: 5`, and run.

<!-- printed by: anyrpg mine/couriers mine/courier.yml, with Grit: 5 in mine/courier.yml -->
```
Values
  Grit       6
  Wits       2
  Charm      4
  Stamina    22
  Load       8
  Pace       4
  Homelands  1

Features
  Sure-Footed (Hill Folk)
    Steep paths do not slow you down.

Checks that fail
  Scores are at most 5 (Base)
```

The hills add 1 to the 5 typed in, and the check reads the finished sheet. It stops nothing: Grit is still 6,
and the sheet names the check that fails and the layer that asks it. The player and the table decide what to do.
A second homeland under `layers` makes `Homelands` 2, and `One homeland` fails the same way.
Change Grit back to 3.

## 6. An item

An item is a layer too, and the courier can put it down again. Make `mine/couriers/gear.yml`:

```yaml
name: Pack Mule
sheet:
  Load: { add: 4 }
  Pace: { at_most: 2 }
features:
  Stubborn: The mule will not cross deep water.
```

In `mine/courier.yml`, add the line `layers: [Pack Mule]` above `picks:`. Load is now 10, and Stubborn joins the features.
Run `anyrpg mine/couriers mine/courier.yml Pace`:

<!-- printed by: anyrpg mine/couriers mine/courier.yml Pace -->
```
Pace 2
  Base             add 3
  Base: Hill Folk  add 1
  Pack Mule        at most 2
```

`at_most` lowers the value to 2 if it is higher. It comes after every `add`, whatever the order of the layers:

```
  Pace   3 --add 1--> 4 --at most 2--> 2
```

So the mule holds the courier to 2, even with the +1 of the hills.

Now put the mule down: delete the line `layers: [Pack Mule]`. Load is 6 and Pace is 4 again, and Stubborn is gone.

## 7. When something is wrong

Make each of these typos in turn, run, and put the line back before the next.

In the `Stamina` line of `mine/couriers/base.yml`, write `Grt` for `Grit`: `Stamina: 10 + Grt * 2`.

<!-- printed by: anyrpg mine/couriers mine/courier.yml, with Stamina: 10 + Grt * 2 in base.yml -->
```
base.yml, line 9: '10 + Grt * 2' reads 'Grt', which no layer defines.
```

That line is all `anyrpg` prints: no sheet. A formula reads only values that start in a layer,
so a typo in a name it reads shows as soon as the rules are read, with the file and the line.

In the `Grit` line of `mine/couriers/homelands.yml`, write `ad` for `add`: `Grit: { ad: 1 }`.

<!-- printed by: anyrpg mine/couriers mine/courier.yml, with Grit: { ad: 1 } in homelands.yml -->
```
homelands.yml, line 4: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.
```

A mistake in the shape of a file shows the same way, with the words that belong there.

Now write `Grt` on the left of that line: `Grt: { add: 1 }`.

<!-- printed by: anyrpg mine/couriers mine/courier.yml, with Grt: { add: 1 } in homelands.yml -->
```
homelands.yml, line 4: Hill Folk changes 'Grt', which no layer starts.
```

The left of a line names the value it changes, and `{ add: 1 }` changes a value another layer starts: `Base` starts `Grit` at 0.
A bare formula starts a value, so `Grt: 1` would be no mistake: the sheet would have a new value, `Grt`, at the end of `Values`.

```
  the typo                    what anyrpg does
  --------------------------  ---------------------------------------------
  right: 10 + Grt * 2         refuses the rules, with the file and the line
  left:  Grt: { add: 1 }      refuses the rules, with the file and the line
  left:  Grt: 1               prints the sheet, with one value more
```

After a change, read the names under `Values`: one you did not mean is a typo.
The [reference](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#mistakes) lists every message.

## What you wrote

Three rule files, `base.yml`, `homelands.yml` and `gear.yml`, and one character file. The courier, as this page leaves it:

```yaml
base: Base
values:
  Grit: 3
  Wits: 2
  Charm: 4
picks:
  Base:
    Homeland: Hill Folk
```

It holds what the player decided, and no number the rules work out. Change a rule, and the next sheet follows it.

The repository holds the same three rule files, in [rules/couriers](https://github.com/g4solio/AnyRpg/tree/main/rules/couriers):
`anyrpg rules/couriers mine/courier.yml` prints the same sheet as your files.

## Where next

- [[Writing a class|Writing-a-class]] gives these couriers levels, the next thing most games need.
- [[How a sheet is worked out|How-a-sheet-is-worked-out]]: why Stamina followed the hills, pass by pass, on this game.
- Keywords this game did not need, in the [rule file reference](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md):
  - [`if`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#conditions): a line that counts only at times.
  - [Braces in a feature](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#features): a number in the words.
  - [`about`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#facts-about-a-layer): facts about a layer.
  - [`stacks`](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#having-the-same-layer-more-than-once):
    a layer a character can have more than once.
- To load the rules and read a sheet from C#: [Using the engine from code](https://github.com/g4solio/AnyRpg/blob/main/docs/using-the-engine-from-code.md).
