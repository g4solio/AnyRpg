# D&D 5e rules

The rule files in this folder translate parts of the System Reference Document 5.1 for MyRpg.
Feature descriptions are short summaries, not the original text.

This work includes material taken from the System Reference Document 5.1 ("SRD 5.1") by Wizards of the Coast LLC
and available at https://dnd.wizards.com/resources/systems-reference-document.
The SRD 5.1 is licensed under the Creative Commons Attribution 4.0 International License
available at https://creativecommons.org/licenses/by/4.0/legalcode.

## What is here
- `base.yml`: the values every character has (abilities, saves, skills, AC, HP), and the checks every character has to keep: no ability score above 20 (24 for the Strength and Constitution of a Barbarian 20), no more than one first class, one race and one background. It asks the player for the first class of the character.
- `skills.yml`: proficiency in each skill, as layers a choice can offer. They share the group `Skill Proficiency`.
  Then expertise in each skill, in the group `Skill Expertise`. An expertise requires the proficiency in its skill: without it, the sheet lists it with the failed checks.
  Also `Half Proficiency`, which Jack of All Trades and Remarkable Athlete both bring: it adds the better of their halves to Strength, Dexterity and Constitution checks without proficiency.
- `abilities.yml`: one point more in each ability score, as layers a choice can take more than once. They share the group `Ability Increase`.
- `feats.yml`: Grappler, the one feat of the SRD, in the group `Feat`. A class offers it in place of an Ability Score Improvement.
  It needs Strength 13 or higher: without it, the sheet lists it with the failed checks.
- `classes/monk.yml`: the Monk, levels 1 to 20, and `Monk as first class`: what it gives only as the class a character starts with.
- `classes/way-of-the-open-hand.yml`: the Monk's monastic tradition. It is in the group `Monastic Tradition`, and its parts join with Monk 3, 6, 11 and 17.
- `classes/fighter.yml`: the Fighter, levels 1 to 20, and `Fighter as first class`.
- `classes/champion.yml`: the Fighter's martial archetype. It is in the group `Martial Archetype`, and its parts join with Fighter 3, 7, 10, 15 and 18.
- `classes/wizard.yml`: the Wizard, levels 1 to 20, and `Wizard as first class`. Its spellcasting is numbers: cantrips known, spells prepared, save DC and attack bonus. Its levels count in `CasterLevel`, and its first level brings `Spell Slots` and asks for the cantrips and the spells prepared.
- `classes/school-of-evocation.yml`: the Wizard's arcane tradition. It is in the group `Arcane Tradition`, and its parts join with Wizard 2, 6, 10 and 14.
- `classes/barbarian.yml`: the Barbarian, levels 1 to 20, and `Barbarian as first class`.
  Also `Raging`, the layer a barbarian has while a rage lasts. It requires `Barbarian 1`: without it, the sheet lists it with the failed checks.
- `classes/path-of-the-berserker.yml`: the Barbarian's primal path. It is in the group `Primal Path`, and its parts join with Barbarian 3, 6, 10 and 14.
- `classes/rogue.yml`: the Rogue, levels 1 to 20, and `Rogue as first class`. Also `Thieves' Tools Expertise`, which the Rogue's Expertise offers next to the skills.
  Like the expertise in a skill, it requires the proficiency, `Thieves' Tools Proficiency`, which `Rogue 1` brings.
- `classes/thief.yml`: the Rogue's roguish archetype. It is in the group `Roguish Archetype`, and its parts join with Rogue 3, 9, 13 and 17.
- `classes/bard.yml`: the Bard, levels 1 to 20, and `Bard as first class`. It casts like the Wizard: its levels count in `CasterLevel`, and its first level brings `Spell Slots`.
- `classes/college-of-lore.yml`: the Bard's college. It is in the group `Bard College`, and its parts join with Bard 3, 6 and 14.
- `classes/cleric.yml`: the Cleric, levels 1 to 20, and `Cleric as first class`. It casts like the Wizard.
- `classes/life-domain.yml`: the Cleric's divine domain. It is in the group `Divine Domain`, and its parts join with Cleric 1, 2, 6, 8, 14 and 17. The first brings bless and cure wounds, which the cleric always has prepared.
- `classes/druid.yml`: the Druid, levels 1 to 20, and `Druid as first class`. It casts like the Wizard.
- `classes/circle-of-the-land.yml`: the Druid's circle. It is in the group `Druid Circle`, and its parts join with Druid 2, 3, 6, 10 and 14.
- `classes/sorcerer.yml`: the Sorcerer, levels 1 to 20, and `Sorcerer as first class`. It casts like the Wizard. Also the eight metamagic options, in the group `Metamagic`.
- `classes/draconic-bloodline.yml`: the Sorcerer's origin. It is in the group `Sorcerous Origin`, and its parts join with Sorcerer 1, 6, 14 and 18. Also the ten dragons it descends from, in the group `Dragon Ancestor`.
- `classes/paladin.yml`: the Paladin, levels 1 to 20, and `Paladin as first class`. It casts from level 2, which brings `Spell Slots` and adds half the paladin levels to `CasterLevel`.
- `classes/oath-of-devotion.yml`: the Paladin's sacred oath. It is in the group `Sacred Oath`, and its parts join with Paladin 3, 7, 15 and 20. The first brings protection from evil and good and sanctuary, which the paladin always has prepared.
- `classes/ranger.yml`: the Ranger, levels 1 to 20, and `Ranger as first class`. It casts from level 2, like the Paladin.
- `classes/hunter.yml`: the Ranger's archetype. It is in the group `Ranger Archetype`, and its parts join with Ranger 3, 7, 11 and 15. Each part asks for one of the options in the file, which are in the groups `Hunter's Prey`, `Defensive Tactics`, `Multiattack` and `Superior Hunter's Defense`.
- `classes/warlock.yml`: the Warlock, levels 1 to 20, and `Warlock as first class`. Its Pact Magic has slots of its own, `PactSlots`, and takes no part in `CasterLevel`. Also the three pact boons, in the group `Pact Boon`. The Pact of the Chain brings find familiar.
- `classes/the-fiend.yml`: the Warlock's patron. It is in the group `Otherworldly Patron`, and its parts join with Warlock 1, 6, 10 and 14. The first adds burning hands and command to `Warlock Spell List`.
- `spell-slots.yml`: the spell slots, in one table for every class that casts. Its levels follow `CasterLevel`: nobody adds them, and each one counts once the character casts at that level.
- `spells/cantrips.yml`: the 24 cantrips, each in the groups of the class lists it is on, `Bard Cantrip` to `Wizard Cantrip`. Each says its school, casting time, range, components and duration with `about`. Also `Cantrip Dice`, which the cantrips whose damage grows with the character level bring.
- `spells/1st-level.yml`: the 49 spells of level 1, each in the groups of the class lists it is on, `1st-Level Bard Spell` to `1st-Level Wizard Spell`. Each says its level, school, casting time, range, components and duration with `about`: a ritual says so in its school, concentration in its duration.
  The spell shield is the layer `Shield Spell`, since `Shield` is the shield a character holds. Its feature is named `Shield`.
- `fighting-styles.yml`: the six fighting styles, as layers a choice can offer. They share the group `Fighting Style`.
- `races/dwarf.yml`: the Dwarf and its subrace, the Hill Dwarf. A race is a layer like any other; it asks for its subrace with a choice.
- `races/elf.yml`: the Elf and its subrace, the High Elf.
- `races/halfling.yml`: the Halfling and its subrace, the Lightfoot.
- `races/human.yml`: the Human, with no subrace.
- `races/dragonborn.yml`: the Dragonborn, and the ten draconic ancestries it picks from in place of a subrace. They share the group `Draconic Ancestry`.
- `races/gnome.yml`: the Gnome and its subrace, the Rock Gnome.
- `races/half-elf.yml`: the Half-Elf, with no subrace, and the five abilities it picks two of for one point more. They share the group `Half-Elf Ability Increase`.
- `races/half-orc.yml`: the Half-Orc, with no subrace. Its Intimidation comes with it, like the Perception of the Elf.
- `races/tiefling.yml`: the Tiefling, with no subrace. Its thaumaturgy comes with it.
- `backgrounds/acolyte.yml`: the Acolyte, the one background of the SRD. A background is a layer like a race, and its two skills come with it.
- `equipment/equipment.yml`: `Equipment`, which the base rules bring: the proficiency with each kind of armor, the coins,
  and the checks every character has to keep: no more than one suit of armor, two hands in use, one mount and one lifestyle.
- `equipment/armor.yml`: the twelve armors and the shield. Each is a layer the character has while it is worn; they share the group `Armor`, the shield aside,
  and the groups `Light Armor`, `Medium Armor` and `Heavy Armor`. Each says with `about` what it costs and weighs, and how long it takes to put on and take off.
  Worn without proficiency, it says what that costs. Also the layers `Light Armor Proficiency` to `Shield Proficiency`, which the classes bring.
- `equipment/weapons.yml`: the 37 weapons, in the groups `Simple Weapon` and `Martial Weapon`, and `Simple Melee Weapon` to `Martial Ranged Weapon`. Each is a layer the character has while it wields it:
  it says its cost, weight and properties with `about`, and its attack and damage in a feature. A weapon held in one hand stacks, one in each hand.
  A melee weapon that can be thrown has a line for that, a light melee weapon one for the bonus attack while another is held,
  and a heavy weapon says it is too heavy for a Small creature.
  Also `Weapon Attacks`, which the base rules bring: what each kind of weapon adds to its attack and damage, and the unarmed strike.
  And `Improvised Weapon`, for anything else wielded, and `Silvered Weapon`, added next to the weapon that is silvered.
- `equipment/adventuring-gear.yml`: the adventuring gear, with the spellcasting focuses, the component pouch and the spellbook: 94 layers in the group `Adventuring Gear`.
  Of its table, only the ammunition and the potion of healing, a magic item, are not here.
  Each is a layer the character has while it carries it, and stacks. Each says what it costs and weighs with `about`, and what the character does with it in a feature.
  The focuses are in the groups `Arcane Focus`, `Druidic Focus` and `Holy Symbol` too.
- `equipment/tools.yml`: the 35 tools, in the group `Tool`, and `Artisan's Tools`, `Gaming Set` or `Musical Instrument`. Each stacks, and says what proficiency adds with it.
  A musical instrument says too that a bard casts through it, as through a spellcasting focus.
  Also the proficiency with each tool and with the vehicles of land and of water, in the group `Tool Proficiency`: `Thieves' Tools Proficiency`, `Land Vehicles Proficiency`, and so on.
- `equipment/mounts-and-vehicles.yml`: the nine mounts, in the group `Mount`, as the rider sees them: each brings `Riding`, what riding asks and gives.
  The tack, in the group `Tack`, and the vehicles, in the groups `Land Vehicle` and `Water Vehicle`, which say what proficiency adds to control them.
- `equipment/lifestyles.yml`: the seven lifestyles, `Wretched Lifestyle` to `Aristocratic Lifestyle`, in the group `Lifestyle`, with what each costs a day.
- `weapon-proficiencies.yml`: proficiency with the simple weapons, with the martial weapons, and with each weapon a class or a race names on its own.
  The classes and the races bring them.

## Making a character
- Start from the layer `Base`. The player types in the six ability scores:
  `Strength`, `Dexterity`, `Constitution`, `Intelligence`, `Wisdom` and `Charisma`.
- Add a race, `Dwarf`, `Elf`, `Halfling`, `Human`, `Dragonborn`, `Gnome`, `Half-Elf`, `Half-Orc` or `Tiefling`,
  a background, `Acolyte`, and the levels of each class in order: `Monk 1`, `Monk 2`, and so on.
  The classes are `Barbarian`, `Bard`, `Cleric`, `Druid`, `Fighter`, `Monk`, `Paladin`, `Ranger`, `Rogue`, `Sorcerer`, `Warlock` and `Wizard`.
  Every level from 2 requires the one before it: a character with `Fighter 1` and `Fighter 3` fails `Fighter 3: Requires Fighter 2`.
- Add an armor or a shield while it is worn, and take it off again.
- Add a weapon while it is wielded, like `Longsword` or `Light Crossbow`, and take it off again. Add one held in each hand twice.
- Add the gear and the tools the character carries, like `Backpack` or `Thieves' Tools`, once for each it carries.
  Add a mount while the character rides it, a vehicle while it drives or steers it, and the lifestyle it lives.
- The player types in the coins too: `CP`, `SP`, `EP`, `GP` and `PP`.
- Add `Raging` when a barbarian starts to rage, and take it off when the rage ends.
- Answer the choices the layers ask:

| Choice | Asked by | Offers |
|---|---|---|
| First Class | `Base` | the group `First Class`: `Monk as first class`, `Fighter as first class`, and so on for each of the twelve classes |
| Skills | each layer of the group `First Class` | two of the skills of that class; three for the Ranger, four for the Rogue, and any three for the Bard |
| Subrace | `Dwarf` | the group `Dwarf Subrace`: `Hill Dwarf` |
| Subrace | `Elf` | the group `Elf Subrace`: `High Elf` |
| Subrace | `Halfling` | the group `Halfling Subrace`: `Lightfoot` |
| Subrace | `Gnome` | the group `Gnome Subrace`: `Rock Gnome` |
| Draconic Ancestry | `Dragonborn` | the group `Draconic Ancestry`: `Black Dragon Ancestry` to `White Dragon Ancestry` |
| Ability Score Increase | `Half-Elf` | two of the group `Half-Elf Ability Increase`, each once |
| Skill Versatility | `Half-Elf` | two of the group `Skill Proficiency` |
| Cantrip | `High Elf` | one of the group `Wizard Cantrip` |
| Fighting Style | `Fighter 1` | the group `Fighting Style` |
| Fighting Style | `Paladin 2` | `Defense`, `Dueling`, `Great Weapon Fighting` and `Protection`, each followed by `Fighting Style` |
| Fighting Style | `Ranger 2` | `Archery`, `Defense`, `Dueling` and `Two-Weapon`, each followed by `Fighting Style` |
| Expertise | `Rogue 1` and 6 | two of the group `Skill Expertise` and `Thieves' Tools Expertise` |
| Expertise | `Bard 3` and 10 | two of the group `Skill Expertise` |
| Cantrips | `Bard 1`, `Cleric 1`, `Druid 1`, `Sorcerer 1`, `Warlock 1` and `Wizard 1` | as many as the class knows, like `WizardCantrips`, of the group of the class, like `Wizard Cantrip` |
| Spells | `Bard 1`, `Cleric 1`, `Druid 1`, `Sorcerer 1`, `Warlock 1`, `Wizard 1`, `Paladin 2` and `Ranger 2` | as many as the class knows or prepares, like `BardSpellsKnown` and `WizardSpellsPrepared`, of the spell list of the class, like `Wizard Spell List`. The level that asks adds the group `1st-Level Wizard Spell` to it. A wizard picks the spells it prepares, not its spellbook |
| Monastic Tradition | `Monk 3` | the group `Monastic Tradition` |
| Martial Archetype | `Fighter 3` | the group `Martial Archetype` |
| Arcane Tradition | `Wizard 2` | the group `Arcane Tradition` |
| Primal Path | `Barbarian 3` | the group `Primal Path` |
| Roguish Archetype | `Rogue 3` | the group `Roguish Archetype` |
| Bard College | `Bard 3` | the group `Bard College` |
| Divine Domain | `Cleric 1` | the group `Divine Domain` |
| Druid Circle | `Druid 2` | the group `Druid Circle` |
| Sorcerous Origin | `Sorcerer 1` | the group `Sorcerous Origin` |
| Sacred Oath | `Paladin 3` | the group `Sacred Oath` |
| Ranger Archetype | `Ranger 3` | the group `Ranger Archetype` |
| Otherworldly Patron | `Warlock 1` | the group `Otherworldly Patron` |
| Metamagic | `Sorcerer 3`, 10 and 17 | two of the group `Metamagic` at level 3, one more at each of the other two |
| Pact Boon | `Warlock 3` | the group `Pact Boon` |
| Cantrips | `Pact of the Tome` | three of the groups `Bard Cantrip` to `Wizard Cantrip`: any cantrip |
| Ability Score Improvement | levels 4, 8, 12, 16 and 19 of every class; `Fighter 6` and 14 and `Rogue 10` too | two of the group `Ability Increase`, or one of the group `Feat`: `Grappler` |
| Additional Fighting Style | `Champion with Fighter 10` | the group `Fighting Style` |
| Bonus Proficiencies | `College of Lore with Bard 3` | three of the group `Skill Proficiency` |
| Dragon Ancestor | `Draconic Bloodline with Sorcerer 1` | the group `Dragon Ancestor`: `Black Dragon Ancestor` to `White Dragon Ancestor` |
| Hunter's Prey, Defensive Tactics, Multiattack, Superior Hunter's Defense | `Hunter with Ranger 3`, 7, 11 and 15 | the group of the same name |

## How the values are named
- `Strength` to `Charisma`, as typed in, and their modifiers `StrengthMod` to `CharismaMod`.
  `StrengthMaximum` and `ConstitutionMaximum`: the highest those two can go, 20 until the Barbarian's Primal Champion raises them to 24.
  The checks keep their names, `Strength is at most 20` and `Constitution is at most 20`, whatever the maximum.
- `Level`, and the levels of each class: its name and `Level`, like `MonkLevel` and `PaladinLevel`. Each class says with `counts` that its levels add to both.
  `Proficiency` follows `Level`.
- The saving throws `StrengthSave` to `CharismaSave`, with `StrengthSaveProficiency` to `CharismaSaveProficiency`: 0 not proficient, 1 proficient.
- The skills `Acrobatics` to `Survival`, with `AcrobaticsProficiency` to `SurvivalProficiency`: 0 none, 1 proficient, 2 expertise.
  A skill of two words is one name: `AnimalHandling`, `SleightOfHand`. A layer of `Skill Expertise` gives the 2.
- `AC`, worked out from `ArmorBase` as [Replacing a formula](../../docs/rule-files.md#replacing-a-formula) shows.
  `HP`, `Speed`, `Darkvision`, `Initiative`, `PassivePerception`, `Attacks`, and `CriticalOn`: the lowest roll of the d20 that is a critical hit.
- Flags and counts: `WearingArmor` is 1 while an armor is worn, `WieldingShield` is 1 while the shield is held,
  `WearingHeavyArmor` is 1 while a heavy armor is worn,
  `SlowedByHeavyArmor` is 1 for who heavy armor slows, `Classes`, `FirstClasses`, `Races` and `Backgrounds` count the classes, the first classes, the races and the backgrounds.
  `Small` is 1 for a Small creature. `Armors`, `Mounts` and `Lifestyles` count the suits of armor worn, the mounts ridden and the lifestyles lived,
  and `Hands` the hands the weapons and the shield take.
- `LightArmorProficiency`, `MediumArmorProficiency`, `HeavyArmorProficiency` and `ShieldProficiency`: 0 not proficient, 1 proficient.
- For each tool its name and `Proficiency`, without spaces or apostrophes, like `ThievesToolsProficiency` and `PanFluteProficiency`: 0 none, 1 proficient, 2 expertise.
  `LandVehiclesProficiency` and `WaterVehiclesProficiency` the same.
- `CP`, `SP`, `EP`, `GP` and `PP`: the coins, as typed in.
- `Weapons` counts the weapons wielded, `MonkWeapons` the monk weapons among them, and `LightMeleeWeapons` the light melee weapons.
  `SimpleWeaponProficiency`, `MartialWeaponProficiency`, `MartialMeleeProficiency`, and for each weapon its name and `Proficiency`,
  like `LongswordProficiency` and `HandCrossbowProficiency`: 0 not proficient, 1 proficient. A weapon's own starts at that of its kind.
- What a weapon adds to its attack and its damage before the proficiency bonus, by kind: `MeleeAttack` and `MeleeDamage`,
  `FinesseAttack` and `FinesseDamage`, `RangedAttack` and `RangedDamage`, and `MonkWeaponAttack` and `MonkWeaponDamage`, which the unarmed strike uses too.
  A finesse weapon takes those of a melee weapon where Strength is the better ability, else the Dexterity modifier,
  and a monk weapon those of a finesse weapon with Martial Arts, else those of a melee weapon: the attack and the damage use one ability.
  `Raging` adds `RageDamage` to `MeleeDamage` unless heavy armor is worn, so it is on every line of a melee attack, with a weapon or unarmed, that uses Strength.
  `MonkWeaponDie` is the die a monk weapon rolls where it is bigger than its own: the `MartialArtsDie` of a monk without armor or a shield,
  and with monk weapons only, else 0.
  `OneHandedDamage` is what a melee weapon held in one hand adds to its damage while it is the only weapon: 2 with Dueling.
  A melee weapon thrown reads `ThrownAttack` and `ThrownDamage`, `ThrownFinesseAttack` and `ThrownFinesseDamage`, or `ThrownMonkWeaponAttack` and `ThrownMonkWeaponDamage`:
  the ability of its melee kind, without the rage, and its line adds `OneHandedDamage` as in melee.
  The bonus attack with a second light weapon reads `BonusAttackFinesseDamage` or `BonusAttackMonkWeaponDamage`: the damage of its kind
  without a positive ability modifier, unless `TwoWeaponFighting` is 1, which the Two-Weapon Fighting style gives.
- What the classes and their subclasses add: `KiPoints`, `KiSaveDC`, `MartialArtsDie` (the sides of the die: 4 is a d4),
  `UnarmoredMovement`, `SlowFallReduction`, `WholenessOfBodyHealing`, `TranquilityDC`,
  `ActionSurgeUses`, `IndomitableUses`, `RemarkableAthlete`, `SurvivorHealing`,
  `RageUses`, `RageDamage`, `BrutalCriticalDice`, `IntimidatingPresenceDC` and `SneakAttackDice`,
  `BardicInspirationDie`, `BardicInspirationUses`, `SongOfRestDie`, `JackOfAllTrades`, `HalfProficiency` (the better of `JackOfAllTrades` and `RemarkableAthlete`),
  `ChannelDivinityUses`, `DestroyUndeadCR` (0.5 is the challenge rating 1/2), `DivineStrikeDice`, `SorceryPoints`,
  `DivineSenseUses`, `LayOnHandsPool`, `AuraRange`, `AuraOfProtection`, `CleansingTouchUses`,
  `FavoredEnemies` and `FavoredTerrains`.
  A value of dice is how many: `SneakAttackDice` 3 is 3d6, and `BrutalCriticalDice` 2 is two more of the weapon's dice.
  A value named `Die` is the sides of one die: `BardicInspirationDie` 8 is a d8, like `MartialArtsDie`.
- What the races add: `BreathWeaponDC` and `BreathWeaponDice`, the d6 of the Dragonborn's breath weapon.
- What a character casts with: `CasterLevel`, its levels in the classes that cast, and `SpellSlots1` to `SpellSlots9`,
  the slots of each spell level, which follow it. They belong to no class by name.
  The Bard, the Cleric, the Druid, the Sorcerer and the Wizard count every level in `CasterLevel`.
  The Paladin and the Ranger add half of theirs from level 2: rounded up alone, which gives the table of the class,
  and rounded down next to another class that casts. `CasterClasses` counts those classes, so that they can tell.
  What follows the casting ability belongs to a class, since another class casts with another:
  the name of the class and `SpellSaveDC`, `SpellAttack`, `Cantrips`, and `SpellsPrepared` or `SpellsKnown`,
  like `WizardSpellSaveDC`, `ClericSpellsPrepared` and `BardSpellsKnown`. The Paladin and the Ranger have no cantrips.
  The Warlock casts apart, with `PactSlots` slots that all have the spell level `PactSlotLevel`, and knows `WarlockInvocations` invocations.
  Such a value is not on the sheet before the level that gives it, and who casts no spells has none of them.
- `CantripDice`: how many dice the damage of a cantrip rolls, and how many beams an eldritch blast has:
  1, and one more at character levels 5, 11 and 17. Only a character with such a cantrip has it.

## Not modelled yet
- The rest of the SRD: the spells of level 2 and up.
- A feat whose prerequisite is lost, like Grappler below Strength 13: the sheet lists the failed check and still lists the feat's feature,
  where the rules say the feat cannot be used until the prerequisite is back.
- The spells of level 2 and up of a class that casts. Its choice of spells offers those of level 1, and asks for as many as the class knows or prepares in all.
  Where that is more than the list of level 1 holds, the choice stays open: a warlock of level 7 knows 8 spells, and the list has 7.
  The engine refuses an answer with fewer, a saved character that holds them loads, and the console lists the choice as still to choose, with what it holds.
- The invocations of a warlock: how many it knows is a number, and which ones is not on the sheet.
  The same holds for the spells of level 2 and up that a domain, a circle or an oath adds,
  for the spells of any level, cantrips too, that a bard learns with Magical Secrets,
  and for what a ranger and a druid of the land choose in words: favored enemies, favored terrains, the land.
- A warlock with another class that casts: the rules let it spend either kind of slot on the spells of both. The sheet has the two kinds apart.
- Two classes that count half their levels, a paladin who is a ranger too: each half is rounded down on its own.
- Channel Divinity of a cleric who is a paladin too: the uses do not add up, as the rules say, and the sheet lists the feature once for each class.
- Any skill in place of one the character has already. The Perception of an elf, the Intimidation of a half-orc and the two skills of an acolyte come with them,
  so the choice of a class refuses them and the player picks another skill of that class. The two skills a half-elf picks are refused the same way.
  The rules let them take any skill instead.
- A cantrip or a spell twice: a character has each once. The same one picked for a second class, or for the Pact of the Tome, is refused,
  and so is thaumaturgy for a tiefling, who has it already, or a spell that a domain, an oath or the Pact of the Chain brings. The player picks another.
  A spell picked before the layer that brings it came opens its choice again.
  The rules let a character have a spell from two classes, each cast with the ability of its class.
- The two spells of a tiefling after thaumaturgy, hellish rebuke and darkness, are only described in words.
- Advantage and disadvantage on rolls, and resistance to damage: only described in words. So is what an armor worn without proficiency,
  a heavy weapon in the hands of a Small creature, or the Stealth of some armors costs: the sheet says it in a feature, and its numbers do not change.
  An armor worn without proficiency does not stop the spells of the sheet either.
- The Small size of the Halfling and the Gnome counts for heavy weapons and for the mounts that carry only a Small rider, and for nothing else.
- How long a rage lasts, and what ends it: the player takes `Raging` off.
  At level 20 the text of Rage says the rages are unlimited, and `RageUses` stays at 6.
- What holds only in a rage, like Relentless Rage, Frenzy and Mindless Rage, is listed whether the barbarian rages or not.
  The spells of a barbarian who casts with another class are listed in a rage too, where `No Spellcasting` says they cannot be cast.
- A raging barbarian with more Dexterity than Strength: a finesse weapon, and a monk weapon with Martial Arts, use Dexterity on the sheet,
  without the damage of the rage. The player can use Strength instead, for a lower attack and more damage.
- Unarmored Defense from two classes: the rules keep the one the character got first. The Monk's and the Barbarian's both raise `ArmorBase`,
  as does the Draconic Resilience of a sorcerer, so the better one counts.
- Languages are only described in words. So are the tools a race or a class names or lets the player pick, which have layers in `equipment/tools.yml` but are not brought:
  the artisan's tools of the dwarf, the tinker's tools of the rock gnome, the three musical instruments of the bard and the tool or instrument of the monk.
- Great Weapon Fighting and Protection: only described in words.
- The bonus attack with a second light weapon that is thrown: the sheet has the bonus attack in melee only.
- Gear, a tool or a focus held in a hand takes none on the sheet: only the weapons and the shield count in `Hands`.
- The properties of a weapon other than the ability it uses, the hands it takes, light, thrown and heavy, like range, reach, loading and ammunition: only described in words, with `about`.
  So is what an improvised weapon is like: the player adds the weapon of the table it is like instead, if the DM says so.
- Which weapon is the pact weapon of a warlock with the Pact of the Blade: every melee weapon the character wields counts as proficient.
- Sacred Weapon of the Oath of Devotion: its bonus to attack rolls is only described in words, not on the weapons' lines.
- An armor or a weapon carried but not worn or wielded: it is a layer only while it is in use, so the sheet does not have the one in the pack.
- Many copies of one item: the player adds an item once for each, so ammunition, and the equipment packs that hold many items, are not there.
- The weight carried and the carrying capacity: each item says its weight with `about`, and nothing adds them up.
- The starting equipment of the classes and of the Acolyte: the player adds what the character takes.
- A mount's own sheet, its armor class, hit points and attacks, and the barding it wears. The rider's sheet has what the mount costs and carries, and its speed, in words.
- Trade goods, food, drink, lodging and services: the player pays for them, and they leave nothing on the sheet. A lifestyle is a layer.
- Multiclassing: what a class gives only when it is not the first one, like the skill of a bard, a ranger or a rogue taken later, or the musical instrument of a bard.
  Its weapons and its armor follow the rules: each class brings with its first level what it gives also when it is taken later,
  and the rest only as the first class. The first class is the one the player picks: it requires the first level of its class, and nothing asks that the level came first.
- Rolled hit points: every level after the first uses the fixed value of the hit die.
- Jack of All Trades and Remarkable Athlete on plain ability checks: the sheet has the skills and initiative, not the bare ability checks.
