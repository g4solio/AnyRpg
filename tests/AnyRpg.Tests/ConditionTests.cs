namespace AnyRpg.Tests;

/// <summary>The conditions, exhaustion and inspiration, in conditions.yml: what a character has for a while.</summary>
public class ConditionTests
{
    private static readonly string[] Conditions =
    [
        "Blinded", "Charmed", "Deafened", "Frightened", "Grappled", "Incapacitated", "Invisible",
        "Paralyzed", "Petrified", "Poisoned", "Prone", "Restrained", "Stunned", "Unconscious",
    ];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // Each condition says what it does in a feature of its own name, and asks nothing of the character.
    [Test]
    public void EachConditionSaysWhatItDoes([ValueSource(nameof(Conditions))] string condition)
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, condition);

        dwarf.FeatureNames().Should().Contain(condition);
        dwarf.FailedChecks().Should().BeEmpty();
        _rules.Layer(condition).Groups.Should().Equal("Condition");
    }

    // What holds the character in place or stops it moving leaves it no speed.
    // The rest leave the speed as it is: that crawling costs a prone character twice the feet is said in words.
    [TestCase("Blinded", 25)]
    [TestCase("Charmed", 25)]
    [TestCase("Deafened", 25)]
    [TestCase("Frightened", 25)]
    [TestCase("Grappled", 0)]
    [TestCase("Incapacitated", 25)]
    [TestCase("Invisible", 25)]
    [TestCase("Paralyzed", 0)]
    [TestCase("Petrified", 0)]
    [TestCase("Poisoned", 25)]
    [TestCase("Prone", 25)]
    [TestCase("Restrained", 0)]
    [TestCase("Stunned", 0)]
    [TestCase("Unconscious", 0)]
    public void SomeConditionsLeaveNoSpeed(string condition, int speed)
    {
        TestCharacters.DwarfFighter().With(_rules, condition).Sheet["Speed"].Should().Be(speed);
    }

    // A grappled or restrained creature cannot benefit from any bonus to its speed.
    // Monk 2: the unarmored movement adds 10 feet.
    [TestCase("Grappled")]
    [TestCase("Restrained")]
    public void NoBonusRaisesASpeedOf0(string condition)
    {
        var monk = TestCharacters.Dnd5e("Monk", 2).With(_rules, "Dwarf");
        monk.Sheet["Speed"].Should().Be(35, "25 and 10 of unarmored movement");

        monk.Add(_rules.Layer(condition));

        monk.Sheet["Speed"].Should().Be(0);
    }

    // A creature has a condition or not: a second one is refused.
    [Test]
    public void ConditionDoesNotStack([ValueSource(nameof(Conditions))] string condition)
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, condition);

        dwarf.Invoking(d => d.Add(_rules.Layer(condition))).Should().Throw<ArgumentException>()
            .WithMessage($"'{condition}' is already on the character, and it does not stack.");
    }

    // Paralyzed, petrified, stunned and unconscious creatures are incapacitated. No other condition makes them so.
    [TestCase("Blinded", false)]
    [TestCase("Charmed", false)]
    [TestCase("Deafened", false)]
    [TestCase("Frightened", false)]
    [TestCase("Grappled", false)]
    [TestCase("Invisible", false)]
    [TestCase("Paralyzed", true)]
    [TestCase("Petrified", true)]
    [TestCase("Poisoned", false)]
    [TestCase("Prone", false)]
    [TestCase("Restrained", false)]
    [TestCase("Stunned", true)]
    [TestCase("Unconscious", true)]
    public void SomeConditionsBringIncapacitated(string condition, bool incapacitated)
    {
        TestCharacters.DwarfFighter().With(_rules, condition).FeatureNames().Contains("Incapacitated").Should().Be(incapacitated);
    }

    // With two conditions that bring it, the character is incapacitated once, and stays so until both are gone.
    [Test]
    public void IncapacitatedUntilTheLastConditionThatBringsItEnds()
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, "Stunned").With(_rules, "Paralyzed");

        dwarf.FeatureNames().Where(name => name == "Incapacitated").Should().ContainSingle();

        dwarf.Remove(_rules.Layer("Stunned"));
        dwarf.FeatureNames().Should().Contain("Incapacitated");

        dwarf.Remove(_rules.Layer("Paralyzed"));
        dwarf.FeatureNames().Should().NotContain("Incapacitated");
    }

    // Unconscious does not bring Prone: the character is still prone when it wakes up.
    [Test]
    public void ProneOutlastsUnconscious()
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, "Unconscious").With(_rules, "Prone");

        dwarf.Remove(_rules.Layer("Unconscious"));

        dwarf.FeatureNames().Should().Contain("Prone").And.NotContain("Incapacitated");
        dwarf.Sheet["Speed"].Should().Be(25);
    }

    // When the condition ends the player takes the layer off, and the sheet is the one from before.
    [Test]
    public void TheConditionEnds()
    {
        var dwarf = TestCharacters.DwarfFighter();
        var speed = dwarf.Sheet["Speed"];

        dwarf.Add(_rules.Layer("Grappled"));
        dwarf.Remove(_rules.Layer("Grappled"));

        dwarf.Sheet["Speed"].Should().Be(speed);
        dwarf.FeatureNames().Should().NotContain("Grappled");
    }

    // Purity of Body makes a monk of level 10 immune to poison: one who is poisoned all the same fails a check,
    // which names the condition the player takes off.
    [Test]
    public void MonkOfLevel10CannotBePoisoned()
    {
        var monk = TestCharacters.Dnd5e("Monk", 9).With(_rules, "Poisoned");
        monk.FailedChecks().Should().BeEmpty("Purity of Body comes at level 10");

        monk.Add(_rules.Layer("Monk 10"));
        monk.FailedChecks().Should().Equal("Poisoned: Immune to being poisoned");

        monk.Remove(_rules.Layer("Poisoned"));
        monk.FailedChecks().Should().BeEmpty();
    }

    // A passive score is 5 lower with disadvantage on the check. Exhaustion from level 1 and poison both give it,
    // and two disadvantages are one: the scores drop by 5 once.
    // Wisdom 12 (+1) and Intelligence 10 (+0), with no skill.
    [TestCase(0, false, 0)]
    [TestCase(1, false, -5)]
    [TestCase(3, false, -5)]
    [TestCase(0, true, -5)]
    [TestCase(1, true, -5)]
    [TestCase(3, true, -5)]
    public void DisadvantageOnChecksLowersThePassiveScoresBy5(int exhaustion, bool poisoned, int change)
    {
        var dwarf = TestCharacters.DwarfFighter();
        dwarf.Set("Wisdom", 12);
        dwarf.Set("Intelligence", 10);
        dwarf.Set("ExhaustionLevel", exhaustion);
        if (poisoned)
            dwarf.Add(_rules.Layer("Poisoned"));

        dwarf.Sheet["PassivePerception"].Should().Be(11 + change);
        dwarf.Sheet["PassiveInsight"].Should().Be(11 + change);
        dwarf.Sheet["PassiveInvestigation"].Should().Be(10 + change);
    }

    // Poison takes the 5 from the passive Perception of a monster too, and exhaustion with it takes them once, as on a character.
    // The goblin: Wisdom 8 (-1) and no Perception, passive Perception 9.
    [Test]
    public void PoisonLowersThePassivePerceptionOfAMonster()
    {
        var goblin = new Character(_rules.Layer("Monster")).With(_rules, "Goblin");
        goblin.Sheet["PassivePerception"].Should().Be(9);

        goblin.Add(_rules.Layer("Poisoned"));

        goblin.Sheet["PassivePerception"].Should().Be(4);
        goblin.FailedChecks().Should().BeEmpty();

        goblin.Set("ExhaustionLevel", 1);

        goblin.Sheet["PassivePerception"].Should().Be(4);
    }

    // Creature gives a monster passive Investigation and Insight too, so poison lowers all three, as on a character.
    // The goblin: Intelligence 10 (+0) and Wisdom 8 (-1), with neither skill: passive Investigation 10 and Insight 9.
    [Test]
    public void PoisonLowersEveryPassiveScoreOfAMonster()
    {
        var goblin = new Character(_rules.Layer("Monster")).With(_rules, "Goblin");
        goblin.Sheet["PassiveInvestigation"].Should().Be(10);
        goblin.Sheet["PassiveInsight"].Should().Be(9);

        goblin.Add(_rules.Layer("Poisoned"));

        goblin.Sheet["PassiveInvestigation"].Should().Be(5);
        goblin.Sheet["PassiveInsight"].Should().Be(4);
    }

    // Levels 2 and 4 halve the speed and the hit point maximum on the sheet, rounded down.
    // Constitution 15, 17 with the dwarf's 2 (+3): 10 + 3 hit points at Fighter 1.
    [TestCase(1, 25, 13)]
    [TestCase(2, 12, 13)]
    [TestCase(4, 12, 6)]
    public void ExhaustionHalvesTheSpeedAndTheHitPointMaximum(int level, int speed, int hitPoints)
    {
        var dwarf = TestCharacters.DwarfFighter();
        dwarf.Set("Constitution", 15);

        dwarf.Set("ExhaustionLevel", level);

        dwarf.Sheet["Speed"].Should().Be(speed);
        dwarf.Sheet["HP"].Should().Be(hitPoints);
    }

    // The texts say what the levels do, and leave the numbers to the sheet.
    [Test]
    public void ExhaustionTextsLeaveTheHalvesToTheSheet()
    {
        var dwarf = TestCharacters.DwarfFighter();

        dwarf.Set("ExhaustionLevel", 4);

        dwarf.DescriptionOf("Speed Halved").Should().Be("Your speed is halved.");
        dwarf.DescriptionOf("Hit Point Maximum Halved").Should().Be("Your hit point maximum is halved.");
    }

    // The player types in the level of exhaustion, and the character has that level and all below it.
    [TestCase(0, new string[0], 25)]
    [TestCase(1, new[] { "Disadvantage on Checks" }, 25)]
    [TestCase(2, new[] { "Disadvantage on Checks", "Speed Halved" }, 12)]
    [TestCase(3, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves" }, 12)]
    [TestCase(4, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved" }, 12)]
    [TestCase(5, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved", "Speed 0" }, 0)]
    [TestCase(6, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved", "Speed 0", "Death" }, 0)]
    public void ExhaustionCountsEveryLevelUpToItsOwn(int level, string[] features, int speed)
    {
        var dwarf = TestCharacters.DwarfFighter();

        dwarf.Set("ExhaustionLevel", level);

        dwarf.Sheet.Features.Where(feature => feature.Source.StartsWith("Exhaustion")).Select(feature => feature.Name)
            .Should().Equal(features);
        dwarf.Sheet["Speed"].Should().Be(speed);
    }

    // A monster has the levels of exhaustion typed in too, as a character has: Monster brings Exhaustion, as Base does.
    // The adult red dragon: speed 40, 256 hit points and passive Perception 23.
    [TestCase(0, new string[0], 40, 256, 23)]
    [TestCase(2, new[] { "Disadvantage on Checks", "Speed Halved" }, 20, 256, 18)]
    [TestCase(3, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves" }, 20, 256, 18)]
    [TestCase(4, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved" }, 20, 128, 18)]
    [TestCase(5, new[] { "Disadvantage on Checks", "Speed Halved", "Disadvantage on Attacks and Saves",
                         "Hit Point Maximum Halved", "Speed 0" }, 0, 128, 18)]
    public void MonsterFollowsTheLevelOfExhaustionTypedIn(int level, string[] features, int speed, int hitPoints, int passivePerception)
    {
        var dragon = new Character(_rules.Layer("Monster")).With(_rules, "Adult Red Dragon");

        dragon.Set("ExhaustionLevel", level);

        dragon.Sheet.Features.Where(feature => feature.Source.StartsWith("Exhaustion")).Select(feature => feature.Name)
            .Should().Equal(features);
        dragon.Sheet["Speed"].Should().Be(speed);
        dragon.Sheet["HP"].Should().Be(hitPoints);
        dragon.Sheet["PassivePerception"].Should().Be(passivePerception);
        dragon.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void ExhaustionHasSixLevels()
    {
        var dwarf = TestCharacters.DwarfFighter();

        dwarf.Set("ExhaustionLevel", 6);
        dwarf.FeatureNames().Should().Contain("Death");
        dwarf.FailedChecks().Should().BeEmpty();

        dwarf.Set("ExhaustionLevel", 7);
        dwarf.FailedChecks().Should().Equal("Base: Exhaustion has six levels");
    }

    // A character has inspiration or not: a second one is refused.
    [Test]
    public void InspirationDoesNotStack()
    {
        var dwarf = TestCharacters.DwarfFighter().With(_rules, "Inspiration");

        dwarf.FeatureNames().Should().Contain("Inspiration");
        dwarf.Invoking(d => d.Add(_rules.Layer("Inspiration"))).Should().Throw<ArgumentException>()
            .WithMessage("'Inspiration' is already on the character, and it does not stack.");
    }
}
