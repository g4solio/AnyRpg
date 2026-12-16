# Prior art: tools for writing, browsing and debugging rules

What other people built to author game rules, game data and rule-like languages,
and what a MyRpg rulebook IDE can take from each.

For each tool: what it is in one line, the one or two ideas worth stealing, the one to avoid, and why.
Where it helps, a short sketch shows the idea on the files of this repository.
The last part lists the patterns that come back again and again.

Facts about the tools come from their documentation, release notes and user forums (sources at the end).
Where I could not confirm a detail, the text says so.

## Where MyRpg starts from

Before looking outside, what MyRpg already has, because several tools below spend years building it:

- **The source is readable text.** 45 YAML files, 5,368 lines, about 300 named layers in `rules/dnd5e`,
  and close to 600 once every class level and every part is counted.
- **Every number tells where it comes from.** `myrpg rules/dnd5e fighter.yml AC` prints the steps:

  ```
  AC 17
    Base                               add 16  reads ArmorBase
    Fighter 1: Defense Fighting Style  add 1   reads WearingArmor
  ```

- **Mistakes name the file and the line**, in plain words:
  `base.yml, line 3: unknown key 'ad'; expected one of: add, at_least, at_most, if.`
- **No ordering knobs.** The rules are applied again and again until the sheet stops changing,
  so an author never says "apply this after that".
- **Cross-file names are checked** when the rules are read: a formula that reads `Dexterty`,
  a choice that offers `Stelth Training`, a group nobody offers.

So the IDE does not need to invent the engine's answers. It needs to put them where the author is looking.

---

## 1. VS Code with the YAML language server and JSON Schema

Red Hat's YAML extension reads a JSON Schema and gives completion, hover text and validation for any YAML file.
A file picks its schema with a comment on its first line, `# yaml-language-server: $schema=<path>`,
or by a pattern in the settings.

**Steal**

- **A schema for the shape of a rule file, almost for free.** One JSON Schema that knows `name`, `sheet`, `add`,
  `at_least`, `at_most`, `if`, `choose`, `pick`, `from`, `levels` and the rest gives completion of keys,
  hover with the meaning of each keyword (taken from `docs/rule-files.md`), and a red line under `ad:`
  in any editor that speaks the protocol. It costs a file, not an application.
- **It meets the author in the editor they already use.** Someone who writes YAML in VS Code keeps doing so.

**Avoid**

- **Stopping at the schema.** A schema only knows shapes. It cannot know that `Dexterty` is no value,
  that `Stelth Training` is no layer, that `10 +` is no formula, or that `WisdomMod` is read on 18 lines in 6 files.
  Its messages are generic too ("Incorrect type. Expected object"), where MyRpg already says
  `'10 + Dexterty' reads 'Dexterty', which no layer defines.` The schema is the first floor, not the house.

```
  what a schema can see                 what only the engine can see
  ---------------------                 ----------------------------
  ad: 2           unknown key           AC: Dexterty + 10     no layer gives 'Dexterty'
  pick: two       not a number          from: Stelth Training  no layer, no group
  levels: [1, 2]  not a map             adds_to: Prayer Bok    no choice offers it
```

## 2. Language servers in general (LSP)

The Language Server Protocol lets one program that understands a language serve every editor:
go to definition, find references, rename, diagnostics, document outline, code lens (a small line of text above
a line of code, like "3 references") and inlay hints (grey text inside a line, like a type or a value).

**Steal**

- **References are the big-picture tool.** In a rulebook almost every question is a reference question:
  who reads `WisdomMod`? Who adds to `AC`? Which choices offer `Grappler`? Which files does a rename of
  `Shield Spell` touch, character files included? Go to definition and find references answer them
  without drawing anything. A rename across rule files *and* character files is something no text search does safely.
- **Code lens and inlay hints put the engine's answers on the line.** Above a value, how many rules read it and how
  many layers change it. At the end of a formula, its value for a sample character:

  ```
  # given by Cleric 1 · read by 2 features: Spellcasting, Turn Undead      <- code lens
  ClericSpellSaveDC: 8 + Proficiency + WisdomMod      = 13 for Cleric 3, Wis 16  <- inlay hint
  ```

**Avoid**

- **Building an editor from scratch to get these.** The protocol exists so that a language gets them once, in
  VS Code, in a web editor (Monaco speaks it too), and elsewhere. An IDE that re-implements text editing
  will spend its first year being worse at typing than Notepad++.

## 3. Foundry VTT and its system data

Foundry is a virtual tabletop. A game system declares its data model in code, ships content in compendium packs,
and changes to a character come from **active effects**: rows of *attribute key, change mode, value*.
Many systems keep their pack content as YAML or JSON in git and build the packs from it.

**Steal**

- **Active effects are MyRpg's layers, and that is reassuring.** The modes line up almost one to one:

  ```
  Foundry change mode     MyRpg operation
  -------------------     ---------------
  Add                     add
  Upgrade                 at_least
  Downgrade               at_most
  Override                (none on purpose: see "Replacing a formula")
  ```

  An effect on an item reaches the actor only while the item is on it, like a MyRpg armor that is a layer only while
  worn. Thousands of Foundry users author effects this way, so the "row of value, operation, amount" shape is a proven
  one for non-programmers. An IDE form for one `sheet` line can look like a Foundry change row.
- **Source content as text in git, built into what the app reads.** The community settled on readable files as the source
  and the database as a build product. MyRpg starts where they ended.

**Avoid**

- **Making the author guess the names.** In Foundry the attribute key is a raw path like `system.attributes.ac.bonus`.
  The official advice is to copy it from an existing effect or to run a script in the browser console to list the keys,
  and some values cannot be targeted at all because they are worked out after the effects apply.
  For MyRpg: completion of value names, of layer names and of group names is not a nicety, it is the first thing to build.
  (MyRpg's fixed-point engine already removes the "too late to change" problem: any rule can read any value.)

## 4. Fantasy Grounds rulesets

Fantasy Grounds rulesets are XML and Lua. A ruleset is **layered** on another: Pathfinder on 3.5E on CoreRPG,
and extensions on top, each overriding objects of the layer below. `/reload` in chat reloads the files.

**Steal**

- **House rules as a layer over a rulebook.** A DM should not edit `rules/dnd5e` to play with a variant. A small folder that
  sits on top of it (a new feat, an item, a changed check) keeps the official rules clean, survives an update of them, and
  shows the DM exactly what their table changed. MyRpg's `Rules a table plays by` pattern is the seed of this.
- **Reload on demand, keep the session.** Edit a file, reload, see the result in the same open game.

**Avoid**

- **Override by replacing whole objects by name.** Overriding a big object to change one detail copies everything else
  with it, and the next update of the base silently diverges. Users also report error messages that point to line 1 of a
  script. If MyRpg gets house-rule layers, they should *add* to the base (a new layer, a new check, `adds_to` a group),
  and the IDE should show the difference against the base, never a silent copy.

## 5. D&D Beyond homebrew tools

D&D Beyond lets a DM make homebrew items, feats, spells, races and subclasses with web forms:
a name, a description, then a list of **modifiers** picked from menus (type, subtype, amount).
Homebrew can be published, versioned, and added to a campaign.

**Steal**

- **Start from an existing thing.** A DM rarely writes a new item from nothing. They take one that is close and change it.
  "Make a copy of Longsword and call it Sunblade" is the most common DM action, and the form should open on the copy.
- **A form for the one thing being made.** For a DM a form with the right boxes (name, groups, about, features, what it
  adds) is friendlier than a blank file, and it cannot produce a wrong key.

**Avoid**

- **A form that is a ceiling.** Forum threads are full of "there is no modifier for that": items cannot grant
  homebrew feats, cannot add an action, cannot change a weapon's range. Staff answers are workarounds. When the menu
  is the only way in, what it lacks the game lacks. For MyRpg: every form must be a view of the YAML, with
  "open as YAML" always one click away, so the text can always say more than the form.

```
  form view of Grappler                            the same, as YAML
  +--------------------------------------+         name: Grappler
  | Name     [Grappler            ]      |         groups: Feat
  | Groups   [Feat                v]     |   <=>   checks:
  | Checks   Needs Strength 13           |           Needs Strength 13: Strength >= 13
  |          [Strength >= 13       ]     |         features:
  | Features ...                         |           ...
  |                  [ open as YAML ]    |
  +--------------------------------------+
```

## 6. Roll20 character sheet editor and sandbox

Roll20 sheets are HTML, CSS and JavaScript "sheet workers". The built-in **preview** ignores sheet workers
and anything that reads attributes, so it shows a sheet that does not behave like the real one.
The **sheet sandbox** loads the files from your disk and updates the sheet at once; authors write in their own
editor and use a browser extension that uploads on every save.

**Steal**

- **Author in your own editor, see the real result beside it, updated on save.** The sandbox exists because authors
  wanted their editor *and* a live result, not a web text box. For MyRpg: an IDE that watches the rulebook folder and
  shows the sheet of a sample character every time a file is saved is useful even to an author who never types in it.

**Avoid**

- **A preview that does not run the real engine.** Roll20's own help says the preview is not accurate and ignores the
  scripts. A fast, fake preview teaches the author to distrust every preview. MyRpg's preview must be the engine's
  own sheet, the one the console prints, never a re-implementation in the front end.

## 7. articy:draft

A tool for writing game narrative: dialogues and quests as **flow** graphs, objects with **templates** (custom types
with fields), global variables, and a **simulation mode** that plays the flow.

**Steal**

- **Nested flow: zoom into a box and it has its own inside.** A scene box holds its dialogues; open it and you see them.
  This is the right answer to "blocks for the big picture, text for the detail": not one huge graph, but levels.

  ```
  rulebook  dnd5e  ->  classes  ->  Cleric  ->  level 1  ->  the line ClericSpellSaveDC
  (files)              (a group)    (a layer)   (a level)    (the YAML)
  ```

- **Two ways to play the simulation.** *Player* mode shows only what a player would see; *analysis* mode shows every
  condition and the value of every variable. For MyRpg: the sheet as the console prints it, and next to it the steps,
  the reads and the `if` of each line.

**Avoid**

- **The tool becomes the only home of the content.** articy keeps the project in its own database and exports it to the game.
  Its simulation does not even run every script (scripts in template properties and custom functions are skipped).
  The content lives in the tool, and the tool's model of the game is not the game. MyRpg's YAML must stay the source,
  and the IDE must run the real engine.

## 8. Twine

A tool for interactive fiction. The **story map** shows passages as boxes and links as arrows.
A link to a passage that does not exist is drawn as an arrow ending in an X.
Search highlights matching passages on the map, tags can colour them, and a Go To box jumps to a passage by name.

**Steal**

- **Broken references are visible on the map itself.** The X at the end of an arrow is the simplest possible diagnostic.
  For MyRpg, a choice whose `from` names no layer, or a `requires` that leads nowhere, should look broken wherever it is drawn.
- **Search lights up the map.** Type `WisdomMod` and every layer that reads it glows. Searching is a way of seeing.

**Avoid**

- **A hand-arranged global map as the main view.** Every passage has a position the author drags and keeps.
  Past a few hundred passages the map is a wall of boxes, and some links made in code (macros) are not drawn at all,
  so the map quietly lies. MyRpg has about 600 layers: a map must be laid out by the tool, filtered to a question,
  and built from parsed references (including value names inside formulas), never from guesses.

## 9. Inky (the editor for ink)

ink is inkle's language for branching stories. Inky shows the script on the left and the story **playing** on the right.
It compiles as you type, the play pane **remembers the choices you made** and fast-forwards to where you were after every
change, an issue browser lists errors, warnings and TODOs with a jump to the line, and alt-click follows a divert to its target.

**Steal**

- **Edit on the left, the result on the right, and the result keeps its place.** This is the single best idea for MyRpg's
  debug loop. Keep a character loaded; after every edit, replay its decisions with the new rules and show the new sheet.
  A character is already "only decisions", so replaying it is exactly what `CharacterFile.Load` does.

  ```
  +-- classes/cleric.yml --------------------+-- Cleric 3, Wis 16 ------------------+
  | 1:                                       | Values                               |
  |   sheet:                                 |   ClericSpellSaveDC   14   (was 13)  |
  |     ClericSpellSaveDC: 8 + Proficiency   |   ClericSpellsPrepared 6             |
  |                        + WisdomMod + 1   | Still to choose                      |
  |                                    ^     |   Spells: pick 6, 5 picked           |
  |                          you typed this  | Failed checks: none                  |
  +------------------------------------------+--------------------------------------+
  | Issues: none                                                                    |
  +---------------------------------------------------------------------------------+
  ```

- **One list of every problem, each a link to its line.** MyRpg's mistakes already carry the file and the line.

**Avoid**

- **One playthrough as the only test.** The preview shows the path you played, and says nothing about the branches you did not.
  One sample character exercises only its own layers: a change to the Druid is invisible on a Fighter.
  MyRpg needs several sample characters, and a way to see which of them a change touched (see Storybook).
  (I could not confirm whether clicking text in Inky's play pane jumps to its source line; the README does not say so.)

## 10. Unreal Blueprints and node editors

Blueprints are Unreal's visual scripting: nodes and wires, typed pins, comment boxes, "collapse to function".
The debugger highlights the wires as they run and shows the values on them.

**Steal**

- **Values on the wires.** While the game runs you can see what flows where. For MyRpg's graph views: on an arrow from
  `WisdomMod` to `ArmorBase`, show `+3`, for the sample character.
- **Collapse a cluster into one named box.** The answer to clutter is grouping with a name, which MyRpg already has:
  a layer is a named box, a group is a named set of boxes.

**Avoid**

- **The graph as the source.** At scale Blueprints become "spaghetti", a word the community uses in thread titles. They are
  stored as binary files that git cannot diff or merge, so teams lock files and buy third-party merge tools.
  MyRpg's rules are short, readable lines; a node editor as the way to *write* them would be a step back.
  Graphs are good as views made from the YAML, not as what is saved.

```
  as a node graph (to write)                    as YAML (to write), graph (to look at)
  [Base]--ArmorBase-->(at_least)--+             ArmorBase:
  [DexterityMod]--------->(+ 10)--+               at_least: 10 + DexterityMod
  [WearingArmor]-->(== 0)-->(if)--+               if: WearingArmor == 0
  six boxes, nine wires                         three lines
```

## 11. Godot's inspector

Godot shows the properties of the selected object as a typed form, generated from what the script exports.
A property that differs from its default shows a **revert** arrow, and a filter shows only the changed ones.
Resources are saved as `.tres` text files, friendly to version control.

**Steal**

- **Show what differs from the default.** In MyRpg terms: in a layer view, the values this layer changes; in a sheet view,
  the values that are not what `Base` starts them at; in a house-rule layer, what it changes against the official rules.
  "What is special here" is often the only thing worth reading.
- **A typed form generated from the data, saved as text.** The form is a view; the file is the truth.

**Avoid**

- **One object at a time.** The inspector shows the selected node and nothing about who else touches the same property.
  For rules, "who else changes AC?" matters more than "what does this layer change?", so a MyRpg inspector should carry
  the references (see LSP) next to every value.

## 12. Machinations.io

A web tool to model game economies as diagrams: sources, pools, drains, converters, gates, connected by resource flows.
The diagram **runs**, step by step or many times, and charts the values over time.

**Steal**

- **Run it many times and plot the curve.** The balance question is rarely "what is AC at level 4" and often
  "how does it grow from 1 to 20, and how does it compare with another build". For MyRpg: a chart of a value across
  the 20 levels of a class, or two builds side by side, computed by the engine for each level.

  ```
  HP by level, Constitution 14, the fixed hit points of each level
  (worked out by hand from the D&D rules here; the real view would ask the engine)

  level         1     5    10    15    20
  Barbarian    14    50    95   140   185   ##############################
  Wizard        8    32    62    92   122   ####################
  ```

**Avoid**

- **A model of the game that is not the game.** A Machinations diagram is drawn next to the real game data and kept in step
  by hand. For MyRpg the chart must come from the rulebook itself; there is nothing to draw and nothing to keep in step.

## 13. CastleDB and spreadsheet-driven game data

CastleDB is a "structured spreadsheet" for game data: each sheet has a typed column model, a column can reference a row
of another sheet (picked from a list), and the data is saved as line-broken JSON so git can diff and merge it.
Many studios use Google Sheets or Excel the same way.

**Steal**

- **A table for many things of one kind.** 37 weapons and 49 spells are a table, not 86 files to open one by one.
  Rows are layers of one group, columns are their `about` facts, their groups and the values they change.
  Sorting, filtering and comparing are free; "which simple weapons are finesse?" is a glance.

  ```
  group: Simple Weapon, Martial Weapon
  name        groups           Properties                         Weapons  proficiency from
  ----------  ---------------  ---------------------------------  -------  -------------------------
  Dagger      Simple Weapon    Finesse, light, thrown (20/60)     1        SimpleWeaponProficiency
  Longsword   Martial Weapon   Versatile (1d10)                   1        MartialMeleeProficiency
  ...
  ```

- **A reference cell is a picker, not free text.** A `from` or a `groups` cell offers the layers and groups that exist.

**Avoid**

- **Tables for things that are not alike.** A class has levels, choices, parts that wait for other layers. A grid cannot show that
  and a spreadsheet hides formulas inside cells. Tables are a view for *uniform* groups (weapons, spells, armor, skills),
  and editing a cell must write back the one YAML line it shows. Using a shared spreadsheet as the source also loses
  review and history, which the YAML in git has today.

## 14. Obsidian graph view, backlinks and local graph

Obsidian is a notes app. Its **global graph** draws every note and link; the **local graph** draws only the notes around
the one you are on, to a chosen depth; the **backlinks** pane lists the notes that link here, with the line around each link.

**Steal**

- **The local graph and the backlinks pane.** The neighbourhood of one thing, one or two steps out, is readable and useful:

  ```
                    Cleric 1 ---adds_to---> Cleric Spell List
                       |                         ^
                     offers                      |
                       v                     adds_to
  Bless <--brings-- Life Domain 1           Cleric 3 (2nd-Level Cleric Spell)
  ```

  And "what links here" with the line of each link is the most used feature in many workflows.

**Avoid**

- **The global graph as the picture of the whole.** Users call it a pretty feature that stops being useful as the notes grow,
  and many say they open it once a month. A drawing of 600 layers and their links is a hairball. The big picture of a rulebook
  is better told with counts and groupings (files, groups, classes by level) than with every edge at once.

## 15. Excel

The most used rule engine in the world, written by people who do not call themselves programmers.
**Trace precedents** and **trace dependents** draw arrows to the cells a formula reads, or that read it, one level per click.
**Evaluate formula** works a formula out one piece at a time, underlining the next piece.

**Steal**

- **Click any value, see its formula and its value together, and walk the chain one step at a time.**
  MyRpg's `Explain` is trace precedents in text. The IDE can make each "reads" a link:
  click `ArmorBase` in the steps of `AC`, see the steps of `ArmorBase`, and so on, with a way back.
- **Step through one formula.** For a long condition like `Classes <= 1 or (Dexterity >= 13 and Wisdom >= 13)`,
  showing each part with its value tells at once which part made a check fail.

  ```
  Classes <= 1  or  (Dexterity >= 13  and  Wisdom >= 13)
  2 <= 1            15 >= 13               12 >= 13
  false         or  (true             and  false)          ==> false: the check fails on Wisdom
  ```

**Avoid**

- **The model is invisible until you click each cell.** In a sheet you see values, never the rules behind them, and nothing
  reviews them. MyRpg already avoids this by keeping rules as named lines in text; the IDE should not hide them behind a sheet view.

## 16. Dhall, CUE and Nickel playgrounds

Configuration languages with web playgrounds: write on the left, see the evaluated result on the right (as JSON or YAML),
with type or contract errors. CUE separates `eval` (show what is known so far) from `export` (fail if anything is not yet concrete).
Nickel's design notes say plainly that error messages are what make the tool useful.

**Steal**

- **Source on one side, the worked-out result on the other, in the browser, with nothing to install.** A "MyRpg playground"
  with the courier rulebook loaded and a two-line character is the best possible first contact for a new rule author,
  and the fastest way to share a question ("why does this give 3?") as a link.
- **Show what is still open, not only what failed.** CUE's "incomplete value" is MyRpg's open choice. A sheet with
  `Spells: pick 6, 5 picked` is not wrong, it is unfinished, and the IDE should say it in that tone.

**Avoid**

- **Errors in the language of the type system.** Unification and contract errors are precise and unreadable to a DM.
  MyRpg's messages are already in plain words; the IDE must show them as they are, not wrap them in a code.

## 17. Storybook

Storybook shows UI components in isolation as **stories**: named example states kept in files, with **controls** to change
the inputs live, and the same stories run as tests, with visual diffs between versions.

**Steal**

- **Sample characters as stories.** A folder of small characters, each a named case: "Cleric 3, Wis 16",
  "Fighter 4 Champion in chain mail", "Monk 1 without armor". Every edit re-works all of them, and the IDE shows
  which sheets changed and how:

  ```
  You changed classes/cleric.yml, line 41
    cleric-3.yml        ClericSpellSaveDC   13 -> 14
    life-cleric-5.yml   ClericSpellSaveDC   14 -> 15
    fighter.yml         no change
    monk-1.yml          no change
  ```

  This answers "did my change break something else?", which a single preview (Inky) cannot.
  MyRpg's tests already hold such characters; the IDE would make them visible.
- **Controls for the typed-in numbers.** A slider for `Wisdom` or a level picker on a story, to see a formula respond.

**Avoid**

- **Diffs of pictures.** Visual snapshots are noisy. A MyRpg sheet is text, so its diff is text: a value, old and new.

---

## Also worth a look: two character builders with editors

These were not on the list, but they are the closest relatives of MyRpg.

- **Hero Lab** (Lone Wolf). Game data written in an editor; logic in "eval scripts", each with a **phase** and a **priority**
  number that decides when it runs, like `Pre-Level` at `10000`. Forums are full of timing questions.
  *Steal:* a debug window that lists what changed a value. *Avoid:* ordering knobs. MyRpg's repeat-until-it-settles engine has
  none, and the IDE must not bring them back as "advanced settings".
- **PCGen.** Rules as plain-text, tab-separated `.lst` files that anyone can edit, which built a large homebrew community.
  *Steal:* the proof that plain-text rules invite contributors. *Avoid:* dense one-line records nobody can read without a manual,
  and a GUI editor that fell behind the format, so people went back to Notepad.

---

## The patterns that recur

1. **The text stays the source; pictures are views of it.**
   Godot (`.tres`), CastleDB (line-broken JSON), Foundry's YAML packs, Inky (plain `.ink`) keep text as the truth.
   The tools that made the visual the only home (Blueprints, articy, D&D Beyond forms) paid in diffs, merges or ceilings.
   *For MyRpg:* every view writes back to a YAML line, and "open as YAML" is always there.

2. **A live result beside the source, from the real engine.**
   Inky, the playgrounds, Roll20's sandbox, Excel. The one that cheats (Roll20's preview) is the one users warn about.
   *For MyRpg:* the preview is the engine's sheet, the one the console prints.

3. **Keep the test case across edits, and keep more than one.**
   Inky fast-forwards to your last choice; Storybook keeps many named states and diffs them.
   *For MyRpg:* sample characters are decisions only, so replaying them after an edit is free; show which sheets changed.

4. **Navigate by references; draw only the neighbourhood.**
   LSP's definition and references, Obsidian's backlinks and local graph, Excel's one-step tracing, Twine's Go To.
   Global maps (Obsidian's graph, Twine's map at scale) are pretty and little used.
   *For MyRpg:* "who reads this, who changes this, who offers this" is the core of the big picture.

5. **Zoom in levels, not one giant canvas.**
   articy's nested flow, Blueprint's collapse to function, an editor's outline.
   *For MyRpg:* rulebook, then file or group, then layer, then level, then line. Each level a readable size.

6. **Problems in place and in one list.**
   Twine's X on a broken arrow, Inky's issue browser, LSP diagnostics.
   *For MyRpg:* the mistakes exist already with file and line; put them under the line and in a list.

7. **The right shape for the job: a table for many alike, a form for one, text for anything.**
   CastleDB and spreadsheets for uniform data, Godot and D&D Beyond for one object, text when neither fits.
   *For MyRpg:* tables for weapons, spells, armor and skills; a form for a new item or feat; YAML for a class.

8. **"Where does this number come from" is the debugger.**
   Excel's tracing, Hero Lab's debug list, Foundry's lack of it (users copy keys from other effects and run console scripts).
   *For MyRpg:* `Explain` already exists. Make each "reads" a link, and step through a formula or a check part by part.

9. **People author by copying something close.**
   D&D Beyond's templates, Foundry's advice to copy an existing effect.
   *For MyRpg:* "new layer like this one" is the first button a DM needs.

10. **A base, and a table's changes on top of it, kept apart.**
    Fantasy Grounds layers rulesets and extensions; the trap is overriding whole objects.
    *For MyRpg:* house rules as a small rulebook beside `dnd5e` that adds layers and checks,
    and a view of what it changes against the base.

11. **Run it many times to see the shape.**
    Machinations' runs and charts, Storybook's stories as tests.
    *For MyRpg:* a value across 20 levels, or two builds side by side, computed by the engine.

12. **Ordering knobs are a smell.**
    Hero Lab's phase and priority, Foundry's change priorities. Authors spend forum threads on them.
    *For MyRpg:* the engine has none; the IDE should keep it that way.

### What this suggests, in one paragraph

Most of the value is in a **language server for rule files** (completion of names, references, rename, the existing mistakes as
diagnostics, code lens with counts, a value for a sample character at the end of a line) plus a **live sheet panel** that replays
a few sample characters after every save and shows what changed. That works inside VS Code with no new editor.
On top of it, a few **views made from the same data**, each answering one question: a table per group, the neighbourhood of
one layer or one value, a chart across levels, and a form for a DM who makes one new thing by copying a close one.
A global graph and a node editor for writing rules are the two ideas the prior art warns against most.

---

## Sources

- Red Hat YAML language server: https://github.com/redhat-developer/yaml-language-server and https://github.com/redhat-developer/vscode-yaml
- LSP specification 3.17 and 3.18: https://microsoft.github.io/language-server-protocol/specifications/lsp/3.17/specification/
- VS Code programmatic language features: https://code.visualstudio.com/api/language-extensions/programmatic-language-features
- Foundry VTT active effects: https://foundryvtt.com/article/active-effects/ ; change types: https://foundryvtt.com/api/variables/CONST.ACTIVE_EFFECT_CHANGE_TYPES.html ; system development: https://foundryvtt.com/article/system-development/ ; LevelDB packs and YAML sources: https://foundryvtt.com/article/v11-leveldb-packs/ , https://pumbers.github.io/game-manglement/articles/vtt_compendia_building
- Fantasy Grounds ruleset layering: https://fantasygroundsunity.atlassian.net/wiki/spaces/FGCP/pages/996644522/Ruleset+-+Layering ; extensions: https://fantasygroundsunity.atlassian.net/wiki/spaces/FGCP/pages/996645657/Developer+Guide+-+Extensions ; scripting: https://fantasygroundsunity.atlassian.net/wiki/spaces/FGCP/pages/996644496/Ruleset+-+Scripting ; reload: https://www.fantasygrounds.com/forums/archive/index.php/t-21534.html
- D&D Beyond homebrew: https://www.dndbeyond.com/posts/1103-how-to-create-a-homebrew-magic-item-using-d-d , https://www.dndbeyond.com/posts/1104-same-vision-new-version-updating-published , https://www.dndbeyond.com/forums/d-d-beyond-general/bugs-support/23505-homebrew-item-cannot-add-feat , https://www.dndbeyond.com/forums/dungeons-dragons-discussion/homebrew-house-rules/21916-what-additional-modifiers-would-you-like-to-see?page=5
- Roll20: https://help.roll20.net/hc/articles/360037773413 , https://wiki.roll20.net/BCS/Editor , https://wiki.roll20.net/BCS/Sandbox
- articy:draft: https://articy.com/en/articydraft/feature-list/ , https://www.articy.com/help/adx/Presentation_Simulation.html , https://www.articy.com/help/Flow_Objects_FlowFragment.html
- Twine: https://twinery.org/1/doc/twine/map.html , Twine 2.2.1 and 2.8.1 release notes (https://mac.softpedia.com/progChangelog/Twine-Changelog-69040.html , https://www.softpedia.com/progChangelog/Twine-Changelog-147920.html), https://emshort.blog/2017/06/13/twine-gardening/
- Inky: https://github.com/inkle/inky
- Unreal Blueprints: https://dev.epicgames.com/documentation/en-us/unreal-engine/collapsing-graphs-in-unreal-engine , https://forums.unrealengine.com/t/spaghetti-what-can-we-do-about-it-messy-blueprints/13336 , https://forums.unrealengine.com/t/pain-of-unreal-engine-binary-assets/24394 , https://forums.unrealengine.com/t/open-source-bpmerge-deterministic-3-way-merge-for-unreal-engine-blueprints/2722265
- Godot: https://docs.godotengine.org/en/stable/tutorials/editor/inspector_dock.html , https://docs.godotengine.org/en/4.7/tutorials/scripting/resources.html
- Machinations: https://machinations.gitbook.io/docs/connections/resource-connections , https://dev.to/goldenxp/machinations-primer-2jfe
- CastleDB: https://github.com/ncannasse/castle , https://gamedeveloper.com/programming/beyond-scriptable-objects-unity-data-management-with-castledb
- Obsidian: https://obsidian.md/help/plugins/graph , https://forum.obsidian.md/t/whats-the-point-of-the-graph-view-how-are-you-using-it/71316 , https://www.eleanorkonik.com/its-not-just-a-pretty-gimmick-in-defense-of-obsidians-graph-view
- Excel: https://support.microsoft.com/office/display-the-relationships-between-formulas-and-cells-a59bef2b-3701-46bf-8ff1-d3518771d507 , https://www.goskills.com/Resources/Formula-auditing-tools-Excel
- CUE: https://cuelang.org/docs/concept/using-the-cue-export-command/ , https://pkg.go.dev/github.com/cue-sh/playground ; Nickel: https://github.com/tweag/nickel/blob/6cf2902d3db768618e1d990c549671e308dd3ff4/RATIONALE.md , https://blog.tweag.io/blog/2021-01-22-nickel-contracts/ ; Dhall: https://github.com/travisbrown/dhallj/issues/185
- Storybook: https://storybook.js.org/docs/basics/writing-stories/ , https://storybook.js.org/blog/stories-are-tests/ , https://storybook.js.org/tutorials/ui-testing-handbook/react/en/visual-testing/
- Hero Lab: https://forums.wolflair.com/threads/evaluation-timing-confusion.64890 , https://github.com/Sklore/HL_DD_5e_Colab/wiki/4.-Common-Scripts
- PCGen: https://github.com/PCGen/pcgen , https://paizo.com/threads/rzs2lf4z
