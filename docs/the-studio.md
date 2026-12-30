# The studio

The studio is a window on a rulebook and its characters. You write the rule files in your editor, and the studio shows what they come to:
the characters, the layers and the sheet of the one you pick, and the steps behind a value, each with the file and the line it is written at.
It reads the files again each time you save one,
and marks what the save changed. It shows what an option of a choice would change, before you pick it,
and what one more level or any other layer would. It changes no file, but for four things, all in the folder of a table:
it writes a layer you tried in the file of a character, it makes a new layer like one you tried, in a file of its own,
it raises a number of the book with a rule of the table, and it has an editor of its own for the files of the table.

This page writes `anyrpg` for `dotnet run --project src/AnyRpg.Cli --`, and `anyrpg-studio` for `dotnet run --project src/AnyRpg.Studio --`,
both run from the repository folder.

## Start it

```
anyrpg-studio rules/dnd5e characters/dnd5e
```

It takes a rulebook folder, then the characters to show, as [`anyrpg check`](rule-files.md#checking-a-rulebook) takes them:
files, or folders, and a folder stands for the character files in it and in its subfolders.
Started with less, the window says how to start it.

The rulebook folder can be [the folder of a table](rule-files.md#the-folder-of-a-table), with the characters of the table after it:

```
anyrpg-studio tables/friday tables/friday/party
```

The sheets are then worked out with the book the table plays and the rules of the table.
A place in a file of the book is named from the folder of the table: `../../rules/dnd5e/races/dwarf.yml, line 14`.

**Or open the folders from the window.** `Open`, above the characters, asks for the rulebook folder, then for a folder of characters,
each in the window your system has for picking a folder. It shows them in place of those it had, and follows them from then on.
Next to the button are the folders the window is on.

- Close either window without a folder, and nothing changes.
- The value picked and what was tried are let go: they were of the other rules.
- It opens one folder of characters. For more than one, or for single character files, start the studio with them.

## The window

With the D&D rules and the characters of the repository, and `AC` clicked on the sheet of the cleric:

```
+----------------------+-------------------------------+-------------------------------------------+
| rules/dnd5e   [Open] | About                         | AC 18                                     |
| characters/dnd5e     |   Name  Sister Maren          |   Base: Creature  add 16  reads ArmorBase |
| [ Find (Ctrl K)    ] |                               |     AC: add ArmorBase                     |
| cleric.yml           | Values                        |     creature.yml, line 42                 |
| Sister Maren         |   [ Find a value          ]   |   Shield          add 2                   |
|                      |   ...                         |     AC: add 2                             |
| fighter.yml          |   Attacks  1                  |     equipment/armor.yml, line 265         |
| Borin Flintbeard     |   AC       18    <- clicked   |                                           |
| ...                  |   ...                         | Reads                                     |
+----------------------+ Features                      |   [ ArmorBase ]                           |
| Layers               |   ...                         |                                           |
| + Base  36 with it   |                               |                                           |
|     base.yml, line 4 |                               |                                           |
|   Player             |                               |                                           |
| ...                  |                               |                                           |
+----------------------+-------------------------------+-------------------------------------------+
```

**Left, the characters.** Each has the name `anyrpg check` gives its file, like `monsters/goblin.yml` for a file in a subfolder,
and under it what its `about` says. The first one is picked when the window opens.

**Above them, a box that finds by name.** `Ctrl K` goes to it from anywhere in the window. What you type lists, under the box,
the characters whose file or `about` has it, then the values of the sheet picked whose name has it,
then the layers of the rulebook whose name has it, each as one [to try](#it-tries-a-layer-the-file-does-not-have). Small and capital letters are one:

```
[ bor                ]
character  fighter.yml
```

- A click on a row goes there: it picks the character, or it shows the steps of the value.
- `Enter` takes the first row. For another row from the keyboard, type more of its name until it is the first.
- The box is emptied once a row is taken, and by `Escape`.
- `Borin` is written in no file name: the fighter is found by the name his `about` gives him.
- The values are those of the character picked. For a value of another sheet, find the character first.

**Under them, the layers** of the character picked: what its sheet is worked out from, [in that order](rule-files.md#the-sheet-is-worked-out-from-the-layers),
each with the place it is written at. What came with a layer is folded under it. Sister Maren has 90 layers, and her list opens with 8 rows:

```
Layers
+ Base  36 with it
    base.yml, line 4
  Player
+ Cleric 1  36 with it
    classes/cleric.yml, line 34
+ Cleric 2  2 with it
    classes/cleric.yml, line 69
+ Dwarf  8 with it
    races/dwarf.yml, line 3
  Chain Mail
    equipment/armor.yml, line 186
  Shield
    equipment/armor.yml, line 256
  Mace
    equipment/weapons.yml, line 249
```

- The rows are the base layer, then `Player`, which is the numbers her file enters, then the layers her file lists.
- `8 with it` counts what came with the Dwarf: the layers it brings and those picked for its choices, and what came with those in turn.
- A part is with the layer it waited for: `Life Domain with Cleric 2` is one of the 2 of `Cleric 2`.
- A click on `+ Dwarf` unfolds them, further in. A click on `- Dwarf` folds them again:

  ```
  - Dwarf
      races/dwarf.yml, line 3
      Battleaxe Proficiency
        weapon-proficiencies.yml, line 12
      Handaxe Proficiency
        weapon-proficiencies.yml, line 32
      Light Hammer Proficiency
        weapon-proficiencies.yml, line 44
      Warhammer Proficiency
        weapon-proficiencies.yml, line 92
      Common Language
        languages.yml, line 6
      Dwarvish Language
        languages.yml, line 13
      Hill Dwarf
        races/dwarf.yml, line 32
      Mason's Tools Proficiency
        equipment/tools.yml, line 532
  ```

- What is unfolded stays unfolded, on the next character you click and after a save.
- The place of a layer is the line of its name. A level, like `Cleric 2`, is where its number is written under `levels`,
  and a part where the layer it waits for is named under `with`. A level the file skips says the line of the name of them all.
- `Player` says no place: its numbers are in the character file.
- Each layer folds what came with it. Unfolded, `Cleric 1` shows 15 rows, and one of them, `Spell Slots`, still folds its 17 levels.

**Middle, the sheet** of the character picked, as `anyrpg` prints it: the same titles and the same lines.
The box under `Values` leaves on the list only the values whose name has what you type in it.
Under `Still to choose`, each option is a button, which [tries it](#it-tries-an-option-of-a-choice).

**Right, the steps** of the value you click, as `anyrpg` prints them for a value:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/cleric.yml AC -->
```
AC 18
  Base: Creature  add 16  reads ArmorBase
  Shield          add 2
```

Under each step, the window says the line that gave it, in the words the engine has for a line: the value, what is done to it,
the formula, and the `if` when the line has one. `AC: add ArmorBase` is the line `AC: ArmorBase` of the creature.
Under that, the window says where the step is written: the rule file, by the name a mistake gives it, and the line.
`equipment/armor.yml, line 265` is the line `AC: { add: 2 }` of the Shield. Add a line above it and save, and the window says line 266.
A click on the place [opens the file at that line](#opening-a-place-in-your-editor) in your editor.

- A level that counts in a value says the line of its `counts`, which the file writes once for all the levels. It says no formula: it has none.
- The step `Player`, what the character file enters, says no place and no formula: it is written in no rule file.

A formula reads only the branch it takes. When the line names a value the step did not read, the window says so under the line:
that value is of a branch the formula did not take. Click `FinesseAttack` on the sheet of the rogue, who is nimbler than strong:

```
FinesseAttack 3
  Base: Weapon Attacks  add 3  reads StrengthMod, DexterityMod
    FinesseAttack: add if(StrengthMod >= DexterityMod, MeleeAttack, DexterityMod)
    did not read MeleeAttack
    equipment/weapons.yml, line 61
```

- The `if` took its last branch: the attack of the rogue with a finesse weapon is the `DexterityMod`, and `MeleeAttack` was never asked.
- The same goes for an `or` that holds at its first side, and an `and` that fails there: what follows is not read.
- `has(FlySpeed)` reads no value the sheet lacks, so a value that is not there is said the same way.

On the sheet, a feature, a choice still to make and a check that fails say their place the same way, each under its own lines:

```
Long Rest (Hit Dice)
  A long rest is at least 8 hours of sleep, ...
    hit-dice.yml, line 12
```

- The place is the line of the name: `Long Rest:` in `rules/dnd5e/hit-dice.yml`.
- The facts of a layer with no feature, like a rope, say no place. Neither does a layer the character lacks,
  which is listed with the checks that fail.

Under the steps, `Reads` has a button for each value a step read. A click picks that value, so one click on `ArmorBase` says where the 16 comes from:

<!-- printed by: anyrpg rules/dnd5e characters/dnd5e/cleric.yml ArmorBase -->
```
ArmorBase 16
  Chain Mail  at least 16
```

What is picked stays picked. Click another character, and the window shows the same value on its sheet:
the `AC` of each character of a party takes one click each.

## Opening a place in your editor

A click on the place under a step opens the rule file at that line, and so does the place under a layer, a feature, a choice or a check.
A mistake that names its file and its line opens the same way, a rule file or a character file:
break the Shield as `AC: { ad: 2 }`, and a click on the mistake, which starts `equipment/armor.yml, line 265: unknown key 'ad'`, goes to line 265.

- With [Zed](https://zed.dev) installed and its `zed` command on the `PATH`, there is nothing to set:
  the studio runs `zed` with the file and the line. Type `zed` in a terminal to see: if it is not found there, the studio does not find it either.
- For another editor, set the variable `ANYRPG_EDITOR` to its command before you start the studio,
  with `{file}` and `{line}` where the place goes. For VS Code it is `code -g {file}:{line}`.
- With no `zed` on the `PATH` and no variable, the place is text, to read or to copy.

Next to the place of what a file of a table writes, `Edit here` opens that file in the window itself:
see [It edits a file of the table](#it-edits-a-file-of-the-table). The place opens your editor all the same.

The fine print:

- The first word of the command is the program, and the rest is what the program takes.
  A program in a folder with a space in its name goes in quotes: `"C:\Program Files\An Editor\edit.exe" {file}:{line}`.
- The variable comes before Zed: with both, the studio runs what the variable says.
- The program is looked for in the folders of the `PATH`, unless the command names its folder.
- On Windows the program has to be a `.exe` or a `.com`. A `.cmd` or a `.bat` is not started:
  `cmd.exe` runs those, and reads a file named `a&b.yml` as two commands. The `code` of VS Code is a `.cmd` there:
  name its `Code.exe`, with its folder.
- A variable whose program is not found is said at the top of the window, and the places stay text.
- An editor that does not start is said under what you clicked.
- While the rules have a mistake, the sheets are those of before it, and so are the places on them.
  A line added above a rule since then leaves its place one line short, and the click goes where the place says.
  The mistake at the top is read from the files as they are now, and opens at its line.
- A mistake found while a sheet is worked out is of no line of the character file. A click on it opens the rule it blames:
  when two layers round one value two ways, the line of the second. Its text says the character and what is wrong, as `anyrpg check` prints it.
- A mistake that names no line stays text: a file or a folder that is not there, and a mistake of a sheet with no rule to blame.

## It follows the files

Save a rule file or a character file, and the window reads everything again a moment later.
Nothing is clicked, and the character and the value picked stay picked. A new character file in a folder shows too,
and so does a folder that is made after the window opened.
On a table, a save in the book it plays is followed as well, and so is another book once the `table.yml` names it.
A book that is not there yet, or that cannot be read, is read when it can be.

- **A mistake in the rules.** The top of the window has the first mistake of each rule file, as `anyrpg check` prints them.
  A click on one [opens it in your editor](#opening-a-place-in-your-editor).
  No sheet can be worked out meanwhile, so the sheets stay as they were read before, and the window says so.
  They follow again with the first save that has no mistake.
- **A mistake in a character file.** That character says `has a mistake` in the list, and its mistake is where its sheet would be.
  The other characters are read.
- **A folder that cannot be watched.** A system can refuse one more folder to watch.
  The window opens all the same and shows the sheets, and its top says which path it does not follow.

## It marks what a save changed

After a save, the window compares each sheet with the sheet before that save, and marks what is different.
Give the Hill Dwarf 2 hit points a level, not 1, in `rules/dnd5e/races/dwarf.yml`, and save:

```
+----------------------+--------------------------------------+
| cleric.yml           | Changed by the last save             |
| Sister Maren         |   Values                             |
| [changed]            |     HP  23, was 21                   |
|                      |   Features                           |
| fighter.yml          |     Long Rest (Hit Dice)  changed    |
| Borin Flintbeard     |                                      |
| [changed]            | Values                               |
|                      |   ...                                |
| monsters/goblin.yml  |   HP     23, was 21                  |
| ...                  |   Speed  25                          |
+----------------------+--------------------------------------+
```

- **In the list**, each character whose sheet changed says `changed`. The 30 others here say nothing: the save did not touch them.
- **At the top of the sheet** is what [`anyrpg diff`](rule-files.md#comparing-two-rulebooks) prints of that character:
  a value with its number and the number it was, and a feature, a fact or a choice with `new`, `gone` or `changed`.
  The why of a value, which `diff` prints after its numbers, is in the steps here.
- **On the sheet**, the row of a value that changed says what it was, and the row of a new value says `new`.
- **In the steps** of a value, the step that changed says what it was. Click `HP`, and the step of the Hill Dwarf is the one marked:

  ```
  HP 23
    Base                         add 6   reads ConstitutionMod, Level
    Base: Cleric as first class  add 3
    Cleric 1                     add 10  reads ClericLevel
    Dwarf: Hill Dwarf            add 4   reads Level
      was add 2
  ```

  A step the save brought says `new`. A step it took away comes after the others, and says `gone`.

The marks are of one save. The next save that changes a sheet takes their place, on every character.
A save that changes no sheet, like one that adds a comment, leaves them.

**Fine print**
- When the window opens, nothing is marked.
- The sheets are compared, not the files. A rule moved to another file, with every sheet as it was, marks nothing.
  The steps are compared when a sheet changed: a rule moved to another layer, with every sheet as it was, marks no step.
- A step is told from the others by its layer, the first thing its line says. A layer that gets another name is one step gone and one new.
- A step that reads a value the save changed is marked too: its rule is written as it was, and it comes to another number.
- What a character file alone says is compared too: its `about`, and the picks of an answer that does not fit.
  A fact of several lines says `changed`, and not the two texts.
- Saves that come within a moment of each other are read once, and marked as one save.
- While the rules have a mistake the sheets stay as they were, so the save that mends the rules is compared with the sheets before the mistake.
  A character file with a mistake is compared the same way, with its last sheet.
  The mark it had is not on show meanwhile, and is back when the file is mended as it was.
- A character file that is new has no sheet before it, and is not marked.
- The list of the layers is not marked. A layer that is new shows by what it changes on the sheet.

## It tries an option of a choice

Borin, the fighter of the repository, has two skills of his first class still to choose.
To see what one of them would do, click it on his sheet, under `Still to choose`:

```
Still to choose
A click on an option shows what it would change. No file is changed.
Skills, for Fighter as first class: pick 2 of
  Acrobatics Proficiency
  Animal Handling Proficiency
  Athletics Proficiency                                 <- clicked
  +-----------------------------------------------------+
  | What Athletics Proficiency would change             |
  |   Values                                            |
  |     AthleticsProficiency  1, was 0                  |
  |     Athletics             6, was 4                  |
  |   Still to choose                                   |
  |     Skills, for Fighter as first class  changed     |
  | No file is changed.                                 |
  +-----------------------------------------------------+
  History Proficiency
  ...
    classes/fighter.yml, line 18
```

- **The box** says what [`anyrpg diff`](rule-files.md#comparing-two-rulebooks) would print between his sheet and his sheet with the skill picked,
  in the words of the box of [the last save](#it-marks-what-a-save-changed): with the skill `Athletics` would be 6, and it is 4.
- **No file is changed**, and nothing else in the window: the values, the steps and the layers are what the files say.
  The box and the option have a tint of their own. To keep the skill, write it in his file, under [`picks`](rule-files.md#character-files).
- **One more pick.** The option joins the picks the choice has, as one more name in his file would.
  Borin has none and the choice asks for two, so with one skill it is still to make: it says `changed`, for the pick it would have.
  A choice the option would answer says `gone`.
- **A click on the option again** takes the box away. A click on another option tries that one [with it](#it-tries-more-than-one-together).
- **What is tried stays tried**, as the value picked does. After a save the box is worked out again, from the files as they are now:
  give `Athletics Proficiency` one more line in `rules/dnd5e/skills.yml`, save, and the box has it.
  Click another character with the same choice to make, and the box says what the option would change there.
- **From the keyboard**, an option is a button: `Tab` goes from one to the next, and `Enter` does what a click does.

**Fine print**
- The option is tried on a copy of the character, read from the text the window read, with the rules it read.
  So the box goes with the sheet on show: while the rules have a mistake, both are of before it.
- An option the character cannot take says so in the title of the box, `cannot be picked`, and why under it:
  one the choice has already and that does not [stack](rule-files.md#having-the-same-layer-more-than-once),
  or one that leads back to the layer that asks.
  So does an option that would leave no sheet to work out: under the title is the mistake the sheet would have.
- A layer on offer in [two ways](rule-files.md#more-than-one-way-to-answer) of a choice is one option. A click on either line tries it, and the box is under both.
- What is tried is kept by the names of the choice and of the option, until the next click on it or until the window closes.
  A choice answered in the file is no longer on the sheet, and its box goes with it.

## It tries more than one together

Click a second option, and the two are tried together. One box says what the sheet would say with both, under the last one clicked:

```
Skills, for Fighter as first class: pick 2 of
  ...
  Athletics Proficiency                                 <- clicked first
  ...
  Perception Proficiency                                <- clicked second
  +-----------------------------------------------------+
  | What Athletics Proficiency and Perception           |
  | Proficiency would change                            |
  |   Values                                            |
  |     AthleticsProficiency   1, was 0                 |
  |     PerceptionProficiency  1, was 0                 |
  |     Athletics              6, was 4                 |
  |     Perception             3, was 1                 |
  |     PassivePerception      13, was 11               |
  |   Still to choose                                   |
  |     Skills, for Fighter as first class  gone        |
  | No file is changed.                                 |
  +-----------------------------------------------------+
```

- With his two skills the choice would be made: it says `gone`.
- The title names all that is tried, in the order it was tried. Each option tried keeps its tint.
- A click on one of them takes that one away, and the box says what is left would change.
- One more option than the choice asks for is tried all the same, as a character file would keep it:
  the answer does not fit, so the choice is still to make, and it says `changed`.
- Options of two choices are tried together the same way.

## It tries a layer the file does not have

To see what one more level would do to Borin, press `Ctrl K`, type `fighter 5`, and take the row `try layer  Fighter 5`.
The level is listed at the top of his sheet, with the box under it, and the sheet is scrolled there:

```
Tried on this sheet
  Fighter 5
  +------------------------------------------------------+
  | What Fighter 5 would change                          |
  |   Values                                             |
  |     Level             5, was 4                       |
  |     XPForLevel        6500, was 2700                 |
  |     Proficiency       3, was 2                       |
  |     HP                54, was 44                     |
  |     Attacks           2, was 1                       |
  |     ...                                              |
  |   Features                                           |
  |     ...                                              |
  |     Extra Attack (Extra Attack)                 new  |
  | No file is changed.                                  |
  +------------------------------------------------------+
About
  Name  Borin Flintbeard
...
```

- **Any layer of the rulebook** can be tried: a level, an item, a feat, a race. With a `Shield`, his `AC` would be 19.
- **Added last.** The layer joins the copy after all his file gives him, its layers and its picks.
  A choice the layer asks is still to make. So is that of one more copy of a layer he has: the copy does not take the answer his file gives the first.
- **A level out of turn** is tried as it is written. With `Fighter 6` and no `Fighter 5`, the box says the check that would fail:
  `Requires Fighter 5 (Fighter 6)  new`.
- **A click on the layer**, under `Tried on this sheet`, takes it away.
- **His layers stay his.** The list of the layers, on the left, is what his file says: the level tried is not in it.
- **With options too.** Layers and options are tried together: one box, under the last one tried.
  Try `Fighter 5`, then click `Athletics Proficiency`: with both, `Athletics` would be 7.
- **It stays tried** on the next character you click, on that sheet, until you take it away.

**Fine print**
- A layer the character has, and that does not [stack](rule-files.md#having-the-same-layer-more-than-once), says `cannot be tried` in the title of the box, and why under it.
- A layer that changes no line of the sheet says `Nothing on this sheet.`
- The choices on the sheet are those of the file. A choice the layer tried would ask is said in the box, as `new`,
  and its options are not on offer: `Fighter 6` would ask an `Ability Score Improvement`, and the window lists none of it.
- What is tried is kept by name. A layer a save takes from the rules is no longer tried, and it is tried again when the rules have it back.

## It gives a layer to a character of a table

The window writes four things, all in the folder of a [table](rule-files.md#the-folder-of-a-table). The first is a layer that is tried,
in the file of a character of the table. Start it on the Friday table, which has a Borin of its own:

```
anyrpg-studio tables/friday tables/friday/party
```

Try a `Shield` on him, as above. In the folder of a table, the box has a button under its lines:

```
Tried on this sheet
  Shield
  +------------------------------------------------------+
  | What Shield would change                             |
  |   Values                                             |
  |     WieldingShield  1, was 0                         |
  |     AC              19, was 17                       |
  |     Hands           1, was 0                         |
  |   Features                                           |
  |     Shield, Cost    new                              |
  |     Shield, Weight  new                              |
  |     Shield, Don     new                              |
  |     Shield, Doff    new                              |
  | No file is changed.                                  |
  | [ Give it to borin.yml ]                             |
  +------------------------------------------------------+
```

A click writes the line of the layer at the end of his `layers`, in `tables/friday/party/borin.yml`:

```yaml
  - Friday Table
  - Gauntlets of the Brawler
  - Shield
```

Then the files are read again, as after any save. The shield is tried no more: it is in the list of his layers,
his sheet marks what the save changed, and a line at the top of the sheet says where it is written:
`Shield is in borin.yml, line 25.` With an editor, a click on that line opens the file there.

- **One line, as you would have typed it.** No other line of the file is changed: its comments, its spacing and its line endings stay.
  A list between brackets gets the name after its last one: `layers: [Dwarf]` becomes `layers: [Dwarf, Shield]`.
  A file with no `layers` gets the word and the line at its end.
- **Only in the folder of a table.** Started on a rulebook, the window has no button, and it has none for a character
  whose file is outside the folder of the table, or is reached through a link in it: a link can lead out of the folder.
  No file of the book is ever written: the book stays as it ships.
- **The file gets what the box showed.** The layer is written last, where it was tried, so the sheet after the click
  is the sheet of the box. When the file would say something else, nothing is written: see the fine print.
- **Layers, and no pick.** The button names what it writes: `Give them to borin.yml` for more than one layer,
  and the names are in its tip. An option tried with them stays tried. To keep a pick, write it in the file.
- **To take it back**, take the line away in your editor, or undo it with git. The window does not.

**Fine print**
- A file saved since the window read it is not written, as the box was worked out from the text before the save:
  `Nothing is written: borin.yml was saved since the window read it. Give it again.`
- Layers written in a way one line cannot be added to are left alone, like `layers: Dwarf`, one name with no list:
  `Nothing is written: the layers of borin.yml are written in a way the window adds no line to. Write the line in the file.`
- One more copy of a layer that [stacks](rule-files.md#each-copy-answers-its-own-choices) is tried with its choices still to make.
  A file that answers them with no list answers them for every copy, so the copy written would take the answer of the first.
  That is not what the box showed, and it is not written:
  `Nothing is written: in the file, Boon would change the sheet another way than the box says. Write the line in borin.yml to see how.`
- A file that is not UTF-8 is not written, as a letter of it would be lost: a file in UTF-16, or one with a comment
  an old editor saved in the letters of Windows. Save it as UTF-8, then give the layer again.
- The file is held while it is checked and written, so a save made in that moment is not written over.
  A file another program has open then is not written: give the layer again.
- A write that fails half way, as on a disk that is full, puts back the text the file had.
- A name that YAML would read another way is written between quotes: `- "Cloak: of Night"`.

## It makes a new layer like one you tried

Most of what a table adds is close to something the book has: a shield that is taller, a cantrip of frost where the book has one of fire.
So the second thing the window writes is a new layer, made from the one you tried.
At a table, the box of one layer tried has a place for a name, and a button next to it:

```
  +------------------------------------------------------+
  | What Shield would change                             |
  |   ...                                                |
  | No file is changed.                                  |
  | [ Give it to borin.yml ]                             |
  | [ Tower Shield        ] [ New layer like Shield ]    |
  +------------------------------------------------------+
```

Type the name of the new layer. A click, or Enter, writes what the book says of the shield under that name,
in a file of its own in the rules of the table, `tables/friday/rules/tower-shield.yml`:

```yaml
# Copied from Shield in equipment/armor.yml.
name: Tower Shield
about:
  Cost: 10 gp
  Weight: 6 lb
  Don: 1 action
  Doff: 1 action
sheet:
  WieldingShield: 1
  Hands: 1
  AC: { add: 2 }
features:
  Without Proficiency:
    text: Checks, saving throws and attack rolls with Strength or Dexterity have disadvantage, and you cast no spells.
    if: ShieldProficiency == 0
```

Then the files are read again. The new layer is tried in place of the other, and a line says where it is written:
`Tower Shield is in rules/tower-shield.yml, line 2.` With an editor, a click on that line opens the file there.

From there the layer is yours to change, in your editor. It says what the shield says, so the box says what it said.
Only what another layer says of `Shield` by its name is not said of the copy: a [part](rule-files.md#parts-that-wait-for-another-layer)
that waits for `Shield` does not wait for `Tower Shield`.
Make its line `AC: { add: 3 }` and save: the box now says 20 for Borin's `AC`, where his sheet says 17.
When the box says what you want, `Give it to borin.yml` writes it in his file.

- **A file of its own, named after the layer.** `Tower Shield` is in `tower-shield.yml`: the letters and the numbers of the name,
  small, with a dash where it has anything else. No file that is there is ever written. A table with no `rules` folder gets one.
- **The book is not written.** The new layer is the table's. The `Shield` of the book stays as it ships,
  and a change made to it later does not reach the copy: the first line of the file says where it came from.
- **Word for word, with the comments inside it.** It is what the file writes from the first word of the layer to the next layer.
  The comments above the layer are not copied: they are often about the layers that follow, all of them.
  It joins the groups the other joins, so a `Frost Spark` made like `Fire Bolt` is offered wherever the cantrips of a wizard are.
  Its features keep their names and their words, also one named after the other layer: those are for you to change.
- **One layer, written whole.** The button is there when one layer is tried, so that "this one" is no guess.
  It is not there for a level, like `Fighter 3`, which is written inside its class, nor for a [part](rule-files.md#parts-that-wait-for-another-layer) of a layer.
  Started on a rulebook that is no table, the window has no such button, and it has none when the `rules` of the table are a link.
- **The table reads with it, or nothing is written.** The table is read with the new text before any of it is on the disk.
  The file is there whole, or it is not there.
- **To take it back**, delete the file. If you gave the layer to a character, take its line out of the character's file too:
  a character with a layer the rules do not have is not read.

**Fine print**
- A name the rules have is not written: `Nothing is written: the rules have a layer named Shield.`
- A name with no letter and no number names no file: `Nothing is written: a file is named after its layer, and this name has no letter and no number.`
- A file of that name can be there, with another layer in it:
  `Nothing is written: tower-shield.yml is there already in the rules of the table. Type another name.`
- A rule file saved since the window read it can have a layer of the name typed. The table would not read with the two:
  `Nothing is written: the table does not read with it.`, and then what the rules say, with the file and the line.
- There is no button for a layer whose file is not UTF-8, as a letter of it would be copied wrong.
- There is none at a table whose book is the `rules` folder of its own: the new file would be a file of the book.
- There is none for a layer of a book the table plays no more, when its `table.yml` names another since the window read it.
- A name that YAML would read another way is written between quotes: `name: "Shield: the tall one"`.

## It raises a number of the book at the table

"At our table, chain mail gives 17." The book says 16, and the book is not the table's to change.
So the third thing the window writes is a rule of the table that raises a number of the book.
Pick `ArmorBase` on Borin's sheet. Under the step of the book that says `at least 16` there is a place for a number, a list, and a button:

```
ArmorBase 16
  Chain Mail  at least 16
    ArmorBase: at_least 16
    ../../rules/dnd5e/equipment/armor.yml, line 199
    [ 17        ] [ Friday Table v ] [ Raise it at this table ]
```

The list is there because Borin has two layers of the table, `Friday Table` and `Gauntlets of the Brawler`. It picks which of them brings the raise.
Type the number. A click, or Enter, writes nothing yet: it says what would be written, and what each sheet of the party would say with it.

```
Chain Mail at this table would be in rules/chain-mail.yml, and Friday Table would bring it.
borin.yml
  Values
    AC         18, was 17
    ArmorBase  17, was 16
```

Under that is `Write it`. It writes two things in the rules of the table. The first is a new layer, in a file of its own,
`tables/friday/rules/chain-mail.yml`:

```yaml
# Raised at this table: Chain Mail says 16 in equipment/armor.yml.
name: Chain Mail at this table
with:
  Chain Mail:
    sheet:
      ArmorBase: { at_least: 17 }
```

The second is its name, after what a layer of the table brings. `Friday Table` brought nothing, so `tables/friday/rules/house-rules.yml` gets one line:

```yaml
# The house rules of the Friday table. Every character of the table takes this layer.
name: Friday Table
brings: [Chain Mail at this table]
checks:
  One class only: Classes <= 1
```

Then the files are read again, and two lines say where each is written:
`Chain Mail at this table is in rules/chain-mail.yml, line 6.` and `Friday Table brings it: rules/house-rules.yml, line 3.`
With an editor, a click on either opens the file there.
Borin's `ArmorBase` now has both numbers as steps, the 16 of the book and the 17 of the table. The higher wins, and his `AC` is 18.

- **It raises, and does not lower.** The button is under a step the book wrote as an `at_least` with no `if`.
  Of two `at_least` the higher wins, so the number of the table cannot count twice. It is not under an `add`, which would stack,
  nor under a line with an `if`, which would be raised whether or not the `if` holds.
- **Who gets it.** Every character with both layers: the one that brings it, and the one of the book.
  The new layer is one [part](rule-files.md#parts-that-wait-for-another-layer) that waits for `Chain Mail`.
  So anyone at the table who takes `Friday Table` and wears chain mail gets the 17, with no line in a character file.
- **A layer of the table brings it.** The button is there when the file of the character lists a layer that a rule file of the table writes whole.
  With more than one, a list next to the number picks which. The one most of the party has is picked first.
- **The book is not written, and neither is a character.** The new file is named after the layer of the book: `Chain Mail` is `chain-mail.yml`.
  In the other file only the name is added: its comments and its spacing stay.
- **The table reads with it, or nothing is written.** The table is read with the two texts before either is on the disk,
  and so is each character of the party. One that would not read with it stops the raise.
  So does one that does not read as it is, for it has no sheet to say a change of: mend it first.
- **What is said is what is written.** A save the window reads has the raise worked out again, and said as it is now.
  `Write it` reads the files again first, the characters with them, and writes only what was said.
  When a file saved since has the raise change something else, like a sheet that was not named, it writes nothing and says
  `Nothing is written yet: a file was saved since, and this is what the raise would change now.` The next click writes that.
- **Both are written, or neither.** The new file is made first. When the name cannot then be written in the other file,
  as on a disk that is full, the new file is taken away again.
- **To change the number**, change it in the file. **To take it back**, take the name out of `brings`, then delete the file.

**Fine print**
- The box takes a number, like `17` or `17.5`, that is more than the book says. A formula is typed in the file afterwards:
  `ArmorBase: { at_least: 12 + DexterityMod }`.
- One raise for each layer of the book. A second raise of chain mail says
  `Nothing is written: Chain Mail at this table raises it already. Change the number in its file.`
- A layer of that name that the character does not have is in the way, as when a raise was cut short after its file was made:
  `Nothing is written: the rules have a layer named Chain Mail at this table, and borin.yml does not have it.`
  `Write that name after what Friday Table brings, in its file.`
- So is a file of that name with something else in it: `Nothing is written: chain-mail.yml is there already in the rules of the table.`
- The file of the layer that brings is held while it is checked and written, as the file of a character is when a layer is given.
  What was saved in it since the first click stays. Where a program can still put another file under its name in that moment,
  as an editor on Linux or macOS that saves by swapping the file, the window reads the file again once it is written,
  and says that the layer is not brought when the name is not in it.
- There is no button on a rulebook that is no table, when the `rules` of the table are a link, or at a table whose book is the `rules` folder of its own.
- There is none when no layer of the table that the character lists can take one more name: a level, which is written inside its class,
  a layer whose file is not UTF-8, or one whose `brings` has something else than names.
- A layer that came with another, like the layer of a raise made before, is not offered to bring the next one.

## It edits a file of the table

The gauntlets of the Friday table add 2 to Borin's initiative. To make that 3, the number is changed in their file,
and their file is the table's. So the fourth thing the window writes is a file of the table, from an editor of its own.
Pick `Initiative` on Borin's sheet. Next to the place of the step the gauntlets give there is a link:

```
Initiative 3
  Base: Creature            add 1  reads DexterityMod
    Initiative: add DexterityMod
    ../../rules/dnd5e/creature.yml, line 34
  Gauntlets of the Brawler  add 2
    Initiative: add 2
    rules/gauntlets.yml, line 7   Edit here
```

A click on `Edit here` opens the file under the three panes, as wide as the window, with the cursor on line 7:

```
+----------------------+-------------------------------+-------------------------------------------+
| ...                  | ...                           | Initiative 3                              |
+----------------------+-------------------------------+-------------------------------------------+
| rules/gauntlets.yml   line 7          [ Save ] [ Discard ] [ Open in your editor ] [ Close ]     |
|                                                                                                  |
| # A magic item of the Friday table. No other table that plays the D&D 5e rules has it.           |
| name: Gauntlets of the Brawler                                                                   |
| about:                                                                                           |
|   Type: Wondrous item                                                                            |
|   Rarity: Uncommon                                                                               |
| sheet:                                                                                           |
|   Initiative: { add: 2 }                                                                         |
| ...                                                                                              |
+--------------------------------------------------------------------------------------------------+
```

Type a 3 where the line says 2. No file is changed yet, and the name of the file says so: `rules/gauntlets.yml, not saved`.
`Save`, or `Ctrl S`, writes the text over the file, and the editor says `Saved.`
Then the files are read again, as after any save: Borin's `Initiative` is 4, his sheet says it was 3,
and the step of the gauntlets says `was add 2`.

- **A file of the table, and no other.** `Edit here` is next to the place of whatever a file of the table writes:
  a layer, a step, a feature, a choice, a check. The list above the characters, `Edit a file of the table`,
  has every file there is to open: the rule files of the table, then its characters.
  What the book writes has no such link, and no file of the book is ever opened here: the book stays as it ships.
- **Your editor is still one click away.** The place next to `Edit here` opens [your editor](#opening-a-place-in-your-editor), as before.
  From the editor of the window, `Open in your editor` sends the file there, at the line of the cursor.
- **Nothing is written until you save.** `Discard` lets go of what you typed, and shows the file as it is saved.
- **The text is yours.** It is saved as you typed it, mistake or not. A mistake in the rules is said at the top of the window,
  as when any editor saves one, and the sheets stay as they were. The editor says
  `Saved. The files do not read as they are: the mistake is at the top of the window.`
  A mistake in the file of a character is where the sheet of that character would be, and the others are read:
  `Saved. borin.yml has a mistake: it is where its sheet would be.`
- **What you typed is not let go of.** With text that is not saved, the editor opens no other file and does not close,
  the window does not close, and `Open` asks for no other folder:
  `rules/gauntlets.yml is not saved. Save it, or discard what you typed.`
- **It follows the file.** A save by another program shows in the editor, as it shows on the sheets.
  Unless you typed something that is not saved. That stays, and `Save` does not write it over the other save:
  `Nothing is written: rules/gauntlets.yml was saved by another program since it was opened here. Discard what you typed to see what it says now.`
  Copy your text first if you want it: `Discard` lets go of it.
- **A plain box.** `Tab` is two spaces, as YAML takes no tab at the start of a line, and it has undo, copy and paste.
  It marks no mistake as you type, completes no word and colours nothing:
  [`anyrpg lsp`](rule-files.md#the-mistakes-the-engine-finds) does the first in your editor, and the schemas the second.

**Fine print**
- The file keeps its line endings, and the mark of UTF-8 it starts with. A line you add ends as the others do:
  as Windows ends them, as Unix does, or as an old Mac did.
- A file that is not UTF-8 is not opened, as a letter of it would be lost:
  `rules/gauntlets.yml is not written as UTF-8, and a letter of it would be lost. Save the file as UTF-8 to edit it here.`
- The file is held while it is checked and written, as the file of a character is when a layer is given.
  A file another program has open then is not written, and what you typed stays: save again.
  Where a program can still put another file under its name in that moment, as an editor on Linux or macOS that saves by swapping the file,
  the window reads the file again once it is written. When it is not what you typed, the text stays typed and not saved,
  and the editor says that another program saved the file.
- `Give it to` and `Write it` leave a file alone while the editor has text of it that is not saved:
  `Nothing is written: party/borin.yml has text in the editor that is not saved. Save it, or discard what you typed.`
- The file of the table itself, `table.yml`, is not in the list, and neither is a file reached through a link in the folder of the table.
- A folder that is a table no more, as when its `table.yml` is deleted, is written in no more:
  `Nothing is written: rules/gauntlets.yml is no more a file of a table that the window writes in.`
- A file deleted while it is open is let go of: `rules/gauntlets.yml is gone.` With text that is not saved, the text stays:
  `rules/gauntlets.yml is gone, and what you typed is not saved. Copy it, then discard it.`
- What was typed in one file is not undone in the next one: undo starts again with each file opened.
- A line a place names that the file no longer has, as when lines were taken out of it since it was read, is its last line.

## What it does not do yet

- It lowers no number of the book, and rewords no feature of it. A table adds to what the book says: to say something else in its place,
  change the rule in a copy of the layer, with [`New layer like`](#it-makes-a-new-layer-like-one-you-tried).
- It marks one save at a time. For the whole of a change made over many saves, [`anyrpg diff`](rule-files.md#comparing-two-rulebooks) compares two folders.
- It tries no option of a choice that a layer tried would ask. For those, write the layer in the character file:
  with `Fighter 5` and `Fighter 6` under his `layers`, the options of that `Ability Score Improvement` are on Borin's sheet, to click.
- It takes no layer off. What the sheet would say without the chain mail is for the file to say: take the line away and save.
- It writes no pick. What an option would change is for you to see, and the character file is yours to change.
- Its editor shows nothing of the party before you save. The sheets follow the save, and what the save changed is marked on them.
- Its editor makes no new file. [`New layer like`](#it-makes-a-new-layer-like-one-you-tried) makes one, to change from there.

## For whoever changes it

The window is in [src/AnyRpg.Studio](../src/AnyRpg.Studio), and it is drawn with [Avalonia](https://avaloniaui.net), light or dark as the system is.
It prints a sheet with the code of the console program, and what a save changed, or what an option would change, with the code of `anyrpg diff`,
so the two say them the same way.

[StudioTests](../tests/AnyRpg.Tests/StudioTests.cs) opens the window with no screen and picks through it, as `dotnet test` runs.
To look at the window after a change, [StudioPicture](../tests/AnyRpg.Tests/StudioPicture.cs) draws it, light and dark,
as it opens, with a layer unfolded, with an option tried, with a level tried, with a layer to give at a table and once it is given,
with a new layer to name and once it is made, with a number to raise and once it is raised,
with a file of the table in its editor and once it is saved,
after a save and after a save with a mistake, into pictures next to the built tests:

```
dotnet test --filter Name=PicturesOfTheWindow
```

The packages of Avalonia send a record of each build to their makers.
[Directory.Build.targets](../Directory.Build.targets) turns that off for every project of the repository, and says what the record holds.
