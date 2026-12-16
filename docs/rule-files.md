# Rule files

The rules of a game are plain YAML files. This page holds the ideas behind them and every word a rule file can use.

| Keyword | Goes in | What it says |
|---|---|---|
| [`name`](#a-layer) | a layer | The name of the layer. |
| [`about`](#facts-about-a-layer) | a layer, a level, a part | Facts about the layer itself, like the range of a spell. They are shown, and no rule reads them. |
| [`sheet`](#values) | a layer, a level, a part | What the layer does to the values of the sheet. |
| [`add`, `at_least`, `at_most`](#operations) | a line of `sheet` | What to do to the value. |
| [`if`](#conditions) | a line of `sheet`, a feature | When the line counts, or when the character has the feature. |
| [`features`](#features) | a layer, a level, a part | What the character can do, in words. The words can hold formulas in `{ }`. |
| [`text`](#a-feature-that-holds-only-at-times) | a feature with an `if` | What the feature says. |
| [`checks`](#checks) | a layer, a level, a part | What the rules ask of the character. |
| [`requires`](#a-layer-that-requires-another) | a layer, a level, a part | The layers the character needs to have this one. |
| [`brings`](#layers-that-come-with-another) | a layer, a level, a part | The layers that come with this one. |
| [`choose`](#choices) | a layer, a level, a part | What the player picks. |
| [`pick`, `from`](#choices) | a choice, or each of its [ways](#more-than-one-way-to-answer) | How many layers, as a number or a [formula](#how-many-to-pick), and out of which. |
| [`groups`](#groups) | a layer | The groups a choice can offer the layer by. |
| [`adds_to`](#a-group-a-layer-adds-to) | a layer, a level, a part | What the layer adds to a group, for the character that has it. |
| [`stacks`](#having-the-same-layer-more-than-once) | a layer | A character can have the layer more than once: added again, or picked more than once. |
| [`with`](#parts-that-wait-for-another-layer) | a layer | Parts of the layer that wait for another layer. |
| [`levels`](#levels) | a layer | The layer is written level by level, like a class. |
| [`counts`](#levels) | a layer with `levels` | The values every level adds 1 to. |
| [`follows`](#levels-that-follow-a-value) | a layer with `levels` | The value the levels follow: nobody adds them, and each one counts once the value reaches it. |

Everything else in a rule file is a name the author picks: of a layer, a fact, a value, a feature, a check, a choice or a group.

A saved character is a file too, with five words: `base`, `about`, `values`, `layers` and `picks`.
See [Character files](#character-files).

## The idea

### A character keeps only decisions

A character keeps what the player decided: the numbers they typed in, the layers they took and the choices they made.
It also keeps what the player wrote about it, like its name: a text, which no rule reads.
A [character file](#character-files) holds exactly that.
A **layer** is anything a character can have: a race, a class level, a feat, an item.
Each layer says what it does to the sheet. A layer can be taken off again: an armor is a layer only while it is worn.

### The sheet is worked out from the layers

The **sheet** is never stored. Every time something changes it is worked out again from the layers, stacked in this order:

```
  what the player decided                                  what is worked out
  -----------------------                                  ------------------

  Base                        where every value starts
    Monk as first class       picked for the base layer
      Acrobatics Proficiency  picked for that layer
      Stealth Proficiency
  Player                      the numbers typed in        ==>  Sheet
  Dwarf                       the layers, in the order         AC 15, HP 17, Stealth 5 ...
    Hill Dwarf                the character got them,          each with the steps that made it
  Monk 1                      each followed by what
  Monk 2                      was picked for it
```

- The base layer comes first: it says where every value starts.
- The numbers the player typed in are a layer too, named `Player`, after the base layer.
  Each one adds to its value, so the base layer starts a typed-in value at 0.
- Then come the layers, in the order the character got them.
- A layer picked for a choice comes right after the layer that asked for it,
  so what the base layer asks for comes even before `Player`.
- A layer that another [brings](#layers-that-come-with-another) comes right after it too, before what was picked for it.
- A part that waits for another layer comes after that layer and what was picked for it (see [Parts](#parts-that-wait-for-another-layer)).

The order changes no number. It is the order in which the steps of a value, the features and the failed checks are listed.

### Rules read each other

The rules of all the layers are applied again and again, until a pass changes nothing.
In each pass every rule reads the sheet of the pass before.
So a rule can read any value, whichever layer changes it and wherever that layer sits in the stack:
the Monk's armor class follows Wisdom even when an item raises Wisdom later.

Three things follow:

- The first pass reads every value as 0, so a formula can divide by 0 there, or fail in another way.
  That is no mistake: a rule is judged on the finished sheet only.
- A value must not be added to itself, directly or through other values, like `HP: { add: HP }`.
  The sheet would never stop changing.
- A change moves one step along a chain of values in each pass: `B` reads `A`, `C` reads `B`, and so on,
  so a chain settles in as many passes as it has values. The engine gives up when a sheet of 30 values
  still changes in pass 31, and never before pass 20. It then names the values still changing.
  A chain of up to 999 values settles: the engine gives up at pass 1000 at the latest.

### Every number tells where it comes from

The sheet is built from steps, and it keeps them. These are the steps of `ArmorBase`
for a character with Dexterity 16, Wisdom 14 and the first level of Monk:

```
  ArmorBase   Base     at least 13    read WearingArmor, DexterityMod
              Monk 1   at least 15    read WearingArmor, WieldingShield, DexterityMod, WisdomMod
                       -----------
                       15
```

Each step names the layer, the operation, the amount and the values its rule read.
Read from top to bottom, the steps give the value.
A picked layer is named with the layer that asked for it: `Base: Monk as first class`.
A layer that another brings is named with that one: `Acolyte: Insight Proficiency`.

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

```
  about      what the layer is           shown as it is written, and no rule reads it
  sheet      what it does to a number    added up with every other layer
  features   what the character can do   shown with its formulas worked out
```

The console program prints the facts with the first feature of the layer, or alone when the layer has none:

```
  Unseen (Grey Cloak)
    Weight   1 lb
    Made of  Elven wool
    Once a day, nobody sees you for 3 minutes.
```

- A fact is a text, never a number: `Level: 3` under `about` is the text `3`, and leaves the value `Level` as it is.
  A number that a rule reads or changes goes under [`sheet`](#values).
- A fact holds no formula: `{Level}` is shown as `{Level}`. A text that follows the sheet is a [feature](#features).
- The sheet lists the facts by layer, in the order they are written, for as long as the character has the layer.
  A layer the character has twice gives them once.
- A text of several lines is written after a `|`.
- It is the `about` of a [character file](#character-files), said of a layer.

## Values

Each line under `sheet` names a value and says what to do to it. A layer names a value only once.

Write a name as one word, of letters, digits and `_`, that does not start with a digit: `SleightOfHand`, not `Sleight of Hand`.
A formula reads such a name as it is. The engine takes any other name too, but a formula reads it only between square brackets:
`[Sleight of Hand] + 1`.
Case counts: `dexterity` is not `Dexterity`.

### Where a value starts

A bare formula is short for `add`, and it is how the base layer says where a value starts:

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
  A formula reads           When the rules are read         When a sheet is worked out
  ------------------------  ------------------------------  ----------------------------------
  Dexterty                  refused, with its file          -
  no layer gives it         and its line

  Shield                    fine: a layer of the            refused, if the character
  only Buckler gives it     rules gives it                  has no Buckler
```

- When the rules are read, the layers of every file count. A name none of them gives is most likely a typo.
- A number the player types in does not count. It adds to where the value starts,
  so a score the player types in needs its line in a layer too, like `Constitution: 0`.
  A [character file](#character-files) that types in a value no layer gives is refused, as most likely a typo:
  no formula of the rule files could read it. A value typed in for a rule written in C#, or only to be shown,
  needs its line in a layer too, like `Luck: 0`.
- When a sheet is worked out, only the layers of the character count, and of their lines only those whose [`if`](#conditions) holds.
  When a rule reads a value that only some layers give, or only lines with an `if`, start the value at 0 in the base layer.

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

## Operations

| Operation | What it does |
|---|---|
| `add` | Adds the amount. |
| `at_least` | Raises the value to the amount, if it is lower. |
| `at_most` | Lowers the value to the amount, if it is higher. |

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
first everything that adds, then `at_least`, then `at_most`. A line has exactly one operation.
Every value starts from 0 before its first step, so a value that only `at_least` gives is never below 0.

```
  Strength   15 --add 2--> 17 --at_least 21--> 21 --at_most 20--> 20
```

A formula with a comma, like `min(DexterityMod, 2)`, cannot go inside `{ }` as it is: there a comma starts the next key.
Write the line in its long form:

```yaml
name: Hide Armor
sheet:
  ArmorBase:
    at_least: 12 + min(DexterityMod, 2)
```

Or put the formula in quotes: `ArmorBase: { at_least: "12 + min(DexterityMod, 2)" }`.

## Conditions

Any line of `sheet` can have an `if`. The line counts only while the formula is true:

```yaml
name: Chain Mail
sheet:
  Speed: { add: -10, if: Strength < 13 and SlowedByHeavyArmor == 1 }
```

A condition can compare with `== != < <= > >=` and join with `and`, `or`, `not`.

A feature can have an `if` too: see [A feature that holds only at times](#a-feature-that-holds-only-at-times).

- While the `if` is false, the line gives nothing, not even 0. A value that only lines with an `if` give is then not on the sheet,
  and a formula that reads it is an error, as one that reads a value no layer gives: start the value at 0 in the base layer.
- The amount is worked out only while the `if` holds. A mistake in it, like a text where a number belongs, shows only then.

## Features

What the character can do that is not a number, as `Name: description`.
The sheet lists them with the layer that gave each one.

```yaml
features:
  Flurry of Blows: After the Attack action, spend 1 ki point to make two unarmed strikes as a bonus action.
```

A description can hold [formulas](#formulas) in braces. Each one is worked out on the finished sheet and written in its place:

```yaml
features:
  Second Wind: As a bonus action, regain 1d10 + {FighterLevel} hit points.
  Slow Fall: Use your reaction to reduce falling damage by {5 * MonkLevel}.
  Standing: "{if(Honor > 0, 'Trusted', 'Watched')} by the guild."
```

```
  what the file says                    the sheet, at Fighter level 4
  regain 1d10 + {FighterLevel} ...  ==> regain 1d10 + 4 ...
```

- A formula can give a word, written between `'`, as the last one does. The rules still read the number, `Honor`:
  no rule reads a description.
- A description is worked out last, like a [check](#checks): it reads the finished numbers and changes none of them.
- A number is written as it is, `4` or `0.5`. Round it in the formula where the text wants it whole: `{floor(Level / 2)}`.
- To show a brace, write it twice: `Costs {{2}} coins.` shows `Costs {2} coins.`
  Any other `{` and `}` go in pairs around a formula.
- Put the description in quotes when it holds a colon followed by a space, or when it starts with `{`.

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

- The sheet lists the feature only while the `if` is true. The number and the words then say the same:
  give the feature the `if` of the line of `sheet` it speaks of.
- The `if` is judged last, on the finished sheet, like the description. It reads the numbers and changes none.
- `text` is a description like any other: it can hold formulas in braces.
  It is not worked out while the feature is left out.
- `text` is always written in the long form. The `if` can be left out, and the feature then always holds.
- No rule can read whether a feature is listed. When a number depends on the same thing, it says so with its own `if`.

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
all the same. It lists the checks that do not hold, each with the layer that asks it:

```
  Player   Strength 22
  Base     asks "Strength is at most 20"   ==>   Sheet
                                                 Strength 22
                                                 failed checks:
                                                   Base: Strength is at most 20
```

The checks of the base layer hold for every character. Any other layer asks its checks only while it is on the character,
so what is about one class sits in that class:

```yaml
name: Monk
levels:
  1:
    sheet:
      Classes: 1
    checks:
      Monk with another class needs Dexterity 13 and Wisdom 13:
        Classes <= 1 or (Dexterity >= 13 and Wisdom >= 13)
```

- A check reads the finished sheet and changes none of its numbers.
- A check that reads a value no layer gives is an error, like any other formula.
- A layer that stacks and is on the character twice asks its checks once.
- `Classes` is a value like any other, not a word of the engine: in the D&D rules each class adds 1 to it at its first level.
- A layer without a layer it [requires](#a-layer-that-requires-another) is listed with the checks that fail too.

## A layer that requires another

A layer can name the layers a character needs to have it, with `requires`: one name, or a list.
It goes in a layer, in a level and in a part.

```yaml
name: Knight
requires: Squire            # or a list: [Squire, Oath]
```

Like a check, it stops nothing: a character can have the Knight without the Squire, and the sheet is worked out
all the same. It lists the missing layer with the checks that fail, with the layer that requires it:

```
  the character      the rule file says           the sheet

  Knight             Knight requires Squire  ==>  failed checks:
                                                    Knight: Requires Squire

  Knight, Squire     Knight requires Squire  ==>  no failed check
```

`with` says something else. A part waits for another layer: it adds what it holds once that layer is there,
and says nothing while it is not. `requires` says the layer is wrong without the other one.

- A required layer counts however it is on the character: as the base layer, added by the player,
  picked for a choice, or brought by another layer.
- The order does not matter: the Knight can come before the Squire.
- Nothing is refused. A requirement can break later, when a layer is taken off or a choice is answered again,
  so the sheet says what is wrong, and a saved character always loads.
- The names are names of layers: no group, no formula. One that is no layer is an error when the rules are read.
- A layer that stacks and is on the character twice is listed once.
- A missing layer is listed after the checks that are formulas, in the order of the stack.
- A requirement on a number, like Strength 13, stays a check.

## Choices

A layer can ask the player to pick other layers. An option is just the name of a layer,
so choosing means "add one of these layers to the character".

```yaml
name: Monk as first class
choose:
  Skills:
    pick: 2
    from: [Acrobatics Proficiency, Athletics Proficiency, History Proficiency,
           Insight Proficiency, Religion Proficiency, Stealth Proficiency]
```

This is what the Monk gives as the class a character starts with: see [What only the first class gives](#what-only-the-first-class-gives).

| Key | What it holds |
|---|---|
| `pick` | How many layers to pick: a number, or a formula. Always written, even when it is 1. |
| `from` | What is on offer: one name or a list of names. |

A choice that can be answered in more than one way is a list of them, each with its `pick` and `from`:
see [More than one way to answer](#more-than-one-way-to-answer).

A name in `from` is a layer, or a whole group of layers:

```
  Monk as first class
    |
    +-- choose "Skills", pick 2, from:
          |
          +-- "Stealth Proficiency"  -->  the layer with that name
          +-- "Skill Proficiency"    -->  every layer in that group
```

The picked layers join the character right after the layer that asked.
In the steps of a value a picked layer is shown with the layer that asked for it: `Monk 4: Dexterity +1`.

- The player must pick exactly as many layers as the choice asks now, all on offer, and each only once unless it stacks (see below).
  A choice of several ways takes an answer that fits one of them whole.
- A picked layer can ask a choice of its own, like a feat that grants a skill.
- A pick may not lead back to the layer that asked for it, directly or through the layers it picked.
- A choice left open stops nothing: the sheet is worked out without it.
- A name in `from` that is no layer, no group and no group a layer [adds to](#a-group-a-layer-adds-to)
  is an error when the rules are read.

### Groups

A layer joins a group with `groups`, which takes one name or a list:

```yaml
name: Acrobatics Proficiency
groups: Skill Proficiency
sheet:
  AcrobaticsProficiency: { at_least: 1 }
```

```yaml
name: Fire Bolt
groups: [Wizard Spell, Sorcerer Spell]
```

So `from: Skill Proficiency` offers every skill without listing them, and a new layer joins every choice
that names its group, without touching the layers that ask.

### A group a layer adds to

A group can also grow with the character. `adds_to` names a group, and what the layer puts in it:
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

- A group that only `adds_to` fills is a group all the same: `from` can name it.
- Any layer can add: a level, a picked layer, a part. The patron a warlock picks adds its spells to the warlock spell list:

  ```yaml
  name: The Fiend
  groups: Otherworldly Patron
  with:
    Warlock 1:
      adds_to:
        Warlock Spell List: [Burning Hands, Command]
  ```

- What a layer adds can be a group that another layer adds to in turn.
- What the answer to a choice brought in adds nothing to that choice: a pick cannot put itself, or another pick of the same answer, on offer.
  The choice offers what it would offer without its answer. A saved answer that counts on such a pick is read, and its choice is open.
- When the layer that added it goes, a pick that only it offered no longer fits: the choice is open again,
  and the pick stays on the character until the player answers again, as with any [answer that no longer fits](#how-many-to-pick).
- Adding to a group that no choice offers is an error when the rules are read: most likely a typo in its name.
  So is a name added that is no layer and no group.
  A group added to a group that a choice offers is offered too, and so on, along a chain of `adds_to` that ends in a `from`.
  A group added only to itself, or two groups added only to each other, are offered by no choice.

### How many to pick

`pick` can be a formula. It reads the values of the sheet, like any other formula:

```yaml
name: Cleric
counts: [Level, ClericLevel]
levels:
  1:
    choose:
      Prepared Spells:
        pick: max(1, ClericLevel + WisdomMod)
        from: Cleric Spell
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

A layer that another layer brings is not refused: see [Layers that come with another](#layers-that-come-with-another).
Nor is an answer that a [character file](#character-files) keeps, or that comes back with a layer taken off and added again (see below).
Then every choice that holds the layer is open, and until the player answers again the sheet has the layer twice:
once for each way it came.

A layer the character can have more than once says so itself, with `stacks`.
It can be added again, and picked twice or as many times as a choice has picks:

```yaml
name: Strength +1
groups: Ability Increase
stacks: true
sheet:
  Strength: { add: 1 }
```

The choice stays as it is. With six such layers, one per ability, this is an ability score improvement:
+2 to one ability is the same layer twice, +1 to two abilities is two layers.

```yaml
choose:
  Ability Score Improvement:
    pick: 2
    from: Ability Increase
```

A layer that does not stack goes to one choice only. The Champion's second fighting style
cannot be the one the Fighter took at level 1:

```
  Fighter 1                  Fighting Style              Defense Fighting Style
  Champion with Fighter 10   Additional Fighting Style   Defense Fighting Style   refused
```

- Answering the same choice again is fine: the new answer replaces the old one and lets go of what it held.
- A layer that stacks can go to as many choices as ask for it, and be added as often as the player likes.
  How many are too many is a rule of the game: a check counts them (see [Flags and counts](#flags-and-counts)).
- Answers are kept for a layer that is taken off. One can come back holding a layer the character got
  another way in the meantime. Then every choice that holds the layer is open again,
  and the player says which one changes, or takes off the layer that was added.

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

So one choice takes three small things or one big one, and refuses a big one with a small one.
The player is told the ways: `For Load, Mule asks for 3 of Gear or 1 of Tent, not Tent and Rope.`
Each way is named as the rule file writes it, without what the layers add to its groups,
and the names of a way of more than one are in brackets: `3 of [Gear, Rope] or 1 of Tent`.

- A choice of one way is written as always, without the list. A list of one way is the same choice.
- Each way has its own `pick`, a number or a formula, and its own `from`. Each `pick` follows the sheet on its own.
- A layer can be on offer in two ways. It is one option of the choice all the same.
- What a choice of one way refuses, a choice of several refuses too: a layer it does not offer,
  and one that does not stack picked twice or held by another choice.
- A [character file](#character-files) keeps the picks, not the way. An answer that mixes two ways, or no longer fits its way,
  is read as it is, and its choice is open.
- The console program prints every way, and a way after the first starts with `or`:

```
  Load, for Mule: pick 3 of
    Rope
    Lamp
  or pick 1 of
    Tent
```

## Layers that come with another

A layer can bring other layers, with `brings`: one name, or a list. It goes in a layer, in a level and in a part.

```yaml
name: Acolyte
brings: [Insight Proficiency, Religion Proficiency]
```

The brought layers are on the character as long as the layer is, right after it. The player answers nothing:
it is what a choice would be with nothing to choose.

```
  the character      the stack                     the steps of InsightProficiency

  Acolyte       ==>  Acolyte                       Base                           add 0
                       Insight Proficiency         Acolyte: Insight Proficiency   at least 1
                       Religion Proficiency
```

`requires` says something else: the layer is wrong without the other one, and the player has to get it.
`brings` puts the other one there.

A character is still meant to have a layer once. The player cannot give a brought layer back, so nothing is refused
where only a brought layer could change. A choice can change, so it does:

```
  brought by two layers       Elf and Sailor bring Perception           once, with the first that brings it
  brought and added           Sailor, and Perception added by hand      once, as the layer the player added
  brought, then picked        Acolyte, then Skills: Insight             the pick is refused
  picked, then brought        Skills: Insight, then Acolyte             the choice is open again, and
                                                                        Insight counts twice until it is answered
```

- A brought layer comes right after the layer that brings it, before what was picked for that layer.
  The steps of a value show it with the layer that brought it: `Acolyte: Insight Proficiency`.
- A brought layer is a layer like any other. It can ask a choice and bring layers of its own,
  a part can wait for it, and it counts for a layer that requires it.
- A layer that does not stack and that two layers bring comes with the first of them in the stack.
  One the player added is not brought at all. Take the first layer off, and it comes with the next one.
- A [part](#parts-that-wait-for-another-layer) brings such a layer only while the character has it no other way.
  When a layer that is no part brings it too, or the player added or picked it, it stays where that puts it,
  wherever the part comes: the order of the layers changes no number.
- A choice cannot pick a layer that came with another: the player picks something else.
  When the layer that brings it comes later, the answer no longer fits and the choice is open again.
  The pick stays on the sheet until the player answers again, as for any answer that no longer fits:
  until then the layer counts twice, once as the pick and once as brought.
- A layer that stacks is brought every time: `brings: [Coin, Coin]` is two coins, on top of those the character has.
- The names are names of layers: no group, no formula. One that is no layer is an error when the rules are read.
- A layer cannot bring itself, directly or through the layers it brings: that is an error when the rules are read.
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

This is how a subclass is written: the Monk asks for its tradition once, at level 3,
and the tradition grows as the Monk gains levels.

- A part holds `about`, `sheet`, `features`, `checks`, `choose`, `requires`, `brings` and `adds_to`, like a level of a class.
- A part joins after the layer it waits for and what was picked for that layer.
  It shows in the steps of a value as `Way of the Open Hand with Monk 6`, a name no layer can have.
- A part joins after the first copy of the layer it waits for, and not again after the next copy of a layer that
  [stacks](#having-the-same-layer-more-than-once): a `Purse` with a part for `Coin` gives it once to a character with two coins.
  A layer that stacks and is on the character twice has each of its parts twice, as it has its sheet twice.
- A part waits for a layer, not for a number. "From character level 5" is still an `if` on a line of the sheet.
- A part waits for a layer the player added, or picked for the choice of a layer, or that one of those brings.
  It does not wait for another part, nor for a layer that a part brings or that was picked for the choice of a part.
- A layer that a part brings, or that was picked for the choice of a part, comes with its own choices,
  but with none of its own parts.
- A part that names no layer is an error when the rules are read.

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
  and a character with `Monk 1` and `Monk 3` then fails `Monk 3: Requires Monk 2`.
  The D&D rules write it in every level from 2. A level they skip is written with only that line.

## Levels that follow a value

Some tables are read by a number, not climbed one level at a time: the pay of a guild by rank,
the spell slots of D&D by the levels of every class that casts. `follows` names the value.
Nobody adds such levels: each one counts once the value has reached it.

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

- The file gives a layer named after it, `Pay`, which [brings](#layers-that-come-with-another) one layer
  for each level written: `Pay 1`, `Pay 3`. A level the file skips is no layer.
- A character gets the levels by having `Pay`. Here the base layer brings it, so every character has it.
- A level holds `sheet` and `features`, and nothing else: nobody takes such a level, so it asks, requires and brings nothing.
- A line or a feature with an `if` of its own counts while both hold: the value at the level, and its own.
  Its own is asked only once the value is there, so it can read what the level gives.
  A message names the line and its `if` as the file writes them, at their own line: the wait for the value is written nowhere.
- `follows` takes the name of one value, not a formula. To follow half of a value, give the half a name in a `sheet`.
- The value has to be on the sheet of every character that has the layer, like any value a rule reads.
  Start it at 0 in the base layer, or let the layers that count it bring the layer:
  in the D&D rules the first level of a class that casts brings `Spell Slots`, so who casts no spells has no line of it.
- `follows` and `counts` do not go together: levels that follow a value count nothing.
- Only what a level holds waits for the value. The level itself is on the character with `Pay`, whatever the rank:
  a part that waits for `Pay 3`, or a layer that requires it, does not wait for rank 3. Write an `if` on the value there.
- The steps of a value name the level after the layers it came with: `Base: Pay: Pay 3`.

## Patterns

Some rules have no keyword of their own. They are said with the keywords above.

### Replacing a formula

Some things do not add to a number: they are another way to work it out. An armor replaces `10 + DexterityMod`.
There is no operation for that. Give the number a value of its own, and let every way to work it out
raise that value with `at_least`. A way that does not always apply says when, with an `if`.
The best one that applies wins.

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
  Base         at_least  10 + DexterityMod              while no armor is worn
  Monk 1       at_least  10 + DexterityMod + WisdomMod  while no armor is worn and no shield is held
  Chain Mail   at_least  16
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

Three rings make `Rings` 3, and the sheet lists `Silver Ring: One ring on each hand` once.
Without `stacks` no check is needed: the second ring is refused.
The D&D rules count classes this way, in `Classes`: each class is a layer of its own.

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
---
name: Monk
counts: [Level, MonkLevel]
levels:
  1:
    sheet:
      HP: 5 * MonkLevel
```

```
  the player decided              what joins

  First Class: Monk     ------>   Monk as first class      HP 3, the saves, the skills
  Monk 1                ------>   Monk 1                   HP 5 * MonkLevel
  Monk 2                ------>   Monk 2
  Fighter 1             ------>   Fighter 1                HP 6 * FighterLevel
                                  (Fighter as first class is not picked)
```

- The first class is what the player says it is. The engine does not work it out from the order of the levels.
- [`requires`](#a-layer-that-requires-another) tells when the picked class has no first level on the character:
  `Monk as first class: Requires Monk 1`.
- The choice picks one first class. Another one can still be added to the character without being picked,
  so the D&D rules count the first classes in a value and check that there is no more than one.
- In the steps of a value the layer shows with the layer that asked for it: `Base: Monk as first class`.
- A game where a character has one class needs none of this: everything goes in level 1.

### Rules a table plays by

A layer can hold nothing but checks. That is how a table says the rules it plays by:
a game where a character has one class adds this layer to its characters, or writes the check in its base layer.

```yaml
name: One Class Only
checks:
  One class only: Classes <= 1
```

## Files

- A rulebook is a folder. Every `.yml` and `.yaml` file in it is read, subfolders included.
- A file holds one layer or several, separated by a line with `---`.
  A file must not end with `---`: the empty layer after it is a mistake.
- `#` starts a comment, at the start of a line or after a space.
- A layer can name layers of any other file.
- A number is written the same on every machine: `1.5`, with a point.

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
```

| Keyword | What it holds |
|---|---|
| `base` | The name of the base layer. Always written. |
| `about` | What the player wrote about the character, as `name: text`: its name, its story. The player picks the names. |
| `values` | The numbers the player typed in, by the name of the value. |
| `layers` | The layers the character got, in the order it got them. A layer that stacks is written once for each time the character has it. A layer picked for a choice is not here: it is under `picks`. A layer that another brings is not in the file at all. |
| `picks` | The answers to choices: the layer that asks, then the name of the choice, then the layer picked or a list of them. |

The sheet is not in the file. Reading the file works the sheet out again, with the rules as they are then:
change a rule, and every saved character follows.

- A text under `about` is kept and shown, and no rule reads it: the sheet is the same with it or without it.
  What a rule depends on is a number under `values` or a [choice](#choices), which offers a list and refuses a name it does not have.
- A text is never a number: `Age: 42` under `about` is the text `42`. A text of several lines is written after a `|`.
- The layer that asks is written as its choices name it: `Fighter 1`, or `Champion with Fighter 10` for a part.
- The answers can come in any order. The answer to a choice of a picked layer waits for the pick that brings the choice.
- An answer that no longer fits is read as it is, and its choice is open.
  So a character saved right after a new level, before the player answered again, still loads.
  So does a pick its choice does not offer now, since the layer that [adds it](#a-group-a-layer-adds-to) is gone.
  An answer that picks a layer the file also has under `layers` is read the same way, unless the layer stacks.
  So is one that picks a layer another layer brings.
- A name the rulebook does not have, a value no layer gives, an answer to a choice no layer of the character asks,
  and a pick its choice can never take, whatever the layers of the rules add to its groups, are mistakes: see [Mistakes](#mistakes).
- An answer kept for a layer that was taken off is not written.
- A character file is not a rule file. Keep it out of the rulebook folder, where every `.yml` and `.yaml` file is read as rules.

## Mistakes

A mistake is reported as soon as the engine can see it: most when the rules are read, the rest when a sheet is worked out,
the choices of a character are looked at, or a character file is read.

When the rules are read, a mistake in a file names the file, from the rulebook folder, and the line.
A `/` parts the folders on every machine:

```
races/dwarf.yml, line 3: unknown key 'ad'; expected one of: add, at_least, at_most, if.
```

| The problem | What the message says after the line |
|---|---|
| A key that does not belong there | `unknown key 'ad'; expected one of: add, at_least, at_most, if.` |
| A key that is missing | `'name' is missing.` |
| A line of `sheet` with no operation, or two | `expected exactly one of: add, at_least, at_most.` |
| A formula that cannot be read | `'10 +' is not a valid formula.` |
| A formula that calls a function that does not exist | `'flor(Level / 2)' calls 'flor', which is no function.` |
| A formula that gives a function the wrong count of numbers | `'max(Level)' cannot be worked out: Max() takes exactly 2 arguments` |
| A formula outside a description that calls `signed` | `'signed(StrengthMod)' calls 'signed', which writes a text: it goes only in a description.` |
| A formula that reads a value no layer of the rules gives | `'10 + Dexterty' reads 'Dexterty', which no layer defines.` |
| Two layers with one name | `two layers are named 'Monk 1'; the other is at monk.yml, line 1.` |
| A layer named like a part of another | `two layers are named 'Oath with Knight'; the other is at oath.yml, line 1.` |
| A layer named `Player` | `'Player' is the name of what the player types in, so no layer can have it.` |
| A part that waits for no layer | `Oath has a part with 'Knigth', which is no layer.` |
| A layer that requires no layer, or a group | `Knight requires 'Squier', which is no layer.` |
| A layer that brings no layer, or a group | `Acolyte brings 'Insigt Proficiency', which is no layer.` |
| A layer that brings itself, directly or through the layers it brings | `Knight brings 'Squire', which leads back to Knight.` |
| A choice that offers no layer and no group | `Rogue offers 'Stelth Training' for Skills, which is no layer and no group.` |
| `adds_to` a group that no choice offers, by name or through a chain of groups it is added to | `Priest 1 adds to 'Prayer Bok', which no choice offers.` |
| `adds_to` a name that is no layer and no group | `Priest 1 adds 'First Prayr' to Prayer Book, which is no layer and no group.` |
| A description with a `{` that is not closed, a `}` that was not opened, or a brace inside a formula | `'{' and '}' go in pairs around a formula.` |
| A list, or a single value, where `name: value` lines belong | `expected 'name: value' lines here.` |
| A file that ends with `---` | `a file must not end with ---.` |
| A [character file](#character-files) in the rulebook folder: it writes `base`, and only the words of a character file | `this is a character file, not a rule file: keep it out of the rulebook folder.` |
| Nothing, or only spaces, where a name or a value belongs | `expected a value here.` |
| `stacks` that is not `true` or `false` | `expected true or false here.` |
| A level that is not a whole number from 1, or is written with a point, like `2.0` | `a level must be a whole number like 2, written without a point, starting from 1.` |
| One level written twice, as `1` and as `01` | `level 1 is written twice.` |
| A value that `counts` names twice | `Monk counts 'Level' twice.` |
| A `pick` written as a number that is not whole, or is written with a point, like `2.0`, or is below 1 | `'pick' must be a whole number like 2, written without a point, starting from 1.` |
| A choice written as an empty list of ways | `Mule asks for Load with no way to answer it.` |
| Something next to `levels` that is not `name`, `counts` or `follows` | `next to 'levels' go only 'name', 'counts' and 'follows'; everything else goes inside a level.` |
| `counts` or `follows` in a layer that has no `levels` | `'counts' goes only next to 'levels'.` |
| `follows` and `counts` in one layer | `levels that follow a value count nothing: 'follows' and 'counts' do not go together.` |
| Levels that follow what is no value of the rules, or a formula | `Pay follows 'Rnk', which no layer defines.` |
| Something in a level that follows a value that is not `sheet` or `features` | `unknown key 'choose'; expected one of: sheet, features.` |
| The same key twice in one place | `Duplicate key Strength` |
| A `[` or `{` that is not closed before a line indented less than it, like `name: [Base` and then `sheet:` | `a '[' or '{' above is not closed before this line.` |
| A tab in the indentation, at the line of the tab | What the YAML reader says, like `While scanning a mapping, found invalid tab as indentation.` |
| YAML that cannot be read | What the YAML reader says. |

A formula is looked at whole, also a branch of an `if(...)` it never takes, and wherever a file holds one:
an amount, an `if`, a check, a `pick`, a description. What it reads is checked once every file is read,
since a formula can read a value another file gives.
So are the names a part waits for, a layer requires, brings or adds to a group and a choice offers, and the value that levels follow.

When two layers have one name, the message names both places: the line of each layer's `name`.
A level is at the line of the name of its layer, so `Monk 1` of `name: Monk` with `levels` is at the line of `name: Monk`.

When a sheet is worked out:

| The problem | What the message says |
|---|---|
| A rule or a check reads a value no layer of the character gives, or only lines whose `if` is false | `Base (AC: add 10 + Shield) reads 'Shield', which nothing defines.` |
| A description, or the `if` of a feature, reads a value no layer of the character gives, or only lines whose `if` is false | `Squire (Second Wind) reads 'FighterLevel', which nothing defines.` |
| A rule gives an amount that is not a number, like `0 / 0` or `Sqrt(-1)` | `Base (Luck: add Sqrt(-1)) gives 'Luck' an amount that is not a number.` |
| A rule gives an infinite amount, like `1 / 0` | `Base (Share: add 100 / Level) gives 'Share' an infinite amount.` |
| The sheet does not stop changing | `The sheet did not settle after 31 passes. Still changing: HP. A rule probably adds back a value it reads.` |
| A formula that can be read but not worked out, like one that puts a text where a number belongs | `base.yml, line 12: 'Level + 'one'' cannot be worked out: The input string 'one' was not in a correct format.` |

The last one names the file and the line of the formula, and ends with what the formula library says.
A formula of a check, of a `pick` and of a description is reported the same way.

When the choices of a character are looked at:

| The problem | What the message says |
|---|---|
| A `pick` formula reads a value no layer of the character gives | `Cleric 1 (Prepared Spells) reads 'DomainSpells', which nothing defines.` |
| A `pick` formula gives a number that is not whole, or below 0 | `Cleric 1 asks for 0.5 Prepared Spells: the number of picks must be a whole number, starting from 0.` |

When a character file is read, a mistake names the file, without its folder, and the line:

```
fighter.yml, line 9: 'Hil Dwarf' is no layer.
```

The messages of a rule file for a wrong key, a missing key, a missing value, a file that ends with `---`
and YAML that cannot be read are the same here. These are its own:

| The problem | What the message says after the line |
|---|---|
| No character in the text, or more than one | `expected one character.` |
| A name that is no layer of the rulebook | `'Hil Dwarf' is no layer.` |
| A value under `values` that no layer of the rulebook gives | `no layer defines 'Gritt'.` |
| A value that is not a number | `expected a number here.` |
| A layer that does not stack, twice under `layers` | `'Chain Mail' is already on the character, and it does not stack.` |
| An answer to a choice no layer of the character asks | `no layer of the character asks for Fighting Style of Fighter 3.` |
| A pick the choice can never offer, whatever the layers of the rules add to its groups | `Fighter 1 does not offer 'Chain Mail' for Fighting Style.` |
| A layer that does not stack, twice in one answer | `'Defense Fighting Style' can be picked only once for Fighting Style of Fighter 1.` |
| A pick that leads back to the layer that asked | `Mirror cannot pick 'Mirror' for Reflection: it leads back to Mirror.` |
