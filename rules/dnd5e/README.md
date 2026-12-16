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
- `equipment/armor.yml`: the twelve armors and the shield. Each is a layer the character has while it is worn; they share the group `Armor`, the shield aside.
- `equipment/weapons.yml`: the 37 weapons, in the groups `Simple Weapon` and `Martial Weapon`. Each is a layer the character has while it wields it:
  it says its properties with `about`, and its attack and damage in a feature. A weapon held in one hand stacks, one in each hand.
  Also `Weapon Attacks`, which the base rules bring: what each kind of weapon adds to its attack and damage, and the unarmed strike.
- `equipment/magic-items.yml`: 30 magic items, those that do the most to a sheet or do it in an odd way:
  the belts and the potions of giant strength, the amulet of health, the gauntlets of ogre power and the headband of intellect,
  the manuals of bodily health and of gainful exercise, the ring and the cloak of protection, the bracers of defense, the stone of good luck,
  the ioun stones of mastery and of protection, the boots of striding and springing, the goggles of night, the robe of the archmagi,
  the staff of power, the wands of the war mage and of magic missiles, the ring of three wishes, the bag of holding,
  the weapons, armors and shields +1, +2 and +3, the mithral armor, the armor of vulnerability, the berserker axe,
  the defender, the flame tongue, the holy avenger and the vorpal sword.
  An item that needs attunement brings `Attunement`, which counts it: a fourth one fails `Attunement: No more than three attuned items`.
  One that only a paladin can attune to requires `Paladin 1`. One for a spellcaster brings `Spellcasting Items`, which tells who casts,
  and adds what the items give to the spell save DC and the spell attack bonus of each class that casts: the item checks who can attune to it.
  A magic weapon or armor of a kind the player picks asks which one it is, and the one picked comes with it.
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
- Add `Raging` when a barbarian starts to rage, and take it off when the rage ends.
- Add a magic item while it does its work: worn, held or carried, as its text says, and attuned to, if it needs that.
  A potion is on the character for the hour it lasts, and a manual for good once it is read. A second manual of one kind adds again.
- Add `Flame Tongue Ablaze` while the flames of a flame tongue burn, and take it off when they go out.
  Type in `DefenderToAC`, how much of the +3 of a defender goes to AC this turn.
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
| Weapon | `Weapon +1`, `Weapon +2` and `Weapon +3` | the groups `Simple Weapon` and `Martial Weapon` |
| Armor | `Armor +1`, `Armor +2` and `Armor +3` | the group `Armor` |
| Armor | `Mithral Armor` | the medium and heavy armors but `Hide Armor`: `Chain Shirt` to `Plate Armor` |
| Sword | `Defender`, `Flame Tongue` and `Holy Avenger` | `Greatsword`, `Longsword`, `Rapier`, `Scimitar` and `Shortsword` |
| Sword | `Vorpal Sword` | the swords that slash: `Greatsword`, `Longsword` and `Scimitar` |
| Axe | `Berserker Axe` | `Battleaxe`, `Greataxe` and `Handaxe` |
| Resisted Damage | `Armor of Vulnerability` | `Armor of Vulnerability against Bludgeoning`, `against Piercing` and `against Slashing` |
| Additional Fighting Style | `Champion with Fighter 10` | the group `Fighting Style` |
| Bonus Proficiencies | `College of Lore with Bard 3` | three of the group `Skill Proficiency` |
| Dragon Ancestor | `Draconic Bloodline with Sorcerer 1` | the group `Dragon Ancestor`: `Black Dragon Ancestor` to `White Dragon Ancestor` |
| Hunter's Prey, Defensive Tactics, Multiattack, Superior Hunter's Defense | `Hunter with Ranger 3`, 7, 11 and 15 | the group of the same name |

## How the values are named
- `Strength` to `Charisma`, as typed in, and their modifiers `StrengthMod` to `CharismaMod`.
  `StrengthMaximum` and `ConstitutionMaximum`: the highest those two can go, 20 until the Barbarian's Primal Champion raises them to 24.
  A belt or a potion of giant strength raises the highest Strength to its score, and a manual raises the highest of its score by 2.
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
- `Weapons` counts the weapons wielded. `SimpleWeaponProficiency`, `MartialWeaponProficiency`, `MartialMeleeProficiency`, and for each weapon its name and `Proficiency`,
  like `LongswordProficiency` and `HandCrossbowProficiency`: 0 not proficient, 1 proficient. A weapon's own starts at that of its kind.
- What a weapon adds to its attack and its damage before the proficiency bonus, by kind: `MeleeAttack` and `MeleeDamage`,
  `FinesseAttack` and `FinesseDamage`, `RangedAttack` and `RangedDamage`, and `MonkWeaponAttack` and `MonkWeaponDamage`, which the unarmed strike uses too.
  A finesse weapon takes those of a melee weapon where Strength is the better ability, else the Dexterity modifier,
  and a monk weapon those of a finesse weapon with Martial Arts, else those of a melee weapon: the attack and the damage use one ability.
  `Raging` adds `RageDamage` to `MeleeDamage` unless heavy armor is worn, so it is on every line of a melee weapon or an unarmed strike whose attack uses Strength.
  `MonkWeaponDie` is the die a monk weapon rolls where it is bigger than its own: the `MartialArtsDie` of a monk without armor or a shield, else 0.
  `OneHandedDamage` is what a melee weapon held in one hand adds to its damage while it is the only weapon: 2 with Dueling.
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
- What the magic items count, read and add: `Attunements` counts the items the character is attuned to.
  `Spellcaster` is 1 for who can cast a spell with a class, from the level where that class casts, or with a race, like the high elf and the tiefling.
  `SorcererWarlockOrWizard` is 1 for a sorcerer, a warlock or a wizard: what an item checks that only such a caster can attune to.
  `SpellSaveDCBonus` and `SpellAttackBonus` are what the items add to the spell save DC and the spell attack bonus of every class that casts.
  `DefenderToAC` is how much of its +3 a defender moves to AC, from 0 to 3. Only a character with such an item has these values.

## Not modelled yet
- The rest of the SRD: the spells of level 2 and up, and the magic items that are not in `equipment/magic-items.yml`.
- A feat whose prerequisite is lost, like Grappler below Strength 13: the sheet lists the failed check and still lists the feat's feature,
  where the rules say the feat cannot be used until the prerequisite is back.
- A magic item on a character who cannot attune to it, like a holy avenger on a fighter or a fourth attuned item:
  the sheet lists the failed check, and the item still gives what it gives, where the rules say it gives nothing.
- Use Magic Device of a thief of level 13, which ignores the class an item asks for: the sheet still lists `Holy Avenger: Requires Paladin 1`,
  and the failed check of the robe of the archmagi and the staff of power.
- A barbarian of level 20 who reads a manual of gainful exercise or of bodily health: the highest of that score stays 24,
  so a score the manual takes above 24 fails `Strength is at most 20` or `Constitution is at most 20`.
  The rules raise the highest to 26 when the manual is read after level 20.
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
- Advantage and disadvantage on rolls, resistance to damage, and the Small size of the Halfling and the Gnome: only described in words.
- How long a rage lasts, and what ends it: the player takes `Raging` off.
  At level 20 the text of Rage says the rages are unlimited, and `RageUses` stays at 6.
- What holds only in a rage, like Relentless Rage, Frenzy and Mindless Rage, is listed whether the barbarian rages or not.
  The spells of a barbarian who casts with another class are listed in a rage too, where `No Spellcasting` says they cannot be cast.
- A raging barbarian with more Dexterity than Strength: a finesse weapon, and a monk weapon with Martial Arts, use Dexterity on the sheet,
  without the damage of the rage. The player can use Strength instead, for a lower attack and more damage.
- Unarmored Defense from two classes: the rules keep the one the character got first. The Monk's and the Barbarian's both raise `ArmorBase`,
  as does the Draconic Resilience of a sorcerer, so the better one counts.
- Proficiencies that are not numbers: armor, tools, instruments and languages are only described in words.
- Great Weapon Fighting, Protection and Two-Weapon Fighting: only described in words.
- The bonus attack with a second light weapon: the sheet lists each weapon with its ability modifier on the damage,
  which that attack adds only with Two-Weapon Fighting, or when it is negative.
- Hands: nothing checks how many weapons and shields a character holds, or that a two-handed weapon leaves no hand for a shield.
  The lance counts as held in one hand, as it is when mounted.
- The properties of a weapon other than the ability it uses and the hands it takes, like range, reach and ammunition: only described in words, with `about`.
- A thrown weapon has one line, its melee one, which adds the damage of a rage. Thrown, it makes a ranged attack, which a rage adds nothing to.
- A monk who wields a weapon that is no monk weapon: the rules take Martial Arts away, and the sheet does not. Armor or a shield does take it away.
- Which weapon is the pact weapon of a warlock with the Pact of the Blade: every melee weapon the character wields counts as proficient.
- Sacred Weapon of the Oath of Devotion: its bonus to attack rolls is only described in words, not on the weapons' lines.
- The bonus of a magic weapon, like that of a weapon +1 or a holy avenger, and the damage it deals more, like the fire of a flame tongue:
  only described in words, in a feature of the item. The line of the weapon does not add it.
- Mithral armor: the armor picked still lists its Stealth Disadvantage, next to the feature of the mithral, which says that it does not hold.
- The curse of the armor of vulnerability: only described in words, and it goes when the layer of the armor goes.
  The rules keep it after the armor comes off, until remove curse or similar magic ends it.
- The charges of an item: how many it holds is a fact, with `about`. How many are left changes in play, and a character does not keep it.
- Magic items that the rule files cannot say yet:
  the ioun stones of agility, fortitude, insight, intellect, leadership and strength, and the belt of dwarvenkind, which raise a score by 2 to a maximum of 20;
  the manual of quickness of action and the tomes of clear thought, understanding, and leadership and influence,
  which raise the highest Dexterity, Intelligence, Wisdom or Charisma, and the base rules have no such values;
  the boots and the potion of speed, which double the speed; and the deck of many things,
  whose cards can destroy the magic items the character wears or carries, give or take experience, or raise a score past 20.
- Things carried but not worn or wielded: only what is worn or wielded is a layer of the character,
  and a magic item that works while it is carried, like the bag of holding and the stone of good luck.
- Armor without proficiency: nothing happens to who wears it. The disadvantage on Stealth of some armors is only described in words.
- Multiclassing: what a class gives only when it is not the first one, like the armor, the skill or the tools of its shorter list of proficiencies.
  Its weapons follow the rules: the Barbarian, the Fighter, the Monk, the Paladin, the Ranger and the Warlock bring theirs with their first level,
  the other classes only as the first class. The first class is the one the player picks: it requires the first level of its class, and nothing asks that the level came first.
- Rolled hit points: every level after the first uses the fixed value of the hit die.
- Jack of All Trades and Remarkable Athlete on plain ability checks: the sheet has the skills and initiative, not the bare ability checks.
