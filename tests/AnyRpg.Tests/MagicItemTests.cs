namespace AnyRpg.Tests;

/// <summary>The magic items of the SRD 5.1 in equipment/magic-items.yml, and what each one does to a sheet.</summary>
public class MagicItemTests
{
    // Every item of the file, as the SRD 5.1 heads it: type, rarity, and who can attune to it. "-": no attunement.
    public static readonly Item[] Table =
    [
        new("Amulet of Health", "Wondrous item", "Rare", "Required"),
        new("Armor +1", "Armor (light, medium or heavy)", "Rare", "-"),
        new("Armor +2", "Armor (light, medium or heavy)", "Very rare", "-"),
        new("Armor +3", "Armor (light, medium or heavy)", "Legendary", "-"),
        new("Armor of Vulnerability", "Armor (plate)", "Rare", "Required"),
        new("Bag of Holding", "Wondrous item", "Uncommon", "-"),
        new("Belt of Dwarvenkind", "Wondrous item", "Rare", "Required"),
        new("Belt of Hill Giant Strength", "Wondrous item", "Rare", "Required"),
        new("Belt of Stone Giant Strength", "Wondrous item", "Very rare", "Required"),
        new("Belt of Frost Giant Strength", "Wondrous item", "Very rare", "Required"),
        new("Belt of Fire Giant Strength", "Wondrous item", "Very rare", "Required"),
        new("Belt of Cloud Giant Strength", "Wondrous item", "Legendary", "Required"),
        new("Belt of Storm Giant Strength", "Wondrous item", "Legendary", "Required"),
        new("Berserker Axe", "Weapon (any axe)", "Rare", "Required"),
        new("Boots of Speed", "Wondrous item", "Rare", "Required"),
        new("Boots of Striding and Springing", "Wondrous item", "Uncommon", "Required"),
        new("Bracers of Defense", "Wondrous item", "Rare", "Required"),
        new("Cloak of Protection", "Wondrous item", "Uncommon", "Required"),
        new("Deck of Many Things Euryale", "Wondrous item", "Legendary", "-"),
        new("Deck of Many Things Idiot", "Wondrous item", "Legendary", "-"),
        new("Deck of Many Things Star", "Wondrous item", "Legendary", "-"),
        new("Deck of Many Things Throne", "Wondrous item", "Legendary", "-"),
        new("Defender", "Weapon (any sword)", "Legendary", "Required"),
        new("Flame Tongue", "Weapon (any sword)", "Rare", "Required"),
        new("Gauntlets of Ogre Power", "Wondrous item", "Uncommon", "Required"),
        new("Goggles of Night", "Wondrous item", "Uncommon", "-"),
        new("Headband of Intellect", "Wondrous item", "Uncommon", "Required"),
        new("Holy Avenger", "Weapon (any sword)", "Legendary", "By a paladin"),
        new("Ioun Stone of Agility", "Wondrous item", "Very rare", "Required"),
        new("Ioun Stone of Fortitude", "Wondrous item", "Very rare", "Required"),
        new("Ioun Stone of Insight", "Wondrous item", "Very rare", "Required"),
        new("Ioun Stone of Intellect", "Wondrous item", "Very rare", "Required"),
        new("Ioun Stone of Leadership", "Wondrous item", "Very rare", "Required"),
        new("Ioun Stone of Mastery", "Wondrous item", "Legendary", "Required"),
        new("Ioun Stone of Protection", "Wondrous item", "Rare", "Required"),
        new("Ioun Stone of Strength", "Wondrous item", "Very rare", "Required"),
        new("Manual of Bodily Health", "Wondrous item", "Very rare", "-"),
        new("Manual of Gainful Exercise", "Wondrous item", "Very rare", "-"),
        new("Manual of Quickness of Action", "Wondrous item", "Very rare", "-"),
        new("Mithral Armor", "Armor (medium or heavy, but not hide)", "Uncommon", "-"),
        new("Potion of Hill Giant Strength", "Potion", "Uncommon", "-"),
        new("Potion of Stone Giant Strength", "Potion", "Rare", "-"),
        new("Potion of Frost Giant Strength", "Potion", "Rare", "-"),
        new("Potion of Fire Giant Strength", "Potion", "Rare", "-"),
        new("Potion of Cloud Giant Strength", "Potion", "Very rare", "-"),
        new("Potion of Storm Giant Strength", "Potion", "Legendary", "-"),
        new("Potion of Speed", "Potion", "Very rare", "-"),
        new("Ring of Protection", "Ring", "Rare", "Required"),
        new("Ring of Three Wishes", "Ring", "Legendary", "-"),
        new("Robe of the Archmagi", "Wondrous item", "Legendary", "By a sorcerer, a warlock or a wizard"),
        new("Shield +1", "Armor (shield)", "Uncommon", "-"),
        new("Shield +2", "Armor (shield)", "Rare", "-"),
        new("Shield +3", "Armor (shield)", "Very rare", "-"),
        new("Staff of Power", "Staff", "Very rare", "By a sorcerer, a warlock or a wizard"),
        new("Stone of Good Luck", "Wondrous item", "Uncommon", "Required"),
        new("Tome of Clear Thought", "Wondrous item", "Very rare", "-"),
        new("Tome of Leadership and Influence", "Wondrous item", "Very rare", "-"),
        new("Tome of Understanding", "Wondrous item", "Very rare", "-"),
        new("Vorpal Sword", "Weapon (any sword that deals slashing damage)", "Legendary", "Required"),
        new("Wand of Magic Missiles", "Wand", "Uncommon", "-"),
        new("Wand of the War Mage +1", "Wand", "Uncommon", "By a spellcaster"),
        new("Wand of the War Mage +2", "Wand", "Rare", "By a spellcaster"),
        new("Wand of the War Mage +3", "Wand", "Very rare", "By a spellcaster"),
        new("Weapon +1", "Weapon (any)", "Uncommon", "-"),
        new("Weapon +2", "Weapon (any)", "Rare", "-"),
        new("Weapon +3", "Weapon (any)", "Very rare", "-"),
    ];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // An item that needs attunement says so, and brings what counts it. A character attunes to one copy of it at most,
    // so it does not stack.
    [TestCaseSource(nameof(Table))]
    public void ItemIsWrittenAsTheSrdSays(Item item)
    {
        var layer = _rules.Layer(item.Name);

        layer.About["Type"].Should().Be(item.Type);
        layer.About["Rarity"].Should().Be(item.Rarity);
        layer.Brings.Select(brought => brought.Name).Contains("Attunement").Should().Be(item.NeedsAttunement);
        if (item.NeedsAttunement)
        {
            layer.About["Attunement"].Should().Be(item.Attunement);
            layer.Stacks.Should().BeFalse();
        }
        else
            layer.About.Should().NotContainKey("Attunement");
    }

    // A layer of the file with a rarity is an item of the table, in its order. The others are what the items share or pick.
    [Test]
    public void TheFileHoldsTheItemsOfTheTable()
    {
        var file = Path.Combine(TestContext.CurrentContext.TestDirectory, "rules", "dnd5e", "equipment", "magic-items.yml");
        var layers = File.ReadLines(file).Where(line => line.StartsWith("name: ")).Select(line => _rules.Layer(line["name: ".Length..]));

        layers.Where(layer => layer.About.ContainsKey("Rarity")).Select(layer => layer.Name).Should().Equal(Table.Select(item => item.Name));
    }

    [Test]
    public void FourthAttunedItemFailsTheCheckOnce()
    {
        var character = Plain().With(_rules, "Ring of Protection").With(_rules, "Cloak of Protection").With(_rules, "Amulet of Health");

        character.Sheet["Attunements"].Should().Be(3);
        character.FailedChecks().Should().BeEmpty();

        character.Add(_rules.Layer("Bracers of Defense"));

        character.Sheet["Attunements"].Should().Be(4);
        character.FailedChecks().Should().Equal("Attunement: No more than three attuned items");
        character.Sheet.Explain("Attunements").Select(step => step.Source).Should().Equal(
            "Ring of Protection: Attunement", "Cloak of Protection: Attunement",
            "Amulet of Health: Attunement", "Bracers of Defense: Attunement");
    }

    [Test]
    public void ItemWithoutAttunementCountsNothing()
    {
        var character = Plain().With(_rules, "Goggles of Night").With(_rules, "Bag of Holding");

        character.Sheet.Defines("Attunements").Should().BeFalse();
    }

    [Test]
    public void SecondCopyOfAnAttunedItemIsRefused()
    {
        var character = Plain().With(_rules, "Ring of Protection");

        character.Invoking(c => c.Add(_rules.Layer("Ring of Protection")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Ring of Protection' is already on the character, and it does not stack.");
    }

    // Constitution 2 more, up to 20. Who is no dwarf also gets what a dwarf has: darkvision, Dwarvish, and the resilience to poison.
    [Test]
    public void BeltOfDwarvenkindOnAHuman()
    {
        var human = Plain().With(_rules, "Human");
        human.Set("Constitution", 18);

        human.With(_rules, "Belt of Dwarvenkind");

        human.Sheet["Constitution"].Should().Be(20, "18, 1 from the race, and 1 of the belt's 2: no more than 20");
        human.Sheet["Darkvision"].Should().Be(60);
        human.FeatureNames().Should().Contain(["Belt of Dwarvenkind", "Dwarven Resilience", "Dwarvish"]);
        human.FailedChecks().Should().BeEmpty();
    }

    // A dwarf has the extras already: the sheet lists its resilience to poison once, as its race gives it.
    [Test]
    public void BeltOfDwarvenkindOnADwarf()
    {
        var dwarf = Plain().With(_rules, "Dwarf");
        dwarf.Set("Constitution", 16);

        dwarf.With(_rules, "Belt of Dwarvenkind");

        dwarf.Sheet["Constitution"].Should().Be(20, "16, 2 from the race and 2 from the belt");
        dwarf.Sheet["Darkvision"].Should().Be(60);
        dwarf.Sheet.Features.Where(feature => feature.Name == "Dwarven Resilience").Select(feature => feature.Source)
            .Should().Equal("Dwarf");
        dwarf.FeatureNames().Should().ContainSingle(name => name == "Dwarvish");
    }

    // The score of the giant, unless the character's is higher. Above 20 the highest Strength is raised too,
    // so the check of the base rules holds. The highest an improvement takes Strength to stays 20.
    [TestCase("Belt of Hill Giant Strength", 21)]
    [TestCase("Belt of Stone Giant Strength", 23)]
    [TestCase("Belt of Frost Giant Strength", 23)]
    [TestCase("Belt of Fire Giant Strength", 25)]
    [TestCase("Belt of Cloud Giant Strength", 27)]
    [TestCase("Belt of Storm Giant Strength", 29)]
    [TestCase("Potion of Hill Giant Strength", 21)]
    [TestCase("Potion of Stone Giant Strength", 23)]
    [TestCase("Potion of Frost Giant Strength", 23)]
    [TestCase("Potion of Fire Giant Strength", 25)]
    [TestCase("Potion of Cloud Giant Strength", 27)]
    [TestCase("Potion of Storm Giant Strength", 29)]
    public void GiantStrength(string item, int strength)
    {
        var character = Plain().With(_rules, item);

        character.Sheet["Strength"].Should().Be(strength);
        character.Sheet["StrengthMod"].Should().Be((strength - 10) / 2);
        character.Sheet["StrengthImprovementMaximum"].Should().Be(20);
        character.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void GiantStrengthDoesNothingToWhoIsStronger()
    {
        var barbarian = TestCharacters.Dnd5e("Barbarian", 20);
        barbarian.Set("Strength", 20);

        barbarian.With(_rules, "Belt of Hill Giant Strength");

        barbarian.Sheet["Strength"].Should().Be(24, "20, and 4 from Primal Champion");
        barbarian.Sheet["StrengthMaximum"].Should().Be(24);
        barbarian.FailedChecks().Should().BeEmpty();
    }

    // The score is 19 while the item is worn, unless it is higher already.
    [TestCase("Gauntlets of Ogre Power", "Strength")]
    [TestCase("Amulet of Health", "Constitution")]
    [TestCase("Headband of Intellect", "Intelligence")]
    public void ScoreOf19(string item, string score)
    {
        var low = Plain().With(_rules, item);
        low.Sheet[score].Should().Be(19);

        var high = Plain().With(_rules, item);
        high.Set(score, 20);
        high.Sheet[score].Should().Be(20);
    }

    // A manual or a tome raises a score, its highest and the highest an improvement takes it to by 2, for good.
    // A second copy does it again.
    [TestCase("Manual of Bodily Health", "Constitution")]
    [TestCase("Manual of Gainful Exercise", "Strength")]
    [TestCase("Manual of Quickness of Action", "Dexterity")]
    [TestCase("Tome of Clear Thought", "Intelligence")]
    [TestCase("Tome of Leadership and Influence", "Charisma")]
    [TestCase("Tome of Understanding", "Wisdom")]
    public void ManualRaisesTheScoreAndItsHighest(string manual, string score)
    {
        var character = Plain();
        character.Set(score, 20);

        character.With(_rules, manual);
        character.Sheet[score].Should().Be(22);
        character.Sheet[$"{score}Maximum"].Should().Be(22);
        character.Sheet[$"{score}ImprovementMaximum"].Should().Be(22);

        character.With(_rules, manual);
        character.Sheet[score].Should().Be(24);
        character.Sheet[$"{score}Maximum"].Should().Be(24);
        character.Sheet[$"{score}ImprovementMaximum"].Should().Be(24);
        character.FailedChecks().Should().BeEmpty();
    }

    // Two improvements raise a score of 19 to 20 alone. A manual or a tome read after them adds its 2 on top:
    // it goes up to the highest of the score, so it comes after them. A belt of giant strength sets the score of its giant.
    [TestCase("Manual of Bodily Health", "Constitution", 22)]
    [TestCase("Manual of Gainful Exercise", "Strength", 22)]
    [TestCase("Manual of Quickness of Action", "Dexterity", 22)]
    [TestCase("Tome of Clear Thought", "Intelligence", 22)]
    [TestCase("Tome of Leadership and Influence", "Charisma", 22)]
    [TestCase("Tome of Understanding", "Wisdom", 22)]
    [TestCase("Belt of Hill Giant Strength", "Strength", 21)]
    public void ItemAfterTwoImprovements(string item, string score, int raised)
    {
        var character = Plain().With(_rules, $"{score} +1").With(_rules, $"{score} +1").With(_rules, item);
        character.Set(score, 19);

        character.Sheet[score].Should().Be(raised);
        character.FailedChecks().Should().BeEmpty();
    }

    // The manual raises the highest an improvement takes Strength to, so the order does not matter:
    // from 18, the manual then Strength +1 make 20 then 21, and Strength +1 then the manual 19 then 21.
    [TestCase("Manual of Gainful Exercise", "Strength +1", 20)]
    [TestCase("Strength +1", "Manual of Gainful Exercise", 19)]
    public void ImprovementAndAManualInEitherOrder(string first, string second, int between)
    {
        var character = Plain().With(_rules, first);
        character.Set("Strength", 18);
        character.Sheet["Strength"].Should().Be(between);

        character.With(_rules, second);
        character.Sheet["Strength"].Should().Be(21);
        character.FailedChecks().Should().BeEmpty();
    }

    // An improvement stops at 20, and at 2 more for each manual: from 18, three improvements make 20 without a manual,
    // 22 after one and 24 after two. Each time the third adds nothing.
    [TestCase(20)]
    [TestCase(22, "Manual of Gainful Exercise")]
    [TestCase(24, "Manual of Gainful Exercise", "Manual of Gainful Exercise")]
    public void ImprovementsAfterManuals(int strength, params string[] manuals)
    {
        var character = Plain();
        character.Set("Strength", 18);
        foreach (var manual in manuals)
            character.With(_rules, manual);

        character.With(_rules, "Strength +1").With(_rules, "Strength +1").With(_rules, "Strength +1");

        character.Sheet["Strength"].Should().Be(strength);
        character.Sheet["StrengthImprovementMaximum"].Should().Be(strength);
        character.FailedChecks().Should().BeEmpty();
    }

    // Like a belt of giant strength, the Star raises the highest Strength, not the highest an improvement takes it to.
    // From 19 the Star makes 21, and Strength +1 after it adds nothing and takes nothing away.
    [Test]
    public void ImprovementAfterTheStarAddsNothing()
    {
        var character = Plain().With(_rules, "Deck of Many Things Star").With(_rules, "Strength +1");
        character.Set("Strength", 19);

        character.Choose(character.ChoiceNamed("Score"), _rules.Layer("Star on Strength"));

        character.Sheet["Strength"].Should().Be(21);
        character.Sheet["StrengthMaximum"].Should().Be(22);
        character.Sheet["StrengthImprovementMaximum"].Should().Be(20);
        character.FailedChecks().Should().BeEmpty();
    }

    // The cap of an improvement reads the whole sheet, so one taken before a manual has the manual's 2 already.
    // It shows only with the Star drawn before the improvement: from 18, the Star makes 20, Strength +1 21 where the rules keep 20,
    // and the manual 23 where the rules give 22. The D&D README lists it with what is not modelled yet.
    [Test]
    public void ImprovementBetweenTheStarAndAManual()
    {
        var character = Plain()
            .With(_rules, "Deck of Many Things Star").With(_rules, "Strength +1").With(_rules, "Manual of Gainful Exercise");
        character.Set("Strength", 18);

        character.Choose(character.ChoiceNamed("Score"), _rules.Layer("Star on Strength"));

        character.Sheet["Strength"].Should().Be(23);
    }

    // The Star of the deck raises a score the player picks by 2, past 20 but not past 24, and the highest it can go with it.
    [TestCase(19, 21, 22)]
    [TestCase(20, 22, 22)]
    public void StarRaisesAScoreOfThePlayersChoice(int strength, int raised, int maximum)
    {
        var character = Plain().With(_rules, "Deck of Many Things Star");
        character.Set("Strength", strength);

        character.Choose(character.ChoiceNamed("Score"), _rules.Layer("Star on Strength"));

        character.Sheet["Strength"].Should().Be(raised);
        character.Sheet["StrengthMaximum"].Should().Be(maximum);
        character.FailedChecks().Should().BeEmpty();
    }

    // Primal Champion gives 23 or 24: the Star adds what fits under 24.
    [TestCase(19, 24)]
    [TestCase(20, 24)]
    public void StarOnABarbarianOf20(int strength, int raised)
    {
        var barbarian = TestCharacters.Dnd5e("Barbarian", 20).With(_rules, "Deck of Many Things Star");
        barbarian.Set("Strength", strength);

        barbarian.Choose(barbarian.ChoiceNamed("Score"), _rules.Layer("Star on Strength"));

        barbarian.Sheet["Strength"].Should().Be(raised);
        barbarian.Sheet["StrengthMaximum"].Should().Be(24);
        barbarian.FailedChecks().Should().BeEmpty();
    }

    // A card drawn goes back to the deck, so the Star can come up again. Each draw asks for its score, the same one or another.
    [Test]
    public void StarDrawnTwice()
    {
        var character = Plain().With(_rules, "Deck of Many Things Star").With(_rules, "Deck of Many Things Star");
        character.Set("Strength", 20);
        var draws = character.Choices.Where(choice => choice.Name == "Score").ToList();

        character.Choose(draws[0], _rules.Layer("Star on Strength"));
        character.Choose(draws[1], _rules.Layer("Star on Dexterity"));
        (character.Sheet["Strength"], character.Sheet["Dexterity"]).Should().Be((22, 12));

        character.Choose(draws[1], _rules.Layer("Star on Strength"));
        (character.Sheet["Strength"], character.Sheet["Dexterity"]).Should().Be((24, 10));
        character.Sheet["StrengthMaximum"].Should().Be(24);
        character.FailedChecks().Should().BeEmpty();
        character.OpenChoices.Where(choice => choice.Name == "Score").Should().BeEmpty();
    }

    // Euryale's curse takes 2 from every saving throw.
    [Test]
    public void EuryaleTakes2FromEverySave()
    {
        var character = Plain();
        var before = character.Sheet;

        character.With(_rules, "Deck of Many Things Euryale");

        foreach (var save in Saves)
            character.Sheet[save].Should().Be(before[save] - 2, save);
    }

    // The Throne gives expertise in Persuasion: the proficiency bonus counts twice. Its keep is in words.
    [Test]
    public void ThroneGivesExpertiseInPersuasion()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.Set("Charisma", 10);

        fighter.With(_rules, "Deck of Many Things Throne");

        fighter.Sheet["Persuasion"].Should().Be(4, "2 for the proficiency bonus, twice");
        fighter.FeatureNames().Should().Contain("Throne");
    }

    // The Idiot takes 1d4 + 1 from Intelligence, which the player picks as rolled, but leaves at least 1.
    [TestCase(10, "Idiot Loss of 2", 8)]
    [TestCase(10, "Idiot Loss of 5", 5)]
    [TestCase(4, "Idiot Loss of 5", 1)]
    public void IdiotLowersIntelligence(int intelligence, string loss, int lowered)
    {
        var character = Plain().With(_rules, "Deck of Many Things Idiot");
        character.Set("Intelligence", intelligence);

        character.Choose(character.ChoiceNamed("Intelligence Lost"), _rules.Layer(loss));

        character.Sheet["Intelligence"].Should().Be(lowered);
        character.FailedChecks().Should().BeEmpty();
    }

    // Like the Star, the Idiot can come up again, and each draw asks for its own roll.
    [Test]
    public void IdiotDrawnTwice()
    {
        var character = Plain().With(_rules, "Deck of Many Things Idiot").With(_rules, "Deck of Many Things Idiot");
        var draws = character.Choices.Where(choice => choice.Name == "Intelligence Lost").ToList();

        character.Choose(draws[0], _rules.Layer("Idiot Loss of 2"));
        character.Choose(draws[1], _rules.Layer("Idiot Loss of 3"));

        character.Sheet["Intelligence"].Should().Be(5);
    }

    // The effect of haste for a minute: the potion brings Hasted, the speed doubled and 2 more AC.
    [Test]
    public void PotionOfSpeed()
    {
        var character = Plain().With(_rules, "Human").With(_rules, "Potion of Speed");

        character.Sheet["Speed"].Should().Be(60);
        character.Sheet["AC"].Should().Be(12, "10, and 2 from haste");
        character.Sheet.About["Potion of Speed"]["Duration"].Should().Be("1 minute");
        character.Sheet.Features.Select(feature => feature.Name).Should().Contain("Hasted");
    }

    // Haste from the potion and from the spell is one haste: the speed is doubled once.
    [Test]
    public void PotionOfSpeedAndTheSpellDoNotAddUp()
    {
        var character = Plain().With(_rules, "Human").With(_rules, "Potion of Speed").With(_rules, "Hasted");

        character.Sheet["Speed"].Should().Be(60);
        character.Sheet["AC"].Should().Be(12);
    }

    // Chain mail 16, Defense 1, the ring 1 and the cloak 1; each saving throw takes the ring's 1 and the cloak's 1.
    [Test]
    public void RingAndCloakOfProtectionAddUp()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.Choose(fighter.ChoiceNamed("Fighting Style"), _rules.Layer("Defense Fighting Style"));
        fighter.With(_rules, "Chain Mail");
        var before = fighter.Sheet;

        fighter.With(_rules, "Ring of Protection").With(_rules, "Cloak of Protection");

        fighter.Sheet["AC"].Should().Be(19);
        foreach (var save in Saves)
            fighter.Sheet[save].Should().Be(before[save] + 2, save);
    }

    [Test]
    public void BracersOfDefenseOnlyWithoutArmorAndShield()
    {
        var character = Plain().With(_rules, "Bracers of Defense");
        character.Set("Dexterity", 14);

        character.Sheet["AC"].Should().Be(14, "10 + 2 Dexterity + 2 bracers");

        character.Add(_rules.Layer("Shield"));
        character.Sheet["AC"].Should().Be(14, "12, and 2 from the shield in place of the bracers");

        character.Remove(_rules.Layer("Shield"));
        character.Add(_rules.Layer("Leather Armor"));
        character.Sheet["AC"].Should().Be(13, "leather 11 + 2 Dexterity, and nothing from the bracers");
    }

    // Every skill, initiative and saving throw takes 1, and so does passive Perception, which reads Perception.
    [Test]
    public void StoneOfGoodLuck()
    {
        var without = Plain().Sheet;
        var with = Plain().With(_rules, "Stone of Good Luck").Sheet;

        foreach (var check in Checks.Concat(TestCharacters.Skills).Concat(Saves).Append("Initiative")
                     .Concat(["PassivePerception", "PassiveInvestigation", "PassiveInsight"]))
            with[check].Should().Be(without[check] + 1, check);
    }

    // A check with a tool is an ability check too: Dexterity 10 (+0) and a proficiency bonus of 2, and 1 from the stone.
    [Test]
    public void StoneOfGoodLuckOnThievesTools()
    {
        var rogue = new Character(_rules.Layer("Base")).WithLevels(_rules, "Rogue", 1).With(_rules, "Thieves' Tools");
        rogue.Set("Dexterity", 10);
        rogue.DescriptionOf("Thieves' Tools").Should().Be("+2 to pick a lock or disarm a trap.");

        rogue.With(_rules, "Stone of Good Luck");

        rogue.Sheet["AbilityCheckBonus"].Should().Be(1);
        rogue.DescriptionOf("Thieves' Tools").Should().Be("+3 to pick a lock or disarm a trap.");
    }

    // The proficiency bonus takes 1, and so does everything that reads it.
    [Test]
    public void IounStoneOfMastery()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.Set("Strength", 16);
        fighter.With(_rules, "Longsword").With(_rules, "Ioun Stone of Mastery");

        fighter.Sheet["Proficiency"].Should().Be(3);
        fighter.Sheet["StrengthSave"].Should().Be(6, "3 Strength + 3 proficiency");
        fighter.DescriptionOf("Longsword").Should().Be("+6 to hit, 1d8+3 slashing damage.");
    }

    [Test]
    public void IounStoneOfProtection()
    {
        var character = Plain().With(_rules, "Ioun Stone of Protection");

        character.Sheet["AC"].Should().Be(11);
    }

    // A stone of a score adds 2 to it, but not past 20.
    [TestCase("Ioun Stone of Agility", "Dexterity")]
    [TestCase("Ioun Stone of Fortitude", "Constitution")]
    [TestCase("Ioun Stone of Insight", "Wisdom")]
    [TestCase("Ioun Stone of Intellect", "Intelligence")]
    [TestCase("Ioun Stone of Leadership", "Charisma")]
    [TestCase("Ioun Stone of Strength", "Strength")]
    public void IounStoneRaisesAScoreBy2UpTo20(string stone, string score)
    {
        var low = Plain().With(_rules, stone);
        low.Set(score, 16);
        low.Sheet[score].Should().Be(18);

        var high = Plain().With(_rules, stone);
        high.Set(score, 19);
        high.Sheet[score].Should().Be(20);
        high.Sheet.Explain(score).Select(step => (step.Source, step.Operation, step.Amount, step.UpTo)).Last()
            .Should().Be((stone, Operation.Add, 2, 20));
        high.FailedChecks().Should().BeEmpty();
    }

    // Primal Champion takes Strength past 20: the stone adds nothing to it, and takes nothing away.
    [Test]
    public void IounStoneOfStrengthLeavesABarbarianOf20As24()
    {
        var barbarian = TestCharacters.Dnd5e("Barbarian", 20);
        barbarian.Set("Strength", 20);

        barbarian.With(_rules, "Ioun Stone of Strength");

        barbarian.Sheet["Strength"].Should().Be(24);
        barbarian.FailedChecks().Should().BeEmpty();
    }

    // The stone and the Star raise a score in the order the character got them. After the Star, the stone adds nothing past 20.
    [TestCase("Deck of Many Things Star", "Ioun Stone of Strength", 21)]
    [TestCase("Ioun Stone of Strength", "Deck of Many Things Star", 22)]
    public void IounStoneAndStarOnOneScore(string first, string second, int strength)
    {
        var character = Plain().With(_rules, first).With(_rules, second);
        character.Set("Strength", 19);

        character.Choose(character.ChoiceNamed("Score"), _rules.Layer("Star on Strength"));

        character.Sheet["Strength"].Should().Be(strength);
        character.FailedChecks().Should().BeEmpty();
    }

    // The Star and the improvements raise a score in the order the character got them. From 18, two improvements make 20, and the Star 22.
    // Drawn first, the Star makes 20, and the improvements add nothing past 20.
    [TestCase("Strength +1", "Strength +1", "Deck of Many Things Star", 22)]
    [TestCase("Deck of Many Things Star", "Strength +1", "Strength +1", 20)]
    public void StarAndImprovementsOnOneScore(string first, string second, string third, int strength)
    {
        var character = Plain().With(_rules, first).With(_rules, second).With(_rules, third);
        character.Set("Strength", 18);

        character.Choose(character.ChoiceNamed("Score"), _rules.Layer("Star on Strength"));

        character.Sheet["Strength"].Should().Be(strength);
        character.FailedChecks().Should().BeEmpty();
    }

    // The boots double the walking speed while their heels are clicked: then the player adds Boots of Speed Clicked.
    [TestCase("Human", 30)]
    [TestCase("Halfling", 25)]
    public void BootsOfSpeedDoubleTheSpeedWhileClicked(string race, int speed)
    {
        var character = Plain().With(_rules, race).With(_rules, "Boots of Speed");
        character.Sheet["Speed"].Should().Be(speed);

        character.With(_rules, "Boots of Speed Clicked");

        character.Sheet["Speed"].Should().Be(2 * speed);
        character.Sheet.Explain("Speed").Select(step => (step.Source, step.Operation, step.Amount)).Last()
            .Should().Be(("Boots of Speed Clicked", Operation.Times, 2));
        character.FailedChecks().Should().BeEmpty();
    }

    // Doubled after every other step: a monk's Unarmored Movement is doubled too, and a speed held at 0 stays 0.
    [Test]
    public void BootsOfSpeedDoubleWhatTheSpeedIsMadeOf()
    {
        var monk = TestCharacters.Dnd5e("Monk", 2).With(_rules, "Human").With(_rules, "Boots of Speed").With(_rules, "Boots of Speed Clicked");
        monk.Sheet["Speed"].Should().Be(80, "30, and 10 from Unarmored Movement, doubled");

        monk.With(_rules, "Grappled");
        monk.Sheet["Speed"].Should().Be(0);
    }

    [Test]
    public void BootsOfSpeedClickedWithoutTheBoots()
    {
        var character = Plain().With(_rules, "Human").With(_rules, "Boots of Speed Clicked");

        character.FailedChecks().Should().Equal("Boots of Speed Clicked: Requires Boots of Speed");
    }

    // Walking speed 30, unless it is faster already, and heavy armor does not slow the wearer.
    [TestCase("Halfling", null, 30)]
    [TestCase("Human", "Chain Mail", 30)]
    [TestCase("Elf", null, 30)]
    public void BootsOfStridingAndSpringing(string race, string? armor, int speed)
    {
        var character = Plain().With(_rules, race);
        if (armor != null)
            character.Add(_rules.Layer(armor));

        character.With(_rules, "Boots of Striding and Springing").Sheet["Speed"].Should().Be(speed);
    }

    [Test]
    public void BootsOfStridingLeaveAFasterMonkAsItIs()
    {
        var monk = TestCharacters.Dnd5e("Monk", 2).With(_rules, "Human");

        monk.With(_rules, "Boots of Striding and Springing").Sheet["Speed"].Should().Be(40, "30, and 10 from Unarmored Movement");
    }

    [Test]
    public void BootsOfStridingKeepHeavyArmorFromSlowing()
    {
        var human = Plain().With(_rules, "Human").With(_rules, "Chain Mail");
        human.Sheet["Speed"].Should().Be(20, "Strength 11 is below the 13 that chain mail asks for");

        human.With(_rules, "Boots of Striding and Springing");

        human.Sheet["Speed"].Should().Be(30);
    }

    // Darkvision 60, or 60 more for who has it: each race that does has 60.
    [TestCase("Human", 60)]
    [TestCase("Halfling", 60)]
    [TestCase("Dragonborn", 60)]
    [TestCase("Dwarf", 120)]
    [TestCase("Elf", 120)]
    [TestCase("Gnome", 120)]
    [TestCase("Half-Elf", 120)]
    [TestCase("Half-Orc", 120)]
    [TestCase("Tiefling", 120)]
    public void GogglesOfNight(string race, int darkvision)
    {
        var character = Plain().With(_rules, race).With(_rules, "Goggles of Night");

        character.Sheet["Darkvision"].Should().Be(darkvision);
        character.DescriptionOf("Goggles of Night").Should().Be($"You have darkvision out to {darkvision} feet.");
    }

    // A belt of dwarvenkind gives a human darkvision, and the goggles add 60 feet to it.
    [Test]
    public void GogglesOfNightWithABeltOfDwarvenkind()
    {
        var human = Plain().With(_rules, "Human").With(_rules, "Belt of Dwarvenkind").With(_rules, "Goggles of Night");

        human.Sheet["Darkvision"].Should().Be(120);
    }

    // The robe and the wand add to the spells of every class that casts, from the level where it casts.
    // Only a sorcerer, a warlock or a wizard can attune to the robe, so the other classes take a level of wizard too.
    [TestCase("Bard", 1)]
    [TestCase("Cleric", 1)]
    [TestCase("Druid", 1)]
    [TestCase("Paladin", 2)]
    [TestCase("Ranger", 2)]
    [TestCase("Sorcerer", 1)]
    [TestCase("Warlock", 1)]
    [TestCase("Wizard", 1)]
    public void RobeOfTheArchmagiAndWandOfTheWarMage(string className, int castingLevel)
    {
        var caster = className is "Sorcerer" or "Warlock" or "Wizard"
            ? TestCharacters.Dnd5e(className, castingLevel)
            : TestCharacters.Dnd5e((className, castingLevel), ("Wizard", 1));
        var saveDC = caster.Sheet[$"{className}SpellSaveDC"];
        var attack = caster.Sheet[$"{className}SpellAttack"];

        caster.With(_rules, "Robe of the Archmagi");
        caster.Sheet[$"{className}SpellSaveDC"].Should().Be(saveDC + 2);
        caster.Sheet[$"{className}SpellAttack"].Should().Be(attack + 2);

        caster.With(_rules, "Wand of the War Mage +3");
        caster.Sheet[$"{className}SpellSaveDC"].Should().Be(saveDC + 2, "the wand adds to spell attacks only");
        caster.Sheet[$"{className}SpellAttack"].Should().Be(attack + 5);
        caster.Sheet.Explain($"{className}SpellAttack").Last().Source.Should().Be($"Spellcasting Items with {className} {castingLevel}");
    }

    [TestCase("Wand of the War Mage +1", 1)]
    [TestCase("Wand of the War Mage +2", 2)]
    [TestCase("Wand of the War Mage +3", 3)]
    public void WandOfTheWarMage(string wand, int bonus)
    {
        var wizard = Wizard().With(_rules, wand);

        wizard.Sheet["WizardSpellAttack"].Should().Be(2 + bonus, "2 proficiency, 0 Intelligence");
        wizard.DescriptionOf("Spellcasting").Should().Contain($"your spell attack bonus is {2 + bonus}");
    }

    [Test]
    public void RobeGivesABaseArmorClassWithoutArmor()
    {
        var wizard = Wizard().With(_rules, "Robe of the Archmagi");
        wizard.Set("Dexterity", 14);

        wizard.Sheet["AC"].Should().Be(17, "15 + 2 Dexterity");

        wizard.Add(_rules.Layer("Shield"));
        wizard.Sheet["AC"].Should().Be(19, "the shield adds to it");

        wizard.Remove(_rules.Layer("Shield"));
        wizard.Add(_rules.Layer("Leather Armor"));
        wizard.Sheet["AC"].Should().Be(13, "leather 11 + 2 Dexterity: the robe's AC is for who wears no armor");
    }

    // Who casts no spells has no spell values on the sheet, with the robe or without it.
    // Nor can a fighter attune to the robe: the sheet lists what is missing, and the robe adds nothing.
    [Test]
    public void RobeOnAFighterAddsToNoSpell()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.With(_rules, "Robe of the Archmagi");

        fighter.Sheet.Values.Where(value => value.EndsWith("SpellSaveDC") || value.EndsWith("SpellAttack")).Should().BeEmpty();
        fighter.Sheet["SpellSaveDCBonus"].Should().Be(0);
        fighter.Sheet["SpellAttackBonus"].Should().Be(0);
        fighter.FailedChecks().Should().Equal($"Robe of the Archmagi: {NoSorcererWarlockOrWizard}");
    }

    // Who can attune to an item made for spellcasters. A paladin and a ranger cast from level 2,
    // and a monk from level 18: Empty Body casts astral projection.
    [TestCase("Robe of the Archmagi", "Sorcerer", 1, null)]
    [TestCase("Robe of the Archmagi", "Warlock", 1, null)]
    [TestCase("Robe of the Archmagi", "Wizard", 1, null)]
    [TestCase("Robe of the Archmagi", "Cleric", 1, NoSorcererWarlockOrWizard)]
    [TestCase("Staff of Power", "Wizard", 1, null)]
    [TestCase("Staff of Power", "Bard", 1, NoSorcererWarlockOrWizard)]
    [TestCase("Wand of the War Mage +1", "Druid", 1, null)]
    [TestCase("Wand of the War Mage +2", "Ranger", 2, null)]
    [TestCase("Wand of the War Mage +3", "Paladin", 1, NoSpellcaster)]
    [TestCase("Wand of the War Mage +3", "Paladin", 2, null)]
    [TestCase("Wand of the War Mage +3", "Rogue", 1, NoSpellcaster)]
    [TestCase("Wand of the War Mage +1", "Monk", 17, NoSpellcaster)]
    [TestCase("Wand of the War Mage +1", "Monk", 18, null)]
    public void AttunementByASpellcaster(string item, string className, int level, string? failedCheck)
    {
        var character = TestCharacters.Dnd5e(className, level);

        character.With(_rules, item);

        character.FailedChecks().Should().Equal(failedCheck == null ? [] : [$"{item}: {failedCheck}"]);
    }

    // The SRD counts whoever can cast a spell with its traits: a high elf with its cantrip, a tiefling with thaumaturgy.
    // A race makes no sorcerer, warlock or wizard.
    [TestCase("Elf", "High Elf", "Wand of the War Mage +1", null)]
    [TestCase("Tiefling", null, "Wand of the War Mage +1", null)]
    [TestCase("Dwarf", "Hill Dwarf", "Wand of the War Mage +1", NoSpellcaster)]
    [TestCase("Elf", "High Elf", "Robe of the Archmagi", NoSorcererWarlockOrWizard)]
    public void AttunementByASpellcasterOfARace(string race, string? subrace, string item, string? failedCheck)
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.With(_rules, race);
        if (subrace != null)
            fighter.Choose(fighter.ChoiceNamed("Subrace"), _rules.Layer(subrace));

        fighter.With(_rules, item);

        fighter.FailedChecks().Should().Equal(failedCheck == null ? [] : [$"{item}: {failedCheck}"]);
    }

    // Use Magic Device: a thief of Rogue 13 ignores the class and the race an item asks for.
    [TestCase("Holy Avenger", "Requires Paladin 1 or Use Magic Device")]
    [TestCase("Robe of the Archmagi", NoSorcererWarlockOrWizard)]
    [TestCase("Staff of Power", NoSorcererWarlockOrWizard)]
    [TestCase("Wand of the War Mage +1", NoSpellcaster)]
    [TestCase("Wand of the War Mage +2", NoSpellcaster)]
    [TestCase("Wand of the War Mage +3", NoSpellcaster)]
    public void ThiefOf13AttunesToAnItemForAnotherClass(string item, string failedCheck)
    {
        TestCharacters.Thief(12).With(_rules, item).FailedChecks().Should().Equal($"{item}: {failedCheck}");

        TestCharacters.Thief(13).With(_rules, item).FailedChecks().Should().BeEmpty();
    }

    // The high elf casts its cantrip with a DC and an attack bonus of its own, and what the items add counts for them too.
    [Test]
    public void ItemsRaiseTheCantripOfAHighElf()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.Set("Intelligence", 14);
        fighter.With(_rules, "Elf");
        fighter.Choose(fighter.ChoiceNamed("Subrace"), _rules.Layer("High Elf"));
        fighter.Sheet["HighElfSpellSaveDC"].Should().Be(12, "8 + 2 proficiency + 2 Intelligence");
        fighter.Sheet["HighElfSpellAttack"].Should().Be(4);

        fighter.With(_rules, "Wand of the War Mage +2");

        fighter.Sheet["HighElfSpellSaveDC"].Should().Be(12, "the wand adds to spell attacks only");
        fighter.Sheet["HighElfSpellAttack"].Should().Be(6);
        fighter.FailedChecks().Should().BeEmpty();
    }

    // The tiefling casts hellish rebuke with a DC of its own, and what the items add to a spell save DC counts for it too.
    [Test]
    public void ItemsRaiseTheHellishRebukeOfATiefling()
    {
        var wizard = TestCharacters.Dnd5e("Wizard", 3);
        wizard.Set("Charisma", 12);
        wizard.With(_rules, "Tiefling");
        wizard.Sheet["TieflingSpellSaveDC"].Should().Be(12, "8 + 2 proficiency + 2 Charisma");

        wizard.With(_rules, "Robe of the Archmagi");

        wizard.Sheet["TieflingSpellSaveDC"].Should().Be(14);
        wizard.DescriptionOf("Tiefling Hellish Rebuke").Should().Contain("saving throw against DC 14,");
        wizard.FailedChecks().Should().BeEmpty();
    }

    // The class that casts can be a second one: a fighter who took a level of wizard can attune to the robe.
    [Test]
    public void RobeOnAFighterWhoIsAWizardToo()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.Set("Strength", 13);
        fighter.Set("Intelligence", 13);
        fighter.With(_rules, "Wizard 1").With(_rules, "Robe of the Archmagi");

        fighter.FailedChecks().Should().BeEmpty();
        fighter.Sheet["WizardSpellAttack"].Should().Be(5, "2 proficiency, 1 Intelligence and 2 from the robe");
    }

    // The staff is a quarterstaff, and adds 2 to AC, to every saving throw and to spell attacks.
    [Test]
    public void StaffOfPower()
    {
        var wizard = Wizard();
        wizard.Set("Strength", 14);
        var before = wizard.Sheet;

        wizard.With(_rules, "Staff of Power");

        wizard.Sheet["AC"].Should().Be(before["AC"] + 2);
        foreach (var save in Saves)
            wizard.Sheet[save].Should().Be(before[save] + 2, save);
        wizard.Sheet["WizardSpellAttack"].Should().Be(before["WizardSpellAttack"] + 2);
        wizard.Sheet["WizardSpellSaveDC"].Should().Be(before["WizardSpellSaveDC"]);
        wizard.DescriptionOf("Quarterstaff").Should().Be("+4 to hit, 1d6+2 bludgeoning damage.", "the wizard is proficient with it");
        wizard.Sheet.About["Staff of Power"]["Charges"].Should().Be("20, and 2d8 + 4 come back each dawn");
    }

    // What changes in play is no decision, so the charges left are not on the sheet: the most it holds is a fact.
    [TestCase("Wand of Magic Missiles", "7, and 1d6 + 1 come back each dawn")]
    [TestCase("Ring of Three Wishes", "3, and none come back")]
    public void ChargesAreAFact(string item, string charges)
    {
        var character = Plain().With(_rules, item);

        character.Sheet.About[item]["Charges"].Should().Be(charges);
        character.FeatureNames().Should().Contain(item);
    }

    [Test]
    public void BagOfHoldingSaysWhatItHolds()
    {
        var about = Plain().With(_rules, "Bag of Holding").Sheet.About["Bag of Holding"];

        about["Weight"].Should().Be("15 lb, whatever it holds");
        about["Holds"].Should().Be("500 lb, up to 64 cubic feet");
    }

    // What the sheet lists when the character is none of those an item asks for, nor a thief with Use Magic Device.
    private const string NoSorcererWarlockOrWizard = "Requires Sorcerer 1, Warlock 1, Wizard 1 or Use Magic Device";

    private const string NoSpellcaster = "Requires Spellcaster or Use Magic Device";

    private static readonly string[] Saves =
        ["StrengthSave", "DexteritySave", "ConstitutionSave", "IntelligenceSave", "WisdomSave", "CharismaSave"];

    private static readonly string[] Checks =
        ["StrengthCheck", "DexterityCheck", "ConstitutionCheck", "IntelligenceCheck", "WisdomCheck", "CharismaCheck"];

    // A character of no class, every score 10.
    private Character Plain()
    {
        var character = new Character(_rules.Layer("Base"));
        foreach (var score in TestCharacters.Abilities)
            character.Set(score, 10);
        return character;
    }

    private Character Wizard()
    {
        var wizard = TestCharacters.Dnd5e("Wizard", 1);
        foreach (var score in TestCharacters.Abilities)
            wizard.Set(score, 10);
        return wizard;
    }

    public record Item(string Name, string Type, string Rarity, string Attunement)
    {
        public bool NeedsAttunement => Attunement != "-";

        public override string ToString() => Name;
    }
}
