Character files and rule files are YAML: plain text, where the spaces at the start of a line count.
This page holds all the YAML they use, in seven points, with the easy mistakes and what the program prints for them.
If you know YAML, skip this page.

As in [[Getting started|Getting-started]], `anyrpg` stands for `dotnet run --project src/AnyRpg.Cli --`, typed in the `AnyRpg` folder.
The examples are lines of two small files:

- `borin.yml`, a character file. Save it in the `AnyRpg` folder, and print it with `anyrpg rules/dnd5e borin.yml`.
- `scratch.yml`, a rule file. Save it in `rules/dnd5e`, and print the sample fighter: `anyrpg rules/dnd5e characters/dnd5e/fighter.yml`.
  The program reads every rule file of `rules/dnd5e`, so a mistake in `scratch.yml` shows there.

## 1. A name and a value

`Strength: 16` is a line of YAML: a name, a colon, a space and a value. The space counts: `Strength:16` is one word, not a name and a value.
The program's messages call the name a key, and lines like this one `name: value` lines.

## 2. Two spaces further in

```yaml
values:
  Strength: 16
  Dexterity: 12
picks:
  Dwarf:
    Subrace: Hill Dwarf
```

A name with nothing after its colon holds the lines under it, two spaces further in:
`Strength` and `Dexterity` are two of the `values`, and `Subrace` belongs to `Dwarf`, which belongs to `picks`.
Indent with the space bar, never with the Tab key, which types a tab in many editors.
These six lines are only part of a character, so as they are they get `borin.yml, line 1: 'base' is missing.`
Make each of these mistakes in turn, and the program prints one line for it:

- `Dexterity` at the left edge, where it is a key of the file and no longer one of the values;
- `Dexterity` one space in, where it lines up with neither `values` nor `Strength`;
- `Dexterity` four spaces in, further than `Strength`;
- a tab in place of the two spaces before `Dexterity`;
- a tab in place of the four spaces before `Subrace`.

<!-- printed by: anyrpg rules/dnd5e borin.yml, with borin.yml the six lines above and Dexterity at the left edge; then one space before Dexterity; then four; then a tab in place of the spaces before Dexterity; then before Subrace -->
```
borin.yml, line 3: unknown key 'Dexterity'; expected one of: base, about, values, layers, picks.
borin.yml, line 3: While parsing a block mapping, did not find expected key.
borin.yml, line 3: While scanning a plain scalar value, found invalid mapping.
borin.yml, line 3: While scanning a plain scalar, found a tab character that violate indentation.
borin.yml, line 6: While scanning a mapping, found invalid tab as indentation.
```

The last four come from the YAML reader, the part of the program that reads the spaces, colons and dashes of a file.
It has words of its own: a mapping is a set of `name: value` lines, and a plain scalar is a value without quotes.

## 3. A list

```yaml
base: Base
layers:
  - Dwarf
  - Chain Mail
```

Each item is a line that starts with `- `, a dash and a space. A short list fits on one line too, in square brackets:
`layers: [Dwarf, Chain Mail]`. Without the dashes, the two lines are one text, and so one name:

<!-- printed by: anyrpg rules/dnd5e borin.yml, with borin.yml the four lines above, "  Dwarf" and "  Chain Mail" without "- " -->
```
borin.yml, line 3: 'Dwarf Chain Mail' is no layer.
```

An item can hold `name: value` lines too, as when a level of a class asks for two ability increases or one feat.
Each `from` lines up with the `pick` above it, two spaces past the dash:

```yaml
choose:
  Ability Score Improvement:
    - pick: 2
      from: Ability Increase
    - pick: 1
      from: Feat
```

A character file writes such items too, for a layer the character has twice that asks a choice:
the answers of [each copy](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#each-copy-answers-its-own-choices), one item for each.
An item with nothing in it yet is `- {}`.

## 4. The short form in `{ }`

```
  the short form              the long form
  Constitution: { add: 2 }    Constitution:
                                add: 2
```

Both say the same: the Dwarf adds 2 to `Constitution`. Inside `{ }` a comma starts the next key:
`{ add: -10, if: Strength < 13 }`, `{ add: 2, up_to: 20 }` or `{ times: 0.5, round: down }`.
So the comma of a formula like `min(DexterityMod, 2)` cuts the formula in two, and `2)` is read as a key:

```yaml
name: Bark Armor
sheet:
  ArmorBase: { at_least: 12 + min(DexterityMod, 2) }
```

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the three lines above in rules/dnd5e/scratch.yml -->
```
scratch.yml, line 3: unknown key '2)'; expected one of: add, up_to, at_least, at_most, times, round, if.
```

Put the formula in quotes, `{ at_least: "12 + min(DexterityMod, 2)" }`, or write the line in the long form.

A word in a formula needs no quotes: `{ at_least: unlimited }`, the word for an endless amount, is read as it is.
And `{ }` can hold a list in `[ ]`: `requires: { one_of: [Sorcerer 1, Warlock 1, Wizard 1] }`.

## 5. Quotes around a text

```yaml
name: Bark Armor
features:
  Rooted: "Once a day: nothing can move you."
  Bark Skin: "{signed(ConstitutionMod)} on saves against fire."
```

A text goes in quotes when it holds a colon and a space, or when it starts with `{`.
Without them, the YAML reader takes the colon for a new key, and the `{` for the short form.
Take the quotes off line 3 and run. Put them back, then take them off line 4:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the four lines above in rules/dnd5e/scratch.yml, no quotes on line 3; then none on line 4 -->
```
scratch.yml, line 3: While scanning a plain scalar value, found invalid mapping.
scratch.yml, line 4: While parsing a block mapping, did not find expected key.
```

## 6. Comments and texts of several lines

```yaml
about:
  Name: Borin Flintbeard   # the name the table knows
  Story: |
    Born in the hills.
    Left at sixteen.
```

`#` starts a comment, at the start of a line or after a space: the program skips the rest of the line.
So a `#` inside a text starts one too: `Name: Borin #2` is the name `Borin`, and `Name: "Borin #2"` keeps the `#2`.
`|` starts a text of several lines: the lines under it, two spaces further in.

## 7. Several layers in one file

```yaml
name: Bark Armor
---
name: Bark Shield
```

A line of `---` goes between two layers. Never put one at the end of the file, ready for the next layer:
it starts a layer with nothing in it. The message names the line after the last:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml, with the three lines above and a fourth, ---, in rules/dnd5e/scratch.yml -->
```
scratch.yml, line 5: a file must not end with ---.
```

Delete `scratch.yml` when you are done.

## The rest

The rule file reference says how the files of a rulebook are laid out, under [Files](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#files),
and lists every message the program prints, under [Mistakes](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#mistakes).
