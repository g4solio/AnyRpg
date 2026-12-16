# partydiff: the result

**All six criteria pass.** A game-neutral before and after, grouped by cause and helped by reach, was enough to show the
surprise of each of the 8 cases in the first 12 lines, with no sheet layout made for D&D. The per-game sheet question
does not need to come back: the biggest case, Proficiency, folds to 4 to 6 lines per character.

The criteria were written before building (direction.md, section 7). Numbers below are from the last `./run.sh`.

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | Each case's surprise in the first 12 text lines and on the first screen of the page | **pass** | table below; `out/NN-name.png` |
| 2 | Proficiency fits in 15 lines or fewer per character | **pass** | Borin 4, Ilwen 6, Maren 6, Pip 5 lines (`out/03-proficiency-3.txt`) |
| 3 | Frost Spark, Circle of the Land and Fighting Styl never print a bare "no change" | **pass** | every "no change" says why ("Frost Spark is not on the character"), and each case leads with an alert |
| 4 | Every number matches `myrpg` | **pass** | `out/verify.txt`: 58 sheets (8 cases, before and after) read by both, every value, feature, open choice, failed check and load error the same |
| 5 | The whole run under 300 ms warm | **pass** | 112 to 138 ms warm for D&D, 2 ms for the couriers; the first run of a process 125 to 551 ms |
| 6 | No D&D word in the code, and the couriers case runs unchanged | **pass** | `check-words.sh` finds none of 53 words in 2,451 lines; case 8 runs on `rules/couriers` with the same program |

## Criterion 1, case by case

The line numbers are those of `out/NN-name.txt`. Every one of these is also above the fold of its page.

| # | Case | What had to be seen | Where it is |
|---|---|---|---|
| 1 | Gauntlets of the Brawler | Pip's rapier stays the same, and the branch `FinesseAttack` took | lines 5-7, the first alert |
| 2 | Chain Mail gives 17 | AC +1 on Borin and Maren; Pip and Ilwen do not change | lines 10-12 |
| 3 | Proficiency starts at 3 | one cause, then the values that read it, folded | line 5, then lines 8-11 (one line per character) |
| 4 | Frost Spark | no number moves; offered by Wizard 1, High Elf, Pact of the Tome; Sorcerer left out; Ilwen's choices offer 15, not 14 | lines 5-11 |
| 5 | Circle of the Land gives 2 cantrips | nobody has it, said loudly; where it is offered; "Bonus Cantrip" still says "one more" | lines 5-9 |
| 6 | `groups: Fighting Styl` | Borin no longer loads, in the engine's words; Fighter 1 and Champion with Fighter 10 lose it; Paladin 2 and Ranger 2 keep it | lines 5-9 |
| 7 | Max Hit Points | Borin HP 44 -> 60, with both steps that give his first level's die; Pip has the rule and does not change | lines 5-11 |
| 8 | Couriers: River Folk get 2 Charm | runs unchanged; Wren (Hill Folk) does not change; offered by Base, Homeland | lines 5-6 and 12 |

## What it looks like

The first lines of case 1, as printed:

```
partydiff 01  Gauntlets of the Brawler: a new item, given to everyone
The change: homebrew/items.yml is new. 1 layer new: Gauntlets of the Brawler. 4 character files add Gauntlets of the Brawler.

LOOK HERE FIRST
! Pip Underbough: FinesseAttack 3, the same, though its rule names MeleeAttack, which moved -1 -> 0.
    Its rule, in Base: Weapon Attacks: if(StrengthMod >= DexterityMod, MeleeAttack, DexterityMod)
    It read StrengthMod -1 and DexterityMod 3, not MeleeAttack. It shows in Rapier: +5 to hit, 1d8+3 piercing damage.
i MeleeAttack (Gauntlets of the Brawler, homebrew/items.yml:7) moves 10 values and 7 texts on 4 characters.
```

One character of case 3, the biggest change: 26 values and 11 texts move on the party, and each character still reads
in a few lines:

```
-- Ilwen, ilwen.yml --------------------------------------------------------------------------------------------------
  Proficiency 2 -> 3       step changed: Base, add 2 -> 3   base.yml:40
    and 8 values that read it: IntelligenceSave 5 -> 6, WisdomSave 3 -> 4, Arcana 5 -> 6, History 5 -> 6, Perception 3
      -> 4, PassivePerception 13 -> 14, WizardSpellSaveDC 13 -> 14, WizardSpellAttack 5 -> 6
    and 4 texts: Unarmed Strike +1 -> +2 to hit, ...; Spellcasting ... DC is 13 -> 14 and your ... bonus is 5 -> 6.
      You know ...; Quarterstaff +1 -> +2 to hit, ...; Quarterstaff in two hands +1 -> +2 to hit, ...
```

## What was learned

- **The finding that mattered most was a value that did not move.** `FinesseAttack` names `MeleeAttack`, but for Pip
  it took the other branch of its `if`, so the gauntlets do nothing for the rapier. The engine already keeps the values
  each step read, and NCalc's `if` is lazy, so the steps show the branch taken. partydiff calls this "held": a value the
  same though its rule names a value that moved. It is an alert when a text of the sheet shows it (Pip's rapier) and a
  note when none does (Ilwen).
- **Grouping by cause is what makes Proficiency readable.** A step that changed in itself (its layer came or went, or its
  rule's text changed) is a cause; every other value that moved is put under the nearest cause by following what each
  step read. No list of "important values" per game was needed. Pip's Sleight of Hand and Stealth move by 2, not 1,
  and that shows on its own: with expertise the rule is `SleightOfHandProficiency * Proficiency`, with 2 for the first.
- **Reach answers the cases where nobody in the party has the change.** "No value moves" is only useful next to "and
  this is where it could come from": the choices that offer the layer, the layers that bring it, or the layer a part
  waits for.
- **Case 7 shows a real mistake in the house rule, as a DM would write it.** `HP: 4 * FighterLevel` adds 4 for every
  level, but the first level already gets the whole die from `Base: Fighter as first class`. Borin gets 60, not 56.
  partydiff does not know that; it shows the whole sum of the steps, and both steps are side by side in it.
- **The engine names a step's source and a feature's source differently.** A step says `Base: Weapon Attacks` (with the
  layer it came with), a feature says `Weapon Attacks`. partydiff keeps two indexes for that. The studio could ask the
  engine for one name.
- **Reading a rulebook is most of the time.** With the default JIT, a warm run was 263 to 282 ms: just under 300. Of
  that, `Rulebook.Load` was 80 to 130 ms per rulebook until about the twentieth run, then 35 to 40 ms. Compiling every
  method fully the first time (`<TieredCompilation>false</TieredCompilation>` in the prototype's project file) brings
  the second run to that speed. The engine was not changed. A studio that stays open reaches the same speed anyway.

## Decisions, and why

| Decision | Why |
|---|---|
| Full JIT on the first call, in the prototype only | the warm run was too close to 300 ms with the default; no engine change needed |
| A held value is an alert only when a text shows it | a number a player reads on the sheet (the rapier's to-hit) matters more than an inner value |
| Characters that did not change share one line per reason | "Ilwen and Pip Underbough: no change: Chain Mail is not on the character" keeps case 2's surprise in 12 lines |
| One or two values that follow are named in the party line, more are counted | "ArmorBase 16 -> 17, and AC 17 -> 18, which reads it" says it all; 8 values would not fit |
| Texts are compared token by token, a number with its sign as one token | "+6 -> +7 to hit" reads better than a word diff that splits "+6" |
| The details view is a CSS `:target`, not a script | headless Edge left a blank band when it shot a page scrolled to an anchor |
| Rendering is a PowerShell script | from Git Bash, Edge returned at once and wrote the PNG later; `Start-Process -Wait` waits for every Edge process, so none is left running |
| The look-alike is the existing layer with the most lines in common | it found that Frost Spark is offered where Ray of Frost is, except Sorcerer 1 (it picked Ray of Frost, 7 of 7 lines, over Fire Bolt, the real source: both answer the same) |

## What is still fake

- The cases are whole copies of the rulebook made by a script. A studio would compare the working files with the last
  saved version.
- The party is four files picked by hand. There is no party file.
- Reach reads two private members of the engine by reflection (`Rulebook._layers`, `Character.Stack`).
- What goes in "Look here first", and whether it is an alert or a note, was tuned on these 8 cases only.
- The look-alike is a count of lines in common: it cannot tell which layer was really copied.
- The pages are static. Nothing can be edited, and no DM has read them yet.
- Timing is from one machine, in one process, best of 3 warm runs.
