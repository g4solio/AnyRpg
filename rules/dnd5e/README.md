# D&D 5e rules

The rule files in this folder translate parts of the System Reference Document 5.1 for MyRpg.
Feature descriptions are short summaries, not the original text.

This work includes material taken from the System Reference Document 5.1 ("SRD 5.1") by Wizards of the Coast LLC
and available at https://dnd.wizards.com/resources/systems-reference-document.
The SRD 5.1 is licensed under the Creative Commons Attribution 4.0 International License
available at https://creativecommons.org/licenses/by/4.0/legalcode.

## What is here
- `base.yml`: the values every character has (abilities, saves, skills, AC, HP), and the checks every character has to keep: no ability score above 20 (24 for the Strength and Constitution of a Barbarian 20), no more than one first class. It asks the player for the first class of the character.
- `skills.yml`: proficiency in each skill, as layers a choice can offer. They share the group `Skill Proficiency`.
  Then expertise in each skill, in the group `Skill Expertise`. An expertise requires the proficiency in its skill: without it, the sheet lists it with the failed checks.
- `abilities.yml`: one point more in each ability score, as layers a choice can take more than once. They share the group `Ability Increase`.
- `classes/monk.yml`: the Monk, levels 1 to 20, and `Monk as first class`: what it gives only as the class a character starts with.
- `classes/way-of-the-open-hand.yml`: the Monk's monastic tradition. It is in the group `Monastic Tradition`, and its parts join with Monk 3, 6, 11 and 17.
- `classes/fighter.yml`: the Fighter, levels 1 to 20, and `Fighter as first class`.
- `classes/champion.yml`: the Fighter's martial archetype. It is in the group `Martial Archetype`, and its parts join with Fighter 3, 7, 10, 15 and 18.
- `classes/wizard.yml`: the Wizard, levels 1 to 20, and `Wizard as first class`. Its spellcasting is numbers: cantrips known, spells prepared, save DC and attack bonus. Its levels count in `CasterLevel`, and its first level brings `Spell Slots`.
- `classes/school-of-evocation.yml`: the Wizard's arcane tradition. It is in the group `Arcane Tradition`, and its parts join with Wizard 2, 6, 10 and 14.
- `classes/barbarian.yml`: the Barbarian, levels 1 to 20, and `Barbarian as first class`.
- `classes/path-of-the-berserker.yml`: the Barbarian's primal path. It is in the group `Primal Path`, and its parts join with Barbarian 3, 6, 10 and 14.
- `classes/rogue.yml`: the Rogue, levels 1 to 20, and `Rogue as first class`. Also `Thieves' Tools Expertise`, which the Rogue's Expertise offers next to the skills.
- `classes/thief.yml`: the Rogue's roguish archetype. It is in the group `Roguish Archetype`, and its parts join with Rogue 3, 9, 13 and 17.
- `spell-slots.yml`: the spell slots, in one table for every class that casts. Its levels follow `CasterLevel`: nobody adds them, and each one counts once the character casts at that level.
- `fighting-styles.yml`: the six fighting styles, as layers a choice can offer. They share the group `Fighting Style`.
- `races/dwarf.yml`: the Dwarf and its subrace, the Hill Dwarf. A race is a layer like any other; it asks for its subrace with a choice.
- `races/elf.yml`: the Elf and its subrace, the High Elf.
- `races/halfling.yml`: the Halfling and its subrace, the Lightfoot.
- `races/human.yml`: the Human, with no subrace.
- `races/dragonborn.yml`: the Dragonborn, and the ten draconic ancestries it picks from in place of a subrace. They share the group `Draconic Ancestry`.
- `races/gnome.yml`: the Gnome and its subrace, the Rock Gnome.
- `races/half-elf.yml`: the Half-Elf, with no subrace, and the five abilities it picks two of for one point more. They share the group `Half-Elf Ability Increase`.
- `races/half-orc.yml`: the Half-Orc, with no subrace. Its Intimidation comes with it, like the Perception of the Elf.
- `races/tiefling.yml`: the Tiefling, with no subrace.
- `backgrounds/acolyte.yml`: the Acolyte, the one background of the SRD. A background is a layer like a race, and its two skills come with it.
- `equipment/armor.yml`: the twelve armors and the shield. Each is a layer the character has while it is worn; they share the group `Armor`, the shield aside.

## Making a character
- Start from the layer `Base`. The player types in the six ability scores:
  `Strength`, `Dexterity`, `Constitution`, `Intelligence`, `Wisdom` and `Charisma`.
- Add a race, `Dwarf`, `Elf`, `Halfling`, `Human`, `Dragonborn`, `Gnome`, `Half-Elf`, `Half-Orc` or `Tiefling`,
  a background, `Acolyte`, and the levels of each class in order: `Monk 1`, `Monk 2`, and so on.
  Every level from 2 requires the one before it: a character with `Fighter 1` and `Fighter 3` fails `Fighter 3: Requires Fighter 2`.
- Add an armor or a shield while it is worn, and take it off again.
- Answer the choices the layers ask:

| Choice | Asked by | Offers |
|---|---|---|
| First Class | `Base` | `Monk as first class`, `Fighter as first class`, `Wizard as first class`, `Barbarian as first class`, `Rogue as first class` |
| Skills | `Monk as first class`, `Fighter as first class`, `Wizard as first class`, `Barbarian as first class`, `Rogue as first class` | two of the skills of that class, four for the Rogue |
| Subrace | `Dwarf` | the group `Dwarf Subrace`: `Hill Dwarf` |
| Subrace | `Elf` | the group `Elf Subrace`: `High Elf` |
| Subrace | `Halfling` | the group `Halfling Subrace`: `Lightfoot` |
| Subrace | `Gnome` | the group `Gnome Subrace`: `Rock Gnome` |
| Draconic Ancestry | `Dragonborn` | the group `Draconic Ancestry`: `Black Dragon Ancestry` to `White Dragon Ancestry` |
| Ability Score Increase | `Half-Elf` | two of the group `Half-Elf Ability Increase`, each once |
| Skill Versatility | `Half-Elf` | two of the group `Skill Proficiency` |
| Fighting Style | `Fighter 1` | the group `Fighting Style` |
| Expertise | `Rogue 1` and 6 | two of the group `Skill Expertise` and `Thieves' Tools Expertise` |
| Monastic Tradition | `Monk 3` | the group `Monastic Tradition` |
| Martial Archetype | `Fighter 3` | the group `Martial Archetype` |
| Arcane Tradition | `Wizard 2` | the group `Arcane Tradition` |
| Primal Path | `Barbarian 3` | the group `Primal Path` |
| Roguish Archetype | `Rogue 3` | the group `Roguish Archetype` |
| Ability Score Improvement | `Monk 4`, 8, 12, 16 and 19; `Fighter 4`, 6, 8, 12, 14, 16 and 19; `Wizard 4`, 8, 12, 16 and 19; `Barbarian 4`, 8, 12, 16 and 19; `Rogue 4`, 8, 10, 12, 16 and 19 | two of the group `Ability Increase` |
| Additional Fighting Style | `Champion with Fighter 10` | the group `Fighting Style` |

## How the values are named
- `Strength` to `Charisma`, as typed in, and their modifiers `StrengthMod` to `CharismaMod`.
  `StrengthMaximum` and `ConstitutionMaximum`: the highest those two can go, 20 until the Barbarian's Primal Champion raises them to 24.
  The checks keep their names, `Strength is at most 20` and `Constitution is at most 20`, whatever the maximum.
- `Level`, and the levels of each class, `MonkLevel`, `FighterLevel`, `WizardLevel`, `BarbarianLevel` and `RogueLevel`. Each class says with `counts` that its levels add to both.
  `Proficiency` follows `Level`.
- The saving throws `StrengthSave` to `CharismaSave`, with `StrengthSaveProficiency` to `CharismaSaveProficiency`: 0 not proficient, 1 proficient.
- The skills `Acrobatics` to `Survival`, with `AcrobaticsProficiency` to `SurvivalProficiency`: 0 none, 1 proficient, 2 expertise.
  A skill of two words is one name: `AnimalHandling`, `SleightOfHand`. A layer of `Skill Expertise` gives the 2.
- `AC`, worked out from `ArmorBase` as [Replacing a formula](../../docs/rule-files.md#replacing-a-formula) shows.
  `HP`, `Speed`, `Darkvision`, `Initiative`, `PassivePerception`, `Attacks`, and `CriticalOn`: the lowest roll of the d20 that is a critical hit.
- Flags and counts: `WearingArmor` is 1 while an armor is worn, `WieldingShield` is 1 while the shield is held,
  `WearingHeavyArmor` is 1 while a heavy armor is worn,
  `SlowedByHeavyArmor` is 1 for who heavy armor slows, `Classes` and `FirstClasses` count the classes and the first classes.
- What the classes and their subclasses add: `KiPoints`, `KiSaveDC`, `MartialArtsDie` (the sides of the die: 4 is a d4),
  `UnarmoredMovement`, `SlowFallReduction`, `WholenessOfBodyHealing`, `TranquilityDC`,
  `ActionSurgeUses`, `IndomitableUses`, `RemarkableAthlete`, `SurvivorHealing`,
  `RageUses`, `RageDamage`, `BrutalCriticalDice`, `IntimidatingPresenceDC` and `SneakAttackDice`.
  A value of dice is how many: `SneakAttackDice` 3 is 3d6, and `BrutalCriticalDice` 2 is two more of the weapon's dice.
- What the races add: `BreathWeaponDC` and `BreathWeaponDice`, the d6 of the Dragonborn's breath weapon.
- What a character casts with: `CasterLevel`, its levels in the classes that cast, and `SpellSlots1` to `SpellSlots9`,
  the slots of each spell level, which follow it. They belong to no class by name.
  What follows the casting ability does, since another class casts with another:
  `WizardCantrips`, `WizardSpellsPrepared`, `WizardSpellSaveDC` and `WizardSpellAttack`.
  Such a value is not on the sheet before the level that gives it, and who casts no spells has none of them.

## Not modelled yet
- The rest of the SRD: the Bard, Cleric, Druid, Paladin, Ranger, Sorcerer and Warlock, feats and spells.
- The spells of a wizard: how many it knows, prepares and can cast are numbers, and which ones is not on the sheet.
- Any skill in place of one the character has already. The Perception of an elf, the Intimidation of a half-orc and the two skills of an acolyte come with them,
  so the choice of a class refuses them and the player picks another skill of that class. The two skills a half-elf picks are refused the same way.
  The rules let them take any skill instead.
- One race and one background: nothing checks that a character has no more than one of each.
- The cantrip of the High Elf and the spells of the Tiefling are only described in words: they are not counted with those of a class.
- Advantage and disadvantage on rolls, resistance to damage, and the Small size of the Halfling and the Gnome: only described in words.
- A rage, while it lasts: the sheet has how often a barbarian rages and the damage a rage adds, not whether it is raging now.
  At level 20 the text of Rage says the rages are unlimited, and `RageUses` stays at 6.
- Unarmored Defense from two classes: the rules keep the one the character got first. The Monk's and the Barbarian's both raise `ArmorBase`, so the better one counts.
- Spell slots of the classes still to write. The table is ready for those that cast with every level:
  such a class counts its levels in `CasterLevel` and brings `Spell Slots`, and two of them read it by the sum of their levels.
  The Paladin and the Ranger count half of theirs, and the Warlock has slots of its own: nothing says either yet.
- Proficiencies that are not numbers: weapons, armor, tools, instruments and languages are only described in words.
- Fighting styles other than Defense: their bonus is on attack and damage rolls, which are not on the sheet.
- Weapons and the rest of the equipment: attack and damage rolls are not on the sheet.
- Things carried but not worn: only what is worn is a layer of the character.
- Armor without proficiency: nothing happens to who wears it. The disadvantage on Stealth of some armors is only described in words.
- Multiclassing: what a class gives only when it is not the first one, like its shorter list of proficiencies. The first class is the one the player picks: it requires the first level of its class, and nothing asks that the level came first.
- Rolled hit points: every level after the first uses the fixed value of the hit die.
- Remarkable Athlete on plain ability checks: the sheet has the skills and initiative, not the bare Strength, Dexterity and Constitution checks.
