namespace AnyRpg.Tests;

public class MulticlassTests
{
    [Test]
    public void LevelsOfTwoClasses()
    {
        var character = MonkThenFighter();

        character.Sheet["Level"].Should().Be(10);
        character.Sheet["MonkLevel"].Should().Be(5);
        character.Sheet["FighterLevel"].Should().Be(5);
        character.Sheet["Proficiency"].Should().Be(4, "it follows the level of the character, not of a class");
        character.Sheet["KiPoints"].Should().Be(5, "ki follows the Monk level");
        character.Sheet["Attacks"].Should().Be(2, "the Extra Attack of two classes does not add up");
    }

    // Extra Attack is one layer that five classes bring: a character of two of them has it once, with the attacks of the better.
    [Test]
    public void ExtraAttackOfTwoClassesIsListedOnce()
    {
        var character = TestCharacters.Dnd5e(("Fighter", 11), ("Paladin", 5));

        character.Sheet["Attacks"].Should().Be(3);
        character.FeatureNames().Should().ContainSingle(name => name == "Extra Attack");
        character.DescriptionOf("Extra Attack").Should().Be("The Attack action on your turn gives you 3 attacks, not one.");
    }

    [Test]
    public void OnlyTheFirstClassGivesItsWholeHitDie()
    {
        MonkThenFighter().Sheet["HP"].Should().Be(58, "8 + 4 levels * 5 for the Monk, 5 levels * 6 for the Fighter");
        FighterThenMonk().Sheet["HP"].Should().Be(59, "10 + 4 levels * 6 for the Fighter, 5 levels * 5 for the Monk");
    }

    [Test]
    public void OnlyTheFirstClassGivesItsSavingThrows()
    {
        var monkFirst = MonkThenFighter().Sheet;
        monkFirst["DexteritySaveProficiency"].Should().Be(1, "from the Monk");
        monkFirst["ConstitutionSaveProficiency"].Should().Be(0, "the Fighter is not the first class");

        var fighterFirst = FighterThenMonk().Sheet;
        fighterFirst["ConstitutionSaveProficiency"].Should().Be(1, "from the Fighter");
        fighterFirst["DexteritySaveProficiency"].Should().Be(0, "the Monk is not the first class");
    }

    [Test]
    public void OnlyTheFirstClassAsksForItsSkills()
    {
        var character = MonkThenFighter();

        character.ChoiceNamed("Skills").Source.Should().Be("Monk as first class");
        character.ChoiceNamed("Tool or Instrument").Source.Should().Be("Monk as first class");
        character.Choices.Should().Contain(choice => choice.Name == "Fighting Style", "any Fighter has a style");
    }

    // The table of multiclassing: each class gives its shorter list of proficiencies, the first class the rest.
    [Test]
    public void EachClassSaysItsProficiencies()
    {
        MonkThenFighter().Sheet.Features.Where(feature => feature.Name == "Proficiencies")
            .Select(feature => $"{feature.Source}: {feature.Description}")
            .Should().Equal(
                "Monk 1: Simple weapons and shortswords.",
                "Fighter 1: Light and medium armor, and shields. Simple and martial weapons.");
        MonkThenFighter().FeatureNames().Should().NotContain("Heavy Armor", "only a fighter as the first class has it");
        FighterThenMonk().FeatureNames().Should().Contain("Heavy Armor");
    }

    [Test]
    public void FirstClassIsTheOneThePlayerPicked()
    {
        var rules = TestRulebook.Dnd5e();
        var character = NewCharacter(rules).WithFirstClass(rules, "Monk");
        character.Add(rules.Layer("Monk 1"));
        character.Add(rules.Layer("Fighter 1"));

        character.Sheet["HP"].Should().Be(14, "8 for the Monk + 6 for the Fighter");
        character.Sheet.Explain("HP").Select(step => step.Source)
            .Should().Equal("Base", "Base: Monk as first class", "Monk 1", "Fighter 1");

        character.Remove(rules.Layer("Monk 1"));

        character.Sheet["HP"].Should().Be(6, "the Monk is still the first class, and gives nothing without Monk 1: 6 for the Fighter");
        character.FailedChecks().Should().Equal("Monk as first class: Requires Monk 1");

        character.WithFirstClass(rules, "Fighter");

        character.Sheet["HP"].Should().Be(10, "the Fighter is the first class now, with its whole d10");
        character.FailedChecks().Should().BeEmpty();
    }

    // Jack of All Trades adds half the proficiency bonus rounded down, Remarkable Athlete rounded up.
    // Both need character level 9 at least, so the proficiency bonus is 4 or more.
    [TestCase(2, 4, 2, Description = "Fighter 7 and Bard 2: both halves of 4 are 2")]
    [TestCase(6, 5, 3, Description = "Fighter 7 and Bard 6: 3 is the better half of 5")]
    public void JackOfAllTradesAndRemarkableAthleteGiveTheBetterHalfOnly(int bardLevel, int proficiency, int half)
    {
        var rules = TestRulebook.Dnd5e();
        var character = NewCharacter(rules).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 7).WithLevels(rules, "Bard", bardLevel);
        character.Choose(character.ChoiceNamed("Martial Archetype"), rules.Layer("Champion"));
        character.Choose(character.ChoiceNamed("Skills"), rules.Layer("Athletics Proficiency"), rules.Layer("Perception Proficiency"));
        character.Set("Strength", 16);
        character.Set("Dexterity", 14);
        character.Set("Intelligence", 10);

        character.Sheet["Proficiency"].Should().Be(proficiency);
        character.Sheet["Initiative"].Should().Be(2 + half, "a Dexterity check: 2 Dexterity and the better half");
        character.Sheet["DexterityCheck"].Should().Be(2 + half);
        character.Sheet["Acrobatics"].Should().Be(2 + half);
        character.Sheet["SleightOfHand"].Should().Be(2 + half);
        character.Sheet["Stealth"].Should().Be(2 + half);
        character.Sheet["Athletics"].Should().Be(3 + proficiency, "proficient: 3 Strength and the whole bonus, no half on top");
        character.Sheet["Arcana"].Should().Be(proficiency / 2, "an Intelligence check: Jack of All Trades alone, rounded down");
        character.Sheet["DexterityCheck"].Should().Be(2 + half, "a plain check takes the better half too");
        character.Sheet["IntelligenceCheck"].Should().Be(proficiency / 2);
    }

    // Unarmored Defense from two classes: the rules keep the one gained first, even where the other gives more.
    // Which came first is the player's answer, not the order of the levels.
    // Dexterity 14 (+2), Constitution 18 (+4) and Wisdom 14 (+2): the Barbarian's gives 16, the Monk's 14.
    [TestCase("Barbarian", "Monk", "Barbarian Unarmored Defense First", 16, "Barbarian 1")]
    [TestCase("Barbarian", "Monk", "Monk Unarmored Defense First", 14, "Monk 1")]
    [TestCase("Monk", "Barbarian", "Barbarian Unarmored Defense First", 16, "Barbarian 1")]
    [TestCase("Monk", "Barbarian", "Monk Unarmored Defense First", 14, "Monk 1")]
    public void UnarmoredDefenseOfTwoClassesIsTheOneGainedFirst(string firstClass, string secondClass, string answer, int ac, string kept)
    {
        var rules = TestRulebook.Dnd5e();
        var character = NewCharacter(rules).WithFirstClass(rules, firstClass)
            .WithLevels(rules, firstClass, 1).WithLevels(rules, secondClass, 1);
        character.Set("Strength", 13);
        character.Set("Dexterity", 14);
        character.Set("Constitution", 18);
        character.Set("Wisdom", 14);
        var first = character.ChoiceNamed("First Unarmored Defense");

        character.PicksAsked(first).Should().Be(1);
        character.OpenChoices.Should().Contain(choice => choice.Name == "First Unarmored Defense");
        character.Sheet["AC"].Should().Be(16, "until the player answers, the better one counts");

        character.Choose(first, rules.Layer(answer));

        character.Sheet["AC"].Should().Be(ac);
        character.Sheet.Features.Where(feature => feature.Name == "Unarmored Defense").Select(feature => feature.Source)
            .Should().Equal(kept);
        character.FailedChecks().Should().BeEmpty();
    }

    // With one class that gives it, Unarmored Defense asks nothing.
    [TestCase("Barbarian")]
    [TestCase("Monk")]
    public void UnarmoredDefenseOfOneClassAsksNothing(string className)
    {
        var rules = TestRulebook.Dnd5e();
        var character = NewCharacter(rules).WithFirstClass(rules, className).WithLevels(rules, className, 1);

        character.PicksAsked(character.ChoiceNamed("First Unarmored Defense")).Should().Be(0);
        character.OpenChoices.Should().NotContain(choice => choice.Name == "First Unarmored Defense");
        character.FeatureNames().Should().Contain("Unarmored Defense");
    }

    // The answer stays with the character when the other class goes, but counts only while both classes give one.
    // Dexterity 14 (+2), Constitution 18 (+4) and Wisdom 14 (+2): the Barbarian's gives 16, the Monk's 14.
    [TestCase("Barbarian", "Monk", "Monk Unarmored Defense First", 16)]
    [TestCase("Monk", "Barbarian", "Barbarian Unarmored Defense First", 14)]
    public void UnarmoredDefenseOfOneClassIsItsOwnWhateverTheAnswerKept(string className, string otherClass, string answer, int ac)
    {
        var rules = TestRulebook.Dnd5e();
        var character = NewCharacter(rules).WithFirstClass(rules, className)
            .WithLevels(rules, className, 1).WithLevels(rules, otherClass, 1);
        character.Set("Strength", 13);
        character.Set("Dexterity", 14);
        character.Set("Constitution", 18);
        character.Set("Wisdom", 14);
        character.Choose(character.ChoiceNamed("First Unarmored Defense"), rules.Layer(answer));

        character.Remove(rules.Layer($"{otherClass} 1"));

        character.Sheet["AC"].Should().Be(ac);
        character.Sheet.Features.Where(feature => feature.Name == "Unarmored Defense").Select(feature => feature.Source)
            .Should().Equal($"{className} 1");
    }

    private static Character MonkThenFighter()
    {
        var rules = TestRulebook.Dnd5e();
        return NewCharacter(rules).WithFirstClass(rules, "Monk").WithLevels(rules, "Monk", 5).WithLevels(rules, "Fighter", 5);
    }

    private static Character FighterThenMonk()
    {
        var rules = TestRulebook.Dnd5e();
        return NewCharacter(rules).WithFirstClass(rules, "Fighter").WithLevels(rules, "Fighter", 5).WithLevels(rules, "Monk", 5);
    }

    // A Constitution of 10 adds nothing to the hit points, so they show the hit dice alone.
    private static Character NewCharacter(Rulebook rules)
    {
        var character = new Character(rules.Layer("Base"));
        character.Set("Constitution", 10);
        return character;
    }
}
