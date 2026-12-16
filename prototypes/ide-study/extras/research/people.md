# Who would use a rulebook workbench, and for what

Research for the next step: an environment to see, change, build and debug a rulebook.
This page is about **people**: who comes, what they come to do, and what that says about
the ideas on the table: a blockish big picture, going down to the YAML, a linter, search and references,
and one tool or two.

Every story uses the project's real names. Every "today" block is real output: the console program
(`src/MyRpg.Cli/bin/Debug/net10.0/myrpg.dll`, as built in the repository) run on `rules/dnd5e`, or on a copy of it
in the scratch folder when a story changes a rule. Nothing in `C:\Code\MyRpg` was changed.
[How this was checked](#how-this-was-checked) lists the files.

## In short

- **Four people, four first questions.** The rule author asks "is the rulebook right?", the DM "what does this change at my table?",
  the player "why is my sheet like this?", the engine developer "what did my change break?".
- **Twenty stories need few things.** Four capabilities carry most of them: explain a number (also *why not*),
  show what changed on real characters, references by meaning, and every mistake at once, while typing.
  Blocks and graphs come after, as views on top of those four.
- **"The big picture" is three pictures.** The map of a rulebook (layers, groups, choices), the stack of a character (layers),
  and the tree of a number (values). They answer different questions. One block picture for all three would mix them up.
- **Blocks lie in four places in this engine:** order (it changes no number), flow (rules read each other in passes, not left to right),
  `at_least` (the best one wins, nothing sums), and text features (a weapon line cannot be plugged into). Any picture must show those truths.
- **Text wins for formulas, prose and comments; structure wins for wiring across files, tables written as steps, and repetition.**
  So the YAML stays the source and is edited as text. Blocks are read-only lenses that click back to the line.
  A form is right in one place: making a new layer from one that exists.
- **Of linter, search and references, references matter most**, then live mistakes (with warnings for what loads fine and is wrong).
  Plain text search is table stakes. Over all, the most needed thing is none of the three: it is the preview of what changed (8 of 20 stories).
- **One core, two faces.** A workbench for the author (text first) and a table for the DM (party first), on the same core.
  What the player needs is the explain panel, which both faces have.
- **The DM is the right person for homebrew that adds**: an item, a spell, a feat. Groups wire it in without touching the author's files.
  **Changing** what the author wrote is a fork today. That is the biggest open question this research found: house rules.

## The four people at a glance

| | Rule author | DM | Player | Engine developer |
|---|---|---|---|---|
| **Writes** | A whole game: `rules/dnd5e`, 45 files, 5368 lines, 299 layers | One homebrew file, a handful of layers | Nothing of the rules. Their character file, maybe | C# in `src/`, tests in `tests/` |
| **Knows** | Every keyword, the book | The game well, the keywords barely | Their character | The engine, the keywords |
| **First question** | Is it right? | What does this change? | Why is it like this? | What did I break? |
| **Fears** | A rule that loads fine and is wrong. A rename that breaks things far away | Breaking the party's sheets. Not knowing how far a change reaches | "The app is wrong" and no way to tell | A sheet that changed somewhere nobody looked. Docs that drift |
| **Comes** | Every day while writing a game | Before a session, an hour a week | At level-up, and at the table | With each feature or bug |
| **Starts at** | A file, or a number that looks wrong | The party | The sheet | A test, or a bug report |

A fifth person shows up quietly: **whoever reviews a change to a rulebook**, in a pull request. They read a git diff of YAML.
The most useful thing they could get is the same as the DM's: "these sample characters changed like this".

---

## The rule author

### A1. "Does my Cleric match the table in the book?"

> I wrote `classes/cleric.yml`, levels 1 to 20. The SRD has a table: cantrips known 3, then 4 at level 4, 5 at level 10.
> Channel Divinity once from level 2, twice from 6, three times from 18. Is every number at the right level?

**Today.** The YAML says it as steps, one level at a time, and the steps are far apart in the file:

```yaml
  1:
    sheet:
      ClericCantrips: { at_least: 3 }
  ...
  4:
    sheet:
      ClericCantrips: { at_least: 4 }
  ...
  10:
    sheet:
      ClericCantrips: { at_least: 5 }
```

To see the table, the author writes it again by hand, as a test: `ClericTests.Table` has 20 `TestCase` lines.
The console prints one character at one level.

**What would help.** A table built from the YAML: take a sample character, add the next level, write down the values the author names.

```
  Cleric, level by level                                        - : not on the sheet yet
  level  Proficiency  ClericCantrips  ChannelDivinityUses  DestroyUndeadCR  SpellSlots1  SpellSlots2
      1            2               3                    -                -            2            -
      2            2               3                    1                -            3            -
      3            2               3                    1                -            4            2
      4            2               4                    1                -            4            3
      5            3               4                    1              0.5            4            3
      6            3               4                    2              0.5            4            3
     ...
     18            6               5                    3                4            4            3
```

The author puts it next to the book. A cell they check can be pinned as expected, and a pinned table *is* the test that
`ClericTests.Table` is today. The same view shows `spell-slots.yml`, which is written as steps with `at_least` and skips
levels 12, 14 and 16 on purpose: as a full grid, the skipped levels stop looking like mistakes.

It knows no class: it adds the next level of a layer that has `levels`, or raises a value. For the couriers it would raise `Grit` from 0 to 5
and show `Stamina` and `Load`.

### A2. "I wired a subclass across two files. Is every part at the right level?"

> I'm writing the Oath of Devotion. The Paladin asks for an oath at level 3. The oath's parts join with Paladin 3, 7, 15 and 20.
> Did I put Aura of Devotion at 7, and not at 8?

**Today.** The two ends sit in two files:

```
# classes/paladin.yml, level 3                 # classes/oath-of-devotion.yml
    choose:                                    name: Oath of Devotion
      Sacred Oath:                             groups: Sacred Oath
        pick: 1                                with:
        from: Sacred Oath                        Paladin 3: ...
                                                 Paladin 7:
                                                   features:
                                                     Aura of Devotion: ...
```

A typo in a name is refused: `Oath of Devotion has a part with 'Paladn 7', which is no layer.`
A wrong level, `Paladin 8`, loads fine, and is wrong.

**What would help.** A timeline of the levels, with every part that waits for one of them snapped under it:

```
  level            1  2  3  4  5  6  7  8  9 10 11 12 13 14 15 16 17 18 19 20
  Paladin asks       FS Oa AS          AS          AS          AS       AS
  Oath of                *           *                       *              *
  Devotion               |           |                       |              |
                         Sacred      Aura of                 Purity         Holy
                         Weapon,     Devotion                of             Nimbus
                         Turn the                            Spirit
                         Unholy

  FS asks for a Fighting Style   Oa asks for a Sacred Oath   AS asks for an Ability Score Improvement
  *  a part of the oath, joining with that Paladin level
```

Against the book, a part at 8 shows at once. The tool says "a layer with `levels`, and the parts that wait for its levels".
It never says "class" or "subclass".

### A3. "I changed one name. What did the engine refuse?"

> I renamed the group `Fighting Style` to `Combat Style` in `fighting-styles.yml`, on its six `groups:` lines.

**Today** (on a copy):

```
classes\champion.yml, line 28: Champion with Fighter 10 offers 'Fighting Style' for Additional Fighting Style, which is no layer and no group.
```

The message is good: file, line, what is wrong. But there is one at a time, and only after a run.
Fix `champion.yml`, run again, and `fighter.yml`, line 46, comes next. `Rulebook` and `RuleFile` throw at the first mistake they meet.

**What would help.** Every mistake at once, underlined at its line while the author types, each with a way out:
"did you mean `Combat Style`, the group of 6 layers?". The engine would collect its mistakes instead of throwing the first.

### A4. "Rename it properly, everywhere it belongs."

> Fine, I want the rename. Where is `Fighting Style`?

**Today.** A text search finds 31 lines in the YAML and 14 in the docs. They are five different kinds of name:

```
  "Fighting Style" in rules/dnd5e

  a group          groups: Fighting Style                 6 layers in fighting-styles.yml
  offered by       from: Fighting Style                   fighter.yml 46, champion.yml 28
  a choice name    Fighting Style:  (under choose)        Fighter 1, Paladin 2, Ranger 2
  a feature name   Fighting Style: You adopt one style    Fighter 1, Paladin 2, Ranger 2
  part of names    Defense Fighting Style, ...            6 layers, and named one by one in paladin.yml and ranger.yml
```

Renaming the group touches 8 of the 31 lines. Renaming the *choice* touches 3 lines of rules, and also every saved character that answered it.
Tried on a copy: rename the choice of Fighter 1, and the rulebook loads fine. The sample character does not:

```
fighter.yml, line 27: no layer of the character asks for Fighting Style of Fighter 1.
```

The author never sees that break: character files live outside the rulebook folder, and they have to.

**What would help.** A rename that knows the kind of name (group, choice, layer, value, feature) and shows every line it will touch first.
Sample characters kept next to the rulebook, so the rename fixes their `picks` too, and loading them is a test.

### A5. "Who else raises ArmorBase?"

> I'm adding Draconic Resilience: 13 + Dexterity without armor. Before I write it: who gives `ArmorBase`, who reads it,
> and what does a monk who is also a sorcerer get?

**Today.** A text search, then reading each hit. The steps of one character show only the steps that applied to it.

**What would help.** The references of a value, split by what they do with it:

```
  ArmorBase
  gives   Base                                at least 10 + DexterityMod                     if WearingArmor == 0
          Monk 1                              at least 10 + DexterityMod + WisdomMod         if WearingArmor == 0 and WieldingShield == 0
          Barbarian 1                         at least 10 + DexterityMod + ConstitutionMod   if WearingArmor == 0
          Draconic Bloodline with Sorcerer 1  at least 13 + DexterityMod                     if WearingArmor == 0
          Padded Armor ... Plate Armor (12)   at least 11 + DexterityMod ... 18
  reads   Base                                AC: ArmorBase

  every line is at least: the best one that applies wins
```

The last line the tool can say from the operations alone, knowing nothing of D&D.
Then the README's known gap, "the rules keep the Unarmored Defense the character got first, the sheet keeps the better one",
is a choice the author makes with open eyes.

---

## The DM

The DM knows the game and barely knows the keywords. They copy what exists and change it.
They want to add to the author's rulebook, not edit it, and they want to see what it does to **their** party before Friday.

### D1. "My homebrew Flame Tongue should add 2d6 fire to the attack line of any sword."

**Today.** Three things stand in the way, and nothing says so:

- There is no "sword". `Longsword`, `Shortsword`, `Greatsword`, `Rapier` and `Scimitar` are in the group `Martial Weapon`, with the axes and the whips.
- The attack line is a text that belongs to the weapon. Another layer cannot add to it:
  ```yaml
  name: Longsword
  features:
    Longsword: "{signed(MeleeAttack + LongswordProficiency * Proficiency)} to hit, 1d8{signed(MeleeDamage + OneHandedDamage)} slashing damage."
  ```
- The line reads five values: `MeleeAttack`, `LongswordProficiency`, `Proficiency`, `MeleeDamage`, `OneHandedDamage`.
  Those are the only hooks. None of them holds dice.

What works today is a copy, tried on a copy of the rules:

```yaml
# homebrew/flame-tongue.yml
# A Flame Tongue longsword: the Longsword, copied, with its fire in words.
name: Flame Tongue Longsword
groups: Martial Weapon
stacks: true
about:
  Properties: Versatile (1d10), magic
sheet:
  Weapons: 1
  LongswordProficiency: { at_least: MartialMeleeProficiency }
features:
  Flame Tongue Longsword: "{signed(MeleeAttack + LongswordProficiency * Proficiency)} to hit, 1d8{signed(MeleeDamage + OneHandedDamage)} slashing damage, and 2d6 fire while it burns."
```

```
  Flame Tongue Longsword (Flame Tongue Longsword)
    Properties  Versatile (1d10), magic
    +5 to hit, 1d8+5 slashing damage, and 2d6 fire while it burns.
```

It works, and it is easy to get subtly wrong: forget `Weapons: 1`, and a fighter with Dueling who holds a dagger too still gets +2.
All 37 weapons of the rulebook have that line.

**What would help.**
- "New layer like this one": copy `Longsword` into the DM's homebrew file, name it, and change only what differs.
- On any text line, show its hooks: "this line reads these 5 values; a layer can raise them; nothing else reaches the line".
- Say plainly when a change is words only: "2d6 fire is in the text; no number changes".
- A note for the warning list: "every other layer in `Martial Weapon` adds 1 to `Weapons`; this one does not".

The honest limit belongs to the *rulebook*, not to the tool: "any sword" and "extra dice on a line" need a group and a value the author adds.
The tool's job is to make that ceiling visible, so the DM asks the author instead of fighting the YAML.

### D2. "+1 to hit with melee weapons. What does it change for my party?"

> I gave Borin Gauntlets of the Brawler.

```yaml
# homebrew/items.yml
name: Gauntlets of the Brawler
sheet:
  MeleeAttack: { add: 1 }
features:
  Gauntlets of the Brawler: +1 to hit with melee weapons.
```

**Today.** Print the sheet twice and compare by eye. Here with `diff`, for a fighter with Strength 16 and Dexterity 14,
holding a longsword and a dagger (the lines that changed, put side by side):

```
                        without     with the gauntlets
  MeleeAttack                 3     4
  FinesseAttack               3     4
  MonkWeaponAttack            3     4
  Unarmed Strike      +5 to hit     +6 to hit
  Longsword           +5 to hit     +6 to hit
  Dagger              +5 to hit     +6 to hit
```

The same gauntlets on the same fighter with Dexterity 18:

```
                        without     with the gauntlets
  MeleeAttack                 3     4
  MonkWeaponAttack            3     4
  Unarmed Strike      +5 to hit     +6 to hit
  Longsword           +5 to hit     +6 to hit
  Dagger              +6 to hit     +6 to hit             not in the diff: no change
```

The dagger is finesse. Its attack takes Dexterity when Dexterity is better (`FinesseAttack: if(StrengthMod >= DexterityMod, MeleeAttack, DexterityMod)`),
and the +1 rides on `MeleeAttack`. The words say "melee weapons", the numbers say "melee weapons used with Strength".
Maybe that is what the DM wants, maybe not. Either way they should see it before the table does.

**What would help.** The party in the margin. Every change to a rule shows, for each character the DM keeps, only what changed:
the values, the lines of text, the checks, the choices that opened. This is the DM's main screen, more than any picture of the rules.

### D3. "Where will my new cantrip show up?"

> I made Frost Spark, a cantrip for wizards. I put it in `Wizard Cantrip`, like Fire Bolt.

**Today.** Nobody tells. The answer takes three hops through three files:

```
  Frost Spark  -- groups -->  Wizard Cantrip
                                 |
                                 +-- Cantrips of Wizard 1           from: Wizard Cantrip        expected
                                 +-- Cantrip of High Elf            from: Wizard Cantrip        a race! surprise
                                 +-- Cantrips of Pact of the Tome   from: every cantrip group   a warlock boon
```

The High Elf is the surprise: a race offers the wizard list. It is right by the book, and the DM did not think of it.

The same question bites the other way with a homebrew fighting style. Put "Blind Fighting Style" in the group `Fighting Style`, and:

```
  Fighter 1                  from: Fighting Style                            offered
  Champion with Fighter 10   from: Fighting Style                            offered
  Paladin 2                  from: [Defense ..., Dueling ..., ...]  4 names  NOT offered
  Ranger 2                   from: [Archery ..., Defense ..., ...]  4 names  NOT offered
```

**What would help.** "Where does this show up": for a layer, every choice that offers it, through every group and every `adds_to`,
and the choices that *could* but list their options by name. It is a references query, two or three hops deep.

### D4. "Does my new feat stack with Grappler?"

```yaml
# homebrew/feats.yml
name: Brawny
groups: Feat
sheet:
  Strength: { add: 1 }
  AthleticsProficiency: { at_least: 1 }
features:
  Brawny: You count as one size larger when you grapple, shove, carry, push, drag or lift.
```

**Today.** The DM's "stack" and the engine's `stacks` are different words. In a rule file, `stacks: true` means
"a character can have this layer more than once". The DM means "do they work together".
The answer is in two halves, and the engine knows only one:

```
                Brawny                     Grappler
  numbers       raises Strength            its check reads Strength:  Grappler needs Strength 13 or higher
                                           --> Brawny can make Grappler's check pass
  words         one size larger            advantage on a creature you grapple; pin it
                in a grapple               --> both are about grapples: the engine cannot judge, read them together
```

And the reach: `groups: Feat` puts Brawny in all 63 choices that offer a feat, the Ability Score Improvements of 12 classes.

**What would help.** Two layers side by side: the values each gives and reads, where they meet, and their words next to each other.
One line that never lies: "the engine judges numbers; these two also meet in words". Never a green "no conflict".

A third of the rulebook is words only: 106 of the 299 layers written change no number (most spells, the metamagic options,
the dragon ancestors, three fighting styles). For those, the engine enforces nothing, and the tool should say so.

### D5. "At our table every level gives the whole hit die."

**Today.** The DM's first try, as a layer in their homebrew folder:

```yaml
# homebrew/house-rules.yml
name: Max Hit Points
sheet:
  HP: { add: 3 * ClericLevel + 4 * FighterLevel }
```

It loads: the rulebook gives both values somewhere. The fighter's sheet does not:

```
Max Hit Points (HP: add 3 * ClericLevel + 4 * FighterLevel) reads 'ClericLevel', which nothing defines.
```

A fighter has no `ClericLevel`; `base.yml` starts `Level` at 0, not each class level. The ways out:

| Way | Today? | Cost |
|---|---|---|
| Edit the hit dice in the 12 class files (24 lines: each level 1, each "as first class") | yes | A fork of the author's files: every new version of the rulebook is merged by hand. |
| Start `ClericLevel: 0` and the other eleven in `base.yml` | yes | A fork too, smaller. |
| A layer with parts that wait for each class (below) | yes | Add-only. The DM needs to know `with`. |
| A keyword to change a layer from another file | no | Engine work, and a new idea in the rule files. |

The add-only way works, tried on a copy:

```yaml
name: Max Hit Points
with:
  Cleric 1:
    sheet:
      HP: 3 * ClericLevel
  Fighter 1:
    sheet:
      HP: 4 * FighterLevel
```

```
HP 18
  Base                           add 3  reads ConstitutionMod, Level
  Base: Fighter as first class   add 4
  Fighter 1                      add 6  reads FighterLevel
  Max Hit Points with Fighter 1  add 4  reads FighterLevel
  Dwarf: Hill Dwarf              add 1  reads Level
```

And it is wrong at level 1, where the first class already gives the whole die: HP should stay 14. The party preview (D2) shows `HP 14 -> 18`
on a level-1 character, and the DM sees it before the table does.

**What would help.** A home for house rules that sits on top of the author's folder and never edits it (a `homebrew/` subfolder works today,
for anything that adds). When a tweak can only be an edit, the tool says so and keeps the edit as a visible patch against the author's file.
Whether the engine should get a way to change a layer from another file is a decision for later: see [Open questions](#open-questions).

### What does not fit yet: the goblin boss

"Make me a goblin boss for Friday" is a common DM job, and the rules have no creatures. A stat block is mostly typed numbers.
The engine could hold one (`base:` in a character file can name any layer), but the D&D `Base` asks for a first class and checks one race,
so a creature needs a base layer of its own, written by the author. Layers pay off for creatures as templates and variants
("Skeleton" on any creature, "Elite" on any goblin), not for a one-off block. The DM face should not lead with monsters until the rulebook has them.

---

## The player

The player edits no rule. They read their sheet and want each number to make sense.
Their stories are all "why", and half of them are "why not".

### P1. "Why is my cleric's AC 18? And why doesn't my Dexterity count?"

**Today**, for Sister Maren, a Hill Dwarf cleric in chain mail with a shield:

```
AC 18
  Base    add 16  reads ArmorBase
  Shield  add 2

ArmorBase 16
  Chain Mail  at least 16
```

The "why" is there, in two lookups. The "why not" is missing: the line of `base.yml` that would use Dexterity,
`ArmorBase: { at_least: 10 + DexterityMod, if: WearingArmor == 0 }`, did not apply, so it is not listed at all.

**What would help.** One tree you can open, with the lines that did not apply and the reason:

```
  AC 18
  +-- Base     add ArmorBase                         16
  |   ArmorBase 16                                   the best that applies wins
  |   +-- Chain Mail  at least 16                    wins
  |   +-- Base        at least 10 + DexterityMod     did not apply: WearingArmor == 0 is false
  |                                                  (WearingArmor 1, from Chain Mail)
  +-- Shield   add 2
```

The engine keeps no step for a line whose `if` is false. Keeping it, marked, is engine work, and it is game-neutral.

### P2. "I picked four spells and it still says pick 4."

**Today.** Her file picks `Spells: [Bless, Healing Word, Shield of Faith, Guiding Bolt]`. The console prints:

```
  Spells, for Cleric 1 (now: Bless, Healing Word, Shield of Faith, Guiding Bolt): pick 4 of
    Bane
    Bless
    Command
    ...
```

Four asked, four picked, still open, and no reason. The reason: Life Domain brings Bless at Cleric 1, so a pick of Bless is refused.
Bless is still in the list of options.

**What would help.** An open choice that says why, per pick:

```
  Spells, for Cleric 1: pick 4                                     open
    Bless            you have it already: Life Domain with Cleric 1 brings it. Pick another.
    Healing Word     fits
    ...
  options
    Bless            (you have it)
    Cure Wounds      (you have it)
```

`Character.OpenChoices` knows an answer does not fit, not why. Saying why is engine work, and game-neutral.

### P3. "Grappler, or +2 Strength, at Fighter 4?"

**Today.** Borin's file, two ways, printed twice, compared:

```
                      Strength +1, Strength +1     Grappler
  Strength            18                           16
  StrengthMod         4                            3
  StrengthSave        6                            5
  Athletics           4                            3
  MeleeAttack         4                            3
  Unarmed Strike      +6 to hit, 5 bludgeoning     +5 to hit, 4 bludgeoning
  features                                         + Grappler (words only: advantage on a creature you grapple)
```

**What would help.** That table, from one click on the choice: each answer side by side, only what differs, and "words only" said where it is true.
It is the DM's preview (D2), pointed at one character and one choice.

### P4. "What do I get at Cleric 2? And could I take Wizard 1 instead?"

**Today**, the two sheets compared:

```
  Cleric 2      Level 1 -> 2, HP 12 -> 21, ClericSpellsPrepared 4 -> 5, SpellSlots1 2 -> 3, ChannelDivinityUses new: 1
                + Channel Divinity, Turn Undead, Preserve Life (Life Domain with Cleric 2)
                Spells, for Cleric 1: pick 4 -> pick 5          the choice opens again

  Wizard 1      Checks that fail
                  Wizard with another class needs Intelligence 13 (Wizard 1)
```

**What would help.** "Next" previews on the character: each level they could add, with what it gives, the choices it opens,
and the checks it would fail. The engine already does all of this; only the comparison is missing.

### P5. "I'm raging. Why doesn't my rapier hit harder?"

**Today**, a barbarian with Strength 14 and Dexterity 16:

```
  Rapier (Rapier)
    +5 to hit, 1d8+3 piercing damage.

FinesseDamage 3
  Base: Weapon Attacks  add 3  reads StrengthMod, DexterityMod

MeleeDamage 4
  Base: Weapon Attacks      add 2  reads StrengthMod
  Raging                    add 2  reads WearingHeavyArmor, RageDamage
```

The rage went to `MeleeDamage`. The rapier is finesse, and its damage took Dexterity, which is higher, so it never read `MeleeDamage`.
The console hints at it (`MeleeDamage` is missing from what `FinesseDamage` read) but does not say it.
The README lists this as a known gap: the player can attack with Strength instead, for less to hit and more damage.

**What would help.** The formula, with the branch it took:

```
  FinesseDamage 3     if(StrengthMod >= DexterityMod, MeleeDamage, DexterityMod)
                         StrengthMod 2 >= DexterityMod 3 ?  no  -->  DexterityMod 3
                         not used: MeleeDamage 4, which has your rage
```

The tool can do this alone: it works out each part of the formula again on the finished sheet.

---

## The engine developer

### E1. "I'm adding a keyword. How does the YAML read?"

> Before `adds_to` (#46) I wanted the Cleric and the Fiend written two or three ways, to pick the one that reads best.

**Today.** YAML in a C# string, `Rulebook.Parse`, run the tests. The standing rule is that the YAML that reads easiest wins,
so the developer needs to *read* candidates on real files, fast.

**What would help.** A scratch pad: YAML on one side, against the real `rules/dnd5e` plus the scratch file, and the sheet,
the steps and the mistakes on the other, live. It is the same panel the DM uses for homebrew.
On hover, each keyword shows its section of `docs/rule-files.md`, which stays the single source (the wiki plan says so).

### E2. "The sheet did not settle."

```
The sheet did not settle after 31 passes. Still changing: HP. A rule probably adds back a value it reads.
```

**What would help.** A pass inspector: pass by pass, which values changed and which rule changed them, and the loop drawn
from the reads (`HP` reads `HP`, or `A` reads `B` reads `A`). The wiki page "How a sheet is worked out" walks the same passes by hand,
on the couriers. The inspector is that page, live.

### E3. "A player says their number is wrong."

**Today.** Load the rulebook and their file, find the value, read the steps, cut the character down to the layers that matter,
write a test in the style of `ClericTests` by hand.

**What would help.** Open their file, click the number, see the tree (P1), then "copy as test": the character, the layers,
the picks and the value as it should be, written as a test the developer pastes into `tests/`.

### E4. "Did my engine change move any sheet?"

**Today.** 47 test classes with numbers picked by hand. A sheet nobody tested can change unseen.

**What would help.** A corpus of sample characters (every class at levels 1 to 20, the sample fighter, the couriers),
printed before and after the change, and the differences listed. It is exactly the DM's party preview (D2), run on the engine instead of the rules.
One feature, two people.

### E5. "Keep the docs, the messages and the tool saying the same, and keep them game-neutral."

**Today.** Every mistake message is in the table of `docs/rule-files.md`, kept by hand in the same pull request as the code.

**What would help.** The tool reads its help from the same doc, so nothing new drifts. And one test for every view of the tool:
does it make sense on `rules/couriers`, which has no classes, no levels and no ability modifiers?
A view that needs a D&D word to make sense is in the wrong place: that word belongs in the rulebook.

---

## What the stories share

| What the tool does | Stories that need it | Count |
|---|---|---|
| **Show what changed** on real characters: values, lines, checks, open choices | D2, D4, D5, P3, P4, E4, A1 (a table is many previews), A4 (sample characters break) | 8 |
| **References by meaning**: who gives, reads, offers, brings, waits for; where a layer shows up | A3, A4, A5, D1 (hooks of a line), D3, D4, E2 (loops) | 7 |
| **Explain a number**, with the lines that did not apply and the branch a formula took | P1, P5, D2, E3, A5 | 5 |
| **Every mistake at once**, live, at its line, with "did you mean" | A3, A4, D5, E1, E3 | 5 |
| **Sample characters kept with the rulebook** (the party, the fixtures) | A4, D2, D5, E3, E4 | 5 |
| **Tables and timelines**: sweep levels or a value; parts under their level | A1, A2, E4 | 3 |
| **New layer like this one** (a form from a template) | D1, D3, D4 | 3 |
| **Why a choice is open** | P2, P4 | 2 |
| **Pass inspector** | E2 | 1 |

The first four rows are the core, and the fifth is what the first one runs on. None of them is a picture of blocks.

---

## Challenging the ideas

### "A more layered, blockish way to see the big picture"

**"The big picture" is three different pictures.** Each has its own nodes and answers its own questions:

```
  1. The map of a rulebook          nodes: layers, groups, choices
     "how is the game wired?"       edges: groups, from, adds_to, brings, requires, with
     for: the author, the DM (D3)

        Fighter 1 ----- choose "Fighting Style" --+
        Champion with Fighter 10 -- choose -------+--> group Fighting Style
                                                        |  joined by
              +-----------+-----------+-----------+-----+------+--------------+
           Archery     Defense     Dueling    Great Weapon  Protection   Two-Weapon
           Ranged      AC +1 if    OneHanded  (words only)  (words only) (words only)
           Attack +2   armor       Damage +2
        Paladin 2 and Ranger 2 name four of them one by one, not the group


  2. The stack of a character       nodes: layers on this character
     "how is she built?"            nesting: picked for, brought by, part of
     for: the player, the DM

        Base                                  brings Weapon Attacks
          picked: Cleric as first class       HP +3, Wisdom and Charisma saves      Skills: open
        Player                                Strength 14, Dexterity 10, ...
        Cleric 1                              HP +5 x ClericLevel, spellcasting     brings Spell Slots
          picked: Life Domain
            part: Life Domain with Cleric 1   brings Bless, Cure Wounds
        Dwarf                                 Constitution +2, Speed 25, Darkvision 60
          picked: Hill Dwarf                  Wisdom +1, HP +1 per level
        Chain Mail                            ArmorBase at least 16
        Shield                                AC +2


  3. The tree of a number           nodes: values and steps
     "where does 18 come from?"     edges: reads
     for: everyone (P1)
```

The engine's word "layer" makes 1 and 2 sound like the same picture. They are not: the map has one node for `Life Domain`,
the stack has `Life Domain` and `Life Domain with Cleric 1` and, later, `with Cleric 2`, each in its place.

**What blocks are good at here:**
- Wiring that is spread over files. Every edge of the map is written at one end only: a choice names a group, a layer joins it,
  and neither file shows the other. Frost Spark (D3) is three hops.
- Tables written as steps: `spell-slots.yml`, the class tables (A1).
- Levels and the parts that wait for them (A2).
- Repetition: the Ability Score Improvement is written 63 times, the line `requires: <class> <level before>` 228 times.
  A structured view can fold them into one tile, "Ability Score Improvement at 4, 8, 12, 16, 19", and point at the one that differs.
- An overview for someone new: 12 classes and their subclasses, 9 races, 37 weapons, 12 armors and the shield, 73 spells, 1 feat.

**Where blocks lie, or get in the way:**

1. **Order.** A stack of blocks reads like layers in a paint program: the top one covers the ones below.
   Here the order changes no number. Every `add` comes first, then every `at_least`, then every `at_most`, whatever the order.
   ```
     what a stack seems to say        what the engine does
     [ Shield     ]  on top: wins     every add, then every at_least, then every at_most,
     [ Chain Mail ]                   again and again until nothing changes.
     [ Monk 1     ]                   Move Chain Mail to the top: nothing changes.
     [ Base       ]  covered
   ```
   So blocks of a stack must not be draggable to "change priority": there is none.
2. **Flow.** Arrows from Base to race to class to sheet look like one pass, left to right.
   The rules read each other in passes until nothing changes: the Monk's AC follows Wisdom even when an item raises Wisdom later.
   A picture of the flow needs a loop in it, not a pipeline.
3. **`at_least`.** Stacked bars that sum to AC would lie: `ArmorBase` is the best of its competitors, and the others lose.
   The picture must show winners and losers (A5, P1), not a sum.
4. **Text features.** A block "Longsword line" invites the DM to drop "2d6 fire" on it (D1). It is one sealed text with five hooks.
   The picture must show the seal and the hooks.
5. **Formulas.** As nested blocks, `if(CasterClasses <= 1, ceiling(PaladinLevel / 2), floor(PaladinLevel / 2))` is a dozen blocks for one line.
   A weapon line, with `signed`, dice and braces, would not fit on a screen.
6. **Scale.** 299 layers written, more than 500 once levels and parts are counted. A whole-rulebook graph is a hairball.
   The map is only useful centered on one thing: a group, a layer, a value, and a hop or two around it.
7. **Comments and layout.** The author's comments carry the intent: `# Heavy armor slows who is not strong enough for it: 1 yes, 0 no.`
   An editor that writes YAML from blocks tends to lose comments, reflow `{ add: 2 }` into the long form, and drop blank lines.
   In a project where readable YAML is the first rule, that is a deal breaker for editing, not for viewing.

**So:** blocks as read-only views (lenses) on the YAML, each focused on one thing, each element clicking back to its line.
The one place a form-like editor fits is a **new** layer from an existing one (D1, D3, D4): it writes a new file, so it reformats nothing.

### "Go down to the single YAML if necessary"

The idea, as phrased, puts the YAML at the bottom, for when it is necessary. The stories say it is the other way around for the author:
the YAML is where they live, and the views are where they go to check.

The YAML is the right level for:
- the source of truth: what git versions, what a pull request shows, what the docs teach;
- formulas, prose and comments (P5's formula, a spell's text, the comments of `base.yml`);
- copying a layer to make a new one, and editing many lines at once;
- precision: `Speed: { add: -10, if: Strength < 13 and SlowedByHeavyArmor == 1 }`.

It is the wrong level for:
- "where is this wired?" (D3, A2), "what does this change?" (D2), "why is it 18?" (P1): nobody should read YAML to answer those.

For the DM the order flips: they start at the party, and the YAML is one click away, always, never the start.
For the player the YAML never needs to show; the line it came from can, on demand.

### "Maybe a linter, search and references": which matter most

1. **References by meaning.** The most stories (7), and they unlock rename (A4), "where does it show up" (D3), the hooks of a line (D1)
   and who competes for a value (A5). Text search cannot do it: "Fighting Style" is five kinds of name in 31 lines.
2. **Live mistakes, all at once.** The engine already *is* a strict linter: it refuses typos with file and line.
   What is missing is all of them at once, while typing, with "did you mean". That needs the engine to collect mistakes instead of throwing.
3. **Warnings: what loads fine and is probably wrong.** Mistakes catch typos. The author's real enemy is the rule that loads and is wrong.
   Game-neutral warnings that come from the rulebook's own patterns, not from knowing D&D:
   - a group that one layer joins and no choice offers: most likely a typo. Today `groups: Fighting Styl` silently drops a layer from Fighter 1's choice.
     (Groups used only as tags, like `Martial Weapon`, are joined by many layers and are fine.)
   - one layer that differs from all its siblings: 37 of 37 weapons add 1 to `Weapons`, and a homebrew one does not (D1);
     228 levels require the level before, and one does not.
   - a feature without the `if` of the line it speaks of: `Defense Fighting Style` has the same `if` on both, as the docs ask.
   - a layer that changes no number, said as information, not as a fault: "words only".
4. **Search.** Plain text search comes free with any editor. Search worth building is a query on the model:
   "layers in group `Martial Weapon`", "layers that give `ArmorBase`", "choices that offer `Bless`". Most of it is references again.

### One tool, or two?

| | One tool, one face | Two tools | One core, two faces |
|---|---|---|---|
| **What** | The same screens for the author and the DM | An author workbench, and a separate DM app | One model of the rulebook (references, mistakes, explain, preview); the author lands on the files, the DM on the party |
| **For** | Least to build | Each one simple | Shared truth; the DM can grow into an author; the player view comes free |
| **Against** | The DM drowns in keywords; the author is slowed by forms | Two codebases, and their answers drift apart | More design work on what each face shows first |

The two jobs are different: the author asks "is the rulebook right?" across 45 files; the DM asks "what does this do to my party?"
for one file. They need the same answers (references, explain, preview), presented from opposite ends. **One core, two faces** fits that.
The player's need, explain and preview on one character, is a panel both faces have.

One thing to weigh at the architecture step: the author already lives in a text editor with git, search and formatting.
The author's face could be a language server in an existing editor (mistakes, references, rename, hover) plus a preview panel,
instead of a new editor. The DM's face could not: a DM will not install a code editor.

### Where text beats blocks, and where blocks beat text

| Text beats blocks | Example from `rules/dnd5e` |
|---|---|
| A formula with branches | `CasterLevel: if(CasterClasses <= 1, ceiling(PaladinLevel / 2), floor(PaladinLevel / 2))` in `paladin.yml` |
| A text that holds formulas | `Club: "{signed(MonkWeaponAttack + ClubProficiency * Proficiency)} to hit, 1d{max(4, MonkWeaponDie)}{signed(MonkWeaponDamage + OneHandedDamage)} bludgeoning damage."` |
| A word picked by a formula | `Destroy Undead: ... if its challenge rating is {if(DestroyUndeadCR < 1, '1/2', DestroyUndeadCR)} or lower.` |
| Prose | The 49 spells of `1st-level.yml`: Color Spray is a paragraph |
| Intent in comments | `base.yml`: `# Every way to work out the armor class raises ArmorBase, and the best one that applies wins.` |
| A new layer by copy | Bless copied into a homebrew spell: change the name, the groups, the facts, the words |
| Review | A pull request shows the YAML diff, line by line |

| Blocks beat text | Example from `rules/dnd5e` |
|---|---|
| Wiring across files | `Paladin 3` asks for `Sacred Oath`; `oath-of-devotion.yml` joins it and waits for Paladin 3, 7, 15, 20 |
| Two hops through groups | Frost Spark in `Wizard Cantrip` reaches Wizard 1, the High Elf and the Pact of the Tome (D3) |
| A table written as steps | `spell-slots.yml`: 20 levels of `at_least`, three levels skipped; the book shows a 20 by 9 grid |
| Competing ways for one value | `ArmorBase`: Base, Monk 1, Barbarian 1, Draconic Bloodline, 12 armors; the best wins |
| Repetition | The Ability Score Improvement, written 63 times; `requires` on 228 levels |
| A character's stack | Base, Cleric as first class, Cleric 1, Life Domain, Life Domain with Cleric 1, Bless, Cure Wounds, Dwarf, Hill Dwarf ... |
| A level timeline | The Paladin's levels with the oath's parts under 3, 7, 15 and 20 (A2) |

---

## "Is this where the DM tweaks rules and creates items?"

Yes, with two corrections.

- **Creating is easy, and should be the DM's first door.** An item is a layer the player adds; a spell, a feat or a fighting style joins a group,
  and every choice that offers the group offers it. No file of the author changes. What the DM needs is a template ("like Longsword"),
  "where does it show up" (D3), and the party preview (D2).
- **Tweaking is a fork today.** Changing a number the author wrote means editing the author's file: the shield's `AC: { add: 2 }`,
  a hit die, a check. Every new version of the rulebook then has to be merged by hand. The add-only ways (a layer on top, parts with `with`) work
  for some tweaks and are hard to find (D5). The tool can show the honest options; whether the engine should let one file change a layer
  of another is an open question.
- And the DM's home is **the party**, not the rule files. They come to see what a change does to Borin and Sister Maren.

## Things the engine would need

Found while writing the stories. All of them are game-neutral.

| Need | Why | Stories |
|---|---|---|
| Collect every mistake of a rulebook, instead of throwing the first | Live mistakes, all at once | A3, A4 |
| Keep the steps whose `if` was false, marked, with what the condition read | "Why not" | P1 |
| Say why an answer does not fit, per pick | "Why is this choice open" | P2 |
| A static index of names: who gives, reads, offers, joins, adds to, brings, requires, waits for, with file and line | References, rename, where it shows up, warnings | A4, A5, D1, D3, D4 |
| Name kinds kept apart in that index: layer, group, choice, value, feature, fact | A rename that touches 8 lines, not 31 | A4 |
| The passes of a settle, kept on demand | Pass inspector | E2 |

The tool can do some things without the engine: working out the parts of a formula again on the finished sheet (P5),
comparing two sheets (D2, P3, P4, E4), building a table level by level (A1).

## Open questions

For the user, with a lean where I have one.

1. **House rules: add-only, or can a file change another file's layer?**
   Add-only keeps the author's files untouched and the rule files simple, and some tweaks become awkward (D5).
   A way to change a layer from another file makes every tweak possible, adds a new idea to the rule files, and makes "where does this number come from" harder.
   *Lean:* add-only first, with a `homebrew/` folder and the tool showing an edit to the author's file as a visible patch. Decide after real DMs try it.
2. **Where do sample characters live?** They are the party for the DM, the fixtures for the author and the corpus for the developer.
   They cannot sit in the rulebook folder, where every `.yml` is read as rules.
   *Lean:* a folder next to the rulebook, like `characters/dnd5e`, that the tool opens with it.
3. **Does a view ever edit?** *Lean:* no, except "new layer like this one", which writes a new file. Everything else clicks to the line.
4. **Author face: new editor, or a language server in an existing one?** For the architecture research. The people say:
   the author already has an editor; the DM does not.
5. **Monsters.** Not until the rulebook has a creature base layer. Then templates, not stat blocks.

## How this was checked

Scratch folder: `C:/Users/daddi/AppData/Local/Temp/claude/s/352875575728/scratchpad/ide/research/try`.

| Story | What was run |
|---|---|
| A3 | `dnd5e-renamed`: a copy of `rules/dnd5e` with `groups: Fighting Style` turned into `Combat Style`, loaded with the sample fighter; then `champion.yml` fixed, to see the next mistake |
| A4 | A copy with the choice `Fighting Style` of Fighter 1 renamed, loaded with `characters/dnd5e/fighter.yml` |
| A4, A5, D3 | Text searches over `rules/dnd5e` for `Fighting Style`, `ArmorBase`, `adds_to`, `from: Feat` |
| D1, D2, D5 | `dnd5e-home` and `dnd5e-home2`: copies with `homebrew/flame-tongue.yml`, `items.yml`, `house-rules.yml`; characters `borin-*.yml`; sheets compared with `diff` |
| D4 | Counted: 63 choices offer `Feat`; 106 of 299 written layers have no `sheet`, `levels`, `with`, `brings`, `choose`, `adds_to`, `checks` or `requires` |
| P1, P2, P4 | `cleric.yml`, `cleric2.yml`, `cleric-l2.yml`, `cleric-wiz.yml`: Sister Maren, a Hill Dwarf Life cleric in chain mail with a shield and a mace |
| P3 | `borin-grappler.yml`: the sample fighter with Grappler in place of Strength +1 twice |
| P5 | `barb.yml`: a Human barbarian 1, Strength 14, Dexterity 16, with a rapier, raging |

The numbers in the tables of A1 come from `ClericTests.Table` and `spell-slots.yml`, not from a run of the console.
