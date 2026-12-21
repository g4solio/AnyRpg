# D&D 5e rules

The rule files in this folder translate parts of the System Reference Document 5.1 for AnyRpg.
Feature descriptions are short summaries, not the original text.

This work includes material taken from the System Reference Document 5.1 ("SRD 5.1") by Wizards of the Coast LLC
and available at https://dnd.wizards.com/resources/systems-reference-document.
The SRD 5.1 is licensed under the Creative Commons Attribution 4.0 International License
available at https://creativecommons.org/licenses/by/4.0/legalcode.

## What is here
- `base.yml`: the values of a character (HP, what it can carry, experience points), with those of `Creature` (abilities, saves, skills, plain ability checks, passive scores, AC),
  and the checks every character has to keep: no ability score above its maximum, 20 unless something raises it (4 more for the Strength and Constitution of a Barbarian 20),
  no more than one first class, one race and one background, and no more than six levels of exhaustion.
  It asks the player for the first class of the character, and brings `Creature`, `Weapon Attacks`, `Unarmed Strike`, `Equipment`, `Hit Dice`, `Experience` and `Exhaustion`.
  It also says how far a character jumps and how fast it climbs, how long it holds its breath and lasts without food, and that it has no more than 20 levels.
- `creature.yml`: `Creature`, what a character and a monster both have: the six scores and their modifiers, the size, the flags of the armor and the shield worn,
  the initiative, the armor class, the saves, the skills, the plain ability checks and the passive scores. `Base` and `Monster` bring it.
- `skills.yml`: proficiency in each skill, as layers a choice can offer. They share the group `Skill Proficiency`.
  Then expertise in each skill, in the group `Skill Expertise`. An expertise requires the proficiency in its skill: without it, the sheet lists it with the failed checks.
  Also `Half Proficiency`, which Jack of All Trades and Remarkable Athlete both bring: it adds the better of their halves to Strength, Dexterity and Constitution checks without proficiency,
  plain or with a skill.
- `abilities.yml`: one point more in each ability score, up to 20, or past it after a manual, a tome or Primal Champion, as layers a choice can take more than once.
  They share the group `Ability Increase`.
- `feats.yml`: Grappler, the one feat of the SRD, in the group `Feat`. A class offers it in place of an Ability Score Improvement.
  It needs Strength 13 or higher: without it, the sheet lists it with the failed checks, and leaves out its feature until the Strength is back.
  Feats are an optional rule: a table that plays without them adds `No Feats`, which checks that `Feats` is 0. Each feat adds 1 to it.
- `conditions.yml`: the fourteen conditions, `Blinded` to `Unconscious`, in the group `Condition`. Each is a layer the character has while it lasts, like `Raging`.
  Those that hold the character in place put `Speed` at 0, and `Paralyzed`, `Petrified`, `Stunned` and `Unconscious` bring `Incapacitated`.
  `Unconscious` does not bring `Prone`, which lasts after the character wakes up: the player adds `Prone` with it.
  Also `Exhaustion`, whose six levels follow `ExhaustionLevel`: levels 2 and 4 halve the speed and the hit point maximum, rounded down,
  and level 5 puts the speed at 0. And `Inspiration`, which a character has or not.
- `combat.yml`: the three degrees of cover, `Half Cover`, `Three-Quarters Cover` and `Total Cover`. Each is a layer the character has while it is behind it, like a condition.
  Only the best cover counts: each brings `Cover`, which counts them, and two at once fail `Only the best cover counts (Cover)`.
- `travel.yml`: the travel paces `Fast Pace` and `Slow Pace`, each a layer the character has while the party travels at it. The normal pace changes nothing, and has no layer.
  Each brings `Travel Pace`, and two at once fail `Only one pace at a time (Travel Pace)`.
- `hit-dice.yml`: the hit dice, one for each level, and what a short and a long rest do with them. The base rules bring it, and each of its parts joins with the first level of a class, with the size of its dice.
  Its feature `Long Rest` says what a long rest gives back: the hit points, up to `HP`, half the hit dice, and a level of exhaustion with food and drink.
  Also `Rolled Hit Points`, for a table that rolls hit points: the dice rolled for the levels after the first, which the player types in, take the place of the fixed values.
  It checks that the dice could roll them: at least 1 for each of those levels, and no more than the highest roll of each.
- `experience.yml`: the experience points each character level needs, in `XPForLevel`. Its levels follow `Level`, and the base rules bring it.
  Also `Levels by Experience`, for a table that gives levels for experience points: it checks that `XP` reaches `XPForLevel`.
- `languages.yml`: the sixteen languages, in the group `Language`, and in `Standard Language` or `Exotic Language`. Each says its script with `about`, but Deep Speech, which is not written.
  Each is named with `Language`, like `Halfling Language`, since `Halfling` is a race.
  Also `Exotic Languages Allowed`, for a table whose GM lets the characters pick exotic languages: it adds them to `Allowed Exotic Language`,
  which the language choices of a race and of a background offer next to `Standard Language`.
- `classes/monk.yml`: the Monk, levels 1 to 20, and `Monk as first class`: what it gives only as the class a character starts with.
  Its level 7 brings `Evasion`, the layer the Rogue brings and the Hunter can pick too, and its level 18 astral projection, which Empty Body casts with ki.
- `classes/way-of-the-open-hand.yml`: the Monk's monastic tradition. It is in the group `Monastic Tradition`, and its parts join with Monk 3, 6, 11 and 17.
- `classes/fighter.yml`: the Fighter, levels 1 to 20, and `Fighter as first class`.
- `classes/champion.yml`: the Fighter's martial archetype. It is in the group `Martial Archetype`, and its parts join with Fighter 3, 7, 10, 15 and 18.
- `classes/wizard.yml`: the Wizard, levels 1 to 20, and `Wizard as first class`. Its spellcasting is numbers: cantrips known, spells prepared, save DC and attack bonus, and the levels of the slots Arcane Recovery gets back. Its levels count in `CasterLevel`, and its first level brings `Spell Slots` and asks for the cantrips and the spells prepared. Its level 20 asks for the two signature spells.
- `classes/school-of-evocation.yml`: the Wizard's arcane tradition. It is in the group `Arcane Tradition`, and its parts join with Wizard 2, 6, 10 and 14.
- `classes/barbarian.yml`: the Barbarian, levels 1 to 20, and `Barbarian as first class`.
  Also `Raging`, the layer a barbarian has while a rage lasts. It requires `Barbarian 1`: without it, the sheet lists it with the failed checks.
- `classes/path-of-the-berserker.yml`: the Barbarian's primal path. It is in the group `Primal Path`, and its parts join with Barbarian 3, 6, 10 and 14.
  Also `Frenzied`, the layer a berserker has while a frenzy lasts. It requires `Raging` and `Path of the Berserker`.
- `classes/rogue.yml`: the Rogue, levels 1 to 20, and `Rogue as first class`. Also `Thieves' Tools Expertise`, which the Rogue's Expertise offers next to the skills.
  Like the expertise in a skill, it requires the proficiency, `Thieves' Tools Proficiency`, which `Rogue 1` brings.
  Its levels 5 and 7 bring `Uncanny Dodge` and `Evasion`, the layers the Hunter can pick too.
- `classes/thief.yml`: the Rogue's roguish archetype. It is in the group `Roguish Archetype`, and its parts join with Rogue 3, 9, 13 and 17.
  Rogue 13 brings `Use Magic Device`, which the magic items that only some classes or races can attune to accept too.
- `classes/bard.yml`: the Bard, levels 1 to 20, and `Bard as first class`. It casts like the Wizard: its levels count in `CasterLevel`, and its first level brings `Spell Slots`.
  Each level that gives it spells known asks for them with a `Spells` choice of its own, as the Sorcerer, the Ranger and the Warlock do.
- `classes/college-of-lore.yml`: the Bard's college. It is in the group `Bard College`, and its parts join with Bard 3, 6 and 14.
- `classes/cleric.yml`: the Cleric, levels 1 to 20, and `Cleric as first class`. It casts like the Wizard.
- `classes/life-domain.yml`: the Cleric's divine domain. It is in the group `Divine Domain`, and its parts join with Cleric 1, 2, 3, 5, 6, 7, 8, 9, 14 and 17.
  Those of Cleric 1, 3, 5, 7 and 9 bring its domain spells, two of each spell level from 1st to 5th, which the cleric always has prepared.
- `classes/druid.yml`: the Druid, levels 1 to 20, and `Druid as first class`. It casts like the Wizard.
- `classes/circle-of-the-land.yml`: the Druid's circle. It is in the group `Druid Circle`, and its parts join with Druid 2, 6, 10 and 14.
  It asks for its land as soon as it is picked, at Druid 2. The seven lands, `Arctic Land` to `Swamp Land`, are in the group `Land`, and each brings its circle spells
  with Druid 3, 5, 7 and 9, two of each spell level from 2nd to 5th, which the druid always has prepared.
- `classes/sorcerer.yml`: the Sorcerer, levels 1 to 20, and `Sorcerer as first class`. It casts like the Wizard. Also the eight metamagic options, in the group `Metamagic`.
- `classes/draconic-bloodline.yml`: the Sorcerer's origin. It is in the group `Sorcerous Origin`, and its parts join with Sorcerer 1, 6, 14 and 18. Also the ten dragons it descends from, in the group `Dragon Ancestor`.
  The SRD names no DC for the saving throw against Draconic Presence: its text gives the sorcerer's spell save DC, a house ruling of this rulebook.
- `classes/paladin.yml`: the Paladin, levels 1 to 20, and `Paladin as first class`. It casts from level 2, which brings `Spell Slots` and `Half Caster`, and adds half the paladin levels to `CasterLevel`.
  Its proficiencies are those of Paladin 1, which a paladin taken as a later class has too; only the first class adds heavy armor.
- `classes/oath-of-devotion.yml`: the Paladin's sacred oath. It is in the group `Sacred Oath`, and its parts join with Paladin 3, 5, 7, 9, 13, 15, 17 and 20.
  Those of Paladin 3, 5, 9, 13 and 17 bring its oath spells, two of each spell level from 1st to 5th, which the paladin always has prepared.
  Its five tenets are facts about it, with `about`.
  Also `Sacred Weapon`, the layer a paladin of devotion has while its weapon is sacred. It requires `Oath of Devotion`: without it, the sheet lists it with the failed checks.
- `classes/ranger.yml`: the Ranger, levels 1 to 20, and `Ranger as first class`. It casts from level 2, like the Paladin.
  Ranger 1 asks a ranger taken as a later class for one skill of its list.
  Also the fourteen favored enemies and the seven favored terrains, in the groups `Favored Enemy` and `Favored Terrain`,
  and `Camouflaged`, the layer a ranger has while it hides in plain sight. It requires `Ranger 10`: without it, it adds nothing to Stealth,
  as `Raging` without `Barbarian 1`, and the sheet lists it with the failed checks.
  Each favored enemy that speaks one of the sixteen languages adds 1 to `FavoredEnemyLanguages`, and Ranger 1 asks for that many languages.
  No beast, construct or ooze of the SRD speaks one, so those three add nothing.
- `classes/hunter.yml`: the Ranger's archetype. It is in the group `Ranger Archetype`, and its parts join with Ranger 3, 7, 11 and 15. Each part asks for one of the options in the file, which are in the groups `Hunter's Prey`, `Defensive Tactics`, `Multiattack` and `Superior Hunter's Defense`.
- `classes/warlock.yml`: the Warlock, levels 1 to 20, and `Warlock as first class`. Its Pact Magic has slots of its own, `PactSlots`, and takes no part in `CasterLevel`.
  Its level 2 asks for the eldritch invocations, and its levels 11, 13, 15 and 17 each ask for the spell of an arcanum.
  Its first level brings `Pact Magic`, whose part joins once another class brings `Spell Slots`: either kind of slot then casts the spells of both.
  Also the three pact boons, in the group `Pact Boon`. The Pact of the Chain brings find familiar.
  Also `Pact Weapon`, the layer a warlock of the Pact of the Blade has while its pact weapon is in hand. It requires `Pact of the Blade`.
  Also the 32 eldritch invocations. The 11 without a prerequisite are in the group `Eldritch Invocation`, and what meets the prerequisite of another adds it:
  `Warlock 5`, 7, 9 and 15, a pact boon, alone or with a warlock level, and the cantrip `Eldritch Blast`, however the character learned it.
  Each also requires its prerequisite: one picked before the warlock lost it opens its choice again, and the sheet lists it with the failed checks.
- `classes/the-fiend.yml`: the Warlock's patron. It is in the group `Otherworldly Patron`, and its parts join with Warlock 1, 3, 5, 6, 7, 9, 10 and 14.
  Those of Warlock 1, 3, 5, 7 and 9 add its expanded spells to `Warlock Spell List`, two of each spell level from 1st to 5th.
  That of Warlock 10 asks for the type of damage Fiendish Resilience resists: one of the thirteen in the group `Fiendish Resilience`.
- `classes/unarmored-defense.yml`: `Unarmored Defense`, which `Barbarian 1` and `Monk 1` bring. A character of both classes has it once: the rules keep the one it gained first,
  so it asks which with `First Unarmored Defense`, and the other class's no longer counts. With one class it asks nothing.
- `classes/channel-divinity.yml`: `Channel Divinity`, which `Cleric 2` and `Paladin 3` bring. A character of both classes has the feature once, with the uses of the class that gives more.
- `classes/extra-attack.yml`: `Extra Attack`, which `Barbarian 5`, `Fighter 5`, `Monk 5`, `Paladin 5` and `Ranger 5` bring. A character of two of these classes has it once,
  and the attacks do not add up: the Fighter's 11th and 20th levels raise them to three and four.
- `classes/lands-stride.yml`: `Land's Stride`, which `Ranger 8` and the Circle of the Land with `Druid 6` bring. A character who is both has it once.
- `classes/half-caster.yml`: `Half Caster`, which `Paladin 2` and `Ranger 2` bring. Next to another class that casts, it adds half the paladin and ranger levels to `CasterLevel`
  as the SRD does: their levels together, halved and rounded down. A paladin 3 who is a ranger 3 casts at level 3, where each class halved on its own would give 2.
- `spell-slots.yml`: the spell slots, in one table for every class that casts. Its levels follow `CasterLevel`: nobody adds them, and each one counts once the character casts at that level.
- `spells/cantrips.yml`: the 24 cantrips, each in the groups of the class lists it is on, `Bard Cantrip` to `Wizard Cantrip`. Each says its school, casting time, range, components and duration with `about`. Also `Cantrip Dice`, which the cantrips whose damage grows with the character level bring.
  `Eldritch Blast` adds the three invocations that need it to `Eldritch Invocation`.
- `spells/1st-level.yml`: the 49 spells of level 1, each in the groups of the class lists it is on, `1st-Level Bard Spell` to `1st-Level Wizard Spell`. Each says its level, school, casting time, range, components and duration with `about`: a ritual says so in its school, concentration in its duration.
  The spell shield is the layer `Shield Spell`, since `Shield` is the shield a character holds. Its feature is named `Shield`.
  Longstrider, mage armor, shield and shield of faith are followed by the layers of their effects, which the player adds while they last, like `Raging`:
  `Under Longstrider`, `Under Mage Armor`, `Shielded` and `Under Shield of Faith`.
  `Under Mage Armor` raises `ArmorBase` to 13 and the Dexterity modifier while no armor is worn. The invocation Armor of Shadows uses it too.
  Armor put on ends the spell: the sheet lists `Mage armor ends when armor is put on (Under Mage Armor)` with the failed checks.
  `Under Longstrider` adds 10 to `Speed`, `Shielded` adds 5 to `AC`, and `Under Shield of Faith` 2.
- `spells/2nd-level.yml` to `spells/9th-level.yml`: the 246 spells of levels 2 to 9, one file a level, of 54, 42, 31, 37, 31, 20, 16 and 15 spells.
  Each is in the groups of the class lists it is on, `2nd-Level Bard Spell` to `9th-Level Wizard Spell`, and says the same facts as a spell of level 1.
  Some are followed by the layers of their effects too: `Aided`, `Under Barkskin`, `Under Darkvision`, `Enlarged`, `Reduced`, `Under Pass without Trace`,
  `Under Spider Climb` and `Under Warding Bond` in `2nd-level.yml`, `Hasted` and `Slowed` in `3rd-level.yml`, `Under True Seeing` in `6th-level.yml`
  and `Under Feeblemind` in `8th-level.yml`.
  `Aided` adds 5 to `HP` for each slot level from the 2nd, `Hasted` doubles `Speed` and adds 2 to `AC` (a potion of speed brings it too), and `Slowed` halves `Speed`, rounded down,
  takes 2 from `AC` and `DexteritySave`, and lowers `Attacks` to 1. `Enlarged` adds 1 to `SizeCategory`, and `Reduced` takes 1.
  Each of the two brings `Size Change`, and the two at once fail `One size change at a time (Size Change)`.
  `Under Barkskin` raises `AC` to 16, `Under Darkvision` raises `Darkvision` to 60, `Under Spider Climb` raises `ClimbSpeed` to `Speed` and `SpiderClimbing` to 1, and `Under True Seeing` raises `Truesight` to 120.
  `Under Pass without Trace` adds 10 to `Stealth`, `Under Warding Bond` adds 1 to `AC` and every save, and `Under Feeblemind` puts `Intelligence` and `Charisma` at 1.
- `fighting-styles.yml`: the six fighting styles, as layers a choice can offer. They share the group `Fighting Style`.
- `races/dwarf.yml`: the Dwarf and its subrace, the Hill Dwarf. A race is a layer like any other: it brings its languages,
  says its age, alignment and size with `about`, and asks for its subrace with a choice.
  A subrace requires its race: without it, the sheet lists it with the failed checks. The Dwarf also asks for its tool.
- `races/elf.yml`: the Elf and its subrace, the High Elf. The High Elf casts its cantrip with Intelligence, and picks one more language.
- `races/halfling.yml`: the Halfling and its subrace, the Lightfoot.
- `races/human.yml`: the Human, with no subrace. It picks one more language.
- `races/dragonborn.yml`: the Dragonborn, and the ten draconic ancestries it picks from in place of a subrace. They share the group `Draconic Ancestry`, and each requires the Dragonborn.
- `races/gnome.yml`: the Gnome and its subrace, the Rock Gnome. Its tinker's tools come with it.
- `races/half-elf.yml`: the Half-Elf, with no subrace, and the five abilities it picks two of for one point more. They share the group `Half-Elf Ability Increase`,
  and each requires the Half-Elf. It picks one more language.
- `races/half-orc.yml`: the Half-Orc, with no subrace. Its Intimidation comes with it, like the Perception of the Elf.
- `races/tiefling.yml`: the Tiefling, with no subrace. Its thaumaturgy comes with it.
- `backgrounds/acolyte.yml`: the Acolyte, the one background of the SRD. A background is a layer like a race, and its two skills come with it.
  It asks for two languages, and says its equipment and the ideals the rules suggest with `about`.
  Its feature is a layer it brings, `Shelter of the Faithful`, in the group `Background Feature`.
- `backgrounds/custom-background.yml`: `Custom Background`, a background of the player's own, as the SRD's Customizing a Background allows.
  It asks for two skills, two tools or languages in all, and the feature of a background. The player writes its equipment and its traits under `about`, in the character file.
- `equipment/equipment.yml`: `Equipment`, which the base rules bring: the proficiency with each kind of armor, the coins,
  and the checks every character has to keep: no more than one suit of armor, two hands in use, one mount and one lifestyle.
- `equipment/armor.yml`: the twelve armors and the shield. Each is a layer the character has while it is worn; they share the group `Armor`, the shield aside,
  and the groups `Light Armor`, `Medium Armor` and `Heavy Armor`. Each says with `about` what it costs and weighs, and how long it takes to put on and take off.
  Worn without proficiency, it says what that costs. Also the layers `Light Armor Proficiency` to `Shield Proficiency`, which the classes bring.
- `equipment/weapons.yml`: the 37 weapons, in the groups `Simple Weapon` and `Martial Weapon`, and `Simple Melee Weapon` to `Martial Ranged Weapon`. Each is a layer the character has while it wields it:
  it says its cost, weight and properties with `about`, and its attack and damage in a feature. A weapon held in one hand stacks, one in each hand.
  A melee weapon that can be thrown has a line for that, and a heavy weapon says it is too heavy for a Small creature.
  A finesse or monk weapon that uses Dexterity has a line with Strength, while Strength deals more damage, as in a rage.
  A light melee weapon has the lines of the bonus attack while another is held, thrown too if it can be, with `once: true`: they show once however many copies are held.
  Also `Weapon Attacks`, which the base rules bring, and the base of a monster: what each kind of weapon adds to its attack and damage.
  And `Unarmed Strike`, the unarmed strike of a character, which only the base rules bring.
  And `Improvised Weapon`, for anything else wielded, and `Silvered Weapon`, added next to the weapon that is silvered.
- `equipment/adventuring-gear.yml`: the adventuring gear, with the spellcasting focuses, the component pouch and the spellbook: 94 layers in the group `Adventuring Gear`.
  Of its table, only the ammunition and the potion of healing, a magic item, are not here.
  Each is a layer the character has while it carries it, and stacks. Each says with `about` what it costs, what it weighs when the table gives a weight, and facts like the light it sheds.
  What the character can do with it, like throwing acid, is a feature.
  The focuses are in the groups `Arcane Focus`, `Druidic Focus` and `Holy Symbol` too.
- `equipment/tools.yml`: the 35 tools, in the group `Tool`, and `Artisan's Tools`, `Gaming Set` or `Musical Instrument`. Each stacks, and says what proficiency, and an item like the stone of good luck, add with it.
  A musical instrument says too that a bard casts through it, as through a spellcasting focus.
  Also the proficiency with each tool and with the vehicles of land and of water, in the group `Tool Proficiency`: `Thieves' Tools Proficiency`, `Land Vehicles Proficiency`, and so on.
  The classes and the races bring them, and the Dwarf's choice of a tool offers three of them.
  The Bard's choices offer the group `Musical Instrument Proficiency`, and the Monk's that group and `Artisan's Tools Proficiency`.
- `equipment/mounts-and-vehicles.yml`: the nine mounts, in the group `Mount`, as the rider sees them: each brings `Riding`, what riding asks and gives.
  The tack, in the group `Tack`, and the vehicles, in the groups `Land Vehicle` and `Water Vehicle`, which say what proficiency, and an item like the stone of good luck, add to control them.
- `equipment/lifestyles.yml`: the seven lifestyles, `Wretched Lifestyle` to `Aristocratic Lifestyle`, in the group `Lifestyle`, with what each costs a day.
- `equipment/magic-items.yml`: 38 magic items, those that do the most to a sheet or do it in an odd way:
  the belts and the potions of giant strength, the amulet of health, the gauntlets of ogre power and the headband of intellect,
  the manuals of bodily health, of gainful exercise and of quickness of action, the tomes of clear thought, of leadership and influence and of understanding,
  the ring and the cloak of protection, the bracers of defense, the stone of good luck,
  the ioun stones of agility, fortitude, insight, intellect, leadership, mastery, protection and strength,
  the belt of dwarvenkind, the Star, Euryale, the Idiot and the Throne of the deck of many things, the boots of speed and the potion of speed,
  the boots of striding and springing, the goggles of night, the robe of the archmagi,
  the staff of power, the wands of the war mage and of magic missiles, the ring of three wishes, the bag of holding,
  the weapons, armors and shields +1, +2 and +3, the mithral armor, the armor of vulnerability, the berserker axe,
  the defender, the flame tongue, the holy avenger and the vorpal sword.
  An item that needs attunement brings `Attunement`, which counts it: a fourth one fails `No more than three attuned items (Attunement)`.
  One for a spellcaster brings `Spellcasting Items`, which adds what the items give to the spell save DC and the spell attack bonus of each class that casts,
  of the cantrip of a high elf, and of the hellish rebuke of a tiefling. It brings `Spellcaster` too, to who casts with a class, from the level where it casts, or with a race.
  A monk casts from level 18: Empty Body casts astral projection.
  One that only some can attune to requires one of them, or `Use Magic Device`: the holy avenger `Paladin 1`,
  the robe of the archmagi and the staff of power `Sorcerer 1`, `Warlock 1` or `Wizard 1`, and a wand of the war mage `Spellcaster`.
  Who has none of them fails `Requires Paladin 1 or Use Magic Device (Holy Avenger)` and its like, and the item gives nothing of its own:
  the sword of a holy avenger is a plain sword, the staff of power a plain quarterstaff.
  A magic weapon or armor of a kind the player picks asks which one it is, and the one picked comes with it.
- `weapon-proficiencies.yml`: proficiency with the simple weapons, with the martial weapons, and with each weapon a class or a race names on its own.
  The classes and the races bring them.
- `monsters/monster.yml`: `Monster`, the base layer of a monster, in place of `Base`. It has the abilities, the saves, the skills and the armor class of a character,
  with a proficiency bonus that follows the challenge rating and hit points that follow the hit dice, and it is proficient with every weapon and armor, and the shield.
  It brings `Exhaustion`, as `Base` does. It does not bring `Equipment`: a stat block lists all its weapons at once, so no check holds its hands to two, and it has no coins.
  Also the six sizes, `Tiny` to `Gargantuan`, which give the die of the hit dice and move `SizeCategory`, and `Experience Points`, whose levels follow the challenge rating.
- `monsters/`: 28 monsters, one file each: the goblin, the kobold, the orc, the skeleton, the zombie, the shadow, the swarm of rats, the ogre,
  the owlbear, the gelatinous cube, the mimic, the werewolf, the troll, the medusa, the hydra, the vampire, the adult and the ancient red dragon,
  the pit fiend, the lich, the kraken, the tarrasque, the homunculus, the flying sword, the mage, the knight, the hill giant and the mummy lord.
  A monster is a layer that gives its numbers and brings its size and its skills.
  Its traits and actions are features, with formulas for their attacks and their DCs. The lich, the pit fiend, the mage and the mummy lord bring their spells too.
  The mimic, the werewolf and the vampire have a layer for each of their other forms, like `Werewolf in Wolf Form`, which requires the monster.
  `shadow.yml` also holds `Strength Drained`, what the touch of a shadow leaves on a creature it hits.

## Making a character
- Start from the layer `Base`. The player types in the six ability scores:
  `Strength`, `Dexterity`, `Constitution`, `Intelligence`, `Wisdom` and `Charisma`.
- Add a race, `Dwarf`, `Elf`, `Halfling`, `Human`, `Dragonborn`, `Gnome`, `Half-Elf`, `Half-Orc` or `Tiefling`,
  a background, `Acolyte` or `Custom Background`, and the levels of each class in order: `Monk 1`, `Monk 2`, and so on.
  The classes are `Barbarian`, `Bard`, `Cleric`, `Druid`, `Fighter`, `Monk`, `Paladin`, `Ranger`, `Rogue`, `Sorcerer`, `Warlock` and `Wizard`.
  Every level from 2 requires the one before it: a character with `Fighter 1` and `Fighter 3` fails `Requires Fighter 2 (Fighter 3)`,
  and `Fighter 3` gives nothing, not even its level, until `Fighter 2` is there.
- Add an armor or a shield while it is worn, and take it off again.
- Add a weapon while it is wielded, like `Longsword` or `Light Crossbow`, and take it off again. Add one held in each hand twice.
- Add the gear and the tools the character carries, like `Backpack` or `Thieves' Tools`, once for each it carries.
  Add a mount while the character rides it, a vehicle while it drives or steers it, and the lifestyle it lives.
- The player types in the coins too: `CP`, `SP`, `EP`, `GP` and `PP`.
- Add `Raging` when a barbarian starts to rage, and take it off when the rage ends.
  A berserker who goes into a frenzy as the rage starts adds `Frenzied` too, and takes it off with `Raging`: then it has one more level of exhaustion to type in.
- Add `Sacred Weapon` when a paladin of devotion makes the weapon it holds sacred, and take it off when that ends.
- Add `Camouflaged` while a ranger of level 10 stays still in its camouflage, and take it off when it moves or acts.
- Add `Pact Weapon` next to the weapon when a warlock of the Pact of the Blade makes its pact weapon appear, and take both off when it is gone.
- Add the layer of a spell's effect while it lasts on the character, and take it off when the spell ends: `Under Feeblemind` when the character is cured.
  `spells/` above lists the sixteen. Each is named `Under` and the spell, like `Under Mage Armor`, or after the spell when its name is a verb, like `Hasted` and `Shielded`.
  With `Aided`, type in `AidSlotLevel`, the level of the slot aid was cast with, when it is above 2nd.
- Add a condition while it lasts, like `Prone` or `Grappled`, and take it off when it ends.
  So with a cover, like `Half Cover`, while the character is behind it, and with `Fast Pace` or `Slow Pace` while the party travels at it.
  Add `Inspiration` when the GM gives it, and take it off when it is spent.
- Add `Strength Drained` once for each point of Strength a shadow drains, and take them off when the character finishes a short or long rest.
- Add a magic item while it does its work: worn, held or carried, as its text says, and attuned to, if it needs that.
  A potion is on the character while it lasts: an hour, or a minute for the potion of speed.
  A manual or a tome is on it for good once it is read, and a second one of a kind adds again.
- Add `Deck of Many Things Star` for good when the Star of a deck of many things is drawn, and pick the score it raises.
  Add it again each time the Star is drawn again: each draw asks for its own score.
  So with the Idiot, `Deck of Many Things Idiot`: each draw asks for the Intelligence the dice took.
  Add `Deck of Many Things Euryale` and `Deck of Many Things Throne` once, and take Euryale off when its curse ends.
- Add `Flame Tongue Ablaze` while the flames of a flame tongue burn, and take it off when they go out.
  So with `Boots of Speed Clicked`, while the heels of boots of speed are clicked.
  Type in `DefenderToAC`, how much of the +3 of a defender goes to AC this turn.
- Type in `XP`, the experience points the character has, and `ExhaustionLevel` while it is exhausted.
- Write what the rules leave to the player under `about` in the character file: the alignment, the personality traits, the ideal, the bond and the flaw.
- A table that plays without feats adds `No Feats` to its characters, and one that gives levels for experience points adds `Levels by Experience`.
- A table that rolls hit points adds `Rolled Hit Points`, and the player types in `HitPointRolls`: the sum of the dice rolled for every level after the first.
  A table whose GM lets the characters pick exotic languages adds `Exotic Languages Allowed`.
- Answer the choices the layers ask:

| Choice | Asked by | Offers |
|---|---|---|
| First Class | `Base` | the group `First Class`: `Monk as first class`, `Fighter as first class`, and so on for each of the twelve classes |
| Skills | each layer of the group `First Class` | two of the skills of that class; three for the Ranger, four for the Rogue, and any three for the Bard |
| Musical Instruments | `Bard as first class` | three of the group `Musical Instrument Proficiency` |
| Skill, Musical Instrument | `Bard 1`, when the Bard is not the first class | one of the group `Skill Proficiency`, and one of the group `Musical Instrument Proficiency` |
| Tool or Instrument | `Monk as first class` | one of the groups `Artisan's Tools Proficiency` and `Musical Instrument Proficiency` |
| Skill | `Ranger 1` and `Rogue 1`, when that class is not the first class | one of the skills of that class |
| Subrace | `Dwarf` | the group `Dwarf Subrace`: `Hill Dwarf` |
| Subrace | `Elf` | the group `Elf Subrace`: `High Elf` |
| Subrace | `Halfling` | the group `Halfling Subrace`: `Lightfoot` |
| Subrace | `Gnome` | the group `Gnome Subrace`: `Rock Gnome` |
| Draconic Ancestry | `Dragonborn` | the group `Draconic Ancestry`: `Black Dragon Ancestry` to `White Dragon Ancestry` |
| Ability Score Increase | `Half-Elf` | two of the group `Half-Elf Ability Increase`, each once |
| Skill Versatility | `Half-Elf` | two of the group `Skill Proficiency` |
| Cantrip | `High Elf` | one of the group `Wizard Cantrip` |
| Extra Language | `Human`, `Half-Elf` and `High Elf` | one of the groups `Standard Language` and `Allowed Exotic Language`, which `Exotic Languages Allowed` fills with the exotic ones |
| Tool Proficiency | `Dwarf` | `Smith's Tools Proficiency`, `Brewer's Supplies Proficiency` or `Mason's Tools Proficiency` |
| Languages | `Acolyte` | two of the groups `Standard Language` and `Allowed Exotic Language`, which `Exotic Languages Allowed` fills with the exotic ones |
| Skills | `Custom Background` | two of the group `Skill Proficiency` |
| Tools or Languages | `Custom Background` | two of the groups `Tool Proficiency`, `Standard Language` and `Allowed Exotic Language` |
| Feature | `Custom Background` | the group `Background Feature`: `Shelter of the Faithful` |
| Fighting Style | `Fighter 1` | the group `Fighting Style` |
| Fighting Style | `Paladin 2` | `Defense`, `Dueling`, `Great Weapon Fighting` and `Protection`, each followed by `Fighting Style` |
| Fighting Style | `Ranger 2` | `Archery`, `Defense`, `Dueling` and `Two-Weapon`, each followed by `Fighting Style` |
| Favored Enemy | `Ranger 1`, 6 and 14 | one of the group `Favored Enemy`: `Aberration Favored Enemy` to `Undead Favored Enemy`. `Humanoid Favored Enemy`, two races of humanoid, can be picked at each of the three |
| Favored Enemy Language | `Ranger 1` | as many as `FavoredEnemyLanguages` of the group `Language`, exotic ones too: one for each favored enemy that speaks one |
| Favored Terrain | `Ranger 1`, 6 and 10 | one of the group `Favored Terrain`: `Arctic Favored Terrain` to `Swamp Favored Terrain` |
| Expertise | `Rogue 1` and 6 | two of the group `Skill Expertise` and `Thieves' Tools Expertise` |
| Expertise | `Bard 3` and 10 | two of the group `Skill Expertise` |
| Cantrips | `Bard 1`, `Cleric 1`, `Druid 1`, `Sorcerer 1`, `Warlock 1` and `Wizard 1` | as many as the class knows, like `WizardCantrips`, of the group of the class, like `Wizard Cantrip` |
| Spells | `Cleric 1`, `Druid 1`, `Wizard 1` and `Paladin 2` | as many as the class prepares, like `WizardSpellsPrepared`, of the spell list of the class, like `Wizard Spell List`. The level that asks adds the group `1st-Level Wizard Spell` to it, and the level that gives the first slot of each higher spell level adds the group of that level: `Wizard 3` adds `2nd-Level Wizard Spell`, and so on up to `Wizard 17` and `9th-Level Wizard Spell`. The Paladin and the Ranger add 2nd to 5th level at levels 5, 9, 13 and 17, and the Warlock, by its pact slots, at levels 3, 5, 7 and 9. The Fiend adds its expanded spells to the warlock list. A wizard picks the spells it prepares, not its spellbook |
| Spells | each level of the Bard, the Sorcerer, the Ranger and the Warlock that gives spells known: `Bard 1` to 9, 11, 13, 15 and 17, `Sorcerer 1` to 11, 13, 15 and 17, `Ranger 2`, 3 and each odd level after, `Warlock 1` to 9 and each odd level after | the spells known that the level gives, from the spell list of the class, which grows as the Spells above says: four at `Bard 1`, two at `Sorcerer 1`, `Warlock 1` and `Ranger 2`, and one at each later level. Answering the choice of one level again is the swap the rules allow when the character gains a level of the class. The Bard's levels 10, 14 and 18 give theirs with Magical Secrets |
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
| Eldritch Invocations | `Warlock 2` | as many as `WarlockInvocations` of the group `Eldritch Invocation`: those without a prerequisite, and those whose prerequisite the warlock meets |
| Pact Boon | `Warlock 3` | the group `Pact Boon` |
| Mystic Arcanum | `Warlock 11`, 13, 15 and 17 | one of the group `6th-Level Warlock Spell` at level 11, `7th-Level Warlock Spell` at 13, `8th-Level Warlock Spell` at 15 and `9th-Level Warlock Spell` at 17 |
| Cantrips | `Pact of the Tome` | three of the groups `Bard Cantrip` to `Wizard Cantrip`: any cantrip |
| Rituals | `Book of Ancient Secrets` | two of the eleven spells of level 1 that are rituals, of any class |
| Signature Spells | `Wizard 20` | two of the group `3rd-Level Wizard Spell`, which do not count against the spells prepared |
| Magical Secrets | `Bard 10`, 14 and 18 | two of the groups `Any Cantrip` to `Any 5th-Level Spell` at level 10, to `Any 7th-Level Spell` at 14 and to `Any 9th-Level Spell` at 18: the cantrips, and the spells of every class list of a level the Bard table gives slots for at that bard level. Answered again at a higher bard level, each offers no more. Only the bard levels fill these groups: `Bard 1` adds the cantrips and the groups of level 1 of every class, and each bard level that adds to `Bard Spell List` adds the groups of its spell level. So a bard who casts with another class too reaches only the spell levels of its bard levels |
| Ability Score Improvement | levels 4, 8, 12, 16 and 19 of every class; `Fighter 6` and 14 and `Rogue 10` too | two of the group `Ability Increase`, or one of the group `Feat`: `Grappler` |
| First Unarmored Defense | `Unarmored Defense`, of a character with `Barbarian 1` and `Monk 1` | `Barbarian Unarmored Defense First` or `Monk Unarmored Defense First`: the one the character gained first. With one of the two classes it asks nothing |
| Weapon | `Weapon +1`, `Weapon +2` and `Weapon +3` | the groups `Simple Weapon` and `Martial Weapon` |
| Armor | `Armor +1`, `Armor +2` and `Armor +3` | the group `Armor` |
| Armor | `Mithral Armor` | the medium and heavy armors but `Hide Armor`: `Chain Shirt` to `Plate Armor` |
| Sword | `Defender`, `Flame Tongue` and `Holy Avenger` | `Greatsword`, `Longsword`, `Rapier`, `Scimitar` and `Shortsword` |
| Sword | `Vorpal Sword` | the swords that slash: `Greatsword`, `Longsword` and `Scimitar` |
| Axe | `Berserker Axe` | `Battleaxe`, `Greataxe` and `Handaxe` |
| Resisted Damage | `Armor of Vulnerability` | `Armor of Vulnerability against Bludgeoning`, `against Piercing` and `against Slashing` |
| Score | `Deck of Many Things Star` | the group `Star Score`: `Star on Strength` to `Star on Charisma` |
| Intelligence Lost | `Deck of Many Things Idiot` | the group `Idiot Loss`: `Idiot Loss of 2` to `Idiot Loss of 5`, as the 1d4 + 1 rolled |
| Additional Fighting Style | `Champion with Fighter 10` | the group `Fighting Style` |
| Bonus Proficiencies | `College of Lore with Bard 3` | three of the group `Skill Proficiency` |
| Additional Magical Secrets | `College of Lore with Bard 6` | two of the groups `Any Cantrip` to `Any 3rd-Level Spell`, the levels a Bard 6 casts, on top of the spells the bard knows |
| Dragon Ancestor | `Draconic Bloodline with Sorcerer 1` | the group `Dragon Ancestor`: `Black Dragon Ancestor` to `White Dragon Ancestor` |
| Land | `Circle of the Land` | the group `Land`: `Arctic Land`, `Coast Land`, `Desert Land`, `Forest Land`, `Grassland Land`, `Mountain Land` and `Swamp Land` |
| Fiendish Resilience | `The Fiend with Warlock 10` | the group `Fiendish Resilience`: `Fiendish Resilience to Acid` to `Fiendish Resilience to Thunder`. The player answers again after a rest to change the type |
| Hunter's Prey, Defensive Tactics, Multiattack, Superior Hunter's Defense | `Hunter with Ranger 3`, 7, 11 and 15 | the group of the same name |

## Making a monster
- Start from the layer `Monster`, and add the layer of the monster, like `Goblin`. It gives the six scores: the player types in none.
  `characters/dnd5e/monsters` holds a file for each monster, as its stat block gives it.
- Add the armor and the weapons its stat block names, like `Leather Armor`, `Shield`, `Scimitar` and `Shortbow` for the goblin.
- Add the effect of a spell while it lasts on the monster, as on a character. The mage's file adds `Under Mage Armor`, for the AC 15 its stat block gives with mage armor:
  take it off when the spell ends, for AC 12.
- Add a form while the monster has it, and take it off again. A form requires its monster, and a monster has one form at a time:

| Form | Of | What changes |
|---|---|---|
| `Mimic in Object Form` | `Mimic` | Adhesive and False Appearance |
| `Werewolf in Hybrid Form` | `Werewolf` | AC 12, the bite and the claws; take `Spear` off |
| `Werewolf in Wolf Form` | `Werewolf` | AC 12, speed 40, the bite; take `Spear` off |
| `Vampire in Bat Form` | `Vampire` | speed 5 and fly 30; no multiattack and no unarmed strike |
| `Vampire in Mist Form` | `Vampire` | speed 0 and fly 20; no action, not even a legendary one |

- Type in `ExhaustionLevel` while the monster is exhausted, as for a character.
- For the hydra, type in `HeadsGrown`: the heads it grew, less those it lost. One lost and two grown back is 1.
  With no head left, the sheet lists `The hydra dies with its last head (Hydra)` with the failed checks.

## How the values are named
- `Strength` to `Charisma`, as typed in, and their modifiers `StrengthMod` to `CharismaMod`.
  `StrengthMaximum` to `CharismaMaximum`: the highest each score can go, 20 until something raises it.
  The Barbarian's Primal Champion adds 4 to those of Strength and Constitution, so a manual read after it adds its 2 on top. An item that sets a score above 20 raises the maximum of that score too:
  a belt or a potion of giant strength raises the highest Strength to its score, and a manual or a tome raises the highest of its score by 2.
  The Star of the deck of many things raises a score by 2 up to 24, and the highest of that score with it.
  `StrengthImprovementMaximum` to `CharismaImprovementMaximum`: the highest an ability score improvement raises each score to, 20 too.
  A manual or a tome raises it by 2 with the maximum, and Primal Champion those of Strength and Constitution by 4,
  so Strength 18 with the manual and Strength +1 is 21 in either order. A belt or a potion of giant strength and the Star raise only the maximum.
  An ability score improvement raises a score up to its improvement maximum, and Primal Champion, a manual and a tome up to the highest of that score.
  These, the Star, the ioun stones and the belt of dwarvenkind add in the order the character got them, after every add without a cap, like a race's.
  So a score of 18 with two improvements is 22 with the Star drawn after them, and 20 with the Star drawn first, as the improvements raise nothing past 20.
  A score of 19 is 21 with the Star drawn first, as an ioun stone raises nothing past 20, and 22 with the stone first.
  Each score is checked against its maximum: `Strength is at most its maximum` and its like.
- The plain ability checks, which use no skill: `StrengthCheck` to `CharismaCheck`. Each is the modifier, and what Jack of All Trades or Remarkable Athlete adds.
- `Level`, and the levels of each class: its name and `Level`, like `MonkLevel` and `PaladinLevel`. Each class says with `counts` that its levels add to both.
  `Proficiency` follows `Level`.
- The saving throws `StrengthSave` to `CharismaSave`, with `StrengthSaveProficiency` to `CharismaSaveProficiency`: 0 not proficient, 1 proficient.
- The skills `Acrobatics` to `Survival`, with `AcrobaticsProficiency` to `SurvivalProficiency`: 0 none, 1 proficient, 2 expertise.
  A skill of two words is one name: `AnimalHandling`, `SleightOfHand`. A layer of `Skill Expertise` gives the 2.
- `AC`, worked out from `ArmorBase` as [Replacing a formula](../../docs/rule-files.md#replacing-a-formula) shows.
  `HP`, `Speed`, `Darkvision`, `Initiative`, `Attacks`, and `CriticalOn`: the lowest roll of the d20 that is a critical hit with a weapon attack.
- `LongJump` and `HighJump`, in feet: how far a character jumps after a run of 10 feet, as far as its Strength score and as high as 3 and its Strength modifier.
  `ClimbSpeed`, half the speed, which Second-Story Work and `Under Spider Climb` raise to the whole. Step of the Wind and the boots of striding and springing say in words that they double or triple a jump.
- The passive scores `PassivePerception`, `PassiveInvestigation` and `PassiveInsight`: 10 and the skill, 5 less while poison or exhaustion gives a disadvantage on checks.
  A fast pace takes 5 more from `PassivePerception`: it is a penalty, not a disadvantage, so it adds up with the poison's.
- `SizeCategory`, the size: 0 Tiny, 1 Small, 2 Medium, 3 Large, 4 Huge and 5 Gargantuan. It is 2 but for the Halfling, the Gnome and a monster of another size.
  `Enlarged` adds 1 and `Reduced` takes 1, never past Gargantuan or below Tiny.
- `CarryingCapacity` and `PushDragLift`, in pounds: 15 and 30 times the Strength, twice that for each size past Medium, and half that for a Tiny creature.
- `XP`, the experience points the player types in, and `XPForLevel`, what the level of the character needs.
  `ExhaustionLevel`, typed in too: 0 for a character or a monster that is not exhausted, up to 6.
  `AidSlotLevel`, typed in with `Aided`: the level of the slot aid was cast with, 2 when nothing is typed in, up to 9.
- `HitPointRolls`, typed in with `Rolled Hit Points`: the sum of the hit dice rolled for every level after the first.
  `FixedHitPoints` and `HighestRolls`: what those levels give at the fixed value of their dice, and at their highest roll. Only a character with the table rule has these values.
- Flags and counts: `WearingArmor` is 1 while an armor is worn, `WieldingShield` is 1 while the shield is held,
  `WearingHeavyArmor` is 1 while a heavy armor is worn,
  `SlowedByHeavyArmor` is 1 for who heavy armor slows, `Classes`, `FirstClasses`, `Races`, `Backgrounds` and `Feats` count the classes, the first classes, the races, the backgrounds and the feats.
  `Small` is 1 for a Small or a Tiny creature, by its `SizeCategory`. `NeedsNoFoodOrWater` is 1 for who needs neither, a monk from level 15: the base rules then leave out Food and Water.
  `Armors`, `Mounts` and `Lifestyles` count the suits of armor worn, the mounts ridden and the lifestyles lived,
  and `Hands` the hands the weapons and the shield take, two for a versatile weapon held in two hands.
  `WearingMetal` is 1 while an armor of metal is worn, and `WearingMithral` while the armor worn is mithral: a medium or heavy armor that slows or hinders Stealth reads it, and starts it at 0.
- `Covers` counts the covers the character is behind, and `Paces` the travel paces it travels at. Only a character with a cover or a pace has them.
  `SizeChanges` counts `Enlarged` and `Reduced`, and only a creature under one of them has it.
  `SpiderClimbing` is 1 under `Under Spider Climb`, and only a creature under it has it: the parts of `Monster` read it.
- `Raging` is 1 while a barbarian rages: the layer `Raging` raises it, and what holds only in a rage, like Relentless Rage, reads it.
  `BardIsFirstClass`, `RangerIsFirstClass` and `RogueIsFirstClass` are 1 when that class is the first class: its first level reads them to ask only a class taken later for one skill, and the Bard for a musical instrument too.
  These start at 0 with the first level of their class.
- `UnarmoredDefenses` counts the classes that give Unarmored Defense, and `BarbarianUnarmoredDefenseFirst` or `MonkUnarmoredDefenseFirst` is 1 for the one the player says came first, while the character has both.
- `Unconscious` is 1 while the character is unconscious: the condition raises it. What falling unconscious ends, like a rage, reads it,
  and so does what holds only while the character is conscious, like the auras of a paladin.
  `CannotBePoisoned`, `CannotBeFrightened` and `CannotBeCharmed` are 1 for who is immune to that condition now: Purity of Body, Nature's Ward,
  and the auras of courage and devotion while the paladin is conscious. Who has the condition all the same fails `Immune to being poisoned`, and so on.
  `CharmAndFearSuspended` is 1 while the Mindless Rage of a raging berserker holds a charm or a fear back.
  These start at 0 in the layers that read them, so a character has them only with such a layer, or one that raises them.
- `LightArmorProficiency`, `MediumArmorProficiency`, `HeavyArmorProficiency` and `ShieldProficiency`: 0 not proficient, 1 proficient.
- For each tool its name and `Proficiency`, without spaces or apostrophes, like `ThievesToolsProficiency` and `PanFluteProficiency`: 0 none, 1 proficient, 2 expertise.
  `LandVehiclesProficiency` and `WaterVehiclesProficiency` the same.
- `CP`, `SP`, `EP`, `GP` and `PP`: the coins, as typed in.
- `Weapons` counts the weapons wielded, `MonkWeapons` the monk weapons among them, and `LightMeleeWeapons` the light melee weapons.
  `MeleeWeaponInTwoHands` is 1 while a melee weapon can be held in two hands: a two-handed one, or a versatile one held alone, without a shield.
  `SimpleWeaponProficiency`, `MartialWeaponProficiency`, `MartialMeleeProficiency`, and for each weapon its name and `Proficiency`,
  like `LongswordProficiency` and `HandCrossbowProficiency`: 0 not proficient, 1 proficient. A weapon's own starts at that of its kind.
- What a weapon adds to its attack and its damage before the proficiency bonus, by kind: `MeleeAttack` and `MeleeDamage`,
  `FinesseAttack` and `FinesseDamage`, `RangedAttack` and `RangedDamage`, and `MonkWeaponAttack` and `MonkWeaponDamage`, which the unarmed strike uses too.
  A finesse weapon takes those of a melee weapon where Strength is the better ability, else the Dexterity modifier,
  and a monk weapon those of a finesse weapon with Martial Arts, else those of a melee weapon: the attack and the damage use one ability.
  The layer `Raging` adds `RageDamage` to `MeleeDamage` unless heavy armor is worn, so it is on every line of a melee attack, with a weapon or unarmed, that uses Strength.
  `Sacred Weapon` adds `SacredWeaponBonus` to the attack of every kind while one weapon is wielded, so it is on the line of that weapon.
  The unarmed strike of anybody without Martial Arts is no weapon: it attacks with `StrengthMod` alone.
  `MonkWeaponDie` is the die a monk weapon rolls where it is bigger than its own: the `MartialArtsDie` of a monk without armor or a shield,
  and with monk weapons only, else 0.
  `OneHandedDamage` is what a melee weapon held in one hand adds to its damage while it is the only weapon: 2 with Dueling.
  A melee weapon thrown reads `ThrownAttack` and `ThrownDamage`, `ThrownFinesseAttack` and `ThrownFinesseDamage`, or `ThrownMonkWeaponAttack` and `ThrownMonkWeaponDamage`:
  the ability of its melee kind, without the rage, and its line adds `OneHandedDamage` as in melee.
  The bonus attack with a second light weapon reads `BonusAttackFinesseDamage` or `BonusAttackMonkWeaponDamage`: the damage of its kind
  without a positive ability modifier, unless `TwoWeaponFighting` is 1, which the Two-Weapon Fighting style gives.
  Thrown, it reads `BonusAttackThrownFinesseDamage` or `BonusAttackThrownMonkWeaponDamage`, the same from the thrown values.
  The line with Strength of a finesse or monk weapon reads `MeleeAttack` and `MeleeDamage`, while `MeleeDamage` is more than the damage of its line with Dexterity, as in a rage.
  `WeaponDice` is how many times a weapon rolls the dice of the table: 1, 2 for a Large monster whose stat block doubles them, and 3 for the hill giant, which is Huge.
  `RadiantSmiteDice` is 1 from Paladin 11, whose Improved Divine Smite adds 1d8 radiant damage to every line of a melee weapon, and of an improvised weapon in melee.
- What the classes and their subclasses add: `KiPoints`, `KiSaveDC`, `MartialArtsDie` (the sides of the die: 4 is a d4),
  `UnarmoredMovement`, `SlowFallReduction`, `WholenessOfBodyHealing`, `TranquilityDC`,
  `ActionSurgeUses`, `IndomitableUses`, `RemarkableAthlete`, `SurvivorHealing`,
  `RageUses`, `RageDamage`, `BrutalCriticalDice`, `IntimidatingPresenceDC` and `SneakAttackDice`,
  `BardicInspirationDie`, `BardicInspirationUses`, `SongOfRestDie`, `JackOfAllTrades`, `HalfProficiency` (the better of `JackOfAllTrades` and `RemarkableAthlete`),
  `MagicalSecrets` (how many of the spells a bard knows come from Magical Secrets),
  `ChannelDivinityUses`, `DestroyUndeadCR` (0.5 is the challenge rating 1/2), `DivineStrikeDice`, `PreserveLifeHealing`,
  `WildShapeUses`, `WildShapeHours`, `WildShapeMaxCR` (0.25 is the challenge rating 1/4), `NaturalRecoveryLevels`, `SorceryPoints`,
  `DivineSenseUses`, `LayOnHandsPool`, `AuraRange`, `AuraOfProtection`, `CleansingTouchUses`, `SacredWeaponBonus`
  and `CamouflageBonus` (what `Camouflaged` adds to Stealth: 10 from Ranger 10, and 0 without it).
  Also `ArcaneRecoveryLevels`, the combined level of the slots Arcane Recovery gets back,
  and `PactWeaponAttacks`, the attacks of the Attack action with the pact weapon: `Pact Weapon` raises `Attacks` to it.
  A value of dice is how many: `SneakAttackDice` 3 is 3d6, and `BrutalCriticalDice` 2 is two more of the weapon's dice.
  `RageUses` is `unlimited` from Barbarian 20, and `WildShapeUses` from Druid 20.
  A value named `Die` is the sides of one die: `BardicInspirationDie` 8 is a d8, like `MartialArtsDie`.
- `FavoredEnemyLanguages`: how many languages a ranger learns from its favored enemies, one for each that speaks one. It starts at 0 with `Ranger 1`.
- What the races add: `BreathWeaponDC` and `BreathWeaponDice`, the d6 of the Dragonborn's breath weapon,
  and `HighElfSpellSaveDC` and `HighElfSpellAttack`, for the cantrip of the High Elf.
  `TieflingSpellSaveDC` is the Tiefling's, for its hellish rebuke, and what the items add to a spell save DC counts for it too.
- What a character casts with: `CasterLevel`, its levels in the classes that cast, and `SpellSlots1` to `SpellSlots9`,
  the slots of each spell level, which follow it. They belong to no class by name.
  The Bard, the Cleric, the Druid, the Sorcerer and the Wizard count every level in `CasterLevel`.
  The Paladin and the Ranger add half of theirs from level 2: rounded up alone, which gives the table of the class.
  Next to another class that casts, `Half Caster` adds half of `HalfCasterLevels` in their place, rounded down:
  every paladin and ranger level, the first too. `CasterClasses` counts the classes that cast, so that they can tell.
  What follows the casting ability belongs to a class, since another class casts with another:
  the name of the class and `SpellSaveDC`, `SpellAttack`, `Cantrips`, and `SpellsPrepared` or `SpellsKnown`,
  like `WizardSpellSaveDC`, `ClericSpellsPrepared` and `BardSpellsKnown`. The Paladin and the Ranger have no cantrips.
  The Warlock casts apart, with `PactSlots` slots that all have the spell level `PactSlotLevel`, and knows `WarlockInvocations` invocations.
  Such a value is not on the sheet before the level that gives it, and who casts no spells has none of them.
- `CantripDice`: how many dice the damage of a cantrip rolls, and how many beams an eldritch blast has:
  1, and one more at character levels 5, 11 and 17. Only a character with such a cantrip has it.
- What the magic items count, read and add: `Attunements` counts the items the character is attuned to.
  `SpellSaveDCBonus` and `SpellAttackBonus` are what the items add to the spell save DC and the spell attack bonus of every class that casts, of the cantrip of a high elf, and of the hellish rebuke of a tiefling.
  `DefenderToAC` is how much of its +3 a defender moves to AC, from 0 to 3. `HolyAuraRange` is how far the aura of a holy avenger reaches, in feet. `Dwarven` is 1 for a dwarf who wears a belt of dwarvenkind,
  whose resilience to poison is for who is no dwarf. Only a character with such an item has these values.
  `AbilityCheckBonus`, which every character has, is what the items add to every ability check without a value of its own: the line of each tool and vehicle, Stonecunning and Artificer's Lore read it.
- What a monster has: `CR`, its challenge rating (0.125 is 1/8, 0.25 is 1/4 and 0.5 is 1/2), `ChallengeRow`, its row in the table
  of experience points, which `Experience Points` follows, and `ChallengeXP`, what it is worth. `HitDice`, how many it has, and `HitDie`, the sides of one, which its size gives.
  `Monsters` counts the monsters. `ClimbSpeed`, `FlySpeed`, `SwimSpeed`, `Blindsight`, `Darkvision` and `Truesight` are on a monster that has them, and on no other monster.
  The parts of `Monster` change its `ClimbSpeed`, `FlySpeed` and `SwimSpeed` as haste, slow, exhaustion and the conditions that hold it in place change its `Speed`.
  Haste, slow and exhaustion leave its `ClimbSpeed` alone while `SpiderClimbing` is 1: spider climb raises it to the `Speed` they have changed already.
  Every character has a `ClimbSpeed` and a `Darkvision` too. `Under Spider Climb`, `Under Darkvision` and `Under True Seeing` give theirs to any creature.
  A monster that casts has `SpellSaveDC`, and `SpellAttack` when it makes spell attacks.
  The spellcaster level of the lich, the mage and the mummy lord is its `CasterLevel` and its `Level`.
  A form raises its flag to 1 while the monster has it: `HybridForm` and `WolfForm` of the werewolf, `BatForm` and `MistForm` of the vampire.
  The hydra has `Heads`, five and the `HeadsGrown` typed in.

## Not modelled yet
- The rest of the SRD, like the magic items that are not in `equipment/magic-items.yml`, and the monsters other than the 28 of `monsters/`.
- A fourth attuned item: the sheet lists the failed check, and the item still gives what it gives, where the rules say it gives nothing.
  No rule can tell which of the four is the one too many.
  An item the character cannot attune to, like a holy avenger on a fighter, gives nothing of its own, as the rules say, but still counts in `Attunements`.
- The two spells a wizard masters with Spell Mastery: which ones is not on the sheet.
- The spellbook of a wizard: the Spellcasting feature says how many spells it holds, and Spells picks the spells prepared from the whole wizard list,
  as if every one were in the book.
- Any skill in place of one the character has already. The Perception of an elf, the Intimidation of a half-orc, the two skills of an acolyte
  and the Deception and Persuasion of the invocation Beguiling Influence come with them,
  so the choice of a class refuses them and the player picks another skill of that class. The two skills a half-elf picks are refused the same way.
  The rules let them take any skill instead.
- A cantrip or a spell twice: a character has each once. The same one picked for a second class, for the Pact of the Tome, the Book of Ancient Secrets, Mystic Arcanum or Magical Secrets, is refused,
  and so is thaumaturgy for a tiefling, who has it already, or a spell that a domain, a land, an oath or the Pact of the Chain brings. The player picks another.
  A spell picked before the layer that brings it came opens its choice again.
  A spell that two of them bring, like lesser restoration of the Life Domain and of the Oath of Devotion, comes once.
  The rules let a character have a spell from two classes, each cast with the ability of its class.
- The swap of a spell known, answering the choice of one level again: nothing counts the swaps, so the player can answer as often as they like,
  where the rules let a bard, a ranger, a sorcerer or a warlock swap one spell when it gains a level of the class.
  Magical Secrets and Additional Magical Secrets answered again take another spell of any class, up to the levels they offer, where the rules let a bard swap only for a spell of the bard list.
- The lasting effects of spells: only the sixteen layers that `spells/` lists above are on the sheet.
  The others, like jump, the bull's strength of enhance ability and fly, are in the words of the spell, and the jumps, what the character can carry and its speeds do not change.
- The two spells of a tiefling after thaumaturgy, hellish rebuke and darkness, are features from character level 3 and 5, not the layers of the spells: the facts of the spells, and what darkness does, are not on its sheet.
- Advantage and disadvantage on rolls, a roll that fails by itself, and resistance to damage: only described in words. So is what a condition does, but for a speed of 0, the halves of exhaustion and the passive scores,
  and what an armor worn without proficiency, a heavy weapon in the hands of a Small creature, or the Stealth of some armors costs: the sheet says it in a feature, and its numbers do not change.
  An armor worn without proficiency does not stop the spells of the sheet either.
  The resistances, immunities and vulnerabilities of a monster are facts, with `about`.
  A disadvantage on checks that always holds, from poison or exhaustion, lowers the passive scores by 5, as the rules say, and once when both give it.
  That of a frightened character holds only while what it fears is in sight, so it lowers nothing.
- Size: `SizeCategory` counts for heavy weapons and for the mounts that carry only a Small rider, through `Small`, and for what a character carries.
  Nothing else reads it: a mount of Large size does not check that its rider is smaller, so an enlarged character still rides a horse on the sheet.
  The size a race says with `about`, and the space a monster's size says, stay as they are under `Enlarged` and `Reduced`.
- A monster that climbs by itself, under spider climb: haste, slow and exhaustion leave its own climbing speed alone, where the rules change it before the spell raises it to the `Speed`.
  So slowed or exhausted it keeps its own climbing speed, where the rules halve it: a slowed adult red dragon under spider climb climbs 40 feet, where the rules give 20.
  A way for a raise to come after `times` would mend it, without `SpiderClimbing`.
- What happens in play: the hit points a character has left, temporary hit points, death saves, the hit dice spent and the uses of a feature spent.
  The player keeps count.
- How long a rage lasts, and what ends it: the player takes `Raging` off. A barbarian who falls unconscious, with `Unconscious`, lists
  `A rage ends when the barbarian falls unconscious (Raging)` with the failed checks, and a paladin's `Sacred Weapon` does the same.
- The spells of a barbarian who casts with another class are listed in a rage too, where `No Spellcasting` says they cannot be cast.
- A raging barbarian with more Dexterity than Strength: only a finesse or monk weapon in one hand has a line with Strength and the rage.
  A versatile one in two hands, the bonus attack with a second weapon and the unarmed strike of Martial Arts use Dexterity on the sheet,
  without the damage of the rage. The player can use Strength instead, for a lower attack and more damage.
- Wild Shape: nothing on the sheet changes in the shape of a beast, where the rules give the druid the Strength, Dexterity, Constitution,
  hit points and speeds of the beast, and no spells until level 18.
- Languages are layers, and what a language lets the character do is only described in words.
- Great Weapon Fighting and Protection: only described in words. Each is listed while its weapon or its shield is held.
- Gear, a tool or a focus held in a hand takes none on the sheet: only the weapons and the shield count in `Hands`.
- The properties of a weapon other than the ability it uses, the hands it takes, light, thrown and heavy, like range, reach, loading and ammunition: only described in words, with `about`.
  So is what an improvised weapon is like: the player adds the weapon of the table it is like instead, if the DM says so.
- Which weapon is the pact weapon of a warlock with the Pact of the Blade: while `Pact Weapon` is on, every melee weapon the character wields counts as proficient,
  and Thirsting Blade raises `Attacks`, which counts for any weapon.
- Sacred Weapon with a weapon in each hand: the sheet cannot tell which one is sacred, so neither line adds the bonus, and the feature says it.
  A monk who holds the sacred weapon gets the bonus on the unarmed strike of Martial Arts too.
- Which two races of humanoid a ranger chooses as a favored enemy: only in words.
- The language a favored enemy teaches: `Favored Enemy Language` offers all sixteen, and nothing checks that a favored enemy speaks the one picked.
  A beast that speaks, like the giant eagle, speaks a language of its own kind, which is not here: a ranger whose favored enemies are beasts learns none.
- An armor or a weapon carried but not worn or wielded: it is a layer only while it is in use, so the sheet does not have the one in the pack.
- Many copies of one item: the player adds an item once for each, so ammunition, and the equipment packs that hold many items, are not there.
- The weight carried: each item says its weight with `about`, and nothing adds them up or weighs them against `CarryingCapacity`.
- The starting equipment of the classes and of the Acolyte: the player adds what the character takes. The Acolyte says its equipment with `about`.
- A mount's own sheet, its armor class, hit points and attacks, and the barding it wears. The rider's sheet has what the mount costs and carries, and its speed, in words.
- Trade goods, food, drink, lodging and services: the player pays for them, and they leave nothing on the sheet. A lifestyle is a layer.
- The bonus of a magic weapon, like that of a weapon +1 or a holy avenger, and the damage it deals more, like the fire of a flame tongue:
  only described in words, in a feature of the item. The line of the weapon does not add it.
- The curse of the armor of vulnerability: only described in words, and it goes when the layer of the armor goes.
  The rules keep it after the armor comes off, until remove curse or similar magic ends it.
- The charges of an item: how many it holds is a fact, with `about`. How many are left changes in play, and a character does not keep it.
- An ability score improvement that would take a score past its improvement maximum: the point past it is dropped without a failed check, where the rules do not let the player pick it.
- An ability score improvement taken before a manual or a tome has the book's 2 already, as its cap reads the whole sheet.
  It shows only with the Star drawn before the improvement: Strength 18, the Star, Strength +1, then the manual, is 23, where the rules give 22.
- The cards of the deck of many things but the Star, Euryale, the Idiot and the Throne. Most of them happen in play, like those that destroy the magic items
  the character wears or carries, or give or take experience. Euryale drawn twice: the SRD does not say whether the curses add up, so the card is added once.
- A druid with a shield of metal: a shield says nothing of what it is made of, so only the words of the `Proficiencies` of Druid 1 say that it uses none.
- Multiclassing: the first class is the one the player picks. It requires the first level of its class, and nothing asks that the level came first.
  The rest follows the rules: each class brings with its first level what it gives also when it is taken later, and the rest only as the first class.
  The first level lists under `Proficiencies` what every member of the class is proficient with, and the first class names what it adds, like `Heavy Armor` for the Fighter or `Weapons` for the Rogue.
  The Bard, the Ranger and the Rogue ask a class taken later for one skill, and the Bard for a musical instrument too. The Monk asks only the first class for its tool or instrument.
  A character with two classes or more needs the scores of each, as the rules say: a barbarian with Strength 12 who takes another class fails `Barbarian with another class needs Strength 13 (Barbarian 1)`.
  The sheet checks the scores as they are, where the rules ask for them only when the class is taken: a score lowered later, by the touch of a shadow, feeblemind or the Idiot of the deck of many things, fails the check too.
- A paladin 1 who is a ranger 1, a wizard 1 and a cleric 1 casts at level 2, where the rules give 3: `Half Caster` comes only with `Paladin 2` or `Ranger 2`.
- What happens to a monster in a fight: the hit points it has left, a recharge, the uses of a day, the legendary actions it has spent.
  The sheet has its full hit points. The bite of the swarm of rats says at how many hit points it starts to bite for less, and the hydra's heads are typed in.
- A weapon of a monster that does more than the one of the weapon table: the arrows of the medusa's longbow poison.
  Its longbow is a feature of the medusa, not the layer of the weapon table.
- The numbers of a stat block that no formula gives are written as they are: the lich's Arcana +18, the mummy lord's slot of 6th level, the DCs to escape a grapple,
  the DCs of the kraken and the tarrasque, and the lich's DCs of 18, for which the SRD names no ability.
  The other DCs of traits are 8, the proficiency bonus and a modifier that gives the stat block's number, though the SRD names no ability for them either.
- The size of a form: the vampire as a bat is Tiny, and its sheet keeps Medium.
- The curse of lycanthropy that the bite of a werewolf gives a humanoid: only described in words.
