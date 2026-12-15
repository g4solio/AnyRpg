# D&D 5e rules

The rule files in this folder translate parts of the System Reference Document 5.1 for MyRpg.
Feature descriptions are short summaries, not the original text.

This work includes material taken from the System Reference Document 5.1 ("SRD 5.1") by Wizards of the Coast LLC
and available at https://dnd.wizards.com/resources/systems-reference-document.
The SRD 5.1 is licensed under the Creative Commons Attribution 4.0 International License
available at https://creativecommons.org/licenses/by/4.0/legalcode.

## What is here
- `base.yml`: the values every character has (abilities, saves, skills, AC, HP), and the checks every character has to keep: no ability score above 20, no more than one first class. It asks the player for the first class of the character.
- `skills.yml`: proficiency in each skill, as layers a choice can offer. They share the group `Skill Proficiency`.
- `abilities.yml`: one point more in each ability score, as layers a choice can take more than once. They share the group `Ability Increase`.
- `classes/monk.yml`: the Monk, levels 1 to 20, and `Monk as first class`: what it gives only as the class a character starts with.
- `classes/way-of-the-open-hand.yml`: the Monk's monastic tradition. It is in the group `Monastic Tradition`, and its parts join with Monk 3, 6, 11 and 17.
- `classes/fighter.yml`: the Fighter, levels 1 to 20, and `Fighter as first class`.
- `classes/champion.yml`: the Fighter's martial archetype. It is in the group `Martial Archetype`, and its parts join with Fighter 3, 7, 10, 15 and 18.
- `classes/wizard.yml`: the Wizard, levels 1 to 20, and `Wizard as first class`. Its spellcasting is numbers: spell slots, cantrips known, spells prepared, save DC and attack bonus.
- `classes/school-of-evocation.yml`: the Wizard's arcane tradition. It is in the group `Arcane Tradition`, and its parts join with Wizard 2, 6, 10 and 14.
- `fighting-styles.yml`: the six fighting styles, as layers a choice can offer. They share the group `Fighting Style`.
- `races/dwarf.yml`: the Dwarf and its subrace, the Hill Dwarf. A race is a layer like any other; it asks for its subrace with a choice.
- `races/elf.yml`: the Elf and its subrace, the High Elf.
- `backgrounds/acolyte.yml`: the Acolyte, the one background of the SRD. A background is a layer like a race, and its two skills come with it.
- `equipment/armor.yml`: the twelve armors and the shield. Each is a layer the character has while it is worn; they share the group `Armor`, the shield aside.

## Making a character
- Start from the layer `Base`. The player types in the six ability scores:
  `Strength`, `Dexterity`, `Constitution`, `Intelligence`, `Wisdom` and `Charisma`.
- Add a race, `Dwarf` or `Elf`, a background, `Acolyte`, and the levels of each class in order: `Monk 1`, `Monk 2`, and so on.
  Every level from 2 requires the one before it: a character with `Fighter 1` and `Fighter 3` fails `Fighter 3: Requires Fighter 2`.
- Add an armor or a shield while it is worn, and take it off again.
- Answer the choices the layers ask:

| Choice | Asked by | Offers |
|---|---|---|
| First Class | `Base` | `Monk as first class`, `Fighter as first class`, `Wizard as first class` |
| Skills | `Monk as first class`, `Fighter as first class`, `Wizard as first class` | two of the skills of that class |
| Subrace | `Dwarf` | the group `Dwarf Subrace`: `Hill Dwarf` |
| Subrace | `Elf` | the group `Elf Subrace`: `High Elf` |
| Fighting Style | `Fighter 1` | the group `Fighting Style` |
| Monastic Tradition | `Monk 3` | the group `Monastic Tradition` |
| Martial Archetype | `Fighter 3` | the group `Martial Archetype` |
| Arcane Tradition | `Wizard 2` | the group `Arcane Tradition` |
| Ability Score Improvement | `Monk 4`, 8, 12, 16 and 19; `Fighter 4`, 6, 8, 12, 14, 16 and 19; `Wizard 4`, 8, 12, 16 and 19 | two of the group `Ability Increase` |
| Additional Fighting Style | `Champion with Fighter 10` | the group `Fighting Style` |

## How the values are named
- `Strength` to `Charisma`, as typed in, and their modifiers `StrengthMod` to `CharismaMod`.
- `Level`, and the levels of each class, `MonkLevel`, `FighterLevel` and `WizardLevel`. Each class says with `counts` that its levels add to both.
  `Proficiency` follows `Level`.
- The saving throws `StrengthSave` to `CharismaSave`, with `StrengthSaveProficiency` to `CharismaSaveProficiency`: 0 not proficient, 1 proficient.
- The skills `Acrobatics` to `Survival`, with `AcrobaticsProficiency` to `SurvivalProficiency`: 0 none, 1 proficient, 2 expertise.
  A skill of two words is one name: `AnimalHandling`, `SleightOfHand`.
- `AC`, worked out from `ArmorBase` as [Replacing a formula](../../docs/rule-files.md#replacing-a-formula) shows.
  `HP`, `Speed`, `Darkvision`, `Initiative`, `PassivePerception`, `Attacks`, and `CriticalOn`: the lowest roll of the d20 that is a critical hit.
- Flags and counts: `WearingArmor` is 1 while an armor is worn, `WieldingShield` is 1 while the shield is held,
  `SlowedByHeavyArmor` is 1 for who heavy armor slows, `Classes` and `FirstClasses` count the classes and the first classes.
- What the classes and their subclasses add: `KiPoints`, `KiSaveDC`, `MartialArtsDie` (the sides of the die: 4 is a d4),
  `UnarmoredMovement`, `SlowFallReduction`, `WholenessOfBodyHealing`, `TranquilityDC`,
  `ActionSurgeUses`, `IndomitableUses`, `RemarkableAthlete` and `SurvivorHealing`.
- What the Wizard casts with: `SpellSlots1` to `SpellSlots9`, the slots of each spell level,
  `WizardCantrips`, `WizardSpellsPrepared`, `WizardSpellSaveDC` and `WizardSpellAttack`.
  The slots belong to no class by name; what follows the casting ability does, since another class casts with another.
  Such a value is not on the sheet before the level that gives it.

## Not modelled yet
- The rest of the SRD: the other races and classes, feats and spells.
- The spells of a wizard: how many it knows, prepares and can cast are numbers, and which ones is not on the sheet.
- Any skill in place of one the character has already. The Perception of an elf and the two skills of an acolyte come with them,
  so the choice of a class refuses them and the player picks another skill of that class. The rules let them take any skill instead.
- One race and one background: nothing checks that a character has no more than one of each.
- The cantrip of the High Elf is only described in words: it is not counted with the cantrips of a class.
- Spell slots with two caster classes: the rules read one table by the sum of their levels.
  The Wizard is the only caster class, and writes its slots level by level. A second one has to move them out of the classes.
- Proficiencies that are not numbers: weapons, armor, tools, instruments and languages are only described in words.
- Fighting styles other than Defense: their bonus is on attack and damage rolls, which are not on the sheet.
- Weapons and the rest of the equipment: attack and damage rolls are not on the sheet.
- Things carried but not worn: only what is worn is a layer of the character.
- Armor without proficiency: nothing happens to who wears it. The disadvantage on Stealth of some armors is only described in words.
- Multiclassing: what a class gives only when it is not the first one, like its shorter list of proficiencies. The first class is the one the player picks: it requires the first level of its class, and nothing asks that the level came first.
- Rolled hit points: every level after the first uses the fixed value of the hit die.
- Remarkable Athlete on plain ability checks: the sheet has the skills and initiative, not the bare Strength, Dexterity and Constitution checks.
