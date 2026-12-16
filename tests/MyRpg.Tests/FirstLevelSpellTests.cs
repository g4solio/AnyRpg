namespace MyRpg.Tests;

public class FirstLevelSpellTests
{
    // The 49 spells of level 1 of the SRD 5.1, typed from its text: name, school, casting time, range, components,
    // duration, and the class lists the spell is on. A ritual says so in its school, concentration in its duration.
    // The casting time is the part before a comma, since a reaction goes on to say when.
    // The components are the letters: a material follows them in brackets.
    private static readonly object[][] Spells =
    [
        ["Alarm", "Abjuration (ritual)", "1 minute", "30 feet", "V, S, M", "8 hours", "Ranger, Wizard"],
        ["Animal Friendship", "Enchantment", "1 action", "30 feet", "V, S, M", "24 hours", "Bard, Druid, Ranger"],
        ["Bane", "Enchantment", "1 action", "30 feet", "V, S, M", "Concentration, up to 1 minute", "Bard, Cleric"],
        ["Bless", "Enchantment", "1 action", "30 feet", "V, S, M", "Concentration, up to 1 minute", "Cleric, Paladin"],
        ["Burning Hands", "Evocation", "1 action", "Self (15-foot cone)", "V, S", "Instantaneous", "Sorcerer, Wizard"],
        ["Charm Person", "Enchantment", "1 action", "30 feet", "V, S", "1 hour", "Bard, Druid, Sorcerer, Warlock, Wizard"],
        ["Color Spray", "Illusion", "1 action", "Self (15-foot cone)", "V, S, M", "1 round", "Sorcerer, Wizard"],
        ["Command", "Enchantment", "1 action", "60 feet", "V", "1 round", "Cleric, Paladin"],
        ["Comprehend Languages", "Divination (ritual)", "1 action", "Self", "V, S, M", "1 hour", "Bard, Sorcerer, Warlock, Wizard"],
        ["Create or Destroy Water", "Transmutation", "1 action", "30 feet", "V, S, M", "Instantaneous", "Cleric, Druid"],
        ["Cure Wounds", "Evocation", "1 action", "Touch", "V, S", "Instantaneous", "Bard, Cleric, Druid, Paladin, Ranger"],
        ["Detect Evil and Good", "Divination", "1 action", "Self", "V, S", "Concentration, up to 10 minutes", "Cleric, Paladin"],
        ["Detect Magic", "Divination (ritual)", "1 action", "Self", "V, S", "Concentration, up to 10 minutes",
            "Bard, Cleric, Druid, Paladin, Ranger, Sorcerer, Wizard"],
        ["Detect Poison and Disease", "Divination (ritual)", "1 action", "Self", "V, S, M", "Concentration, up to 10 minutes",
            "Cleric, Druid, Paladin, Ranger"],
        ["Disguise Self", "Illusion", "1 action", "Self", "V, S", "1 hour", "Bard, Sorcerer, Wizard"],
        ["Divine Favor", "Evocation", "1 bonus action", "Self", "V, S", "Concentration, up to 1 minute", "Paladin"],
        ["Entangle", "Conjuration", "1 action", "90 feet", "V, S", "Concentration, up to 1 minute", "Druid"],
        ["Expeditious Retreat", "Transmutation", "1 bonus action", "Self", "V, S", "Concentration, up to 10 minutes",
            "Sorcerer, Warlock, Wizard"],
        ["Faerie Fire", "Evocation", "1 action", "60 feet", "V", "Concentration, up to 1 minute", "Bard, Druid"],
        ["False Life", "Necromancy", "1 action", "Self", "V, S, M", "1 hour", "Sorcerer, Wizard"],
        ["Feather Fall", "Transmutation", "1 reaction", "60 feet", "V, M", "1 minute", "Bard, Sorcerer, Wizard"],
        ["Find Familiar", "Conjuration (ritual)", "1 hour", "10 feet", "V, S, M", "Instantaneous", "Wizard"],
        ["Floating Disk", "Conjuration (ritual)", "1 action", "30 feet", "V, S, M", "1 hour", "Wizard"],
        ["Fog Cloud", "Conjuration", "1 action", "120 feet", "V, S", "Concentration, up to 1 hour", "Druid, Ranger, Sorcerer, Wizard"],
        ["Goodberry", "Transmutation", "1 action", "Touch", "V, S, M", "Instantaneous", "Druid, Ranger"],
        ["Grease", "Conjuration", "1 action", "60 feet", "V, S, M", "1 minute", "Wizard"],
        ["Guiding Bolt", "Evocation", "1 action", "120 feet", "V, S", "1 round", "Cleric"],
        ["Healing Word", "Evocation", "1 bonus action", "60 feet", "V", "Instantaneous", "Bard, Cleric, Druid"],
        ["Hellish Rebuke", "Evocation", "1 reaction", "60 feet", "V, S", "Instantaneous", "Warlock"],
        ["Heroism", "Enchantment", "1 action", "Touch", "V, S", "Concentration, up to 1 minute", "Bard, Paladin"],
        ["Hideous Laughter", "Enchantment", "1 action", "30 feet", "V, S, M", "Concentration, up to 1 minute", "Bard, Wizard"],
        ["Hunter's Mark", "Divination", "1 bonus action", "90 feet", "V", "Concentration, up to 1 hour", "Ranger"],
        ["Identify", "Divination (ritual)", "1 minute", "Touch", "V, S, M", "Instantaneous", "Bard, Wizard"],
        ["Illusory Script", "Illusion (ritual)", "1 minute", "Touch", "S, M", "10 days", "Bard, Warlock, Wizard"],
        ["Inflict Wounds", "Necromancy", "1 action", "Touch", "V, S", "Instantaneous", "Cleric"],
        ["Jump", "Transmutation", "1 action", "Touch", "V, S, M", "1 minute", "Druid, Ranger, Sorcerer, Wizard"],
        ["Longstrider", "Transmutation", "1 action", "Touch", "V, S, M", "1 hour", "Bard, Druid, Ranger, Wizard"],
        ["Mage Armor", "Abjuration", "1 action", "Touch", "V, S, M", "8 hours", "Sorcerer, Wizard"],
        ["Magic Missile", "Evocation", "1 action", "120 feet", "V, S", "Instantaneous", "Sorcerer, Wizard"],
        ["Protection from Evil and Good", "Abjuration", "1 action", "Touch", "V, S, M", "Concentration, up to 10 minutes",
            "Cleric, Paladin, Warlock, Wizard"],
        ["Purify Food and Drink", "Transmutation (ritual)", "1 action", "10 feet", "V, S", "Instantaneous", "Cleric, Druid, Paladin"],
        ["Sanctuary", "Abjuration", "1 bonus action", "30 feet", "V, S, M", "1 minute", "Cleric"],
        ["Shield", "Abjuration", "1 reaction", "Self", "V, S", "1 round", "Sorcerer, Wizard"],
        ["Shield of Faith", "Abjuration", "1 bonus action", "60 feet", "V, S, M", "Concentration, up to 10 minutes", "Cleric, Paladin"],
        ["Silent Image", "Illusion", "1 action", "60 feet", "V, S, M", "Concentration, up to 10 minutes", "Bard, Sorcerer, Wizard"],
        ["Sleep", "Enchantment", "1 action", "90 feet", "V, S, M", "1 minute", "Bard, Sorcerer, Wizard"],
        ["Speak with Animals", "Divination (ritual)", "1 action", "Self", "V, S", "10 minutes", "Bard, Druid, Ranger"],
        ["Thunderwave", "Evocation", "1 action", "Self (15-foot cube)", "V, S", "Instantaneous", "Bard, Druid, Sorcerer, Wizard"],
        ["Unseen Servant", "Conjuration (ritual)", "1 action", "60 feet", "V, S, M", "1 hour", "Bard, Warlock, Wizard"],
    ];

    private static readonly string[] Abilities = ["Strength", "Dexterity", "Constitution", "Intelligence", "Wisdom", "Charisma"];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    [TestCaseSource(nameof(Spells))]
    public void Facts(string spell, string school, string castingTime, string range, string components, string duration,
        string classes)
    {
        var layer = _rules.Layer(LayerOf(spell));
        var about = layer.About;

        about.Keys.Should().Equal(["Level", "School", "Casting Time", "Range", "Components", "Duration"],
            "the level comes first, so that a sheet with spells of several levels tells which slot each one takes");
        about["Level"].Should().Be("1");
        about["School"].Should().Be(school);
        about["Casting Time"].Split(", ")[0].Should().Be(castingTime);
        about["Range"].Should().Be(range);
        about["Components"].Split(" (")[0].Should().Be(components);
        about["Duration"].Should().Be(duration);
        layer.Groups.Should().Equal(classes.Split(", ").Select(className => $"1st-Level {className} Spell"));
        layer.Features.Select(feature => feature.Name).Should().Equal(spell);
    }

    [Test]
    public void TheGroupsHoldTheSpellsOfTheTableAndNoOther()
    {
        var groups = new[] { "Bard", "Cleric", "Druid", "Paladin", "Ranger", "Sorcerer", "Warlock", "Wizard" }
            .Select(className => $"1st-Level {className} Spell").ToList();
        var choice = new Choice("Spells", [new Way(_ => 1, groups)], "any class");

        _rules.Options(choice).Select(spell => spell.Name).Should()
            .BeEquivalentTo(Spells.Select(row => LayerOf((string)row[0])));
    }

    // The class lists of the table, as the choice of each class offers them, at the level it starts to cast.
    [TestCase("Bard", 1, 20)]
    [TestCase("Cleric", 1, 15)]
    [TestCase("Druid", 1, 16)]
    [TestCase("Paladin", 2, 11)]
    [TestCase("Ranger", 2, 11)]
    [TestCase("Sorcerer", 1, 17)]
    [TestCase("Warlock", 1, 7)]
    [TestCase("Wizard", 1, 27)]
    public void ClassList(string className, int level, int count)
    {
        var listed = Spells.Where(row => ((string)row[6]).Split(", ").Contains(className))
            .Select(row => LayerOf((string)row[0])).ToList();

        var offered = _rules.Options(Caster(className, level).ChoiceNamed("Spells")).Select(spell => spell.Name);

        offered.Should().BeEquivalentTo(listed);
        listed.Should().HaveCount(count, "the SRD lists that many of level 1 for the class");
    }

    // With 16 in every ability: the spells a class knows from its table, or its modifier 3 and its level (or half of it).
    [TestCase("Bard", 1, 4, 8, 14)]
    [TestCase("Cleric", 1, 4, 8, 13)]
    [TestCase("Druid", 1, 4, 8, 13)]
    [TestCase("Paladin", 2, 4, 5, 8)]
    [TestCase("Ranger", 2, 2, 4, 6)]
    [TestCase("Sorcerer", 1, 2, 6, 11)]
    [TestCase("Warlock", 1, 2, 6, 10)]
    [TestCase("Wizard", 1, 4, 8, 13)]
    public void HowManyToPick(string className, int firstLevel, int first, int fifth, int tenth)
    {
        SpellsAsked(className, firstLevel).Should().Be(first);
        SpellsAsked(className, 5).Should().Be(fifth);
        SpellsAsked(className, 10).Should().Be(tenth);
    }

    [TestCase("Paladin")]
    [TestCase("Ranger")]
    public void HalfCastersPickFromLevelTwo(string className)
    {
        Caster(className, 1).Choices.Should().NotContain(choice => choice.Name == "Spells", "it casts from level 2");

        Caster(className, 2).ChoiceNamed("Spells").Source.Should().Be($"{className} 2");
    }

    [Test]
    public void ShieldSpellIsNotTheShieldYouHold()
    {
        var wizard = Caster("Wizard", 1);
        wizard.Choose(wizard.ChoiceNamed("Spells"), Layers("Shield Spell", "Mage Armor", "Magic Missile", "Sleep"));
        wizard.Add(_rules.Layer("Shield"));

        wizard.Sheet["WieldingShield"].Should().Be(1, "the layer Shield is still the shield in your hand");
        wizard.Sheet["AC"].Should().Be(15, "10, 3 Dexterity and 2 for the shield; the spell is only known");
        wizard.Sheet.Features.Single(feature => feature.Name == "Shield").Source.Should().Be("Shield Spell");
    }

    // Spells that come with a subclass or a boon: always prepared, or known, and not counted among the picks.
    [TestCase("Cleric", 1, "Divine Domain", "Life Domain", new[] { "Bless", "Cure Wounds" })]
    [TestCase("Paladin", 3, "Sacred Oath", "Oath of Devotion", new[] { "Protection from Evil and Good", "Sanctuary" })]
    [TestCase("Warlock", 3, "Pact Boon", "Pact of the Chain", new[] { "Find Familiar" })]
    public void SpellsComeWith(string className, int level, string choice, string pick, string[] spells)
    {
        var caster = Caster(className, level);
        var asked = SpellsAsked(className, level);

        caster.Choose(caster.ChoiceNamed(choice), _rules.Layer(pick));

        caster.FeatureNames().Where(spells.Contains).Should().Equal(spells, "each comes once, and nobody picked it");
        caster.Choices.SelectMany(caster.Picks).Select(picked => picked.Name).Should().NotContain(spells);
        caster.PicksAsked(caster.ChoiceNamed("Spells")).Should().Be(asked, "they are not counted");
    }

    // The Fiend adds two spells to the warlock spell list, for its warlock only.
    [Test]
    public void FiendAddsToTheWarlockSpellList()
    {
        var warlock = Caster("Warlock", 1);
        _rules.Options(warlock.ChoiceNamed("Spells")).Should().HaveCount(7);
        warlock.Invoking(w => w.Choose(w.ChoiceNamed("Spells"), Layers("Burning Hands", "Command")))
            .Should().Throw<ArgumentException>().WithMessage("Warlock 1 does not offer 'Burning Hands' for Spells.");

        warlock.Choose(warlock.ChoiceNamed("Otherworldly Patron"), _rules.Layer("The Fiend"));

        _rules.Options(warlock.ChoiceNamed("Spells")).Select(spell => spell.Name)
            .Should().HaveCount(9).And.Contain(["Burning Hands", "Command"]);
        warlock.Choose(warlock.ChoiceNamed("Spells"), Layers("Burning Hands", "Command"));
        warlock.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
    }

    [Test]
    public void SpellOfTheDomainIsNotPickedAgain()
    {
        var cleric = Caster("Cleric", 1);
        cleric.Choose(cleric.ChoiceNamed("Divine Domain"), _rules.Layer("Life Domain"));
        var spells = cleric.ChoiceNamed("Spells");

        cleric.Invoking(c => c.Choose(spells, Layers("Bless", "Guiding Bolt", "Healing Word", "Sanctuary")))
            .Should().Throw<ArgumentException>().WithMessage("'Bless' already comes with Life Domain with Cleric 1.");

        cleric.Choose(spells, Layers("Bane", "Guiding Bolt", "Healing Word", "Sanctuary"));
        cleric.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
    }

    [Test]
    public void SpellPickedBeforeTheDomainIsAskedAgain()
    {
        var cleric = Caster("Cleric", 1);
        cleric.Choose(cleric.ChoiceNamed("Spells"), Layers("Bless", "Guiding Bolt", "Healing Word", "Sanctuary"));

        cleric.Choose(cleric.ChoiceNamed("Divine Domain"), _rules.Layer("Life Domain"));

        cleric.OpenChoices.Should().Contain(choice => choice.Name == "Spells", "the domain brings Bless, and the cleric can prepare another");
        cleric.FeatureNames().Where(name => name == "Bless").Should().ContainSingle("the pick stays until the player answers again");

        // Saved so, the character loads all the same, with the choice still open.
        var copy = CharacterFile.Read(CharacterFile.Write(cleric), _rules);
        copy.OpenChoices.Should().Contain(choice => choice.Name == "Spells");
        copy.Picks(copy.ChoiceNamed("Spells")).Select(spell => spell.Name).Should().Contain("Bless");
    }

    [Test]
    public void SpellPickedBeforeTheOathIsAskedAgain()
    {
        var paladin = Caster("Paladin", 2);
        paladin.Choose(paladin.ChoiceNamed("Spells"), Layers("Protection from Evil and Good", "Bless", "Command", "Heroism"));
        paladin.Add(_rules.Layer("Paladin 3"));

        paladin.Choose(paladin.ChoiceNamed("Sacred Oath"), _rules.Layer("Oath of Devotion"));

        paladin.OpenChoices.Select(choice => $"{choice.Name} of {choice.Source}").Should().Contain("Spells of Paladin 2");
    }

    [Test]
    public void SpellTakenForOneClassIsRefusedForAnother()
    {
        var character = Caster("Wizard", 1).WithLevels(_rules, "Sorcerer", 1);
        character.Choose(SpellsOf(character, "Wizard 1"), Layers("Magic Missile", "Shield Spell", "Sleep", "Detect Magic"));
        var sorcerer = SpellsOf(character, "Sorcerer 1");

        character.Invoking(c => c.Choose(sorcerer, Layers("Magic Missile", "Burning Hands")))
            .Should().Throw<ArgumentException>().WithMessage("'Magic Missile' is already picked for Spells of Wizard 1.");

        character.Choose(sorcerer, Layers("Burning Hands", "Thunderwave"));
        character.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
    }

    [Test]
    public void ClericWhoPreparesMoreThanTheListHoldsKeepsTheChoiceOpen()
    {
        var cleric = Caster("Cleric", 20);
        cleric.Set("Wisdom", 20);
        var spells = cleric.ChoiceNamed("Spells");
        var everyOne = _rules.Options(spells).ToArray();

        cleric.PicksAsked(spells).Should().Be(25, "5 Wisdom and 20 levels");
        everyOne.Should().HaveCount(15);
        cleric.Invoking(c => c.Choose(spells, everyOne))
            .Should().Throw<ArgumentException>().WithMessage("Cleric 1 asks for 25 Spells, not 15.");

        // A saved character keeps them, as an answer that does not fit: the choice is open until the higher levels exist.
        cleric.Restore(spells, everyOne);
        var copy = CharacterFile.Read(CharacterFile.Write(cleric), _rules);

        copy.OpenChoices.Should().Contain(choice => choice.Name == "Spells");
        copy.FeatureNames().Should().Contain(everyOne.Select(spell => spell.Name));
    }

    [Test]
    public void SavedCasterIsReadBackWithItsSpells()
    {
        var wizard = Caster("Wizard", 5);
        wizard.Choose(wizard.ChoiceNamed("Cantrips"), Layers("Fire Bolt", "Light", "Mage Hand", "Message"));
        var prepared = Layers("Alarm", "Detect Magic", "Find Familiar", "Identify", "Mage Armor", "Magic Missile",
            "Shield Spell", "Sleep");
        wizard.Choose(wizard.ChoiceNamed("Spells"), prepared);

        var text = CharacterFile.Write(wizard);
        var copy = CharacterFile.Read(text, _rules);

        copy.Picks(copy.ChoiceNamed("Spells")).Should().Equal(prepared);
        copy.OpenChoices.Should().NotContain(choice => choice.Name == "Spells");
        CharacterFile.Write(copy).Should().Be(text);
    }

    // The shield a character holds is the layer Shield, so the spell's layer has another name.
    private static string LayerOf(string spell) => spell == "Shield" ? "Shield Spell" : spell;

    private Character Caster(string className, int level)
    {
        var caster = new Character(_rules.Layer("Base")).WithFirstClass(_rules, className).WithLevels(_rules, className, level);
        foreach (var ability in Abilities)
            caster.Set(ability, 16);

        return caster;
    }

    private int SpellsAsked(string className, int level)
    {
        var caster = Caster(className, level);
        return caster.PicksAsked(caster.ChoiceNamed("Spells"));
    }

    private static Choice SpellsOf(Character character, string level) =>
        character.Choices.Single(choice => choice.Name == "Spells" && choice.Source == level);

    private Layer[] Layers(params string[] names) => names.Select(_rules.Layer).ToArray();
}
