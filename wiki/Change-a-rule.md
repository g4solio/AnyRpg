The rules of D&D are the `.yml` files in `rules/dnd5e` and its subfolders. To change a rule, edit its file and print the sheet again:
every number that depends on it follows.

This page does that to the sample fighter, a dwarf. First it gives a race a trait, in the book itself.
Then it makes a table that plays the book, with a subrace, a magic item and house rules of its own, and the book is left as it ships.
As in [[Getting started|Getting-started]], `anyrpg` stands for `dotnet run --project src/AnyRpg.Cli --`.
Each printout is of the fighter as it ships, or of the copy this page makes of it, with the changes of this page made so far.
If you changed the fighter in Getting started, take those changes out first.
If YAML is new to you, read [[The YAML you need|The-YAML-you-need]] first.

## Give a race a trait

Say the dwarves of your table react fast: +1 to initiative. Open `rules/dnd5e/races/dwarf.yml` in a text editor.
Under `sheet`, the layer `Dwarf` lists what a dwarf does to the numbers. Add the line marked `# new` at the end of that list:

<!-- copied from: rules/dnd5e/races/dwarf.yml, with the new line -->
```yaml
sheet:
  Races: 1
  Constitution: { add: 2 }
  Speed: { add: 25 }
  Darkvision: { at_least: 60 }
  SlowedByHeavyArmor: { at_most: 0 }
  Initiative: { add: 1 }               # new
```

So that the sheet says it in words too, add a line at the end of its `features`, just above the line `---`, indented like the others:

```yaml
  Stout Heart: You add 1 to your initiative.
```

Print the sheet again. Under `Values`, `Initiative` goes from 1 to 2, and `Stout Heart (Dwarf)` joins the features.
Add `Initiative` at the end of the command to see where the 2 comes from:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/fighter.yml Initiative, with Initiative and Stout Heart added to races/dwarf.yml -->
```
Initiative 2
  Base: Creature  add 1  reads DexterityMod
  Dwarf           add 1
```

`Creature`, which the base layer brings, gives the Dexterity modifier, 1, and the dwarf adds 1.
A line of `sheet` must use the name the rules use: `Initiative`, not `Init`. `Values` holds every name, and
[How the values are named](https://github.com/g4solio/AnyRpg/blob/main/rules/dnd5e/README.md#how-the-values-are-named)
in the D&D README says what each one is.

## Make a table

The trait is in the book now: every table that plays `rules/dnd5e` has it.
What only your table plays goes in a folder of its own, and no file of the book is touched.
Make a folder `tables/ours`, and in it a file `table.yml`:

```yaml
# Our table plays the D&D rules, with the rules of its own in its folder rules.
book: ../../rules/dnd5e
```

`book` is the path of the rulebook folder, from the folder of the table.
Next to the file, make a folder `party` for the characters of the table,
and copy `characters/dnd5e/fighter.yml` into it as `borin.yml`: Borin Flintbeard, as your table plays him.

```
tables/ours/
  table.yml        names the book
  rules/           the rules of the table: you make it in the next step
  party/
    borin.yml      a copy of the sample fighter
```

From here on, a command names the table where it named the rulebook, and Borin where it named the fighter:
`anyrpg tables/ours tables/ours/party/borin.yml`.

<!-- printed by: anyrpg tables/ours tables/ours/party/borin.yml Initiative, with tables/ours/table.yml made and fighter.yml copied to its party as borin.yml -->
The sheet is the one you had, and `Initiative` is still 2, with the same two steps:
the table plays the book, trait included, and has no rule of its own yet.

## Add a subrace

The SRD has one dwarf subrace, the Hill Dwarf. A new one needs no change to `dwarf.yml`.
Make a folder `rules` in `tables/ours` for what your table adds: `anyrpg` reads it after the book.
In it, make a file `forge-dwarf.yml`:

```yaml
# A subrace of our table.
name: Forge Dwarf
groups: Dwarf Subrace
sheet:
  Strength: { add: 1 }
features:
  Forge Born: You have resistance to fire damage.
```

The Dwarf asks for its subrace out of the group `Dwarf Subrace`, and the line `groups` puts the Forge Dwarf in it.
So the choice offers both, and `dwarf.yml` stays as it is:

```
  Dwarf  -- Subrace, from Dwarf Subrace -->  Hill Dwarf    rules/dnd5e/races/dwarf.yml
                                             Forge Dwarf   tables/ours/rules/forge-dwarf.yml
```

[Groups](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#groups) in the reference says more.
Pick the new one: near the end of `borin.yml`, change `Subrace: Hill Dwarf` to `Subrace: Forge Dwarf`.
Strength goes from 18 to 19, and the Hill Dwarf's +1 Wisdom and 4 hit points are gone.
Add `Strength` at the end of the command: one of its steps is the subrace, named with the layer that asked for it:

<!-- printed by: anyrpg tables/ours tables/ours/party/borin.yml Strength, with rules/forge-dwarf.yml and the Forge Dwarf picked -->
```
Strength 19
  Base: Creature          add 0
  Player                  add 16
  Dwarf: Forge Dwarf      add 1
  Fighter 4: Strength +1  add 1 up to 20  reads StrengthImprovementMaximum
  Fighter 4: Strength +1  add 1 up to 20  reads StrengthImprovementMaximum
```

The two `Strength +1` come last, though Fighter 4 came before the Dwarf: an ability score improvement raises a score up to 20,
and an [`add` with a cap](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#adding-up-to-a-cap) comes after every `add` without one.

Without the line `groups`, the Dwarf does not offer it, and the character file is refused:

<!-- printed by: anyrpg tables/ours tables/ours/party/borin.yml, with the Forge Dwarf picked and its groups line taken out -->
```
borin.yml, line 35: Dwarf does not offer 'Forge Dwarf' for Subrace.
```

## Make a magic item

An item is a layer the character has while it is worn. In the `rules` of your table, make a file `cloak.yml`:

```yaml
# A magic item of our table.
name: Cloak of the Mountain
about:
  Type: Wondrous item
  Rarity: Uncommon
sheet:
  AC: { add: 1 }
  StrengthSave: { add: 1 }
  DexteritySave: { add: 1 }
  ConstitutionSave: { add: 1 }
  IntelligenceSave: { add: 1 }
  WisdomSave: { add: 1 }
  CharismaSave: { add: 1 }
features:
  Mountain's Mantle: While you wear it, you gain +1 to AC and to every saving throw. Your AC is {AC}.
```

- `about` holds [facts](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#facts-about-a-layer) about the item.
  The sheet shows them, and no rule reads them.
- The six saving throws are `StrengthSave` to `CharismaSave`, as How the values are named says.
- `{AC}` is a [formula](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#features): the sheet writes the AC in its place.

The cloak does what the shipped Cloak of Protection does, without the attunement:
copying an item and changing it is the quickest way to make one.

Put the cloak on: in `borin.yml`, add the line `- Cloak of the Mountain` at the end of `layers`.
AC goes from 17 to 18, every save goes up by 1, and the cloak ends the features, its facts first:

<!-- printed by: anyrpg tables/ours tables/ours/party/borin.yml, with the Forge Dwarf, rules/cloak.yml, and Cloak of the Mountain under layers -->
```
Features
  ...
  Mountain's Mantle (Cloak of the Mountain)
    Type    Wondrous item
    Rarity  Uncommon
    While you wear it, you gain +1 to AC and to every saving throw. Your AC is 18.

...
```

To take it off, you would delete the line. Keep it on for now.

**Add to `AC`, not to `ArmorBase`.** Put the cloak's +1 on `ArmorBase` instead, and AC stays 17. The steps of `ArmorBase` show why:

<!-- printed by: anyrpg tables/ours tables/ours/party/borin.yml ArmorBase, with the Forge Dwarf and the cloak, its AC line changed to ArmorBase -->
```
ArmorBase 16
  Cloak of the Mountain  add 1
  Chain Mail             at least 16
```

Every `add` comes before an `at_least`: the cloak makes `ArmorBase` 1, then the chain mail raises it to 16.
`ArmorBase` is what the armor alone gives: 16 for chain mail, 10 + the Dexterity modifier without armor.
`AC` is `ArmorBase` plus what adds on top, like a shield or the cloak.
[Replacing a formula](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#replacing-a-formula) in the reference shows how the armors are written.
Put the +1 back on `AC`.

**A score above 20 needs its maximum raised too.** The base rules check that Strength is no higher than `StrengthMaximum`, 20.
An item that goes past it raises the maximum as well, like the shipped belts of giant strength. In the `rules` of your table, make `gauntlets.yml`:

```yaml
name: Gauntlets of the Forge
sheet:
  Strength: { at_least: 21 }
  StrengthMaximum: { at_least: 21 }
```

Put them on: add `- Gauntlets of the Forge` at the end of `layers`. The fighter's Strength goes from 19 to 21,
its maximum to 21, and no check fails. Like the belts, they set the score: an `add: 2` would come before the two `Strength +1`,
which would then stop at 20. Delete the last line of `gauntlets.yml`, and the maximum is 20 again:
the sheet ends with `Strength is at most its maximum (Base)` under `Checks that fail`. Take the gauntlets off again.

**Attunement.** A shipped item that needs it, like the Cloak of Protection, has two lines for it.
`Attunement: Required`, under `about`, is for the sheet to show. `brings: Attunement` counts the item: a fourth one fails a check.
Copy both into yours. [What is here](https://github.com/g4solio/AnyRpg/blob/main/rules/dnd5e/README.md#what-is-here) in the D&D README lists the magic items.

## Keep house rules apart from the SRD files

Editing `dwarf.yml` works, but it is a shipped file: when an update of the rules changes it too, `git pull` can conflict with your edit.
And the trait is in the book, for every table that plays it.
`git pull` leaves files of your own alone, like those in `tables/ours`. With a ZIP download, copy your `tables/ours` folder into the new `tables`.
So take the two lines out of `dwarf.yml` again, and make `our-table.yml` in the `rules` of your table:

```yaml
# The house rules of our table. Every character takes this layer.
name: Our Table
checks:
  One class only: Classes <= 1
with:
  Dwarf:
    sheet:
      Initiative: { add: 1 }
    features:
      Stout Heart: You add 1 to your initiative.
```

- Under `with`, a [part](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#parts-that-wait-for-another-layer)
  waits for a layer. The part `Dwarf` joins a character who has the Dwarf, and nobody else.
  A part can wait for a class level, a subrace or an armor too: `Fighter 1`, `Hill Dwarf`, `Chain Mail`.
- The check is outside the parts, so it holds for every character with the layer. A check stops nothing:
  a fighter who takes `Wizard 1` too still gets a sheet, with `One class only (Our Table)` under `Checks that fail`.
  See [Rules a table plays by](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#rules-a-table-plays-by).

Every character of the table takes the layer: in `borin.yml`, add the line `- Our Table` at the end of `layers`.
Ask for `Initiative` again: the trait is back, now from the part:

<!-- printed by: anyrpg tables/ours tables/ours/party/borin.yml Initiative, with races/dwarf.yml as it ships, the Forge Dwarf, the cloak, and rules/our-table.yml under layers -->
```
Initiative 2
  Base: Creature        add 1  reads DexterityMod
  Our Table with Dwarf  add 1
```

The book is as it ships again, and so is the sample fighter: all your table changed is in `tables/ours`.
Read Borin with the book alone, and he is refused at the first rule that is your table's and not the book's:

<!-- printed by: anyrpg rules/dnd5e tables/ours/party/borin.yml, with the table as it is -->
```
borin.yml, line 23: 'Cloak of the Mountain' is no layer.
```

[The folder of a table](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#the-folder-of-a-table) in the reference says more,
and [tables/friday](https://github.com/g4solio/AnyRpg/tree/main/tables/friday) is a table that ships.

## What to watch

**A typo in the name on the left of a line is caught only when the line changes a value.**
`{ add: 1 }` changes a value some layer starts, so `Initative: { add: 1 }` is refused when the rules are read:

<!-- printed by: anyrpg tables/ours tables/ours/party/borin.yml, with Our Table, its Initiative line written Initative -->
```
rules/our-table.yml, line 8: Our Table with Dwarf changes 'Initative', which no layer starts.
```

A file of your table is named from the folder of the table: `rules/our-table.yml` is `tables/ours/rules/our-table.yml`.

A formula alone, like `Initative: 1`, starts a value, and so does an `at_least`: such a typo is no mistake to `anyrpg`,
and `Values` has one name more, near its end.
When a number does not move, look near the end of `Values`, or ask for the value by name: its steps show who adds to it.
A typo in a formula, on the right, is caught when the rules are read.

**Put a text in quotes when it holds `: `.** Write the text of Stout Heart as `Initiative: +1 for every dwarf.`, and `anyrpg` prints only this:

<!-- printed by: anyrpg tables/ours tables/ours/party/borin.yml, with Our Table, its Stout Heart text changed to Initiative: +1 for every dwarf. -->
```
rules/our-table.yml, line 10: While scanning a plain scalar value, found invalid mapping.
```

`Stout Heart: "Initiative: +1 for every dwarf."` is fine.

**Never end a file with `---`**: [[The YAML you need|The-YAML-you-need]] shows what goes wrong, and the rest of the YAML these files use.
**Keep character files out of `rules/dnd5e`, and out of the `rules` of a table**, where every `.yml` file is read as rules.
The `party` of the table is for them:
see [where to keep your characters](https://github.com/g4solio/AnyRpg/wiki/Getting-started#where-to-keep-your-characters).
[Mistakes](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md#mistakes) in the reference has every message.

The other pages start from the book and the fighter as they ship, and this page leaves both so: nothing is left to take out.

## Next

- Why the steps come in the order they do: [[How a sheet is worked out|How-a-sheet-is-worked-out]].
- Every word a rule file can use: the [rule file reference](https://github.com/g4solio/AnyRpg/blob/main/docs/rule-files.md).
- A game of your own, from nothing: [[Your first rule file|Your-first-rule-file]].
