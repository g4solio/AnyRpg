# partydiff: notes on the one-night prototype

Code, cases and outputs: `prototypes/partydiff/` on branch `feature/rulebook-ide-prototype`
(worktree `C:\Code\MyRpg\.claude\worktrees\wf_093b99ed-a47-12`). One command, from Git Bash in that folder: `./run.sh`.
The full verdict, criterion by criterion, is in `prototypes/partydiff/RESULT.md`.

**Verdict: all six criteria pass.** A before and after of whole sheets on a party, grouped by cause and helped by reach,
showed the surprise of each of the 8 cases in the first 12 lines, with no sheet layout made for D&D. The per-game sheet
question does not come back: Proficiency, the biggest change (26 values and 11 texts), folds to 4 to 6 lines a character.

## The screenshots

All at 1440x900, the real `rules/dnd5e` with Borin, Sister Maren, Pip and Ilwen (the last one is `rules/couriers` with Wren).

| File | What it shows |
|---|---|
| `01-gauntlets.png` | a new item given to all four. First alert: Pip's `FinesseAttack` stays 3, because its `if` took the Dexterity branch, so the rapier gains nothing |
| `02-gauntlets-cards.png` | the four character cards: one cause each (`MeleeAttack`), the values and texts that follow it, the feature added |
| `03-chain-mail-17.png` | one number in `armor.yml`. Borin and Maren AC +1; Ilwen and Pip on one line, with the reason they do not change |
| `04-proficiency-3.png` | the big one: one cause, "moves 26 values and 11 texts on 4 characters", one line a character |
| `05-proficiency-3-cards.png` | each character folded under the cause; Pip's Sleight of Hand and Stealth move by 2 (expertise), with no D&D grouping |
| `06-frost-spark.png` | a cantrip that moves no number: nobody has it, where it is offered, the Sorcerer left out next to its look-alike, Ilwen's two open choices now 15 options |
| `07-circle-of-the-land.png` | a change nobody in the party has, said as an alert, with where it could come from and the words "one more" that did not change |
| `08-fighting-styl.png` | a typo in `groups:`. Borin no longer loads, in the engine's words; Fighter 1 and Champion with Fighter 10 lose Defense; Paladin 2 and Ranger 2 keep it; the lone group |
| `09-max-hit-points.png` | a house rule with parts: Borin 44 -> 60 with the whole sum of steps; Ilwen and Pip have it and do not change, and why |
| `10-couriers-river-folk.png` | the same program on the second game, unchanged |

## What it shows

- Per character: the values that changed, grouped by cause (the step that changed, then the values that only moved
  because they read it, folded with a count), the texts that changed with the words around each change, features added
  or gone, checks, open choices whose options changed, a line that says why nothing changed, and the engine's message
  when a file no longer loads.
- For the rulebook: the YAML lines that changed (or the new file), each changed layer with who in the party has it, its
  reach before and after (which choices offer it, which layers bring it, which layer a part waits for), look-alikes,
  groups no choice offers, and the words of a changed layer whose numbers moved but whose text did not.
- On top, "Look here first": alerts (red) before notes (grey), each in plain words, with the rule and the place
  (`file:line`) under it.

## What was learned building it

- **A value that did not move was the best finding.** The engine keeps what each step read, and `if()` is lazy, so the
  steps show the branch taken. "Its rule names MeleeAttack, which moved, but it read StrengthMod and DexterityMod"
  explains Pip's rapier in one line. Nobody had to write a rule about finesse weapons.
- **Cause first, then what followed, is the whole trick for big changes.** Without it, Proficiency is 26 lines of numbers;
  with it, it is one line per character in the summary and 4 to 6 in the card.
- **"No change" needs a reason, and reach gives it.** "Circle of the Land with Druid 2 is not on the character" plus
  "it joins a character that has Druid 2 and Circle of the Land, offered by Druid 2 > Druid Circle" turns an empty
  report into a useful one.
- **Speed is the rulebook load.** About 35-40 ms per rulebook once fully compiled; 80-130 ms with .NET's default JIT
  for the first 20 runs. The prototype turns tiered compilation off (one line in its project file) and runs in 110-140 ms
  warm. A studio that stays open would be faster still, since it reads the rulebook once and only the edited file again.
- **Every number matched the console.** 58 sheets replayed by `myrpg` and by partydiff, all the same. The engine needed
  no change.

## What surprised

- The Max Hit Points house rule, written as a DM would, gives Borin 60 where the whole die every level would be 56: the
  first level already has its whole die from `Base: Fighter as first class`. partydiff did not detect that; it printed
  the full sum of steps, and the two steps sit next to each other in it. The diff found a rules bug without knowing
  any rules.
- The engine names sources two ways: a step says `Base: Weapon Attacks`, a feature says `Weapon Attacks`. Easy to trip on.
- The look-alike for Frost Spark was Ray of Frost, not Fire Bolt (the file it was copied from): 7 of 7 lines in common
  with both. The answer (the Sorcerer is left out) was right anyway.
- Headless Edge from Git Bash returns at once and writes the PNG later, and shooting a page scrolled to an anchor left a
  blank band. Rendering moved to PowerShell (`Start-Process -Wait`), and the card view became a CSS `:target`.

## What is still fake

- The cases are whole copies of the rulebook, made by `make-cases.sh`. A studio would compare the working files with the
  last saved version, on every save.
- The party is four files chosen by hand; there is no party file.
- Reach reads `Rulebook._layers` and `Character.Stack` by reflection. The product would ask the engine for them.
- What counts as an alert, and the order of "Look here first", was tuned on these 8 cases only.
- The look-alike is a count of shared lines; it cannot know what was really copied.
- The pages are static: no editing, no search, no links into the YAML. No DM has read them yet.
- Timing is one machine, best of 3 warm runs in one process.
