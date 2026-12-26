# Rule file reference

This page says exactly what each word of a rule file does, what a character file holds, and what each message means.

Two layers of the courier game, cut short from [rules/couriers](../rules/couriers):

```yaml
name: Base
sheet:
  Grit: 0
  Stamina: 10 + Grit * 2
---
name: Hill Folk
sheet:
  Grit: { add: 1 }
features:
  Sure-Footed: Steep paths do not slow you down.
```

The courier of [rules/couriers/README.md](../rules/couriers/README.md) typed in Grit 3, Wits 2 and Charm 4,
picked Hill Folk and took the Pack Mule. As in [Getting started](https://github.com/g4solio/AnyRpg/wiki/Getting-started), `anyrpg` is the console program:
`dotnet run --project src/AnyRpg.Cli --`, run from the repository folder.
Save the courier as `courier.yml` in the repository folder, and `anyrpg rules/couriers courier.yml` prints its sheet:

<!-- printed by: anyrpg rules/couriers courier.yml -->
```
Values
  Grit       4
  Wits       2
  Charm      4
  Stamina    18
  Load       10
  Pace       2
  Homelands  1

Features
  Sure-Footed (Hill Folk)
    Steep paths do not slow you down.
  Stubborn (Pack Mule)
    The mule will not cross deep water.
```

Grit is the 3 typed in and 1 from Hill Folk, and Stamina reads it. The other lines come from the rest of the files.

## Contents

| Keyword | Goes in | What it says |
|---|---|---|
| [`name`](#a-layer) | a layer | The name of the layer. |
| [`sheet`](#values) | a layer, a level, a part | What the layer does to the values of the sheet. |
| [`add`, `at_least`, `at_most`, `times`](#operations) | a line of `sheet` | What to do to the value. |
| [`up_to`](#adding-up-to-a-cap) | a line of `sheet` with `add` | The cap the add stops at. |
| [`round`](#multiplying-a-value) | a line of `sheet` with `times` | Whether the value is rounded `up` or `down` at the end. |
| [`unlimited`](#an-unlimited-amount) | a formula | An endless amount, larger than any number. |
| [`if`](#conditions) | a line of `sheet`, a feature | When the line counts, or when the character has the feature. |
| [`features`](#features) | a layer, a level, a part | What the character can do, in words. The words can hold formulas in `{ }`. |
| [`text`](#a-feature-that-holds-only-at-times) | the long form of a feature | What the feature says. |
| [`once`](#a-feature-listed-once) | the long form of a feature | The sheet lists the feature once, however many copies of its layer the character has. |
| [`checks`](#checks) | a layer, a level, a part | What the rules ask of the character. |
| [`levels`](#levels) | a layer | The layer is written level by level, like a class. |
| [`counts`](#levels) | a layer with `levels` | The values every level adds 1 to. |
| [`choose`](#choices) | a layer, a level, a part | What the player picks. |
| [`pick`, `from`](#choices) | a choice, or each of its [ways](#more-than-one-way-to-answer) | How many layers, as a number or a [formula](#how-many-to-pick), and out of which. |
| [`groups`](#groups) | a layer | The groups a choice can offer the layer by. |
| [`stacks`](#having-the-same-layer-more-than-once) | a layer | A character can have the layer more than once: added again, or picked more than once. |
| [`requires`](#a-layer-that-requires-another) | a layer, a level, a part | The layers the character needs to have this one: without them, it gives nothing. |
| [`one_of`](#one-of-a-list) | `requires`, alone or in its list | A list of layers, any one of which will do. |
| [`brings`](#layers-that-come-with-another) | a layer, a level, a part | The layers that come with this one. |
| [`with`](#parts-that-wait-for-another-layer) | a layer | Parts of the layer that wait for another layer. |
| [`adds_to`](#a-group-a-layer-adds-to) | a layer, a level, a part | What the layer adds to a group, for the character that has it. |
| [`follows`](#levels-that-follow-a-value) | a layer with `levels` | A value to read the levels by, like spell slots by caster level. Nobody adds such a level: it counts once the value reaches it. |
| [`about`](#facts-about-a-layer) | a layer, a level, a part | Facts about the layer itself, like the range of a spell. They are shown, and no rule reads them. |
| [Character files](#character-files): `base`, `about`, `values`, `layers`, `picks` | a character file | What the player decided, kept in a file. |
| [The folder of a table](#the-folder-of-a-table): `book` | `table.yml`, in the folder of a table | The rulebook the table plays. The rules of its own go in its folder `rules`. |
| [Mistakes](#mistakes) | | Every message, and what it means. |

Everything else in a rule file is a name the author picks: of a layer, a fact, a value, a feature, a check, a choice or a group.
Words like layer, step and part are explained in the [Glossary](https://github.com/g4solio/AnyRpg/wiki/Glossary).
[Files](#files) and [The idea](#the-idea) come before the keywords, and [Patterns](#patterns) after them: rules that need no keyword of their own.

## Files

- A rulebook is a folder. Every `.yml` and `.yaml` file in it is read, subfolders included.
- A table with rules of its own keeps them in [a folder of the table](#the-folder-of-a-table), which names the rulebook it plays.
- A file holds one layer or several, separated by a line with `---`. `---` never ends a file: the empty layer after it is a mistake.
- `#` starts a comment, at the start of a line or after a space.
- A layer can name layers of any file.
- A number is written with a point on every machine: `1.5`.
- Keep character files out of the folder: a character file in it is read as a rule file, and refused.
- A message names a file from the rulebook folder, with a `/` between folders on every machine: `races/dwarf.yml`.

For YAML itself, like spaces, lists and quotes, see [The YAML you need](https://github.com/g4solio/AnyRpg/wiki/The-YAML-you-need).

## The idea

### A character keeps only decisions

A character keeps what the player decided: the numbers they typed in, the layers they took, the choices they made,
and what they wrote about it, like its name. A [character file](#character-files) holds exactly that.
A **layer** is anything a character can have: a homeland, a class level, a feat, an item. Each layer says what it does to the sheet.
A layer can be taken off again: the Pack Mule is a layer only while it travels with the courier.

### The sheet is worked out from the layers

The **sheet** is never stored. Every time something changes it is worked out again from the layers, stacked in an order. The courier above:

```
  Base            the base layer
    Hill Folk     picked for the choice Homeland of Base
  Player          Grit 3, Wits 2 and Charm 4, typed in
  Pack Mule       a layer the courier took
```

- The base layer comes first, then `Player`: the numbers the player typed in, each added to its value.
  Then come the layers the character got, in the order it got them.
- Each layer is followed by what comes with it: the layers it [brings](#layers-that-come-with-another),
  the layers picked for its choices, then the [parts](#parts-that-wait-for-another-layer) that wait for it,
  each followed in turn by what comes with it. So what the base layer asks for comes even before `Player`.
- The steps of a value, the features and the failed checks are listed in this order. The order changes a number in one case only:
  two [adds with a cap](#adding-up-to-a-cap) on one value, where the second raises what the first left.

### Rules read each other

The rules of all the layers are applied again and again, in passes, until a pass changes nothing.
Each rule reads the sheet of the pass before, so it can read any value, wherever the layer that changes it sits:
`Stamina` in `Base` reads the Grit that Hill Folk adds after it.

- The first pass reads every value as 0, so a formula can divide by 0 there, or fail in another way.
  That is no mistake: a rule is judged on the finished sheet only.
- A value must not be added to itself. A line whose amount or cap reads the value it changes, like `Stamina: { add: Stamina }`,
  is refused when the rules are read. Its `if` may read the value.
  A loop through other values is not caught: with `Wits: { add: Charm }` and `Charm: { add: Wits }` the sheet would never stop changing.
- In each pass a change reaches one more value along a chain: Grit is 4 after the first pass, and Stamina reads that 4 in the second.
  So a chain settles in as many passes as it has values. The engine gives up on a sheet still changing
  after one pass more than it has values, at least 20 passes and at most 1000, and names the values still changing.

### Every number tells where it comes from

The sheet keeps the steps that made each value. `anyrpg rules/couriers courier.yml Grit Stamina` prints them for the two values named after the file:

<!-- printed by: anyrpg rules/couriers courier.yml Grit Stamina -->
```
Grit 4
  Base             add 0
  Base: Hill Folk  add 1
  Player           add 3

Stamina 18
  Base  add 18  reads Grit
```

Each step names the layer, the operation, the amount and the values its rule reads. From top to bottom, the steps give the value.
A picked layer is named with the layer that asked for it, `Base: Hill Folk`, and a brought layer with the layer that brings it.
[How a sheet is worked out](https://github.com/g4solio/AnyRpg/wiki/How-a-sheet-is-worked-out) follows this courier pass by pass.

## A layer

A layer is one YAML document: its `name`, and what it does.

```yaml
name: Dwarf
sheet:
  Constitution: { add: 2 }
  Speed: { add: 25 }
```

The name is how the player, the code and the other layers find the layer: no two layers of a rulebook share a name.
One name is taken: `Player`, which the sheet gives to what the player types in.
Every other key is optional. A layer with only a name is fine, for instance one that other layers wait for.

## Values

Each line under `sheet` names a value and says what to do to it. A layer names a value only once.
A layer that has a line for a value **gives** it. The messages say that it **defines** it: the two mean the same.

Write a name as one word, of letters, digits and `_`, that does not start with a digit: `SleightOfHand`, not `Sleight of Hand`.
A formula reads such a name as it is. The engine takes any other name too, but a formula reads it only between square brackets:
`[Sleight of Hand] + 1`. Case counts: `dexterity` is not `Dexterity`.

### Where a value starts

A bare formula, without `{ }`, is short for `add`. It is how the base layer says where a value starts:

```yaml
name: Base
sheet:
  Level: 0
  Constitution: 0
  ConstitutionMod: floor((Constitution - 10) / 2)
  HP: ConstitutionMod * Level
```

Every value a formula reads must start in a layer. The engine looks for it twice:

```
  a formula reads                    when the rules are read            when a sheet is worked out
  Dexterty, which no layer gives     refused, with its file and line    -
  Shield, which only Buckler gives   fine                               refused, if the character has no Buckler
```

- When a rule reads a value that only some layers give, or only lines with an [`if`](#conditions),
  start the value at 0 in the base layer.
- A number the player types in does not start a value: it adds to where the value starts.
  So a score the player types in needs its line in a layer too, like `Constitution: 0`.
  A [character file](#character-files) that types in a value no layer gives is refused, as most likely a typo.

A value starts with a bare formula, like `Grit: 0`, with [`at_least`](#operations),
or as the levels of a class [count](#levels) it. Every other line changes a value some layer starts:
`add`, `at_most` and `times`, in `{ }` or in the long form. So a typo in the name such a line changes is refused when the rules are read.
With `Lod: { add: 4 }` in the Pack Mule the message is `gear.yml, line 3: Pack Mule changes 'Lod', which no layer starts.`

- The value can start in any layer of any file, even one the character never has.
- A typo in a bare formula, like `Lod: 4`, or in an `at_least`, still starts a new value: the sheet lists `Lod 4` at the end of `Values`.
- A value that only lines with an `if` give starts with `at_least`, as in `Fodder: { at_least: 1, if: Mounted == 1 }`,
  or at 0 in the base layer.

### Formulas

A formula can use numbers, the names of values, `+ - * /`, brackets and the functions of the formula library. Among them:
`floor`, `ceiling`, `min`, `max`, `abs`, `if(condition, then, otherwise)`, `sqrt`, `pow(number, power)`, `truncate`, `sign`
and `round(number, digits)`. A function can be written in any case: `Floor` is `floor`.
`/` does not round: `7 / 2` is 3.5, and `floor(7 / 2)` is 3.
`round` takes two numbers, and rounds a half to the even number: `round(2.5, 0)` is 2, and `round(3.5, 0)` is 4.

A function that does not exist, like `flor`, is refused when the rules are read.
So is a function given the wrong count of numbers, like `max(Level)`: `min` and `max` take exactly two.

One more function is meant for texts: `signed(number)` writes the number with its sign, `+3` for 3, `-1` for -1 and `+0` for 0.

```yaml
features:
  Longsword: "{signed(StrengthMod + Proficiency)} to hit, 1d8{signed(StrengthMod)} slashing damage."
```

With StrengthMod 3 and Proficiency 2 the sheet shows `+5 to hit, 1d8+3 slashing damage.`
`signed` gives a text, not a number, so it goes only in a [description](#features):
in a line of `sheet`, an `if`, a check or a pick it is refused when the rules are read.

### Whether the sheet has a value

`has(name)` is true when the sheet has the value of that name, and false when it has not.
A hasted creature moves twice as fast, and flies twice as fast if it flies:

```yaml
name: Hasted
sheet:
  Speed: { times: 2 }
  FlySpeed: { times: 2, if: has(FlySpeed) }
```

A creature without a `FlySpeed` gets no line for it. Without the `if`, the `times` line would give it a `FlySpeed` of 0.

**Fine print**
- Asking about a value that is not there is no mistake, where reading it would be.
  A value is there when a layer of the character gives it: one that only lines whose `if` is false give is not.
- When the value is there, the steps list it among the values the line reads.
- `has` takes one name, as a formula reads it: `has(FlySpeed)`, or `has([Fly Speed])`. Anything else, like `has(Speed + 1)`, is refused when the rules are read.
- A name that no layer of the rules gives is refused when the rules are read, as in any formula: `has(FlySped)`.
- `has` goes in any formula: an amount, an `if`, a check, a `pick`, a description.

### An unlimited amount

The word `unlimited` is an endless amount, larger than any number. A courier with a royal pass changes horses as often as they like:

```yaml
name: Royal Pass
sheet:
  HorseChanges: { at_least: unlimited }
```

The sheet and the steps write it `unlimited`, and so does a description: `"Changes of horse a day: {HorseChanges}."`
shows `Changes of horse a day: unlimited.` A value that reads it is unlimited too: `HorseChanges - 1` is.

**Fine print**
- An endless amount comes only from the word, or from a value that is unlimited.
  A formula that gives one any other way, like `100 / Level` at level 0, is a mistake: most likely a division by 0, not a rule meant to be endless.
- `-unlimited` is below any number.
- `signed` writes `unlimited` as `+unlimited`, and `-unlimited` as it is.
- Nothing multiplied stays nothing: `times: unlimited` leaves a 0 at 0, and `times: 0` makes an unlimited value 0.
- An amount, a cap or a value that is no number is a mistake: a line like `Odds: unlimited - unlimited`,
  or two lines that add `unlimited` and `-unlimited` to one value.
  Elsewhere it is not caught: a description shows `NaN`, and a check or an `if` finds it neither below, equal to nor above any number.
- In C# an unlimited amount is `double.PositiveInfinity`.

## Operations

A line of `sheet` has exactly one operation. Each one has three spellings: in a rule file, in the steps the program prints, and in C#.

| In a rule file | Printed | In C# | What it does |
|---|---|---|---|
| `add` | `add` | `Operation.Add` | Adds the amount. |
| `at_least` | `at least` | `Operation.AtLeast` | Raises the value to the amount, if it is lower. |
| `at_most` | `at most` | `Operation.AtMost` | Lowers the value to the amount, if it is higher. |
| `times` | `times` | `Operation.Times` | Multiplies the value by the amount. See [Multiplying a value](#multiplying-a-value). |

```yaml
name: Belt of Giant Strength
sheet:
  Strength: { at_least: 21 }
---
name: Improved Critical
sheet:
  CriticalOn: { at_most: 19 }
```

The operations are applied in the order of the table, whatever the order of the layers:
first `add`, then `at_least`, then `at_most`, then `times`.
An `add` with a [cap](#adding-up-to-a-cap) comes after every `add` without one.
Every value starts from 0 before its first step, so a value that only `at_least` gives is never below 0.

```
  Strength   15 --add 2--> 17 --at least 21--> 21 --at most 20--> 20
```

A formula with a comma, like `min(DexterityMod, 2)`, cannot go inside `{ }` as it is: there a comma starts the next key,
and the message is `unknown key '2)'`. Write the line in its long form:

```yaml
name: Hide Armor
sheet:
  ArmorBase:
    at_least: 12 + min(DexterityMod, 2)
```

Or put the formula in quotes: `ArmorBase: { at_least: "12 + min(DexterityMod, 2)" }`.
[The YAML you need](https://github.com/g4solio/AnyRpg/wiki/The-YAML-you-need) shows both forms of a line.

### Adding up to a cap

`up_to` next to `add` caps the add. A courier's scores are at most 5, so a lucky charm adds 1 to Grit, but never past 5:

```yaml
name: Lucky Charm
sheet:
  Grit: { add: 1, up_to: 5 }
```

```
  Grit   3 --add 1 up to 5--> 4
  Grit   5 --add 1 up to 5--> 5     nothing past the cap
  Grit   7 --add 1 up to 5--> 7     the cap never lowers a value
```

`at_most: 5` would not do: it would also hold to 5 a Grit that another layer raises past it.

Two adds with a cap on one value go in the order of the [stack](#the-sheet-is-worked-out-from-the-layers),
and each raises what the one before it left. It is the one place where the order of the layers changes a number.
A saint's medal adds 2 to Grit, up to 8:

```yaml
name: Saint's Medal
sheet:
  Grit: { add: 2, up_to: 8 }
```

A courier with Grit 4 who got the charm, then the medal, has Grit 7:

<!-- printed by: anyrpg charms courier.yml Grit, where charms holds a Base with Grit: 0, the Lucky Charm and the Saint's Medal above, and courier.yml is: base: Base, values: Grit: 4, layers: [Lucky Charm, Saint's Medal] -->
```
Grit 7
  Base           add 0
  Player         add 4
  Lucky Charm    add 1 up to 5
  Saint's Medal  add 2 up to 8
```

With the medal first, Grit is 6: the medal raises it past the charm's cap, and the charm adds nothing:

<!-- printed by: anyrpg charms courier.yml Grit, with layers: [Saint's Medal, Lucky Charm] in courier.yml -->
```
Grit 6
  Base           add 0
  Player         add 4
  Saint's Medal  add 2 up to 8
  Lucky Charm    add 1 up to 5
```

**Fine print**
- An `add` with a cap comes after every `add` without one, whatever the order of the layers, and before `at_least` and `at_most`.
  So the charm adds nothing to a Grit of 4 that the hills raise to 5.
- A layer names a value only once, so it gives a value one `add` with a cap at most, and a layer the character has twice
  gives the same one with each copy. A layer made in C# can give more: they go in the order of its rules, and of the changes each rule gives.
- A [character file](#character-files) lists the layers in the order the character got them, so the order comes back with it.
- The cap is a formula, like the amount: `up_to: GritMaximum` follows the sheet.
- An amount below 0 takes off, as it would without a cap: `{ add: -1, up_to: 5 }` makes a Grit of 3 a 2, and a Grit of 7 a 6.
  The cap only stops a raise, so `up_to: unlimited` is the same as no cap.
- `up_to` goes only with `add`.
- The steps show the cap: `Lucky Charm  add 1 up to 5`. In C# it is `UpTo`, on the `Change` and on the `Step`.

### Multiplying a value

`times` multiplies the value by the amount, after every other step. A tailwind doubles a courier's pace, and a lame horse halves it:

```yaml
name: Tailwind
sheet:
  Pace: { times: 2 }
---
name: Lame Horse
sheet:
  Pace: { times: 0.5, round: down }
```

```
  Pace   3 --at most 2--> 2 --times 2--> 4             the Pack Mule, then the wind
  Pace   3 --times 0.5--> 1.5 --round down--> 1        the lame horse
```

`round` says how the value is rounded once it is multiplied: `up` or `down`.
Without it the engine does not round: a pace of 3 halved is 1.5.

**Fine print**
- `times` comes after `at_most`, whatever the order of the layers. So a value held at 0 stays 0,
  and a value that `at_least` raises is multiplied too.
- Two `times` on one value multiply each other, and their product does not depend on their order.
- The value is rounded once, after every `times`: a pace of 3 halved and doubled is 3, not 2.
- Two lines that round one value apart, one `up` and one `down`, are a mistake when the sheet is worked out.
  A line without `round` has no say.
- `round` goes only with `times`. Round any other amount in its formula, with `floor` or `ceiling`.
- The steps show the rounding on its line: `Lame Horse  times 0.5 round down`.
  In C# it is `Round`, a `Rounding`, on the `Change` and on the `Step`.

## Conditions

Any line of `sheet` can have an `if`. The line counts only while the formula is true.
Chain mail slows a character with less than 13 Strength:

```yaml
name: Chain Mail
sheet:
  Speed: { add: -10, if: Strength < 13 }
```

A condition can compare with `== != < <= > >=` and join with `and`, `or`, `not`.
Put brackets after `not`: `not (Strength > 13)`. Without them `not` takes `Strength` alone, and nothing says so.
A [feature](#a-feature-that-holds-only-at-times) can have an `if` too.

- While the `if` is false, the line gives nothing, not even 0. A value that only lines with an `if` give is then not on the sheet,
  and a formula that reads it is an error, as one that reads a value no layer gives: start the value at 0 in the base layer.
- The amount is worked out only while the `if` holds. A mistake in it, like a text where a number belongs, shows only then.

## Features

What the character can do that is not a number, as `Name: description`. The sheet lists them with the layer that gave each one.

```yaml
features:
  Flurry of Blows: After the Attack action, spend 1 ki point to make two unarmed strikes as a bonus action.
```

Put the description in quotes when it holds a colon followed by a space, or when it starts with `{`:
`Rage: "Bonus action: you fly into a rage."`. Without the quotes YAML reads it as something else, and the program [says so](#mistakes).

A description can hold [formulas](#formulas) in braces. Each one is worked out on the finished sheet and written in its place:

```yaml
features:
  Second Wind: As a bonus action, regain 1d10 + {FighterLevel} hit points.
  Slow Fall: Use your reaction to reduce falling damage by {5 * MonkLevel}.
  Standing: "{if(Honor > 0, 'Trusted', 'Watched')} by the guild."
```

At Fighter level 4 the sheet shows `As a bonus action, regain 1d10 + 4 hit points.`

**Fine print**
- A formula can give a word, written between `'`, as the last one does. The rules still read the number, `Honor`:
  no rule reads a description.
- A description is worked out last, like a [check](#checks): it reads the finished numbers and changes none of them.
- A number is written as it is, `4` or `0.5`. Round it in the formula where the text wants it whole: `{floor(Level / 2)}`.
- To show a brace, write it twice: `Costs {{2}} coins.` shows `Costs {2} coins.` Any other `{` and `}` go in pairs around a formula.

### A feature that holds only at times

`Name: description` is the short form. The long form says when the character has the feature:
its description goes under `text`, next to an `if`.

```yaml
sheet:
  ArmorBase: { at_least: 10 + DexterityMod + WisdomMod, if: WearingArmor == 0 }
features:
  Martial Arts: With unarmed strikes you can use Dexterity instead of Strength.
  Unarmored Defense:
    text: Without armor, your AC is 10 + your Dexterity modifier + your Wisdom modifier.
    if: WearingArmor == 0
```

```
  the monk                the sheet lists
  without armor      ==>  Martial Arts, Unarmored Defense
  in chain mail      ==>  Martial Arts
  armor put down     ==>  Martial Arts, Unarmored Defense
```

**Fine print**
- The sheet lists the feature only while the `if` is true. The number and the words then say the same:
  give the feature the `if` of the line of `sheet` it speaks of.
- The `if` is judged last, on the finished sheet, like the description. It reads the numbers and changes none.
- `text` is a description like any other: its formulas in braces are not worked out while the feature is left out.
- The long form always has a `text`. The `if` can be left out, and the feature then always holds.
- No rule can read whether a feature is listed. When a number depends on the same thing, it says so with its own `if`.

### A feature listed once

A layer that [stacks](#having-the-same-layer-more-than-once) lists its features with each copy:
a fighter with a dagger in each hand has a dagger line for each. But the two daggers make one bonus attack.
`once: true`, in the long form, lists a feature once, however many copies of its layer the character has:

```yaml
name: Dagger
stacks: true
sheet:
  LightWeapons: 1
features:
  Dagger: "{signed(DexterityMod + Proficiency)} to hit, 1d4{signed(DexterityMod)} piercing damage."
  Dagger as a bonus attack:
    text: "{signed(DexterityMod + Proficiency)} to hit, 1d4 piercing damage."
    if: LightWeapons >= 2
    once: true
```

```
  the fighter          the sheet lists
  one dagger      ==>  Dagger
  two daggers     ==>  Dagger, Dagger as a bonus attack, Dagger
```

**Fine print**
- `once` says how often the sheet lists the feature, and nothing more. It is no rule of the game, like once a turn or once a day:
  say those in the `text`.
- The feature is listed with the first copy of its layer, in the order of the stack.
- Every copy still gives its lines of `sheet`: two daggers make `LightWeapons` 2.
- `once` is `true` or `false`. Left out, it is `false`, and every copy lists the feature.
- A layer on the character twice asks its [checks](#checks) once and shows its [facts](#facts-about-a-layer) once, with no keyword.

## Checks

What the rules ask of a character, as `Name: formula`. The formula must be true.

```yaml
name: Base
sheet:
  Strength: 0
checks:
  Strength is at most 20: Strength <= 20
```

A check stops nothing. The player can still type the number or take the layer, and the sheet is worked out
all the same. It lists the checks that do not hold, each with the layer that asks it. With Strength 22 typed in:

<!-- printed by: anyrpg checks strong.yml, where checks holds the Base above and strong.yml is: base: Base, values: Strength: 22 -->
```
Values
  Strength  22

Checks that fail
  Strength is at most 20 (Base)
```

The base layer asks its checks of every character. Any other layer asks its checks only while it is on the character,
so what is about one feat sits in that feat:

```yaml
name: Grappler
checks:
  Grappler needs Strength 13: Strength >= 13
```

**Fine print**
- A check reads the finished sheet and changes none of its numbers.
- A check that reads a value no layer gives is an error, like any other formula.
- A layer that stacks and is on the character twice asks its checks once.
- A layer without a layer it [requires](#a-layer-that-requires-another) is listed with the checks that fail too, and its own checks are not asked.

## Levels

A layer can be written level by level, like a class. Every level becomes a layer of its own, named after it: "Monk 2".
`counts` names the values every level adds 1 to.

```yaml
name: Monk
counts: [Level, MonkLevel]
levels:
  1:
    sheet:
      HP: 5 * MonkLevel
  2:
    sheet:
      KiPoints: MonkLevel
    features:
      Ki: You have as many ki points as monk levels.
  3:
```

```
  the file                             the layers     what `counts` adds to each

  name: Monk                           Monk 1         Level 1, MonkLevel 1
  counts: [Level, MonkLevel]   ==>     Monk 2         Level 1, MonkLevel 1
  levels: 1, 2, 3                      Monk 3         Level 1, MonkLevel 1

  A character with Monk 1, Monk 2 and Fighter 1:      Level 3, MonkLevel 2, FighterLevel 1
```

**Fine print**
- A level holds `about`, `sheet`, `features`, `checks`, `choose`, `requires`, `brings` and `adds_to`.
  Nothing else goes next to `levels` but `name`, `counts` and [`follows`](#levels-that-follow-a-value).
- `counts` takes one name, or a list that names each value once. The names are the author's: the engine has no `Level` of its own.
  A game with ranks and no total writes `counts: SwordRank`.
- A value that one layer counts, like `MonkLevel`, keeps `KiPoints: MonkLevel` right for a character
  with levels in two classes. A value that every class counts, like `Level`, is their total.
- Without `counts` the levels add to no value: they are layers named after their level, and no more.
- A character with no level has none of the counted values. When the base layer reads one, start it there at 0.
- A level that is empty, or that the file skips, is still a level.
- The engine does not put levels in order by itself: a character can have `Monk 3` without `Monk 2`.
  A level that needs the one before it says so, with `requires: Monk 2` in level 3,
  and the sheet of a character with `Monk 1` and `Monk 3` then lists `Requires Monk 2 (Monk 3)` under `Checks that fail`.
  Until `Monk 2` is there, `Monk 3` gives nothing, not even its count: `MonkLevel` is 1.
  The D&D rules write it in every level from 2. A level that adds nothing else is written with only that line.

## Choices

A layer can ask the player to pick other layers. An option is the name of a layer,
so choosing means "add one of these layers to the character". The Monk as a [first class](#what-only-the-first-class-gives) asks for two skills:

```yaml
name: Monk as first class
choose:
  Skills:
    pick: 2
    from: [Acrobatics Proficiency, Athletics Proficiency, History Proficiency,
           Insight Proficiency, Religion Proficiency, Stealth Proficiency]
```

| Key | What it holds |
|---|---|
| `pick` | How many layers to pick: a number, or a formula. Always written, even when it is 1. |
| `from` | What is on offer: one name or a list of names. |

A name in `from` is a layer, or a whole [group](#groups) of layers.
A choice that can be answered in more than one way is a list of them: see [More than one way to answer](#more-than-one-way-to-answer).

The picked layers join the character right after the layer that asked.
In the steps of a value a picked layer is shown with the layer that asked for it: `Fighter 4: Strength +1`.

A choice left open stops nothing: the sheet is worked out without it, and the console program lists it under `Still to choose`.
It lists the options in the order of the files, by their path from the rulebook folder, and then as each file writes them.
It leaves out a layer the character has already and cannot have twice, since a pick of it would be refused:
see [Having the same layer more than once](#having-the-same-layer-more-than-once).
When no option is left, it lists `(none left)`.

**Fine print**
- The player must pick exactly as many layers as the choice asks now, all on offer, and each only once unless it stacks (see below).
  A choice of several ways takes an answer that fits one of them whole.
- A picked layer can ask a choice of its own, like a feat that grants a skill.
- A pick may not lead back to the layer that asked for it, directly or through the layers it picked, or their parts.
- A name in `from` that is no layer, no group and no group a layer [adds to](#a-group-a-layer-adds-to)
  is an error when the rules are read.

### Groups

A layer joins a group with `groups`, which takes one name or a list, like `groups: [Wizard Spell, Sorcerer Spell]`:

```yaml
name: Acrobatics Proficiency
groups: Skill Proficiency
sheet:
  AcrobaticsProficiency: { at_least: 1 }
```

So `from: Skill Proficiency` offers every skill without listing them, and a new layer joins every choice
that names its group, without touching the layers that ask.
A group can also grow with the character: see [A group a layer adds to](#a-group-a-layer-adds-to).

### How many to pick

`pick` can be a formula. It reads the values of the sheet, like any other formula:

```yaml
name: Cleric
counts: [Level, ClericLevel]
levels:
  1:
    choose:
      Spells:
        pick: max(1, ClericLevel + WisdomMod)
        from: Cleric Spell List
```

The number follows the sheet. When it grows, with a level or more Wisdom, the choice is open again
and the player answers it again, with all the picks. The earlier picks stay on the character until then.
When it drops, the choice is open too, and nothing is lost: if the number comes back, the answer fits again.
With a Wisdom modifier of 1:

```
                 Cleric 1   Cleric 2           Cleric 2, answered again
  asks for       2          3                  3
  picked         2          2  (they stay)     3
  open           no         yes                no
```

**Fine print**
- A plain number is checked when the rules are read: a whole number written without a point, like `2`, from 1.
- A formula must give a whole number, from 0. The engine does not round and knows no lowest number:
  those are rules of the game, so the formula says them, with `floor`, `ceiling` or `max`.
- A choice that asks for 0 is not open.
- A formula that reads a value no layer gives is an error, like any other formula.
- The number is read with what the choice has picked so far. A pick that changes the number of its own choice
  opens the choice again.

### Having the same layer more than once

A character has a layer once. A second copy is refused, whichever way the player gives it:

```
  added again                   Chain Mail, then Chain Mail          refused
  picked twice for one choice   Skills: Stealth, Stealth             refused
  picked for two choices        Skills: Stealth   Hobby: Stealth     refused
  added and picked              Stealth added     Hobby: Stealth     refused
```

A layer the character can have more than once says so itself, with `stacks`.
It can be added again, and picked twice or as many times as a choice has picks:

```yaml
name: Strength +1
groups: Ability Increase
stacks: true
sheet:
  Strength: { add: 1, up_to: 20 }
```

The choice needs no keyword for that. With six such layers, one per ability, a choice with `pick: 2` and `from: Ability Increase`
is an ability score improvement: +2 to one ability is the same layer twice, +1 to two abilities is two layers.

**Fine print**
- A layer that another layer brings is not refused, unless it is picked: see [Layers that come with another](#layers-that-come-with-another).
  Nor is an answer that a [character file](#character-files) keeps.
  Then every choice that holds the layer is open, and until the player answers again the sheet has the layer twice.
- Answering the same choice again is fine: the new answer replaces the old one and lets go of what it held.
- A layer that stacks can go to as many choices as ask for it, and be added as often as the player likes.
  How many are too many is a rule of the game: a check counts them (see [Flags and counts](#flags-and-counts)).
- A layer taken off takes the answers to its choices with it, and those of the layers it picked:
  added again, it asks its choices again. An answer that another layer of the character still asks stays.

### Each copy answers its own choices

A layer that stacks and asks a choice asks it again with each copy. A courier can win the road's boon more than once,
and each boon gives its own gift:

```yaml
name: Boon
stacks: true
choose:
  Gift:
    pick: 1
    from: [Mighty, Swift]
```

With two boons the courier has two choices, and answers each on its own: one boon can give Mighty and the other Swift.
A message and the console program name the second copy `Boon (2)`, the third `Boon (3)`:

<!-- printed by: anyrpg boons courier.yml, where boons holds a Base, the Boon above, Mighty and Swift, and courier.yml is: base: Base, layers: [Boon, Boon], picks: Boon: [{ Gift: Mighty }]; the end of what it prints -->
```
Still to choose
  Gift, for Boon (2): pick 1 of
    Swift
```

A [character file](#character-files) writes the answers of the copies as a list, one entry for each copy, in the order of the layers:

```yaml
picks:
  Boon:
    - Gift: Mighty
    - Gift: Swift
```

**Fine print**
- The copies are counted in the order of the character's layers, wherever each one comes from.
  A copy is known by its place. Say an item brought the first boon and is taken off:
  the second boon becomes the first, and takes the first one's answers.
- A layer picked by one copy counts for the others: Swift, which does not stack, cannot be the gift of both boons.
- A copy with no answer yet is `{}` in the list. A layer the character has once has its answers without the list.
- One entry without the list, as files were written before each copy kept its own answers, answers every copy.
  Written again, the file has the list.
- In C#, each `Choice` has its `Copy`, from 0, and `AskedBy`, the name a message gives it: `Boon (2)`.
  A choice a caller takes from a layer is the first copy's: take the others from `Character.Choices`.

### More than one way to answer

Some choices can be answered in more than one way: a mule carries three small loads, or one tent.
Such a choice is a list of ways, each with its own `pick` and `from`:

```yaml
name: Mule
choose:
  Load:
    - pick: 3
      from: Gear
    - pick: 1
      from: Tent
---
name: Rope
groups: Gear
stacks: true
---
name: Lamp
groups: Gear
---
name: Tent
```

An answer fits when it fits one way whole: as many layers as that way asks for now, all on offer in that way.

```
  Load: 3 of Gear, or 1 of Tent

  Rope, Rope, Lamp   3 of Gear              fits
  Tent               1 of Tent              fits
  Rope, Lamp         2 of Gear: too few     refused
  Tent, Rope         a mix of the two ways  refused
```

The console program prints every way of an open choice, and a way after the first starts with `or`.
An answer that no longer fits, or that mixes two ways, is read from a [character file](#character-files) as it is,
and its picks are shown after `now`:

<!-- printed by: anyrpg mule mule.yml, where mule holds the four layers above and mule.yml is: base: Mule, picks: Mule: Load: [Tent, Rope] -->
```
Still to choose
  Load, for Mule (now: Tent, Rope): pick 3 of
    Rope
    Lamp
  or pick 1 of
    Tent
```

`Choose`, which answers a choice from C#, refuses such an answer: `For Load, Mule asks for 3 of Gear or 1 of Tent, not Tent and Rope.`
Each way is named as the rule file writes it, without what the layers add to its groups,
and the names of a way of more than one are in brackets: `3 of [Gear, Rope] or 1 of Tent`.

**Fine print**
- A choice of one way is written as always, without the list. A list of one way is the same choice.
- Each way has its own `pick`, a number or a formula, and its own `from`. Each `pick` follows the sheet on its own.
- A layer can be on offer in two ways. It is one option of the choice all the same.
- What a choice of one way refuses, a choice of several refuses too: a layer it does not offer,
  and one that does not stack picked twice or held by another choice.
- A character file keeps the picks, not the way.

## A layer that requires another

A layer can name the layers a character needs to have it, with `requires`: one name, or a list. It goes in a layer, a level and a part.

```yaml
name: Knight
requires: Squire            # or a list: [Squire, Oath]
features:
  Charge: You charge on horseback.
```

A character can have the Knight without the Squire, and the sheet is worked out all the same.
But then the Knight gives nothing: none of its lines of `sheet` and none of its features, so the sheet has no Charge.
It lists the missing layer with the checks that fail, with the layer that requires it:

<!-- printed by: anyrpg knight knight.yml, where knight holds Base, Squire and the Knight above, and knight.yml is: base: Base, layers: [Knight] -->
```
Checks that fail
  Requires Squire (Knight)
```

Once the Squire is there, the Knight gives its lines and its features.

**Fine print**
- A required layer counts however it is on the character: as the base layer, added by the player,
  picked for a choice, or brought by another layer.
- The order does not matter: the Knight can come before the Squire.
- Nothing is refused. A requirement can break later, when a layer is taken off or a choice is answered again,
  so the sheet says what is wrong, and a saved character always loads.
- A layer that gives nothing asks none of its own [checks](#checks): they would read what it does not give.
  Its [parts](#parts-that-wait-for-another-layer) are its own, and give nothing either,
  and a [level](#levels) adds nothing to what it `counts`.
- What comes with it stays: the layers it [brings](#layers-that-come-with-another), its choices and what was picked for them,
  and its [facts](#facts-about-a-layer). What it [adds to a group](#a-group-a-layer-adds-to) is still offered, as its choices are still asked.
- It is still on the character: it counts for a layer that requires it, and a part that waits for it joins.
- The names are names of layers: no group, no formula. One that is no layer is an error when the rules are read.
- A layer that stacks and is on the character twice is listed once.
- A missing layer is listed after the checks that are formulas, in the order of the stack.
- A requirement on a number, like Strength 13, stays a [check](#checks): the layer gives all the same.

### One of a list

When any of a few layers will do, `requires` holds `one_of` and the list. Any of three guilds can stamp a courier's pass:

```yaml
name: Guild Pass
requires: { one_of: [Carters, Boatmen, Riders] }
```

A courier of the Boatmen meets it, and so does a courier of two guilds. For a courier of none the pass gives nothing,
and the sheet has a failed check that names the list:

<!-- printed by: anyrpg guilds courier.yml, where guilds holds Base, the guilds Carters, Boatmen and Riders, and the Guild Pass above, and courier.yml is: base: Base, layers: [Guild Pass] -->
```
Checks that fail
  Requires Carters, Boatmen or Riders (Guild Pass)
```

**Fine print**
- The names are names of layers, as for `requires`, and the list counts each one however it is on the character.
- The list of `requires` can hold one `one_of`, next to the layers it needs all of. A knight needs a squire, and one of two oaths:
  `requires: [Squire, { one_of: [Iron Oath, Silver Oath] }]`. Without either, the sheet lists both:
  `Requires Squire (Knight)` and `Requires Iron Oath or Silver Oath (Knight)`. A second `one_of` in the list is an error when the rules are read.
- An empty list is an error when the rules are read: nothing could meet it.
- In C# the list is `RequiresOneOf`, on the `Layer`.

## Layers that come with another

A layer can bring other layers, with `brings`: one name, or a list. It goes in a layer, in a level and in a part.

```yaml
name: Acolyte
brings: [Insight Proficiency, Religion Proficiency]
```

The brought layers are on the character as long as the layer is, right after it. The player answers nothing:
it is what a choice would be with nothing to choose. [`requires`](#a-layer-that-requires-another) adds no layer:
without the one it names, the layer that requires it gives nothing.

```
  the character      the stack                     the steps of InsightProficiency

  Acolyte       ==>  Acolyte                       Base                          add 0
                       Insight Proficiency         Acolyte: Insight Proficiency  at least 1
                       Religion Proficiency
```

A character is still meant to have a layer once. The player cannot give a brought layer back, so it is never refused.
A pick can be given back, so the pick gives way:

```
  brought by two layers       Elf and Sailor bring Perception           once, with the first that brings it
  brought and added           Sailor, and Perception added by hand      once, as the layer the player added
  brought, then picked        Acolyte, then Skills: Insight             the pick is refused
  picked, then brought        Skills: Insight, then Acolyte             the choice is open again: Insight counts twice
```

**Fine print**
- A brought layer comes right after the layer that brings it, before what was picked for that layer.
  The steps of a value show it with the layer that brought it: `Acolyte: Insight Proficiency`.
- A brought layer is a layer like any other. It can ask a choice and bring layers of its own,
  a part can wait for it, and it counts for a layer that requires it.
- A layer that does not stack and that two layers bring comes with the first of them in the stack.
  One the player added is not brought at all. Take the first layer off, and it comes with the next one.
- A [part](#parts-that-wait-for-another-layer) brings such a layer only while the character has it no other way.
  When a layer that is no part brings it too, or the player added or picked it, it stays where that puts it,
  wherever the part comes.
- A choice cannot pick a layer that came with another: the player picks something else.
  When the layer that brings it comes later, the answer no longer fits and the choice is open again.
  The pick stays on the sheet until the player answers again, as for any answer that no longer fits:
  until then the layer counts twice, once as the pick and once as brought.
- A layer that stacks is brought every time: `brings: [Coin, Coin]` is two coins, on top of those the character has.
- The names are names of layers: no group, no formula. One that is no layer is an error when the rules are read.
- A layer cannot bring itself, directly or through the layers it brings and their parts: that is an error when the rules are read.
  A pick that brings back the layer that asked for it is refused, like one that leads back through a choice.
- A brought layer is not written in a [character file](#character-files): it comes back with the layer that brings it.

## Parts that wait for another layer

A layer can keep some of what it gives for later. Under `with`, each part names the layer it waits for
and joins the character once that layer is on it:

```yaml
name: Way of the Open Hand
groups: Monastic Tradition
with:
  Monk 3:
    features:
      Open Hand Technique: After a Flurry of Blows hit you can knock the target prone, push it or stop its reactions.
  Monk 6:
    sheet:
      WholenessOfBodyHealing: 3 * MonkLevel
    features:
      Wholeness of Body: As an action, regain hit points equal to three times your monk level.
```

```
  Monk 3  -- asks "Monastic Tradition" -->  Way of the Open Hand
                                              |
  Monk 3  is on the character  ------------>  +-- with Monk 3   joins
  Monk 6  is on the character  ------------>  +-- with Monk 6   joins
  Monk 11 is not there yet                    +-- with Monk 11  waits
```

This is how a subclass is written: the Monk asks for its tradition once, at level 3, and it grows as the Monk gains levels.

`requires` says something else. A part waits: it adds what it holds once the other layer is there, and says nothing while it is not.
A layer that requires another gives nothing without it too, but it is wrong without it: the sheet lists it with the checks that fail.

**Fine print**
- A part holds `about`, `sheet`, `features`, `checks`, `choose`, `requires`, `brings` and `adds_to`, like a level of a class.
- A part joins after the layer it waits for and what was picked for that layer.
  It shows in the steps of a value as `Way of the Open Hand with Monk 6`, a name no layer can have.
- A part joins after the first copy of the layer it waits for, and not again after the next copy of a layer that
  [stacks](#having-the-same-layer-more-than-once): a `Purse` with a part for `Coin` gives it once to a character with two coins.
  A layer that stacks and is on the character twice has each of its parts twice, as it has its sheet twice.
- A part waits for a layer, not for a number. "From character level 5" is still an `if` on a line of the sheet.
- A part waits for a layer however it came: added by the player, picked, brought, or with another part.
  A layer that a part brings, or that was picked for the choice of a part, comes with its own choices and its own parts.
- A part may not lead back to its own layer, through the layers it brings or picks, or their parts:
  each copy of the layer has the part, so it would join again and again. In a rule file that is an error
  when the rules are read, like a [layer that brings itself](#layers-that-come-with-another). A pick that does it is refused.
- A part that names no layer is an error when the rules are read.

## A group a layer adds to

A [group](#groups) can also grow with the character. `adds_to` names a group, and what the layer puts in it:
one layer or group, or a list. A choice that offers the group then offers that too, to a character that has the layer.

```yaml
name: Cleric
levels:
  1:
    adds_to:
      Cleric Spell List: 1st-Level Cleric Spell
    choose:
      Spells:
        pick: ClericSpellsPrepared
        from: Cleric Spell List
  3:
    adds_to:
      Cleric Spell List: 2nd-Level Cleric Spell
```

```
  Spells, from Cleric Spell List
    |
    +-- Cleric 1 adds 1st-Level Cleric Spell     a cleric 1 picks from these
    +-- Cleric 3 adds 2nd-Level Cleric Spell     a cleric 3 from these too
```

Any layer can add: a level, a picked layer, a part. The patron a warlock picks adds its spells to the warlock spell list:

```yaml
name: The Fiend
groups: Otherworldly Patron
with:
  Warlock 1:
    adds_to:
      Warlock Spell List: [Burning Hands, Command]
```

**Fine print**
- A group that only `adds_to` fills is a group all the same: `from` can name it.
- What a layer adds can be a group that another layer adds to in turn.
- The layers that the answer to a choice brought in add nothing to that choice: a pick cannot put itself, or another pick of the same answer, on offer.
  The choice offers what it would offer without its answer. A saved answer that counts on such a pick is read, and its choice is open.
- When the layer that added it goes, a pick that only it offered no longer fits: the choice is open again,
  and the pick stays on the character until the player answers again, as with any [answer that no longer fits](#how-many-to-pick).
- Adding to a group that no choice offers is an error when the rules are read: most likely a typo in its name.
  So is a name added that is no layer and no group.
  A group added to a group that a choice offers is offered too, and so on, along a chain of `adds_to` that ends in a `from`.
  A group added only to itself, or two groups added only to each other, are offered by no choice.

## Levels that follow a value

Some tables are read by a number, not climbed one level at a time: the pay of a guild by rank, the spell slots of D&D
by the levels of every class that casts. `follows` names the value. Nobody adds such levels: each counts once the value reaches it.

```yaml
name: Pay
follows: Rank
levels:
  1:
    sheet:
      Coins: { at_least: 2 }
  3:
    sheet:
      Coins: { at_least: 5 }
    features:
      Seat: You sit at the table of the guild.
---
name: Base
brings: Pay
sheet:
  Rank: 0
---
name: Squire
counts: Rank
levels:
  1:
  2:
---
name: Scribe
counts: Rank
levels:
  1:
```

```
  the file                 the layers     what each one holds counts while

  name: Pay                Pay            (it brings the two below)
  follows: Rank    ==>     Pay 1          Rank >= 1
  levels: 1, 3             Pay 3          Rank >= 3

  the character                      Rank     the sheet
  Squire 1                           1        Coins 2
  Squire 1, Squire 2                 2        Coins 2             no level is written for 2
  Squire 1, Squire 2, Scribe 1       3        Coins 5, Seat       the squire and the scribe count together
```

**Fine print**
- Unlike a class, `Pay` is a layer too: it [brings](#layers-that-come-with-another) one layer
  for each level written, `Pay 1` and `Pay 3`. A level the file skips is no layer.
- A character gets the levels by having `Pay`. Here the base layer brings it, so every character has it.
- A level holds `sheet` and `features`, and nothing else: nobody takes such a level, so it asks, requires and brings nothing.
- A line or a feature with an `if` of its own counts while both hold: the value at the level, and its own.
  Its own is asked only once the value is there, so it can read what the level gives.
  A message names the line and its `if` as the file writes them, at their own line: the wait for the value is written nowhere.
- `follows` takes the name of one value, not a formula. To follow half of a value, give the half a name in a `sheet`.
- The value has to be on the sheet of every character that has the layer, like any value a rule reads.
  Start it at 0 in the base layer, or let the layers that count it bring the layer:
  in the D&D rules the level at which a class starts casting brings `Spell Slots`, and the Warlock has its own slots.
- `follows` and `counts` do not go together: levels that follow a value count nothing.
- Only what a level holds waits for the value. The level itself is on the character with `Pay`, whatever the rank:
  a part that waits for `Pay 3`, or a layer that requires it, does not wait for rank 3. Write an `if` on the value there.
- The steps of a value name the level after the layers it came with: `Base: Pay: Pay 3`.

## Facts about a layer

What a player wants to read about the layer itself goes under `about`, as `name: text`:
the range of a spell, the weight of a rope. The author picks the names.

```yaml
name: Grey Cloak
about:
  Weight: 1 lb
  Made of: Elven wool
sheet:
  Stealth: 2
features:
  Unseen: Once a day, nobody sees you for {Level} minutes.
```

The console program prints the facts with the first feature of the layer, or alone when the layer has none:

<!-- printed by: anyrpg cloak cloak.yml, where cloak holds the Grey Cloak and a Base with Level: 0 and Stealth: 0, and cloak.yml is: base: Base, values: Level: 3, layers: [Grey Cloak] -->
```
Values
  Level    3
  Stealth  2

Features
  Unseen (Grey Cloak)
    Weight   1 lb
    Made of  Elven wool
    Once a day, nobody sees you for 3 minutes.
```

**Fine print**
- A fact is a text, never a number: `Level: 3` under `about` is the text `3`, and leaves the value `Level` as it is.
  A number that a rule reads or changes goes under [`sheet`](#values).
- A fact holds no formula: `{Level}` is shown as `{Level}`. A text that follows the sheet is a [feature](#features).
- The sheet lists the facts by layer, in the order they are written, for as long as the character has the layer.
  A layer the character has twice gives them once.
- A text of several lines is written after a `|`, as in the `about` of a [character file](#character-files).

## Patterns

Some rules have no keyword of their own. They are said with the keywords above.

### Replacing a formula

Some things do not add to a number: they are another way to work it out. An armor replaces `10 + DexterityMod`.
There is no operation for that. Give the number a value of its own, and let every way to work it out raise that value
with `at_least`. A way that does not always apply says when, with an `if`. The best one that applies wins.

```yaml
name: Base
sheet:
  Dexterity: 0
  DexterityMod: floor((Dexterity - 10) / 2)
  WearingArmor: 0
  ArmorBase: { at_least: 10 + DexterityMod, if: WearingArmor == 0 }
  AC: ArmorBase
---
name: Chain Mail
sheet:
  WearingArmor: { at_least: 1 }
  ArmorBase: { at_least: 16 }
---
name: Shield
sheet:
  AC: { add: 2 }
```

```
                         ArmorBase
  Base         at least  10 + DexterityMod              while no armor is worn
  Chain Mail   at least  16
                         ---------------------
                         the best that applies  ==>  AC, and a shield adds 2 on top
```

So ring mail is 14 even for a character who would have 15 without it,
and two armors worn by mistake count as the better one: they do not add up.

### Flags and counts

A value can say yes or no with 1 and 0, like `WearingArmor`. A layer raises such a flag with `at_least: 1`,
so two armors still say 1. A layer that should be counted adds 1 instead, and a check reads the count:

```yaml
name: Base
sheet:
  Rings: 0
---
name: Silver Ring
stacks: true
sheet:
  Rings: 1
checks:
  One ring on each hand: Rings <= 2
```

Three rings make `Rings` 3, and the sheet lists `One ring on each hand (Silver Ring)` once.
Without `stacks` no check is needed: the second ring is refused.
The D&D rules count classes this way, in `Classes`: each class adds 1 to it at its first level.

### What only the first class gives

In some games the class a character starts with gives more than a class it takes later:
the whole hit die at first level, the saving throws, the skills.
A rule file has no word for that. It is a layer of its own, and the base layer asks the player for it:

```yaml
name: Base
choose:
  First Class:
    pick: 1
    from: First Class
---
name: Monk as first class
groups: First Class
requires: Monk 1
sheet:
  # The whole d8 at first level, in place of the 5 of any other level.
  HP: 3
  DexteritySaveProficiency: { at_least: 1 }
choose:
  Skills:
    pick: 2
    from: [Acrobatics Proficiency, Stealth Proficiency]
```

With the Monk of [Levels](#levels), a character who starts as a monk and takes a level of fighter later has:

```
  the player decided              what joins

  First Class: Monk     ------>   Monk as first class      HP 3, the saves, the skills
  Monk 1                ------>   Monk 1                   HP 5 * MonkLevel
  Fighter 1             ------>   Fighter 1                HP 6 * FighterLevel
                                  (Fighter as first class is not picked)
```

- The first class is what the player says it is. The engine does not work it out from the order of the levels.
- [`requires`](#a-layer-that-requires-another) tells when the picked class has no first level on the character:
  the sheet lists `Requires Monk 1 (Monk as first class)`, and the first class gives nothing until the level is there.
- The choice picks one first class. Another one can still be added to the character without being picked,
  so the D&D rules count the first classes in a value and check that there is no more than one.
- In the steps of a value the layer shows with the layer that asked for it: `Base: Monk as first class`.
- A game where a character has one class needs none of this: everything goes in level 1.

### Rules a table plays by

A layer can hold nothing but checks. That is how a table says the rules it plays by:
a table that allows one class only adds this layer to its characters, or writes the check in its base layer.

```yaml
name: One Class Only
checks:
  One class only: Classes <= 1
```

A house rule that changes a layer of the rulebook can wait for it in a [part](#parts-that-wait-for-another-layer):
[Change a rule](https://github.com/g4solio/AnyRpg/wiki/Change-a-rule) shows how.
[The folder of a table](#the-folder-of-a-table) keeps such rules out of the rulebook.

## Character files

A character can be kept in a file. The file holds what the player decided, and no number the rules work out:

```yaml
base: Base
about:
  Name: Borin Flintbeard
  Story: |
    Born in the hills.
    Left at sixteen.
values:
  Strength: 16
  Dexterity: 12
layers:
  - Fighter 1
  - Fighter 2
  - Fighter 3
  - Fighter 4
  - Dwarf
  - Chain Mail
picks:
  Base:
    First Class: Fighter as first class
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

| Keyword | What it holds |
|---|---|
| `base` | The name of the base layer. Always written. |
| `about` | What the player wrote about the character, as `name: text`: its name, its story. The player picks the names. |
| `values` | The numbers the player typed in, by the name of the value. |
| `layers` | The layers the character got, in the order it got them. A layer that stacks is written once for each time the character has it. A layer picked for a choice is not here: it is under `picks`. A layer that another brings is not in the file at all. |
| `picks` | The answers to choices: the layer that asks, then the name of the choice, then the layer picked or a list of them. A layer that stacks and is on the character more than once holds a list, with the answers of each copy: see [Each copy answers its own choices](#each-copy-answers-its-own-choices). |

The sheet is not in the file: it is worked out from the file with the rules the file is read with,
so change a rule, and every saved character follows.

Keep the file outside the rulebook folder, as [Files](#files) says. The repository keeps its samples in [characters/dnd5e](../characters/dnd5e), next to [rules/dnd5e](../rules/dnd5e).

**Fine print**
- A text under `about` is kept and shown, and no rule reads it: the sheet is the same with it or without it.
  What a rule depends on is a number under `values` or a [choice](#choices), which offers a list and refuses a name it does not have.
- Like a [fact](#facts-about-a-layer), a text under `about` is never a number: `Age: 42` is the text `42`.
  A text of several lines goes after a `|`, like `Story` above.
- The layer that asks is written by its name: `Fighter 1`, or `Champion with Fighter 10` when a part asks.
- The answers can come in any order. The answer to a choice of a picked layer waits for the pick that brings the choice.
- An answer that no longer fits is read as it is, and its choice is open: the console program shows its picks after
  [`now`](#more-than-one-way-to-answer).
  So a character saved right after a new level, before the player answered again, still loads.
  So does a pick its choice does not offer now, since the layer that [adds it](#a-group-a-layer-adds-to) is gone.
  An answer that picks a layer the file also has under `layers` is read the same way, unless the layer stacks.
  So is one that picks a layer another layer brings.
- These are [mistakes](#mistakes):
  - a name the rulebook does not have;
  - a value no layer gives;
  - an answer to a choice no layer of the character asks;
  - a pick its choice can never take, whatever the layers of the rules add to its groups.

## The folder of a table

A table plays a rulebook with rules of its own: a magic item, a house rule. They are kept in a folder of the table, outside the rulebook.
So the rulebook stays as it ships, and another table plays it with other rules.
[tables/friday](../tables/friday) is the table of Friday night:

```
tables/friday/
  table.yml                the book the table plays
  rules/gauntlets.yml      a magic item of the table
  rules/house-rules.yml    its house rules
  party/borin.yml          Borin, as this table plays him
```

`table.yml` names the book, by its path from the folder of the table:

<!-- copied from: tables/friday/table.yml, its last line -->
```yaml
book: ../../rules/dnd5e
```

A folder with a `table.yml` goes wherever a rulebook folder goes: before a character file, and after `check`, `diff` and `lsp`.
It is read as the book, and then the rule files of its folder `rules`:

<!-- printed by: anyrpg tables/friday tables/friday/party/borin.yml Initiative Speed -->
```
Initiative 3
  Base: Creature            add 1  reads DexterityMod
  Gauntlets of the Brawler  add 2

Speed 30
  Base                     add 0
  Dwarf                    add 25
  Friday Table with Dwarf  add 5
```

The gauntlets and the house rule are of this table alone. The book does not have them, and refuses the same file:

<!-- printed by: anyrpg rules/dnd5e tables/friday/party/borin.yml -->
```
borin.yml, line 23: 'Friday Table' is no layer.
```

[`diff`](#comparing-two-rulebooks), with the book first and the table after it, says what the table changes for the characters of the book.
Here it changes no sheet, since none of them has taken a layer of the table:

<!-- printed by: anyrpg diff rules/dnd5e tables/friday characters/dnd5e -->
```
The 32 character files have the same sheet as before.

Layers no character has
  Gauntlets of the Brawler  new  rules/gauntlets.yml, line 2
  Friday Table              new  rules/house-rules.yml, line 2
  Friday Table with Dwarf   new  rules/house-rules.yml, line 6
```

**Fine print**
- `table.yml` has one word, `book`. The file can be named `table.yaml` too.
- The path is written with `/` between folders, which every machine reads.
- The book and the rules of the table are one rulebook. A rule of the table names any layer of the book,
  and changes one in a [part](#parts-that-wait-for-another-layer), as the [rules a table plays by](#rules-a-table-plays-by) do.
  Two layers of one name are a mistake, whichever of the two folders each is in.
- The book is read first, so a choice offers the layers of the book and then those of the table.
- Of the folder of a table, only its folder `rules` is read as rules. So its characters can be kept in it, as in `party` here.
  They are still given by their path, as with a rulebook: `anyrpg check tables/friday tables/friday/party`.
- A character file is of one table. Borin of Friday is a file of his own:
  Borin as the book has him is still [characters/dnd5e/fighter.yml](../characters/dnd5e/fighter.yml).
- A message names a file from the folder of the table: `rules/gauntlets.yml`,
  and `../../rules/dnd5e/races/dwarf.yml` for a file of the book.
- A table plays a book, and not another table.
- The folder of a table is kept out of the rulebook folder, which reads every file under it as rules.
- These are [mistakes](#mistakes), each said at the line of `book`:
  - a path with no folder at it;
  - the folder of another table;
  - a book that the folder of the table is inside.

## Mistakes

A mistake is reported as soon as the engine can see it: most when the rules are read, the rest when a sheet is worked out,
the choices of a character are looked at, or a character file is read.

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with ad for add in Constitution of rules/dnd5e/races/dwarf.yml -->
When the rules are read, a mistake names the file, from the rulebook folder with a `/` between folders on every machine,
and the line: `races/dwarf.yml, line 13: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.`

| The problem | What the message says after the line |
|---|---|
| A key that does not belong there | `unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.` |
| A formula with a comma inside `{ }`: write the line in its [long form](#operations) | `unknown key '2)'; expected one of: add, up_to, at_least, at_most, times, round, if.` |
| A character file in the rulebook folder: move it out | `this is a character file, not a rule file: keep it out of the rulebook folder.` |
| The file of a table in the rulebook folder: move the folder of the table out | `this is the file of a table, not a rule file: keep the table out of the rulebook folder.` |
| A key that is missing | `'name' is missing.` |
| A line of `sheet` with no operation, or two | `expected exactly one of: add, at_least, at_most, times.` |
| `up_to` next to an operation that is not `add` | `'up_to' goes only with 'add'.` |
| `round` next to an operation that is not `times` | `'round' goes only with 'times'.` |
| `round` that is not `up` or `down` | `expected up or down here.` |
| A formula that cannot be read | `'10 +' is not a valid formula.` |
| A formula that calls a function that does not exist | `'flor(Level / 2)' calls 'flor', which is no function.` |
| A formula that gives a function the wrong count of numbers | `'max(Level)' cannot be worked out: Max() takes exactly 2 arguments` |
| A formula outside a description that calls `signed` | `'signed(StrengthMod)' calls 'signed', which writes a text: it goes only in a description.` |
| A formula that gives [`has`](#whether-the-sheet-has-a-value) anything but the name of one value | `'has(Speed + 1)' calls 'has', which takes the name of one value and nothing else.` |
| A formula that reads a value no layer of the rules gives | `'10 + Dexterty' reads 'Dexterty', which no layer defines.` |
| A line whose amount or `up_to` reads the value it changes (see [Rules read each other](#rules-read-each-other)) | `'-floor(Speed / 2)' reads 'Speed', the value its line changes.` |
| Two layers with one name | `two layers are named 'Monk 1'; the other is at base.yml, line 3.` |
| A layer named like a part of another | `two layers are named 'Oath with Knight'; the other is at oath.yml, line 1.` |
| A layer named `Player` | `'Player' is the name of what the player types in, so no layer can have it.` |
| A value named `unlimited`, in `sheet` or in `counts`: a formula would read the word, never the value | `'unlimited' is the word for an endless amount, so no value can have it.` |
| A part that waits for no layer | `Oath has a part with 'Knigth', which is no layer.` |
| A layer that requires no layer, or a group | `Knight requires 'Squier', which is no layer.` |
| A line with `add`, `at_most` or `times` on a value no layer starts: most likely a typo (see [Where a value starts](#where-a-value-starts)) | `Pack Mule changes 'Lod', which no layer starts.` |
| `requires: { one_of: [] }`, a list of none | `Guild Pass requires one of an empty list.` |
| Something in `requires` that is not `one_of`, in `{ }` | `unknown key 'any_of'; expected one of: one_of.` |
| A second `one_of` in the list of `requires` | `Knight requires a second 'one_of': a list holds only one.` |
| A layer that brings no layer, or a group | `Acolyte brings 'Insigt Proficiency', which is no layer.` |
| A layer that brings itself, directly or through the layers it brings and their parts | `Knight brings 'Squire', which leads back to Knight.` |
| A choice that offers no layer and no group | `Rogue offers 'Stelth Training' for Skills, which is no layer and no group.` |
| `adds_to` a group that no choice offers, by name or through a chain of groups it is added to | `Priest 1 adds to 'Prayer Bok', which no choice offers.` |
| `adds_to` a name that is no layer and no group | `Priest 1 adds 'First Prayr' to Prayer Book, which is no layer and no group.` |
| A description with a `{` that is not closed, a `}` that was not opened, or a brace inside a formula | `'{' and '}' go in pairs around a formula.` |
| A file that ends with `---`: take the last `---` away | `a file must not end with ---.` |
| A list, or a single value, where `name: value` lines belong | `expected 'name: value' lines here.` |
| Nothing, or only spaces, where a name or a value belongs | `expected a value here.` |
| `stacks` or `once` that is not `true` or `false` | `expected true or false here.` |
| A level that is not a whole number from 1, or is written with a point, like `2.0` | `a level must be a whole number like 2, written without a point, starting from 1.` |
| One level written twice, as `1` and as `01` | `level 1 is written twice.` |
| A value that `counts` names twice | `Monk counts 'Level' twice.` |
| A `pick` written as a number that is not whole, or is written with a point, like `2.0`, or is below 1 | `'pick' must be a whole number like 2, written without a point, starting from 1.` |
| A choice written as an empty list of ways | `Mule asks for Load with no way to answer it.` |
| A choice, or one of its ways, whose `from` is an empty list | `Mule asks for Load from an empty list.` |
| Something next to `levels` that is not `name`, `counts` or `follows` | `next to 'levels' go only 'name', 'counts' and 'follows'; everything else goes inside a level.` |
| `counts` or `follows` in a layer that has no `levels` | `'counts' goes only next to 'levels'.` or `'follows' goes only next to 'levels'.` |
| `follows` and `counts` in one layer | `levels that follow a value count nothing: 'follows' and 'counts' do not go together.` |
| Levels that follow what is no value of the rules, or a formula | `Pay follows 'Rnk', which no layer defines.` |
| Something in a level that follows a value that is not `sheet` or `features` | `unknown key 'choose'; expected one of: sheet, features.` |
| The same key twice in one place | `Duplicate key Strength` |
| A text with a colon and a space in it, not in quotes: put the text in quotes | `While scanning a plain scalar value, found invalid mapping.` |
| A text that starts with `{` and goes on after the `}`, not in quotes: put the text in quotes | `While parsing a block mapping, did not find expected key.` |
| A text that is only a formula in braces, like `{Level}`, not in quotes: put it in quotes | Under `features`: `unknown key 'Level'; expected one of: text, if, once.` Under `about`: `expected a value here.` |
| A `[` or `{` still open at a line indented no more than the name it is the value of, like `name: [Base` above `sheet:`: close it, or indent that line more | `a '[' or '{' above is still open here: close it, or indent this line more.` |
| A text that starts with `!` and a tag the YAML reader cannot read, like `!<>`: put the text in quotes | `a '!' at the start of a text makes a YAML tag, and this one cannot be read: put the text in quotes.` |
| A tab in the indentation: put spaces in its place | `While scanning a mapping, found invalid tab as indentation.` or `While scanning a plain scalar, found a tab character that violate indentation.` |
| Other YAML that cannot be read | What the YAML reader says. |

A formula is looked at whole, also a branch of an `if(...)` it never takes, and wherever a file holds one:
an amount, an `if`, a check, a `pick`, a description. What it reads is checked once every file is read,
since a formula can read a value another file gives.
So are the names that parts wait for, that layers require, bring or add to a group, and that choices offer, and the values that levels follow.

When two layers have one name, the message names both places: the line of each layer's `name`.
A level is at the line of the name of its layer, so `Monk 1` of `name: Monk` with `levels` is at the line of `name: Monk`.

When a sheet is worked out:

| The problem | What the message says |
|---|---|
| A rule or a check reads a value no layer of the character gives, or only lines whose `if` is false | `Base (AC: add 10 + Shield) reads 'Shield', which nothing defines.` |
| A description, or the `if` of a feature, reads a value no layer of the character gives, or only lines whose `if` is false | `Squire (Second Wind) reads 'FighterLevel', which nothing defines.` |
| A rule gives an amount that is not a number, like `0 / 0` or `Sqrt(-1)` | `Base (Luck: add Sqrt(-1)) gives 'Luck' an amount that is not a number.` |
| A formula gives an endless amount without the word `unlimited`, like `100 / Level` at level 0 | `base.yml, line 4: '100 / Level' gives an infinite amount: an endless one is written unlimited.` |
| A value comes out as no number: two lines add `unlimited` and `-unlimited` to it | `'HorseChanges' comes out as no number: its steps add an endless amount and take one away.` |
| A rule gives a cap that is not a number | `Cracked Charm (Grit: add 1 up_to Sqrt(-1)) gives 'Grit' a cap that is not a number.` |
| Two lines round one value apart, one `up` and one `down` | `Lame Horse rounds 'Pace' down and Ferry rounds it up: a value is rounded one way.` |
| The sheet does not stop changing (see [Rules read each other](#rules-read-each-other)) | `The sheet did not settle after 20 passes. Still changing: Wits, Charm. A rule probably adds back a value it reads.` |
| A formula that puts a yes or no where a number belongs, like `Level + (Level > 2)` | `base.yml, line 12: 'Level + (Level > 2)' cannot be worked out: a yes or no stands where a number belongs.` |
| A formula that can be read but not worked out, like one that puts a text where a number belongs | `base.yml, line 12: 'Level + 'one'' cannot be worked out: The input string 'one' was not in a correct format.` |

The last two name the file and the line of the formula. The last one ends with what the formula library says.
A formula of a check, of a `pick` and of a description is reported the same way.

When the choices of a character are looked at:

| The problem | What the message says |
|---|---|
| A `pick` formula reads a value no layer of the character gives | `Cleric 1 (Spells) reads 'DomainSpells', which nothing defines.` |
| A `pick` formula gives a number that is not whole, or below 0 | `Cleric 1 asks for 0.5 Spells: the number of picks must be a whole number, starting from 0.` |

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with Hil Dwarf for Hill Dwarf -->
When a character file is read, a mistake names the file, without its folder, and the line.
With `Hil Dwarf` for `Hill Dwarf` in [characters/dnd5e/fighter.yml](../characters/dnd5e/fighter.yml): `fighter.yml, line 35: 'Hil Dwarf' is no layer.`

A character file gives the same messages as a rule file for a wrong key, a missing key, a missing value,
a file that ends with `---` and YAML that cannot be read. These are its own:

| The problem | What the message says after the line |
|---|---|
| No character in the text, or more than one | `expected one character.` |
| A name that is no layer of the rulebook | `'Hil Dwarf' is no layer.` |
| A value under `values` that no layer of the rulebook gives | `no layer defines 'Gritt'.` |
| A value that is not a number | `expected a number here.` |
| A layer that does not stack, twice under `layers` | `'Chain Mail' is already on the character, and it does not stack.` |
| An answer to a choice no layer of the character asks, or one for a copy the character does not have | `no layer of the character asks for Fighting Style of Fighter 3.` or `no layer of the character asks for Gift of Boon (2).` |
| A pick the choice can never offer, whatever the layers of the rules add to its groups | `Fighter 1 does not offer 'Chain Mail' for Fighting Style.` |
| A layer that does not stack, twice in one answer | `'Defense Fighting Style' can be picked only once for Fighting Style of Fighter 1.` |
| A pick that leads back to the layer that asked | `Mirror cannot pick 'Mirror' for Reflection: it leads back to Mirror.` |

When [the folder of a table](#the-folder-of-a-table) is read, a mistake of its file names it, `table.yml`, and the line.
The file gives the same messages as a rule file for a wrong key, a missing key, a missing value and YAML that cannot be read.
These are its own:

| The problem | What the message says after the line |
|---|---|
| Nothing in the file, or a line with `---` | `expected one table: a line 'book:' with the folder of the rulebook the table plays.` |
| A path with no folder at it. The folder is named whole | `there is no folder 'C:\Code\AnyRpg\rules\dnd5': 'book' is the path of the rulebook folder, from the folder of the table.` |
| A path no folder can have, as the null character YAML reads from `"\0"` | `this cannot be the path of a folder: 'book' is the path of the rulebook folder, from the folder of the table.` |
| The folder of another table | `'../saturday' is the folder of a table, not of a rulebook: name the book that table plays.` |
| A book that the folder of the table is inside | `this table is inside its book: keep the folder of a table out of the rulebook folder.` |

The console program prints a mistake as its message alone, with no sheet, and ends with exit code 1.
It has messages of its own. A path is named whole, as the machine writes it:

<!-- printed by: anyrpg; anyrpg courier.yml rules/couriers; anyrpg rules/couriers courier.yml Nope; anyrpg rules/courier courier.yml; anyrpg rules/couriers curier.yml; all from C:\Code\AnyRpg -->
| The problem | What it prints |
|---|---|
| A rulebook folder or a character file left out, or given in the other's place | `Usage: anyrpg <rulebook folder> <character file> [value ...]`, and under it `anyrpg check <rulebook folder> [character file or folder ...]`, `anyrpg diff <old rulebook folder> <new rulebook folder> <character file or folder ...>` and `anyrpg lsp <rulebook folder> [character file or folder ...]` |
| A value named after the file that the sheet does not have | `The sheet has no value named 'Nope'.` |
| A rulebook folder that cannot be opened | `Could not find a part of the path 'C:\Code\AnyRpg\rules\courier'.` |
| A character file that is not there, or a name Windows keeps for a device, like `CON` | `There is no file 'C:\Code\AnyRpg\curier.yml'.` |

### Checking a rulebook

`anyrpg check` prints no sheet. It reads a rulebook and says whether it has a mistake:

<!-- printed by: anyrpg check rules/couriers -->
```
The rules have no mistake.
```

After the rulebook folder go the characters to read with it: files, or folders.
A folder stands for every `.yml` and `.yaml` file in it and in its subfolders, so this reads Borin, the three who travel with him, and every monster.
Each is read as if its sheet were printed, so a mistake that shows only when a sheet is worked out is found too:

<!-- printed by: anyrpg check rules/dnd5e characters/dnd5e -->
```
The rules and 32 character files have no mistake.
```

With a mistake, it prints the message and ends with exit code 1, so a script can tell.
Each rule file says its first mistake, so two files with a typo take one run.
The mistakes of the rules are printed alone: no character can be read without the rules.

<!-- printed by: anyrpg check rules/dnd5e characters/dnd5e, with ad for add in Constitution of races/dwarf.yml and in Dexterity of races/elf.yml -->
```
races/dwarf.yml, line 13: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.
races/elf.yml, line 12: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.
```

When the rules have none, each character file says its first mistake in the same way.
A file of a folder is named by its path from the folder, with a `/` between folders, as a rule file is:

<!-- printed by: anyrpg check rules/dnd5e characters/dnd5e, with Hil Dwarf for Hill Dwarf in fighter.yml and Scimtar for Scimitar in monsters/goblin.yml -->
```
fighter.yml, line 35: 'Hil Dwarf' is no layer.
monsters/goblin.yml, line 10: 'Scimtar' is no layer.
```

<!-- printed by: anyrpg check rules/couriers courier.yml, with the lines Wits: { add: Charm } and Charm: { add: Wits } added to the sheet of Pack Mule -->
A mistake found when a sheet is worked out names no character, so the file goes before it. With the loop of
[Rules read each other](#rules-read-each-other) in the Pack Mule:
`courier.yml: The sheet did not settle after 20 passes. Still changing: Wits, Charm. A rule probably adds back a value it reads.`

**Fine print**
- A check that fails and a choice still to make are on the sheet, and are no mistakes: `check` does not print them.
- The files of a folder are read in the order of their paths, so the mistakes come in the same order on every machine.
- What rule files share, the names of layers, groups and values, is checked once each rule file can be read.
  A file that cannot be read gives no layer and no value, so every file that names one would have a mistake that is none.
  A name written wrong in another file shows in the run after.
- Only `check` goes on after a mistake of the rules: a sheet and [`diff`](#comparing-two-rulebooks) print the first, and stop.
- A file named by itself after the rulebook folder, like `courier.yml` above, is named without its folder, as its sheet names it.
- The mistake of a formula names its rule file and line, also when the character file has the same name:
  `mule.yml: mule.yml, line 4: ...` is the character `mule.yml`, then line 4 of the rule file `mule.yml`.
- A character file that cannot be opened gets what the machine says, with its path whole, and the other files are still read.
  A folder that cannot be walked ends the check with what the machine says: no file is passed over unsaid.
- A path after the rulebook folder that is no file and no folder gets `There is no file or folder`, with the path whole.
- `check` is read as the word, never as a folder: a rulebook folder named `check` is written `./check`.

### Comparing two rulebooks

`anyrpg diff` says what a change to the rules does to the characters.
It takes the rulebook as it was, the rulebook as it is now, and the characters to read with both: files or folders, as for `check`.
Here `tougher-dwarves` is a copy of `rules/dnd5e` where the Hill Dwarf gets 2 hit points a level, not 1:

<!-- printed by: anyrpg diff rules/dnd5e tougher-dwarves characters/dnd5e, where tougher-dwarves is a copy of rules/dnd5e with HP: { add: 2 * Level } in the Hill Dwarf and 2 for each 1 in its Dwarven Toughness -->
```
cleric.yml
  Values
    HP  23, was 21  races/dwarf.yml, line 37: Dwarf: Hill Dwarf add 4, was add 2
  Features
    Long Rest (Hit Dice)            changed
    Dwarven Toughness (Hill Dwarf)  changed

fighter.yml
  Values
    HP  48, was 44  races/dwarf.yml, line 37: Dwarf: Hill Dwarf add 8, was add 4
  Features
    Long Rest (Hit Dice)            changed
    Dwarven Toughness (Hill Dwarf)  changed

The other 30 character files have the same sheet as before.
```

A character whose sheet changes is named as `check` names it, with what the sheet says differently under the titles of the sheet.
A value says its number, the number it was, and why. A feature, a fact about a layer and a choice still to make say `new`, `gone` or `changed`.
A check that fails says `new`, and one that no longer fails says `gone`.

The why of a value is read from [its steps](#the-sheet-is-worked-out-from-the-layers), before and after:
- A step that gives another amount is the cause. It says the rule file and the line that write its rule, from the rulebook folder,
  then the step, and what it was: the Hill Dwarf of line 37 added 2 to the cleric, and adds 4.
- A step that reads a value that changed follows that value, and names it: with `Proficiency` starting at 3,
  the fighter says `StrengthSave  7, was 6  reads Proficiency`, and `Proficiency` itself says the line of `base.yml`.
- A step the value did not have ends with `new`, and one it no longer has with `gone`. The line of a step that is gone is of the old rulebook.
- A value that is `new` or `gone` says its steps, which are all new or all gone.
Long Rest is here because its text follows the sheet: it names the hit points. To read a text that changed, print the sheet with each rulebook.

A change can break a character file. That is a mistake the file has with the new rules alone, and it says so.
Here `stout-dwarves` is a copy of `rules/dnd5e` where the Hill Dwarf is named Stout Dwarf:

<!-- printed by: anyrpg diff rules/dnd5e stout-dwarves characters/dnd5e, where stout-dwarves is a copy of rules/dnd5e with name: Stout Dwarf for name: Hill Dwarf -->
```
With the new rules: cleric.yml, line 33: 'Hill Dwarf' is no layer.
With the new rules: fighter.yml, line 35: 'Hill Dwarf' is no layer.
The other 30 character files have the same sheet as before.

Layers no character has
  Stout Dwarf  new  races/dwarf.yml, line 32
```

A change to a layer no character has shows on no sheet. Those layers are listed after the sheets, so the change is not missed:
nobody is a Stout Dwarf, and no sheet says what one gets. Each layer says `changed`, `new` or `gone`, and where it is written.
The Hill Dwarf is gone and is not listed: the cleric and the fighter had it, and their files say what its going does.

A change can also load with no mistake and take a layer out of a choice. After the layers come the wires that are new and gone,
and what each choice offers now. Here `one-letter` is a copy of `rules/dnd5e` where the Defense Fighting Style
is in the group `Fighting Styl`, one letter short:

<!-- printed by: anyrpg diff rules/dnd5e one-letter characters/dnd5e, where one-letter is a copy of rules/dnd5e with groups: Fighting Styl in the Defense Fighting Style -->
```
With the new rules: fighter.yml, line 27: Fighter 1 does not offer 'Defense Fighting Style' for Fighting Style.
The other 31 character files have the same sheet as before.

Wires
  Defense Fighting Style  new   groups Fighting Styl
  Defense Fighting Style  gone  groups Fighting Style

What a choice offers
  Additional Fighting Style, for Champion with Fighter 10  gone  Defense Fighting Style
  Fighting Style, for Fighter 1                            gone  Defense Fighting Style
```

- A wire is what a layer writes of another layer or of a group. It is worded as a rule file words it:
  `groups Fighting Style`, `requires Squire`, `requires one of Scout, Smith`, `brings Shield`, `adds Shield to Calling`,
  and `chooses Callings from Calling` for what a choice of the layer picks from.
- A choice is named as the sheet names it, by its name and the layer that asks it. It says the layers it offers that it did not, with `new`,
  and those it no longer offers, with `gone`: the fighter's file breaks, and no other character had the style to say
  that a Champion of level 10 lost it too.
- Both lists are of the two rulebooks, whoever the characters are.

**Fine print**
- The old rulebook is any folder that holds the rules as they were: a copy made before the change, or another checkout of the repository.
- A sheet that changes is no mistake. `diff` ends with exit code 0 when every file was compared, and with 1 after a mistake.
- A mistake in a rulebook is printed alone, after `In the old rules:` or `In the new rules:`. No character can be read without the rules.
- A mistake a character file has with both rulebooks is its own, and is printed once, as `check` prints it.
  A file with a mistake is not compared, and the others still are.
- A fact is named by its layer and its name, like `Chain Mail, Weight`.
- A layer no character has is listed when the two rulebooks write it differently. A level is a layer of its own, listed at its number,
  and so is a part, listed at the name it waits for. A layer that is `gone` says its line in the old rulebook.
- A layer is compared as its file writes it, less its comments and its empty lines. One only moved in its file has not changed.
  One written another way that says the same is listed, and so is a layer for the change of a part written under it.
- A comment is what YAML reads as one, on a line of its own or after something. A line of a text that starts with `#` is a line of the text.
- Each rule file is read once: the layers, the wires and the choices are of the texts the sheets were worked out from.
- What a class writes outside its levels, like `counts`, is of no layer: a change there lists none.
- A layer only one rulebook has says no wire, and a choice only one rulebook has is not listed: its layer is new, gone or changed.
- A choice offers what a character could be offered: also what any layer of the rules [adds to its groups](#a-group-a-layer-adds-to).
- The wires and the choices are compared as the engine reads them, so a rule file written another way that says the same lists none.
  The layers of a `one_of` are said in the order of their names, and one with a comma in its name between quotes:
  `requires one of "Rider, Scout", Smith`.
- A step is told by its layer and by what it does, `add` or `at_least`. One that does what a step did before is that step.
  Of the others, the first before is the first after.
- A value whose every step is the step it was says `the same steps, in another order`. The order counts where steps have a limit:
  `add 5 up to 40` gives another number before `add 10 up to 42` than after it.
- A step keeps the amount it gave, and not its formula. A rule changed together with a value it reads says the value alone,
  and a step that is new because its `if` holds now reads like one whose rule is new.
- Two causes are said for a value, and three values it reads, with how many more there are: `and 1 more`.
- A text says no why. To see why a text changed, print the sheet with each rulebook.
- The order is not compared: a rulebook that only moves a value, a feature or an option of a choice changes no sheet here.
- A text is compared as the sheet prints it: one that only ends its lines another way has not changed.
- When the paths after the two rulebook folders hold no character file: `There is no character file to compare.`
- `diff` is read as the word, never as a folder: a rulebook folder named `diff` is written `./diff`.

### Mistakes as you type

The folder [schemas](../schemas) holds a JSON Schema for rule files, one for character files and one for the file of a table:
a description of the shape of a file, which the YAML support of an editor reads. The files themselves stay YAML.
With a schema, the editor marks a key that is no keyword as it is typed, completes the keywords,
and says what a keyword does when the mouse is over it.

[Zed](https://zed.dev) reads [.zed/settings.json](../.zed/settings.json) when it opens the repository folder, and needs nothing more:
the files under `rules` follow the first schema, and those under `characters` the second.
Of a table under `tables`, the `table.yml` follows the third, the files under its `rules` the first and those under its `party` the second.
Another editor takes the same three files, wherever it is told which schema a YAML file follows.

**Fine print**
- A schema says the shape of a file: which keywords go where, and what follows each.
  A name that is no layer, a formula that reads a value nothing gives and a pick its choice does not offer
  are found by [`check`](#checking-a-rulebook).
- A value of several words, like `Sleight of Hand`, is marked, since a name is written as one word.
  The engine reads it, and a formula reads it between square brackets.
- The schema follows the way this page writes things. Three spellings the engine reads too are marked:
  `true`, `false` or a number under `values` in quotes; a text that is only `null` or `~`, which the engine takes as that word;
  and `""` for a level or a part with nothing in it.
- A rulebook, a character or a table kept in another folder is not covered: add its folder next to those in `.zed/settings.json`.
- Nothing is marked in a copy of the repository kept under a folder whose name starts with a dot, like `.claude/worktrees`:
  the YAML support of the editor does not look into such folders.

### The mistakes the engine finds

A schema knows the shape of a file, and no more. `anyrpg lsp` is a language server: a program the editor starts and talks with,
which marks what [`check`](#checking-a-rulebook) finds, at its line, as you type it and before you save. It takes what `check` takes:

```
anyrpg lsp <rulebook folder> [character file or folder ...]
```

Misspell a value in the Hill Dwarf, `HP: { add: Levle }`, and half a second later line 37 of `races/dwarf.yml` is marked:
`'Levle' reads 'Levle', which no layer defines.` Mend it, and the mark goes.

- The first mistake of each rule file is marked, and the first of each character file, as `check` prints them.
- A mistake found when a sheet is worked out is marked on the rule it blames. It is marked once, and says whose sheet it is on:
  `cleric.yml and 3 more`, then what is wrong.
- What is checked is the text the editor has, saved or not. A file that is not open is read from the disk.
- The folders are read from the folder the editor has open.
- The rulebook folder can be [the folder of a table](#the-folder-of-a-table): `anyrpg lsp tables/friday tables/friday/party`.
  The server then reads the book of the table too: it marks a mistake in a file of the book, goes there from a name,
  lists the uses of a name in both, and a rename changes both.
  Another table that plays the same book is not read: `check` it after a rename that changed the book.

`anyrpg lsp` also goes from the name of a layer to where the layer is written. Put the cursor on `Chain Mail` in
[characters/dnd5e/fighter.yml](../characters/dnd5e/fighter.yml) and ask the editor for the definition, F12 in Zed:
it opens `equipment/armor.yml` at the line `name: Chain Mail`.

- A name goes to its layer wherever a file writes it: under `layers` and `picks` in a character file,
  under `brings`, `requires`, `from`, `with` and the like in a rule file.
- A level goes to the line of its number: `Fighter 3` to the `3:` under `levels` in `classes/fighter.yml`.
- A word that is no name of a layer goes to no layer: a keyword, a group, a choice.
- Nor does a word under `sheet`, `features`, `about` or `checks`, or under `values` in a character file, whatever it is called.
  Those write values, features, facts and checks, and none of them is a layer. `Darkvision: 0` under `sheet` in `base.yml`
  is a value: it does not go to the spell Darkvision.

It goes from the name of a value to [where the value starts](#where-a-value-starts) too. Put the cursor on `Strength`
under `values` in the same character file: F12 opens `creature.yml` at the line `Strength: 0`.

- A value is named in three kinds of place, and its name goes from each. Before the colon of a line under `sheet`,
  under `values` in a character file, and under `counts` and `follows`. In a formula: after the colon of a line under `sheet`
  or `checks`, and after `if` and `pick`. And in the braces of a text, under `features` and `about`.
  In `classes/cleric.yml`, the `ClericLevel` of `HP: 5 * ClericLevel` and the one of `{ClericLevel} or lower` go to the same line.
- It goes to the line that starts the value in the base layer: its first step, on the sheet of a character with the base layer
  and nothing else. The lines of the other layers that change the value are not listed.
- Two base layers can start a value on two lines. Then the editor is given both, and shows them for you to pick.
  The D&D rulebook has `Base` for a character and `Monster` for a monster: on `HP`, F12 offers
  `HP: ConstitutionMod * Level` in `base.yml`, for a character, and the line of `monsters/monster.yml`, for a monster.
- Which layers are base layers is read from the character files the server was started with, and from nowhere else.
- A value no base layer starts goes to every line that starts it, in whichever layer: a bare formula, an `at_least`,
  or the `counts` of a layer with levels. `ClericLevel` goes to `counts: [Level, ClericLevel, CasterLevel]` in `classes/cleric.yml`.
  `SwimSpeed`, which only some monsters have, goes to the line of each of them.
- A word of a text outside its braces goes nowhere. Neither does the name of a feature, of a fact or of a check.
- A word between quotes, single or double, is one the formula says, and no name: the `'spell'` of
  `{if(ClericSpellsPrepared == 1, 'spell', 'spells')}` in `classes/cleric.yml` goes nowhere.
  And a brace written twice is a brace of the text, as the engine reads it: `{{Level}}` holds no formula.

And it lists who uses a name. Put the cursor on `Chain Mail` in the same character file and ask the editor for the references,
Shift-Alt-F12 in Zed: it lists the 4 lines that name the armor. They are `name: Chain Mail` in `equipment/armor.yml`,
a line of `equipment/magic-items.yml`, and a line in the file of the cleric and in the file of the fighter, who both wear it.

- A use is a place F12 goes from to that name, and the list has every one: the rule files first, then the character files.
  Each use is the letters of the name, not its whole line.
- The uses of a layer are the line that writes it and the lines that name it. A level is written at its number:
  `Fighter 3` lists the `3:` of `classes/fighter.yml` with the lines that name the level.
  Asked from that `3:`, the list is the same.
- The uses of a value are the lines that start it, the lines that change it, the formulas and the braces of a text that read it,
  and the character files that enter it. On `HP` in `base.yml`, the list has the line of each class that gives hit points,
  like `HP: 5 * ClericLevel` in `classes/cleric.yml`, the `HP: { add: Level }` of the Hill Dwarf, and the texts that say `{HP}`.
- A layer and a value of one name are listed apart. `Darkvision` under `sheet` in `base.yml` lists the lines of the value,
  and not the line `name: Darkvision` of the spell.
- A word that names nothing is used by nobody: a keyword, a number, a word of a text outside its braces,
  a word a formula says between quotes. A keyword names nothing also when a layer is called as it is.
  Nor is the name of a class: its levels are the layers, each with its own uses.

And it renames a layer or a value. Put the cursor on `Chain Mail` in the same character file and ask the editor to rename,
F2 in Zed, then type `Chainmail`: the 4 lines of the list above say `Chainmail`, in the rule files and in the character files alike.

- The new name is written over the letters of each use the list has, and nothing else changes. A name between quotes stays
  between them, and a quote of the new name is written as they ask.
- The server changes no file. It tells the editor what to change in which file, and the editor does it.
- A value is renamed where it is named: the lines that start it and change it, the formulas and the braces that read it,
  and the character files that enter it. A text that says the name outside its braces keeps its words, and so does a comment.
- The check is asked first, on the files as they would be, and a rename that would leave a mistake is refused, with the mistake.
  `Hit Points` for `HP` is refused, since a formula reads a name of one word:
  `With the new name: rules/dnd5e/hit-dice.yml, line 13: 'Hit Points' is not a valid formula.`
- A name that is taken is refused: `'AC' is a value already.` A layer and a value are told apart,
  so each may take a name the other has.
- So is, for a layer, a name the files write already where layers are named: that of a group or of a choice.
  `Fighting Style` for `Chain Mail` is refused, `'Fighting Style' is a name these files write already.`:
  every choice that offers the group would offer the armor too, with no line of it changed.
- A level is not renamed, and neither is a class. `Fighter 3` is named after its class and its number, and no line writes that name.
- While a file has a mistake, nothing is renamed. The editor is told so, `Nothing is renamed while a file has a mistake:`,
  with the first one, its file and its line.

And it shows what a name is, at the mouse. Rest the mouse on `Chain Mail` in the same character file, or press Ctrl-K Ctrl-I in Zed:
the editor shows `rules/dnd5e/equipment/armor.yml`, line 186, and under it the armor as that file writes it.

- A layer is shown as its file writes it, as the editor has the file: the lines between the `---` around it,
  with the comment right above them. The first 30 lines are shown, with how many more there are.
- A level is shown as its number and the lines under it: `Fighter 3` as the `3:` of `classes/fighter.yml`.
- A value is shown as its steps on the sheet of a character, as `anyrpg` prints them when a value is named after the files.
  In a character file the sheet is that character's. On `Strength` in the file of the fighter:
  `Strength 18, on the sheet of characters/dnd5e/fighter.yml`, and under it his four steps.
  A value that sheet lacks says so, and the sheet of nobody else is shown in its place.
- In a rule file the sheet is that of the first character with a step of the value written on that line, so the line is seen at work.
  On `HP: 6 * FighterLevel` in `classes/fighter.yml` it is the fighter's, where that line is the step
  `Fighter 1  add 24  reads FighterLevel`. With no such character, it is the first with a step written in that file,
  and then the first whose sheet has the value.
- A value no character file has on its sheet says so. A sheet with a mistake is passed over.
- A word that names no layer and no value shows nothing from the server. The help on a keyword is the schema's, and is still there.

While the rules have a mistake, no name goes anywhere, nobody is listed, nothing is renamed and nothing is shown:
the line a layer or a value was on may be another now. Mend what is marked first.

**In Zed**

Zed starts a language server it does not know through an extension. The one for `anyrpg lsp` is in [editors/zed](../editors/zed):
a few lines that tell Zed which program to start. To install it:

1. Install Rust with [rustup](https://rustup.rs). Zed builds the extension with it. On Windows, Rust needs the linker of
   Visual Studio too: in Visual Studio Installer, add "Desktop development with C++".
2. Build the console program, which Zed starts: `dotnet build`.
3. Start Zed again if it was open while Rust was installed: it looks for Rust where it did when it started.
4. In Zed, run `zed: install dev extension`, and pick the folder `editors/zed`.

[.zed/settings.json](../.zed/settings.json) says the program and its folders, under `lsp`, `anyrpg`, `binary`:
the console program as `dotnet build` leaves it, the D&D rulebook and its characters. For another rulebook, change the folders there.

**Fine print**
- The server is tested as an editor talks with it. The extension has no test: it was tried by hand, in Zed 1.33 on Windows.
- If the install fails, `zed: open log` says why. `running rustc: program not found` is step 3, and
  `linker link.exe not found` is the linker of step 1.
- Zed starts the program in the folder it has open, and the settings name `anyrpg.dll` from there. If the server does not start,
  Zed keeps what it said with its language server logs.
- It marks mistakes, goes to layers and to values, lists who uses them, renames them and shows them at the mouse,
  and no more: it completes no word. The help on a keyword stays with the schema.
- At the mouse a layer is shown as text, not read as YAML: its lines are told by how far they are from the margin.
  A comment nearer the margin than a level ends the level there.
- The steps at the mouse are those of the last check, which is run half a second after the last thing typed.
- Where a file names layers, a word that is the name of a layer goes to that layer: a group or a choice called as a layer is would go to it too,
  and would be listed among its uses.
- A formula is looked at one line and one word at a time. A name with a space, which a formula reads between square brackets,
  goes nowhere from the formula. Neither does a name in braces that were opened on the line before. Neither is listed as a use.
- In a formula a number is a number, and a word before a bracket is a function, like `max(`: neither is a use of a value,
  also when a value is called as it is.
- A name is read as its line writes it. One spelled with an escape of YAML, like `\x41` for `A`, is not seen.
- It goes to a line, not to a letter of it: the editor lands on the first word of the line. A use is listed at its letters.
- The list of uses has the line that writes the name, also for an editor that asks to leave it out.
- A level is asked about from a line that names it, like `Fighter 3` in a character file, and from its own line:
  the number alone is the name of no layer, and stands for the level written there. A rename is refused from either.
- A rename changes the lines the list of uses has, and no other. A line that names the layer or the value in a way
  the server does not see would be left naming nothing: the check finds it, and the rename is refused. Such a line is
  a formula that reads the value on its second line, or the name of a part, which is built from the name of its layer,
  written whole under `picks` in a character file. That layer or that value is renamed by hand.
- A name YAML would not read back is refused too, like one that ends in a space or holds ` #`:
  `'Helm # of iron' would not be read as a name where it is written.`
  So is a name a formula would not read as one: called `2`, a value would be a number in every formula that reads it.
- The rulebook and every character are read once more for a rename, so it takes about as long as a check.
  Undoing a rename, and saving the files it changed, are the editor's.
- Every file is read again for each list. While one of them cannot be opened, nobody is listed:
  a list without that file would say less than it seems to. A character file or folder of the settings that is not there
  has no uses, as it has no mistakes.
- One server reads one rulebook, the one of the settings.
- A file another program changes is read again at the next thing you type or save in the editor.
  Until then the rules are those of the last check: a level that moved in such a file is listed at the line it was on.
- A file not saved once yet is not checked: the files are those of the disk, each with the text the editor has of it.
- `lsp` is read as the word, never as a folder: a rulebook folder named `lsp` is written `./lsp`.
- Started with no folder, it prints how to call it and ends.
