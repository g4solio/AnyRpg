namespace MyRpg.Tests;

public class HigherLevelSpellTests
{
    // The 246 spells of levels 2 to 9 of the SRD 5.1: name, level, school, casting time, range, components, duration,
    // and the class lists the spell is on, written as FirstLevelSpellTests writes those of level 1.
    // They come from the API of dnd5eapi.co (2014), set right where the text of the SRD 5.1 says otherwise:
    // - The SRD writes Pass without Trace, Meld into Stone, Protection from Energy and Commune with Nature
    //   with their small words in lowercase.
    // - Where the API gives the range Self, the SRD gives the area too, like Self (60-foot line): Gust of Wind, Fear,
    //   Lightning Bolt, Speak with Plants, Spirit Guardians, Tiny Hut, Antilife Shell, Cone of Cold,
    //   Globe of Invulnerability, Sunbeam, Prismatic Spray, Antimagic Field and Control Weather.
    // - Plant Growth takes 1 action or 8 hours to cast, where the API says 1 action.
    // - Glyph of Warding and Symbol last until dispelled or triggered, where the API says until dispelled.
    //   Find the Path, Forbiddance and Project Image last 1 day, where it says 24 hours,
    //   and Etherealness up to 8 hours, where it says 8 hours.
    // - Revivify is necromancy, and Mass Cure Wounds and Mass Heal are evocation, where the API says conjuration.
    // - Create Food and Water is on the lists of the cleric and the paladin, not of the druid. Meld into Stone is on
    //   the druid's too. Divination is on the cleric's, not the druid's, and Arcane Eye on the wizard's alone.
    // The SRD writes the duration of Weird as up to one minute: it is 1 minute here, as everywhere else.
    // The casting time is the part before a comma, since a reaction goes on to say when.
    // The components are the letters: a material follows them in brackets.
    internal static readonly object[][] Spells =
    [
        // 2nd level
        ["Acid Arrow", 2, "Evocation", "1 action", "90 feet", "V, S, M", "Instantaneous", "Wizard"],
        ["Aid", 2, "Abjuration", "1 action", "30 feet", "V, S, M", "8 hours", "Cleric, Paladin"],
        ["Alter Self", 2, "Transmutation", "1 action", "Self", "V, S", "Concentration, up to 1 hour", "Sorcerer, Wizard"],
        ["Animal Messenger", 2, "Enchantment (ritual)", "1 action", "30 feet", "V, S, M", "24 hours", "Bard, Druid, Ranger"],
        ["Arcane Lock", 2, "Abjuration", "1 action", "Touch", "V, S, M", "Until dispelled", "Wizard"],
        ["Arcanist's Magic Aura", 2, "Illusion", "1 action", "Touch", "V, S, M", "24 hours", "Wizard"],
        ["Augury", 2, "Divination (ritual)", "1 minute", "Self", "V, S, M", "Instantaneous", "Cleric"],
        ["Barkskin", 2, "Transmutation", "1 action", "Touch", "V, S, M", "Concentration, up to 1 hour", "Druid, Ranger"],
        ["Blindness/Deafness", 2, "Necromancy", "1 action", "30 feet", "V", "1 minute", "Bard, Cleric, Sorcerer, Wizard"],
        ["Blur", 2, "Illusion", "1 action", "Self", "V", "Concentration, up to 1 minute", "Sorcerer, Wizard"],
        ["Branding Smite", 2, "Evocation", "1 bonus action", "Self", "V", "Concentration, up to 1 minute", "Paladin"],
        ["Calm Emotions", 2, "Enchantment", "1 action", "60 feet", "V, S", "Concentration, up to 1 minute", "Bard, Cleric"],
        ["Continual Flame", 2, "Evocation", "1 action", "Touch", "V, S, M", "Until dispelled", "Cleric, Wizard"],
        ["Darkness", 2, "Evocation", "1 action", "60 feet", "V, M", "Concentration, up to 10 minutes", "Sorcerer, Warlock, Wizard"],
        ["Darkvision", 2, "Transmutation", "1 action", "Touch", "V, S, M", "8 hours", "Druid, Ranger, Sorcerer, Wizard"],
        ["Detect Thoughts", 2, "Divination", "1 action", "Self", "V, S, M", "Concentration, up to 1 minute", "Bard, Sorcerer, Wizard"],
        ["Enhance Ability", 2, "Transmutation", "1 action", "Touch", "V, S, M", "Concentration, up to 1 hour",
            "Bard, Cleric, Druid, Sorcerer"],
        ["Enlarge/Reduce", 2, "Transmutation", "1 action", "30 feet", "V, S, M", "Concentration, up to 1 minute", "Sorcerer, Wizard"],
        ["Enthrall", 2, "Enchantment", "1 action", "60 feet", "V, S", "1 minute", "Bard, Warlock"],
        ["Find Steed", 2, "Conjuration", "10 minutes", "30 feet", "V, S", "Instantaneous", "Paladin"],
        ["Find Traps", 2, "Divination", "1 action", "120 feet", "V, S", "Instantaneous", "Cleric, Druid, Ranger"],
        ["Flame Blade", 2, "Evocation", "1 bonus action", "Self", "V, S, M", "Concentration, up to 10 minutes", "Druid"],
        ["Flaming Sphere", 2, "Conjuration", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 minute", "Druid, Wizard"],
        ["Gentle Repose", 2, "Necromancy (ritual)", "1 action", "Touch", "V, S, M", "10 days", "Cleric, Wizard"],
        ["Gust of Wind", 2, "Evocation", "1 action", "Self (60-foot line)", "V, S, M", "Concentration, up to 1 minute",
            "Druid, Sorcerer, Wizard"],
        ["Heat Metal", 2, "Transmutation", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 minute", "Bard, Druid"],
        ["Hold Person", 2, "Enchantment", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 minute",
            "Bard, Cleric, Druid, Sorcerer, Warlock, Wizard"],
        ["Invisibility", 2, "Illusion", "1 action", "Touch", "V, S, M", "Concentration, up to 1 hour", "Bard, Sorcerer, Warlock, Wizard"],
        ["Knock", 2, "Transmutation", "1 action", "60 feet", "V", "Instantaneous", "Bard, Sorcerer, Wizard"],
        ["Lesser Restoration", 2, "Abjuration", "1 action", "Touch", "V, S", "Instantaneous", "Bard, Cleric, Druid, Paladin, Ranger"],
        ["Levitate", 2, "Transmutation", "1 action", "60 feet", "V, S, M", "Concentration, up to 10 minutes", "Sorcerer, Wizard"],
        ["Locate Animals or Plants", 2, "Divination (ritual)", "1 action", "Self", "V, S, M", "Instantaneous", "Bard, Druid, Ranger"],
        ["Locate Object", 2, "Divination", "1 action", "Self", "V, S, M", "Concentration, up to 10 minutes",
            "Bard, Cleric, Druid, Paladin, Ranger, Wizard"],
        ["Magic Mouth", 2, "Illusion (ritual)", "1 minute", "30 feet", "V, S, M", "Until dispelled", "Bard, Wizard"],
        ["Magic Weapon", 2, "Transmutation", "1 bonus action", "Touch", "V, S", "Concentration, up to 1 hour", "Paladin, Wizard"],
        ["Mirror Image", 2, "Illusion", "1 action", "Self", "V, S", "1 minute", "Sorcerer, Warlock, Wizard"],
        ["Misty Step", 2, "Conjuration", "1 bonus action", "Self", "V", "Instantaneous", "Sorcerer, Warlock, Wizard"],
        ["Moonbeam", 2, "Evocation", "1 action", "120 feet", "V, S, M", "Concentration, up to 1 minute", "Druid"],
        ["Pass without Trace", 2, "Abjuration", "1 action", "Self", "V, S, M", "Concentration, up to 1 hour", "Druid, Ranger"],
        ["Prayer of Healing", 2, "Evocation", "10 minutes", "30 feet", "V", "Instantaneous", "Cleric"],
        ["Protection from Poison", 2, "Abjuration", "1 action", "Touch", "V, S", "1 hour", "Cleric, Druid, Paladin, Ranger"],
        ["Ray of Enfeeblement", 2, "Necromancy", "1 action", "60 feet", "V, S", "Concentration, up to 1 minute", "Warlock, Wizard"],
        ["Rope Trick", 2, "Transmutation", "1 action", "Touch", "V, S, M", "1 hour", "Wizard"],
        ["Scorching Ray", 2, "Evocation", "1 action", "120 feet", "V, S", "Instantaneous", "Sorcerer, Wizard"],
        ["See Invisibility", 2, "Divination", "1 action", "Self", "V, S, M", "1 hour", "Bard, Sorcerer, Wizard"],
        ["Shatter", 2, "Evocation", "1 action", "60 feet", "V, S, M", "Instantaneous", "Bard, Sorcerer, Warlock, Wizard"],
        ["Silence", 2, "Illusion (ritual)", "1 action", "120 feet", "V, S", "Concentration, up to 10 minutes", "Bard, Cleric, Ranger"],
        ["Spider Climb", 2, "Transmutation", "1 action", "Touch", "V, S, M", "Concentration, up to 1 hour", "Sorcerer, Warlock, Wizard"],
        ["Spike Growth", 2, "Transmutation", "1 action", "150 feet", "V, S, M", "Concentration, up to 10 minutes", "Druid, Ranger"],
        ["Spiritual Weapon", 2, "Evocation", "1 bonus action", "60 feet", "V, S", "1 minute", "Cleric"],
        ["Suggestion", 2, "Enchantment", "1 action", "30 feet", "V, M", "Concentration, up to 8 hours", "Bard, Sorcerer, Warlock, Wizard"],
        ["Warding Bond", 2, "Abjuration", "1 action", "Touch", "V, S, M", "1 hour", "Cleric"],
        ["Web", 2, "Conjuration", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 hour", "Sorcerer, Wizard"],
        ["Zone of Truth", 2, "Enchantment", "1 action", "60 feet", "V, S", "10 minutes", "Bard, Cleric, Paladin"],
        // 3rd level
        ["Animate Dead", 3, "Necromancy", "1 minute", "10 feet", "V, S, M", "Instantaneous", "Cleric, Wizard"],
        ["Beacon of Hope", 3, "Abjuration", "1 action", "30 feet", "V, S", "Concentration, up to 1 minute", "Cleric"],
        ["Bestow Curse", 3, "Necromancy", "1 action", "Touch", "V, S", "Concentration, up to 1 minute", "Bard, Cleric, Wizard"],
        ["Blink", 3, "Transmutation", "1 action", "Self", "V, S", "1 minute", "Sorcerer, Wizard"],
        ["Call Lightning", 3, "Conjuration", "1 action", "120 feet", "V, S", "Concentration, up to 10 minutes", "Druid"],
        ["Clairvoyance", 3, "Divination", "10 minutes", "1 mile", "V, S, M", "Concentration, up to 10 minutes",
            "Bard, Cleric, Sorcerer, Wizard"],
        ["Conjure Animals", 3, "Conjuration", "1 action", "60 feet", "V, S", "Concentration, up to 1 hour", "Druid, Ranger"],
        ["Counterspell", 3, "Abjuration", "1 reaction", "60 feet", "S", "Instantaneous", "Sorcerer, Warlock, Wizard"],
        ["Create Food and Water", 3, "Conjuration", "1 action", "30 feet", "V, S", "Instantaneous", "Cleric, Paladin"],
        ["Daylight", 3, "Evocation", "1 action", "60 feet", "V, S", "1 hour", "Cleric, Druid, Paladin, Ranger, Sorcerer"],
        ["Dispel Magic", 3, "Abjuration", "1 action", "120 feet", "V, S", "Instantaneous",
            "Bard, Cleric, Druid, Paladin, Sorcerer, Warlock, Wizard"],
        ["Fear", 3, "Illusion", "1 action", "Self (30-foot cone)", "V, S, M", "Concentration, up to 1 minute",
            "Bard, Sorcerer, Warlock, Wizard"],
        ["Fireball", 3, "Evocation", "1 action", "150 feet", "V, S, M", "Instantaneous", "Sorcerer, Wizard"],
        ["Fly", 3, "Transmutation", "1 action", "Touch", "V, S, M", "Concentration, up to 10 minutes", "Sorcerer, Warlock, Wizard"],
        ["Gaseous Form", 3, "Transmutation", "1 action", "Touch", "V, S, M", "Concentration, up to 1 hour", "Sorcerer, Warlock, Wizard"],
        ["Glyph of Warding", 3, "Abjuration", "1 hour", "Touch", "V, S, M", "Until dispelled or triggered", "Bard, Cleric, Wizard"],
        ["Haste", 3, "Transmutation", "1 action", "30 feet", "V, S, M", "Concentration, up to 1 minute", "Sorcerer, Wizard"],
        ["Hypnotic Pattern", 3, "Illusion", "1 action", "120 feet", "S, M", "Concentration, up to 1 minute",
            "Bard, Sorcerer, Warlock, Wizard"],
        ["Lightning Bolt", 3, "Evocation", "1 action", "Self (100-foot line)", "V, S, M", "Instantaneous", "Sorcerer, Wizard"],
        ["Magic Circle", 3, "Abjuration", "1 minute", "10 feet", "V, S, M", "1 hour", "Cleric, Paladin, Warlock, Wizard"],
        ["Major Image", 3, "Illusion", "1 action", "120 feet", "V, S, M", "Concentration, up to 10 minutes",
            "Bard, Sorcerer, Warlock, Wizard"],
        ["Mass Healing Word", 3, "Evocation", "1 bonus action", "60 feet", "V", "Instantaneous", "Cleric"],
        ["Meld into Stone", 3, "Transmutation (ritual)", "1 action", "Touch", "V, S", "8 hours", "Cleric, Druid"],
        ["Nondetection", 3, "Abjuration", "1 action", "Touch", "V, S, M", "8 hours", "Bard, Ranger, Wizard"],
        ["Phantom Steed", 3, "Illusion (ritual)", "1 minute", "30 feet", "V, S", "1 hour", "Wizard"],
        ["Plant Growth", 3, "Transmutation", "1 action or 8 hours", "150 feet", "V, S", "Instantaneous", "Bard, Druid, Ranger"],
        ["Protection from Energy", 3, "Abjuration", "1 action", "Touch", "V, S", "Concentration, up to 1 hour",
            "Cleric, Druid, Ranger, Sorcerer, Wizard"],
        ["Remove Curse", 3, "Abjuration", "1 action", "Touch", "V, S", "Instantaneous", "Cleric, Paladin, Warlock, Wizard"],
        ["Revivify", 3, "Necromancy", "1 action", "Touch", "V, S, M", "Instantaneous", "Cleric, Paladin"],
        ["Sending", 3, "Evocation", "1 action", "Unlimited", "V, S, M", "1 round", "Bard, Cleric, Wizard"],
        ["Sleet Storm", 3, "Conjuration", "1 action", "150 feet", "V, S, M", "Concentration, up to 1 minute", "Druid, Sorcerer, Wizard"],
        ["Slow", 3, "Transmutation", "1 action", "120 feet", "V, S, M", "Concentration, up to 1 minute", "Sorcerer, Wizard"],
        ["Speak with Dead", 3, "Necromancy", "1 action", "10 feet", "V, S, M", "10 minutes", "Bard, Cleric"],
        ["Speak with Plants", 3, "Transmutation", "1 action", "Self (30-foot radius)", "V, S", "10 minutes", "Bard, Druid, Ranger"],
        ["Spirit Guardians", 3, "Conjuration", "1 action", "Self (15-foot radius)", "V, S, M", "Concentration, up to 10 minutes", "Cleric"],
        ["Stinking Cloud", 3, "Conjuration", "1 action", "90 feet", "V, S, M", "Concentration, up to 1 minute", "Bard, Sorcerer, Wizard"],
        ["Tiny Hut", 3, "Evocation (ritual)", "1 minute", "Self (10-foot-radius hemisphere)", "V, S, M", "8 hours", "Bard, Wizard"],
        ["Tongues", 3, "Divination", "1 action", "Touch", "V, M", "1 hour", "Bard, Cleric, Sorcerer, Warlock, Wizard"],
        ["Vampiric Touch", 3, "Necromancy", "1 action", "Self", "V, S", "Concentration, up to 1 minute", "Warlock, Wizard"],
        ["Water Breathing", 3, "Transmutation (ritual)", "1 action", "30 feet", "V, S, M", "24 hours", "Druid, Ranger, Sorcerer, Wizard"],
        ["Water Walk", 3, "Transmutation (ritual)", "1 action", "30 feet", "V, S, M", "1 hour", "Cleric, Druid, Ranger, Sorcerer"],
        ["Wind Wall", 3, "Evocation", "1 action", "120 feet", "V, S, M", "Concentration, up to 1 minute", "Druid, Ranger"],
        // 4th level
        ["Arcane Eye", 4, "Divination", "1 action", "30 feet", "V, S, M", "Concentration, up to 1 hour", "Wizard"],
        ["Banishment", 4, "Abjuration", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 minute",
            "Cleric, Paladin, Sorcerer, Warlock, Wizard"],
        ["Black Tentacles", 4, "Conjuration", "1 action", "90 feet", "V, S, M", "Concentration, up to 1 minute", "Wizard"],
        ["Blight", 4, "Necromancy", "1 action", "30 feet", "V, S", "Instantaneous", "Druid, Sorcerer, Warlock, Wizard"],
        ["Compulsion", 4, "Enchantment", "1 action", "30 feet", "V, S", "Concentration, up to 1 minute", "Bard"],
        ["Confusion", 4, "Enchantment", "1 action", "90 feet", "V, S, M", "Concentration, up to 1 minute", "Bard, Druid, Sorcerer, Wizard"],
        ["Conjure Minor Elementals", 4, "Conjuration", "1 minute", "90 feet", "V, S", "Concentration, up to 1 hour", "Druid, Wizard"],
        ["Conjure Woodland Beings", 4, "Conjuration", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 hour", "Druid, Ranger"],
        ["Control Water", 4, "Transmutation", "1 action", "300 feet", "V, S, M", "Concentration, up to 10 minutes",
            "Cleric, Druid, Wizard"],
        ["Death Ward", 4, "Abjuration", "1 action", "Touch", "V, S", "8 hours", "Cleric, Paladin"],
        ["Dimension Door", 4, "Conjuration", "1 action", "500 feet", "V", "Instantaneous", "Bard, Sorcerer, Warlock, Wizard"],
        ["Divination", 4, "Divination (ritual)", "1 action", "Self", "V, S, M", "Instantaneous", "Cleric"],
        ["Dominate Beast", 4, "Enchantment", "1 action", "60 feet", "V, S", "Concentration, up to 1 minute", "Druid, Sorcerer"],
        ["Fabricate", 4, "Transmutation", "10 minutes", "120 feet", "V, S", "Instantaneous", "Wizard"],
        ["Faithful Hound", 4, "Conjuration", "1 action", "30 feet", "V, S, M", "8 hours", "Wizard"],
        ["Fire Shield", 4, "Evocation", "1 action", "Self", "V, S, M", "10 minutes", "Wizard"],
        ["Freedom of Movement", 4, "Abjuration", "1 action", "Touch", "V, S, M", "1 hour", "Bard, Cleric, Druid, Ranger"],
        ["Giant Insect", 4, "Transmutation", "1 action", "30 feet", "V, S", "Concentration, up to 10 minutes", "Druid"],
        ["Greater Invisibility", 4, "Illusion", "1 action", "Touch", "V, S", "Concentration, up to 1 minute", "Bard, Sorcerer, Wizard"],
        ["Guardian of Faith", 4, "Conjuration", "1 action", "30 feet", "V", "8 hours", "Cleric"],
        ["Hallucinatory Terrain", 4, "Illusion", "10 minutes", "300 feet", "V, S, M", "24 hours", "Bard, Druid, Warlock, Wizard"],
        ["Ice Storm", 4, "Evocation", "1 action", "300 feet", "V, S, M", "Instantaneous", "Druid, Sorcerer, Wizard"],
        ["Locate Creature", 4, "Divination", "1 action", "Self", "V, S, M", "Concentration, up to 1 hour",
            "Bard, Cleric, Druid, Paladin, Ranger, Wizard"],
        ["Phantasmal Killer", 4, "Illusion", "1 action", "120 feet", "V, S", "Concentration, up to 1 minute", "Wizard"],
        ["Polymorph", 4, "Transmutation", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 hour", "Bard, Druid, Sorcerer, Wizard"],
        ["Private Sanctum", 4, "Abjuration", "10 minutes", "120 feet", "V, S, M", "24 hours", "Wizard"],
        ["Resilient Sphere", 4, "Evocation", "1 action", "30 feet", "V, S, M", "Concentration, up to 1 minute", "Wizard"],
        ["Secret Chest", 4, "Conjuration", "1 action", "Touch", "V, S, M", "Instantaneous", "Wizard"],
        ["Stone Shape", 4, "Transmutation", "1 action", "Touch", "V, S, M", "Instantaneous", "Cleric, Druid, Wizard"],
        ["Stoneskin", 4, "Abjuration", "1 action", "Touch", "V, S, M", "Concentration, up to 1 hour", "Druid, Ranger, Sorcerer, Wizard"],
        ["Wall of Fire", 4, "Evocation", "1 action", "120 feet", "V, S, M", "Concentration, up to 1 minute", "Druid, Sorcerer, Wizard"],
        // 5th level
        ["Animate Objects", 5, "Transmutation", "1 action", "120 feet", "V, S", "Concentration, up to 1 minute", "Bard, Sorcerer, Wizard"],
        ["Antilife Shell", 5, "Abjuration", "1 action", "Self (10-foot radius)", "V, S", "Concentration, up to 1 hour", "Druid"],
        ["Arcane Hand", 5, "Evocation", "1 action", "120 feet", "V, S, M", "Concentration, up to 1 minute", "Wizard"],
        ["Awaken", 5, "Transmutation", "8 hours", "Touch", "V, S, M", "Instantaneous", "Bard, Druid"],
        ["Cloudkill", 5, "Conjuration", "1 action", "120 feet", "V, S", "Concentration, up to 10 minutes", "Sorcerer, Wizard"],
        ["Commune", 5, "Divination (ritual)", "1 minute", "Self", "V, S, M", "1 minute", "Cleric"],
        ["Commune with Nature", 5, "Divination (ritual)", "1 minute", "Self", "V, S", "Instantaneous", "Druid, Ranger"],
        ["Cone of Cold", 5, "Evocation", "1 action", "Self (60-foot cone)", "V, S, M", "Instantaneous", "Sorcerer, Wizard"],
        ["Conjure Elemental", 5, "Conjuration", "1 minute", "90 feet", "V, S, M", "Concentration, up to 1 hour", "Druid, Wizard"],
        ["Contact Other Plane", 5, "Divination (ritual)", "1 minute", "Self", "V", "1 minute", "Warlock, Wizard"],
        ["Contagion", 5, "Necromancy", "1 action", "Touch", "V, S", "7 days", "Cleric, Druid"],
        ["Creation", 5, "Illusion", "1 minute", "30 feet", "V, S, M", "Special", "Sorcerer, Wizard"],
        ["Dispel Evil and Good", 5, "Abjuration", "1 action", "Self", "V, S, M", "Concentration, up to 1 minute", "Cleric, Paladin"],
        ["Dominate Person", 5, "Enchantment", "1 action", "60 feet", "V, S", "Concentration, up to 1 minute", "Bard, Sorcerer, Wizard"],
        ["Dream", 5, "Illusion", "1 minute", "Special", "V, S, M", "8 hours", "Bard, Warlock, Wizard"],
        ["Flame Strike", 5, "Evocation", "1 action", "60 feet", "V, S, M", "Instantaneous", "Cleric"],
        ["Geas", 5, "Enchantment", "1 minute", "60 feet", "V", "30 days", "Bard, Cleric, Druid, Paladin, Wizard"],
        ["Greater Restoration", 5, "Abjuration", "1 action", "Touch", "V, S, M", "Instantaneous", "Bard, Cleric, Druid"],
        ["Hallow", 5, "Evocation", "24 hours", "Touch", "V, S, M", "Until dispelled", "Cleric"],
        ["Hold Monster", 5, "Enchantment", "1 action", "90 feet", "V, S, M", "Concentration, up to 1 minute",
            "Bard, Sorcerer, Warlock, Wizard"],
        ["Insect Plague", 5, "Conjuration", "1 action", "300 feet", "V, S, M", "Concentration, up to 10 minutes",
            "Cleric, Druid, Sorcerer"],
        ["Legend Lore", 5, "Divination", "10 minutes", "Self", "V, S, M", "Instantaneous", "Bard, Cleric, Wizard"],
        ["Mass Cure Wounds", 5, "Evocation", "1 action", "60 feet", "V, S", "Instantaneous", "Bard, Cleric, Druid"],
        ["Mislead", 5, "Illusion", "1 action", "Self", "S", "Concentration, up to 1 hour", "Bard, Wizard"],
        ["Modify Memory", 5, "Enchantment", "1 action", "30 feet", "V, S", "Concentration, up to 1 minute", "Bard, Wizard"],
        ["Passwall", 5, "Transmutation", "1 action", "30 feet", "V, S, M", "1 hour", "Wizard"],
        ["Planar Binding", 5, "Abjuration", "1 hour", "60 feet", "V, S, M", "24 hours", "Bard, Cleric, Druid, Wizard"],
        ["Raise Dead", 5, "Necromancy", "1 hour", "Touch", "V, S, M", "Instantaneous", "Bard, Cleric, Paladin"],
        ["Reincarnate", 5, "Transmutation", "1 hour", "Touch", "V, S, M", "Instantaneous", "Druid"],
        ["Scrying", 5, "Divination", "10 minutes", "Self", "V, S, M", "Concentration, up to 10 minutes",
            "Bard, Cleric, Druid, Warlock, Wizard"],
        ["Seeming", 5, "Illusion", "1 action", "30 feet", "V, S", "8 hours", "Bard, Sorcerer, Wizard"],
        ["Telekinesis", 5, "Transmutation", "1 action", "60 feet", "V, S", "Concentration, up to 10 minutes", "Sorcerer, Wizard"],
        ["Telepathic Bond", 5, "Divination (ritual)", "1 action", "30 feet", "V, S, M", "1 hour", "Wizard"],
        ["Teleportation Circle", 5, "Conjuration", "1 minute", "10 feet", "V, M", "1 round", "Bard, Sorcerer, Wizard"],
        ["Tree Stride", 5, "Conjuration", "1 action", "Self", "V, S", "Concentration, up to 1 minute", "Druid, Ranger"],
        ["Wall of Force", 5, "Evocation", "1 action", "120 feet", "V, S, M", "Concentration, up to 10 minutes", "Wizard"],
        ["Wall of Stone", 5, "Evocation", "1 action", "120 feet", "V, S, M", "Concentration, up to 10 minutes", "Druid, Sorcerer, Wizard"],
        // 6th level
        ["Blade Barrier", 6, "Evocation", "1 action", "90 feet", "V, S", "Concentration, up to 10 minutes", "Cleric"],
        ["Chain Lightning", 6, "Evocation", "1 action", "150 feet", "V, S, M", "Instantaneous", "Sorcerer, Wizard"],
        ["Circle of Death", 6, "Necromancy", "1 action", "150 feet", "V, S, M", "Instantaneous", "Sorcerer, Warlock, Wizard"],
        ["Conjure Fey", 6, "Conjuration", "1 minute", "90 feet", "V, S", "Concentration, up to 1 hour", "Druid, Warlock"],
        ["Contingency", 6, "Evocation", "10 minutes", "Self", "V, S, M", "10 days", "Wizard"],
        ["Create Undead", 6, "Necromancy", "1 minute", "10 feet", "V, S, M", "Instantaneous", "Cleric, Warlock, Wizard"],
        ["Disintegrate", 6, "Transmutation", "1 action", "60 feet", "V, S, M", "Instantaneous", "Sorcerer, Wizard"],
        ["Eyebite", 6, "Necromancy", "1 action", "Self", "V, S", "Concentration, up to 1 minute", "Bard, Sorcerer, Warlock, Wizard"],
        ["Find the Path", 6, "Divination", "1 minute", "Self", "V, S, M", "Concentration, up to 1 day", "Bard, Cleric, Druid"],
        ["Flesh to Stone", 6, "Transmutation", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 minute", "Warlock, Wizard"],
        ["Forbiddance", 6, "Abjuration (ritual)", "10 minutes", "Touch", "V, S, M", "1 day", "Cleric"],
        ["Freezing Sphere", 6, "Evocation", "1 action", "300 feet", "V, S, M", "Instantaneous", "Wizard"],
        ["Globe of Invulnerability", 6, "Abjuration", "1 action", "Self (10-foot radius)", "V, S, M", "Concentration, up to 1 minute",
            "Sorcerer, Wizard"],
        ["Guards and Wards", 6, "Abjuration", "10 minutes", "Touch", "V, S, M", "24 hours", "Bard, Wizard"],
        ["Harm", 6, "Necromancy", "1 action", "60 feet", "V, S", "Instantaneous", "Cleric"],
        ["Heal", 6, "Evocation", "1 action", "60 feet", "V, S", "Instantaneous", "Cleric, Druid"],
        ["Heroes' Feast", 6, "Conjuration", "10 minutes", "30 feet", "V, S, M", "Instantaneous", "Cleric, Druid"],
        ["Instant Summons", 6, "Conjuration (ritual)", "1 minute", "Touch", "V, S, M", "Until dispelled", "Wizard"],
        ["Irresistible Dance", 6, "Enchantment", "1 action", "30 feet", "V", "Concentration, up to 1 minute", "Bard, Wizard"],
        ["Magic Jar", 6, "Necromancy", "1 minute", "Self", "V, S, M", "Until dispelled", "Wizard"],
        ["Mass Suggestion", 6, "Enchantment", "1 action", "60 feet", "V, M", "24 hours", "Bard, Sorcerer, Warlock, Wizard"],
        ["Move Earth", 6, "Transmutation", "1 action", "120 feet", "V, S, M", "Concentration, up to 2 hours", "Druid, Sorcerer, Wizard"],
        ["Planar Ally", 6, "Conjuration", "10 minutes", "60 feet", "V, S", "Instantaneous", "Cleric"],
        ["Programmed Illusion", 6, "Illusion", "1 action", "120 feet", "V, S, M", "Until dispelled", "Bard, Wizard"],
        ["Sunbeam", 6, "Evocation", "1 action", "Self (60-foot line)", "V, S, M", "Concentration, up to 1 minute",
            "Druid, Sorcerer, Wizard"],
        ["Transport via Plants", 6, "Conjuration", "1 action", "10 feet", "V, S", "1 round", "Druid"],
        ["True Seeing", 6, "Divination", "1 action", "Touch", "V, S, M", "1 hour", "Bard, Cleric, Sorcerer, Warlock, Wizard"],
        ["Wall of Ice", 6, "Evocation", "1 action", "120 feet", "V, S, M", "Concentration, up to 10 minutes", "Wizard"],
        ["Wall of Thorns", 6, "Conjuration", "1 action", "120 feet", "V, S, M", "Concentration, up to 10 minutes", "Druid"],
        ["Wind Walk", 6, "Transmutation", "1 minute", "30 feet", "V, S, M", "8 hours", "Druid"],
        ["Word of Recall", 6, "Conjuration", "1 action", "5 feet", "V", "Instantaneous", "Cleric"],
        // 7th level
        ["Arcane Sword", 7, "Evocation", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 minute", "Bard, Wizard"],
        ["Conjure Celestial", 7, "Conjuration", "1 minute", "90 feet", "V, S", "Concentration, up to 1 hour", "Cleric"],
        ["Delayed Blast Fireball", 7, "Evocation", "1 action", "150 feet", "V, S, M", "Concentration, up to 1 minute", "Sorcerer, Wizard"],
        ["Divine Word", 7, "Evocation", "1 bonus action", "30 feet", "V", "Instantaneous", "Cleric"],
        ["Etherealness", 7, "Transmutation", "1 action", "Self", "V, S", "Up to 8 hours", "Bard, Cleric, Sorcerer, Warlock, Wizard"],
        ["Finger of Death", 7, "Necromancy", "1 action", "60 feet", "V, S", "Instantaneous", "Sorcerer, Warlock, Wizard"],
        ["Fire Storm", 7, "Evocation", "1 action", "150 feet", "V, S", "Instantaneous", "Cleric, Druid, Sorcerer"],
        ["Forcecage", 7, "Evocation", "1 action", "100 feet", "V, S, M", "1 hour", "Bard, Warlock, Wizard"],
        ["Magnificent Mansion", 7, "Conjuration", "1 minute", "300 feet", "V, S, M", "24 hours", "Bard, Wizard"],
        ["Mirage Arcane", 7, "Illusion", "10 minutes", "Sight", "V, S", "10 days", "Bard, Druid, Wizard"],
        ["Plane Shift", 7, "Conjuration", "1 action", "Touch", "V, S, M", "Instantaneous", "Cleric, Druid, Sorcerer, Warlock, Wizard"],
        ["Prismatic Spray", 7, "Evocation", "1 action", "Self (60-foot cone)", "V, S", "Instantaneous", "Sorcerer, Wizard"],
        ["Project Image", 7, "Illusion", "1 action", "500 miles", "V, S, M", "Concentration, up to 1 day", "Bard, Wizard"],
        ["Regenerate", 7, "Transmutation", "1 minute", "Touch", "V, S, M", "1 hour", "Bard, Cleric, Druid"],
        ["Resurrection", 7, "Necromancy", "1 hour", "Touch", "V, S, M", "Instantaneous", "Bard, Cleric"],
        ["Reverse Gravity", 7, "Transmutation", "1 action", "100 feet", "V, S, M", "Concentration, up to 1 minute",
            "Druid, Sorcerer, Wizard"],
        ["Sequester", 7, "Transmutation", "1 action", "Touch", "V, S, M", "Until dispelled", "Wizard"],
        ["Simulacrum", 7, "Illusion", "12 hours", "Touch", "V, S, M", "Until dispelled", "Wizard"],
        ["Symbol", 7, "Abjuration", "1 minute", "Touch", "V, S, M", "Until dispelled or triggered", "Bard, Cleric, Wizard"],
        ["Teleport", 7, "Conjuration", "1 action", "10 feet", "V", "Instantaneous", "Bard, Sorcerer, Wizard"],
        // 8th level
        ["Animal Shapes", 8, "Transmutation", "1 action", "30 feet", "V, S", "Concentration, up to 24 hours", "Druid"],
        ["Antimagic Field", 8, "Abjuration", "1 action", "Self (10-foot-radius sphere)", "V, S, M", "Concentration, up to 1 hour",
            "Cleric, Wizard"],
        ["Antipathy/Sympathy", 8, "Enchantment", "1 hour", "60 feet", "V, S, M", "10 days", "Druid, Wizard"],
        ["Clone", 8, "Necromancy", "1 hour", "Touch", "V, S, M", "Instantaneous", "Wizard"],
        ["Control Weather", 8, "Transmutation", "10 minutes", "Self (5-mile radius)", "V, S, M", "Concentration, up to 8 hours",
            "Cleric, Druid, Wizard"],
        ["Demiplane", 8, "Conjuration", "1 action", "60 feet", "S", "1 hour", "Warlock, Wizard"],
        ["Dominate Monster", 8, "Enchantment", "1 action", "60 feet", "V, S", "Concentration, up to 1 hour",
            "Bard, Sorcerer, Warlock, Wizard"],
        ["Earthquake", 8, "Evocation", "1 action", "500 feet", "V, S, M", "Concentration, up to 1 minute", "Cleric, Druid, Sorcerer"],
        ["Feeblemind", 8, "Enchantment", "1 action", "150 feet", "V, S, M", "Instantaneous", "Bard, Druid, Warlock, Wizard"],
        ["Glibness", 8, "Transmutation", "1 action", "Self", "V", "1 hour", "Bard, Warlock"],
        ["Holy Aura", 8, "Abjuration", "1 action", "Self", "V, S, M", "Concentration, up to 1 minute", "Cleric"],
        ["Incendiary Cloud", 8, "Conjuration", "1 action", "150 feet", "V, S", "Concentration, up to 1 minute", "Sorcerer, Wizard"],
        ["Maze", 8, "Conjuration", "1 action", "60 feet", "V, S", "Concentration, up to 10 minutes", "Wizard"],
        ["Mind Blank", 8, "Abjuration", "1 action", "Touch", "V, S", "24 hours", "Bard, Wizard"],
        ["Power Word Stun", 8, "Enchantment", "1 action", "60 feet", "V", "Instantaneous", "Bard, Sorcerer, Warlock, Wizard"],
        ["Sunburst", 8, "Evocation", "1 action", "150 feet", "V, S, M", "Instantaneous", "Druid, Sorcerer, Wizard"],
        // 9th level
        ["Astral Projection", 9, "Necromancy", "1 hour", "10 feet", "V, S, M", "Special", "Cleric, Warlock, Wizard"],
        ["Foresight", 9, "Divination", "1 minute", "Touch", "V, S, M", "8 hours", "Bard, Druid, Warlock, Wizard"],
        ["Gate", 9, "Conjuration", "1 action", "60 feet", "V, S, M", "Concentration, up to 1 minute", "Cleric, Sorcerer, Wizard"],
        ["Imprisonment", 9, "Abjuration", "1 minute", "30 feet", "V, S, M", "Until dispelled", "Warlock, Wizard"],
        ["Mass Heal", 9, "Evocation", "1 action", "60 feet", "V, S", "Instantaneous", "Cleric"],
        ["Meteor Swarm", 9, "Evocation", "1 action", "1 mile", "V, S", "Instantaneous", "Sorcerer, Wizard"],
        ["Power Word Kill", 9, "Enchantment", "1 action", "60 feet", "V", "Instantaneous", "Bard, Sorcerer, Warlock, Wizard"],
        ["Prismatic Wall", 9, "Abjuration", "1 action", "60 feet", "V, S", "10 minutes", "Wizard"],
        ["Shapechange", 9, "Transmutation", "1 action", "Self", "V, S, M", "Concentration, up to 1 hour", "Druid, Wizard"],
        ["Storm of Vengeance", 9, "Conjuration", "1 action", "Sight", "V, S", "Concentration, up to 1 minute", "Druid"],
        ["Time Stop", 9, "Transmutation", "1 action", "Self", "V", "Instantaneous", "Sorcerer, Wizard"],
        ["True Polymorph", 9, "Transmutation", "1 action", "30 feet", "V, S, M", "Concentration, up to 1 hour", "Bard, Warlock, Wizard"],
        ["True Resurrection", 9, "Necromancy", "1 hour", "Touch", "V, S, M", "Instantaneous", "Cleric, Druid"],
        ["Weird", 9, "Illusion", "1 action", "120 feet", "V, S", "Concentration, up to 1 minute", "Wizard"],
        ["Wish", 9, "Conjuration", "1 action", "Self", "V", "Instantaneous", "Sorcerer, Wizard"],
    ];

    // How many spells of each level, from the 2nd up, the SRD lists for each class.
    private static readonly Dictionary<string, int[]> CountsFromLevel2 = new()
    {
        ["Bard"] = [19, 15, 8, 16, 7, 10, 5, 3],
        ["Cleric"] = [17, 19, 8, 13, 10, 8, 4, 4],
        ["Druid"] = [17, 12, 15, 14, 9, 5, 6, 4],
        ["Paladin"] = [8, 6, 3, 3],
        ["Ranger"] = [11, 9, 4, 2],
        ["Sorcerer"] = [21, 20, 10, 11, 9, 8, 5, 5],
        ["Warlock"] = [10, 11, 4, 4, 7, 4, 5, 5],
        ["Wizard"] = [31, 28, 23, 23, 19, 15, 12, 12],
    };

    // What the Fiend adds to the warlock spell list, by spell level.
    private static readonly Dictionary<int, string[]> FiendSpells = new()
    {
        [1] = ["Burning Hands", "Command"],
        [2] = ["Blindness/Deafness", "Scorching Ray"],
        [3] = ["Fireball", "Stinking Cloud"],
        [4] = ["Fire Shield", "Wall of Fire"],
        [5] = ["Flame Strike", "Hallow"],
    };

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    [TestCaseSource(nameof(Spells))]
    public void Facts(string spell, int level, string school, string castingTime, string range, string components,
        string duration, string classes)
    {
        var layer = _rules.Layer(spell);
        var about = layer.About;

        about.Keys.Should().Equal(["Level", "School", "Casting Time", "Range", "Components", "Duration"],
            "the level comes first, so that a sheet with spells of several levels tells which slot each one takes");
        about["Level"].Should().Be($"{level}");
        about["School"].Should().Be(school);
        about["Casting Time"].Split(", ")[0].Should().Be(castingTime);
        about["Range"].Should().Be(range);
        about["Components"].Split(" (")[0].Should().Be(components);
        about["Duration"].Should().Be(duration);
        layer.Groups.Should().Equal(classes.Split(", ").Select(className => $"{Ordinal(level)}-Level {className} Spell"));
        layer.Features.Select(feature => feature.Name).Should().Equal(spell);
    }

    // Some texts hold the numbers of the caster. A human wizard of level 17, with 17 in every ability score,
    // has a Dexterity modifier of 3, a speed of 30, and 6 + 3 at level 1 and 4 + 3 at each of 16 levels more: 121 hit points.
    [TestCase("Mirror Image", "A copy has AC 13,")]
    [TestCase("Arcane Hand", "121 hit points, your hit point maximum,")]
    [TestCase("Mislead", "up to 60 feet, twice your speed,")]
    [TestCase("Project Image", "up to 60 feet, twice your speed,")]
    [TestCase("Shapechange", "a challenge rating of 17 or lower,")]
    public void TextHoldsTheNumbersOfTheCaster(string spell, string text)
    {
        var wizard = TestCharacters.Caster("Wizard", 17);
        wizard.Add(_rules.Layer("Human"));

        wizard.Add(_rules.Layer(spell));

        wizard.DescriptionOf(spell).Should().Contain(text);
    }

    // The SRD's Conjure Animals gives twice as many beasts with a slot of 5th level, three times with one of 7th, four times with one of 9th.
    [Test]
    public void ConjureAnimalsGivesFourTimesAsManyWithASlotOf9thLevel()
    {
        _rules.CharacterWith("Conjure Animals").DescriptionOf("Conjure Animals")
            .Should().EndWith("A slot of 5th or 6th level doubles their number, one of 7th or 8th triples it, and one of 9th quadruples it.");
    }

    [TestCase(2, 54)]
    [TestCase(3, 42)]
    [TestCase(4, 31)]
    [TestCase(5, 37)]
    [TestCase(6, 31)]
    [TestCase(7, 20)]
    [TestCase(8, 16)]
    [TestCase(9, 15)]
    public void TheGroupsOfALevelHoldTheSpellsOfTheTableAndNoOther(int level, int count)
    {
        var groups = CountsFromLevel2.Keys.Select(className => $"{Ordinal(level)}-Level {className} Spell").ToList();
        var choice = new Choice("Spells", [new Way(_ => 1, groups)], "any class");
        var listed = Spells.Where(row => (int)row[1] == level).Select(row => (string)row[0]).ToList();

        _rules.Options(choice).Select(spell => spell.Name).Should().BeEquivalentTo(listed);
        listed.Should().HaveCount(count, "the SRD has that many spells of the level");
    }

    // The class level that gives the first slot of a spell level adds the spells of that level to the list of the class:
    // Bard, Cleric, Druid, Sorcerer and Wizard 2nd at 3 up to 9th at 17, Paladin and Ranger 2nd at 5 up to 5th at 17,
    // and the Warlock, by the level of its pact slots, 2nd at 3 up to 5th at 9.
    [TestCase("Bard", 2, 3)]
    [TestCase("Bard", 3, 5)]
    [TestCase("Bard", 4, 7)]
    [TestCase("Bard", 5, 9)]
    [TestCase("Bard", 6, 11)]
    [TestCase("Bard", 7, 13)]
    [TestCase("Bard", 8, 15)]
    [TestCase("Bard", 9, 17)]
    [TestCase("Cleric", 2, 3)]
    [TestCase("Cleric", 3, 5)]
    [TestCase("Cleric", 4, 7)]
    [TestCase("Cleric", 5, 9)]
    [TestCase("Cleric", 6, 11)]
    [TestCase("Cleric", 7, 13)]
    [TestCase("Cleric", 8, 15)]
    [TestCase("Cleric", 9, 17)]
    [TestCase("Druid", 2, 3)]
    [TestCase("Druid", 3, 5)]
    [TestCase("Druid", 4, 7)]
    [TestCase("Druid", 5, 9)]
    [TestCase("Druid", 6, 11)]
    [TestCase("Druid", 7, 13)]
    [TestCase("Druid", 8, 15)]
    [TestCase("Druid", 9, 17)]
    [TestCase("Sorcerer", 2, 3)]
    [TestCase("Sorcerer", 3, 5)]
    [TestCase("Sorcerer", 4, 7)]
    [TestCase("Sorcerer", 5, 9)]
    [TestCase("Sorcerer", 6, 11)]
    [TestCase("Sorcerer", 7, 13)]
    [TestCase("Sorcerer", 8, 15)]
    [TestCase("Sorcerer", 9, 17)]
    [TestCase("Wizard", 2, 3)]
    [TestCase("Wizard", 3, 5)]
    [TestCase("Wizard", 4, 7)]
    [TestCase("Wizard", 5, 9)]
    [TestCase("Wizard", 6, 11)]
    [TestCase("Wizard", 7, 13)]
    [TestCase("Wizard", 8, 15)]
    [TestCase("Wizard", 9, 17)]
    [TestCase("Paladin", 2, 5)]
    [TestCase("Paladin", 3, 9)]
    [TestCase("Paladin", 4, 13)]
    [TestCase("Paladin", 5, 17)]
    [TestCase("Ranger", 2, 5)]
    [TestCase("Ranger", 3, 9)]
    [TestCase("Ranger", 4, 13)]
    [TestCase("Ranger", 5, 17)]
    [TestCase("Warlock", 2, 3)]
    [TestCase("Warlock", 3, 5)]
    [TestCase("Warlock", 4, 7)]
    [TestCase("Warlock", 5, 9)]
    public void ClassListGrowsWithTheSlots(string className, int spellLevel, int classLevel)
    {
        Listed(className, spellLevel).Should().HaveCount(CountsFromLevel2[className][spellLevel - 2],
            "the SRD lists that many of the level for the class");

        var caster = TestCharacters.Caster(className, classLevel);
        HighestSlotLevel(caster, className).Should().Be(spellLevel, "the class table gives the first slot of that level here");
        Offered(caster).Should().BeEquivalentTo(ListedUpTo(className, spellLevel));

        var before = TestCharacters.Caster(className, classLevel - 1);
        HighestSlotLevel(before, className).Should().Be(spellLevel - 1);
        Offered(before).Should().BeEquivalentTo(ListedUpTo(className, spellLevel - 1), "nothing of the next level one class level before");
    }

    // After the last spell level of the class, no level adds anything.
    [TestCase("Bard", 9)]
    [TestCase("Cleric", 9)]
    [TestCase("Druid", 9)]
    [TestCase("Sorcerer", 9)]
    [TestCase("Wizard", 9)]
    [TestCase("Paladin", 5)]
    [TestCase("Ranger", 5)]
    [TestCase("Warlock", 5)]
    public void ClassListAtLevel20(string className, int highestLevel)
    {
        Offered(TestCharacters.Caster(className, 20)).Should().BeEquivalentTo(ListedUpTo(className, highestLevel));
    }

    // A cleric of level 20 with Wisdom 20 prepares 25 spells, of any level it has slots of.
    [Test]
    public void ClericOfLevel20PreparesFromEveryLevel()
    {
        var cleric = TestCharacters.Caster("Cleric", 20);
        cleric.Set("Wisdom", 20);
        var spells = cleric.ChoiceNamed("Spells");
        var prepared = _rules.Layers("Bless", "Cure Wounds", "Guiding Bolt", "Healing Word", "Sanctuary",
            "Aid", "Lesser Restoration", "Spiritual Weapon", "Dispel Magic", "Revivify", "Spirit Guardians",
            "Banishment", "Death Ward", "Guardian of Faith", "Flame Strike", "Greater Restoration", "Raise Dead",
            "Heal", "Heroes' Feast", "Regenerate", "Resurrection", "Earthquake", "Holy Aura", "Mass Heal", "True Resurrection");

        cleric.PicksAsked(spells).Should().Be(25, "5 Wisdom and 20 levels");
        _rules.Options(spells).Should().HaveCount(98, "15 cleric spells of level 1, and 17, 19, 8, 13, 10, 8, 4 and 4 of levels 2 to 9");
        cleric.Invoking(c => c.Choose(spells, prepared[..24]))
            .Should().Throw<ArgumentException>().WithMessage("Cleric 1 asks for 25 Spells, not 24.");

        cleric.Choose(spells, prepared);
        cleric.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");

        var copy = CharacterFile.Read(CharacterFile.Write(cleric), _rules);
        copy.Picks(copy.ChoiceNamed("Spells")).Should().Equal(prepared);
        copy.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
    }

    [Test]
    public void SpellOfAHigherLevelIsNotOfferedBeforeItsSlots()
    {
        var wizard = TestCharacters.Caster("Wizard", 2);
        var spells = wizard.ChoiceNamed("Spells");

        wizard.Invoking(w => w.Choose(spells, _rules.Layers("Magic Missile", "Shield Spell", "Sleep", "Detect Magic", "Misty Step")))
            .Should().Throw<ArgumentException>().WithMessage("Wizard 1 does not offer 'Misty Step' for Spells.");

        wizard.Add(_rules.Layer("Wizard 3"));
        wizard.Choose(wizard.ChoiceNamed("Spells"), _rules.Layers("Magic Missile", "Shield Spell", "Sleep", "Detect Magic", "Misty Step", "Web"));
        wizard.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
    }

    [TestCase(11, 6, 7)]
    [TestCase(13, 7, 4)]
    [TestCase(15, 8, 5)]
    [TestCase(17, 9, 5)]
    public void MysticArcanumAsksForOneWarlockSpellOfItsLevel(int warlockLevel, int spellLevel, int count)
    {
        ArcanumOf(TestCharacters.Caster("Warlock", warlockLevel - 1), warlockLevel).Should().BeNull($"it comes with Warlock {warlockLevel}");

        var warlock = TestCharacters.Caster("Warlock", warlockLevel);
        var arcanum = ArcanumOf(warlock, warlockLevel)!;

        warlock.PicksAsked(arcanum).Should().Be(1);
        Listed("Warlock", spellLevel).Should().HaveCount(count, "the SRD lists that many of the level for the warlock");
        _rules.Options(arcanum).Select(spell => spell.Name).Should().BeEquivalentTo(Listed("Warlock", spellLevel));
        warlock.Choices.Count(choice => choice.Name == "Mystic Arcanum").Should().Be(spellLevel - 5, "one for each arcanum so far");
    }

    // An arcanum is no spell known, and none of its level is on the list of the warlock's spells known.
    [Test]
    public void ArcanumIsNoSpellKnown()
    {
        var warlock = TestCharacters.Caster("Warlock", 17);
        var known = warlock.SpellsAsked();

        warlock.Invoking(w => w.Choose(ArcanumOf(w, 11)!, _rules.Layer("Etherealness")))
            .Should().Throw<ArgumentException>().WithMessage("Warlock 11 does not offer 'Etherealness' for Mystic Arcanum.");

        warlock.Choose(ArcanumOf(warlock, 11)!, _rules.Layer("Circle of Death"));
        warlock.Choose(ArcanumOf(warlock, 13)!, _rules.Layer("Etherealness"));
        warlock.Choose(ArcanumOf(warlock, 15)!, _rules.Layer("Feeblemind"));
        warlock.Choose(ArcanumOf(warlock, 17)!, _rules.Layer("Foresight"));

        warlock.OpenChoices.Should().NotContain(choice => choice.Name == "Mystic Arcanum");
        warlock.FeatureNames().Should().Contain(["Circle of Death", "Etherealness", "Feeblemind", "Foresight"]);
        warlock.SpellsAsked().Should().Be(known, "an arcanum is not counted among the spells known");
        Offered(warlock).Should().NotContain(["Circle of Death", "Etherealness", "Feeblemind", "Foresight"]);
    }

    // Spells that come with a subclass after its first level: always prepared, not counted among the picks,
    // from the class level that gives slots of their level. An oath spell need not be on the paladin list, like Commune.
    [TestCase("Cleric", "Divine Domain", "Life Domain", 3, 2, new[] { "Lesser Restoration", "Spiritual Weapon" })]
    [TestCase("Cleric", "Divine Domain", "Life Domain", 5, 3, new[] { "Beacon of Hope", "Revivify" })]
    [TestCase("Cleric", "Divine Domain", "Life Domain", 7, 4, new[] { "Death Ward", "Guardian of Faith" })]
    [TestCase("Cleric", "Divine Domain", "Life Domain", 9, 5, new[] { "Mass Cure Wounds", "Raise Dead" })]
    [TestCase("Paladin", "Sacred Oath", "Oath of Devotion", 5, 2, new[] { "Lesser Restoration", "Zone of Truth" })]
    [TestCase("Paladin", "Sacred Oath", "Oath of Devotion", 9, 3, new[] { "Beacon of Hope", "Dispel Magic" })]
    [TestCase("Paladin", "Sacred Oath", "Oath of Devotion", 13, 4, new[] { "Freedom of Movement", "Guardian of Faith" })]
    [TestCase("Paladin", "Sacred Oath", "Oath of Devotion", 17, 5, new[] { "Commune", "Flame Strike" })]
    public void SubclassSpellsComeAtTheirLevel(string className, string choice, string pick, int classLevel, int spellLevel,
        string[] spells)
    {
        spells.Select(LevelOf).Should().AllBeEquivalentTo(spellLevel);

        WithSubclass(className, classLevel - 1, choice, pick).FeatureNames().Should().NotContain(spells);

        var caster = WithSubclass(className, classLevel, choice, pick);
        caster.FeatureNames().Where(spells.Contains).Should().Equal(spells, "each comes once, and nobody picked it");
        caster.Choices.SelectMany(caster.Picks).Select(picked => picked.Name).Should().NotContain(spells);
        caster.PicksAsked(caster.ChoiceNamed("Spells")).Should().Be(TestCharacters.SpellsAsked(className, classLevel), "they are not counted");
    }

    [Test]
    public void SpellOfTheDomainOfLevel3IsNotPickedAgain()
    {
        var cleric = WithSubclass("Cleric", 3, "Divine Domain", "Life Domain");
        var spells = cleric.ChoiceNamed("Spells");

        cleric.Invoking(c => c.Choose(spells, _rules.Layers("Lesser Restoration", "Aid", "Bane", "Command", "Guiding Bolt", "Healing Word")))
            .Should().Throw<ArgumentException>().WithMessage("'Lesser Restoration' already comes with Life Domain with Cleric 3.");

        cleric.Choose(spells, _rules.Layers("Prayer of Healing", "Aid", "Bane", "Command", "Guiding Bolt", "Healing Word"));
        cleric.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
    }

    // Lesser Restoration comes with the Life Domain at Cleric 3, and with the Oath of Devotion at Paladin 5.
    [Test]
    public void SpellThatTheDomainAndTheOathBothBringComesOnce()
    {
        var character = WithSubclass("Cleric", 3, "Divine Domain", "Life Domain").WithLevels(_rules, "Paladin", 5);
        character.Choose(character.ChoiceNamed("Sacred Oath"), _rules.Layer("Oath of Devotion"));
        var paladinSpells = character.Choices.Single(choice => choice.Name == "Spells" && choice.Source == "Paladin 2");

        character.FeatureNames().Where(name => name == "Lesser Restoration").Should().ContainSingle();
        character.FailedChecks().Should().BeEmpty();
        character.Invoking(c => c.Choose(paladinSpells, _rules.Layers("Lesser Restoration", "Aid", "Bless", "Command", "Heroism")))
            .Should().Throw<ArgumentException>().WithMessage("'Lesser Restoration' already comes with *");
    }

    // The Fiend adds two spells of each level to the warlock spell list, at the warlock level that raises its pact slots to that level.
    [TestCase(3, 2)]
    [TestCase(5, 3)]
    [TestCase(7, 4)]
    [TestCase(9, 5)]
    public void FiendAddsItsSpellsOfEachLevel(int warlockLevel, int spellLevel)
    {
        var added = FiendSpells[spellLevel];
        added.Select(LevelOf).Should().AllBeEquivalentTo(spellLevel);
        added.Should().OnlyContain(spell => !ClassesOf(spell).Contains("Warlock"), "they are not on the warlock list");

        Offered(Fiend(warlockLevel - 1)).Should().NotContain(added, "not before the pact slots of their level");

        var withFiend = Offered(Fiend(warlockLevel));
        withFiend.Should().BeEquivalentTo(
            ListedUpTo("Warlock", spellLevel).Concat(Enumerable.Range(1, spellLevel).SelectMany(level => FiendSpells[level])));
        Offered(TestCharacters.Caster("Warlock", warlockLevel)).Should().NotContain(added, "only the Fiend adds them");
    }

    [Test]
    public void FiendAddsNothingAfterTheFifthLevel()
    {
        Offered(Fiend(20)).Should().BeEquivalentTo(ListedUpTo("Warlock", 5).Concat(FiendSpells.Values.SelectMany(spells => spells)));

        var warlock = Fiend(11);
        _rules.Options(ArcanumOf(warlock, 11)!).Select(spell => spell.Name).Should().BeEquivalentTo(Listed("Warlock", 6),
            "the arcanum is a spell of the warlock list, which the Fiend adds none of 6th level to");
    }

    private static string Ordinal(int level) => level switch
    {
        1 => "1st",
        2 => "2nd",
        3 => "3rd",
        _ => $"{level}th",
    };

    private static int LevelOf(string spell) => (int)Spells.Single(row => (string)row[0] == spell)[1];

    private static string[] ClassesOf(string spell) => ((string)Spells.Single(row => (string)row[0] == spell)[7]).Split(", ");

    // The spells of one level on the list of a class: those of level 1 from FirstLevelSpellTests, the others from the table above.
    private static List<string> Listed(string className, int level) => level == 1
        ? FirstLevelSpellTests.Spells.Where(row => ((string)row[6]).Split(", ").Contains(className))
            .Select(row => FirstLevelSpellTests.LayerOf((string)row[0])).ToList()
        : Spells.Where(row => (int)row[1] == level && ((string)row[7]).Split(", ").Contains(className))
            .Select(row => (string)row[0]).ToList();

    private static List<string> ListedUpTo(string className, int level) =>
        Enumerable.Range(1, level).SelectMany(each => Listed(className, each)).ToList();

    // The highest spell level the class casts at: of the slots of the table, or of the warlock's pact slots.
    private static int HighestSlotLevel(Character caster, string className) => className == "Warlock"
        ? (int)caster.Sheet["PactSlotLevel"]
        : caster.Sheet.SpellSlots().Count();

    private Character WithSubclass(string className, int level, string choice, string pick)
    {
        var caster = TestCharacters.Caster(className, level);
        caster.Choose(caster.ChoiceNamed(choice), _rules.Layer(pick));
        return caster;
    }

    private Character Fiend(int level) => WithSubclass("Warlock", level, "Otherworldly Patron", "The Fiend");

    // A class that knows its spells asks for them level by level, and each of those choices offers the same list.
    private List<string> Offered(Character caster) =>
        _rules.Options(caster.Choices.First(choice => choice.Name == "Spells")).Select(spell => spell.Name).ToList();

    private static Choice? ArcanumOf(Character warlock, int level) =>
        warlock.Choices.SingleOrDefault(choice => choice.Name == "Mystic Arcanum" && choice.Source == $"Warlock {level}");
}
