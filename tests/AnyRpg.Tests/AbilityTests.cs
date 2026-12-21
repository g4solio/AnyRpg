namespace AnyRpg.Tests;

/// <summary>What base.yml and creature.yml work out from the ability scores beyond their modifiers: the plain ability checks,
/// the passive scores, what Strength carries, how far a character jumps and climbs, and how long it lasts without air or food.
/// Also the layers of abilities.yml, which raise a score by one.</summary>
public class AbilityTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // What an ability score improvement offers: one point more in a score, up to 20.
    [Test]
    public void AbilityIncreaseAddsOneUpTo20([ValueSource(typeof(TestCharacters), nameof(TestCharacters.Abilities))] string ability)
    {
        var character = new Character(_rules.Layer("Base"));
        character.Set(ability, 10);

        character.Add(_rules.Layer($"{ability} +1"));

        character.Sheet[ability].Should().Be(11);

        character.Set(ability, 20);
        character.Sheet[ability].Should().Be(20);
    }

    // Strength +1 twice at Fighter 4, as the sample fighter has them. From 19 the second adds nothing past 20, and no check fails:
    // the rules do not let the player pick it. A Strength typed in past 20 stays as it is, and fails the check.
    [TestCase(16, 18)]
    [TestCase(19, 20)]
    [TestCase(21, 21, "Base: Strength is at most its maximum")]
    public void ImprovementsGoUpTo20(int typed, int strength, params string[] failed)
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 4);
        fighter.Set("Strength", typed);

        fighter.Choose(fighter.ChoiceNamed("Ability Score Improvement"), _rules.Layer("Strength +1"), _rules.Layer("Strength +1"));

        fighter.Sheet["Strength"].Should().Be(strength);
        fighter.FailedChecks().Should().Equal(failed);
    }

    // A check that uses no skill is the modifier alone: it never adds the proficiency bonus.
    [Test]
    public void PlainCheckIsTheModifier([ValueSource(typeof(TestCharacters), nameof(TestCharacters.Abilities))] string ability)
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 5);

        fighter.Set(ability, 15);

        fighter.Sheet[$"{ability}Check"].Should().Be(2);
    }

    // Jack of All Trades adds half the proficiency bonus, rounded down, to every plain check.
    // Bard 5: proficiency 3, half 1.
    [Test]
    public void JackOfAllTradesAddsToEveryPlainCheck([ValueSource(typeof(TestCharacters), nameof(TestCharacters.Abilities))] string ability)
    {
        var bard = TestCharacters.Dnd5e("Bard", 5);

        bard.Set(ability, 15);

        bard.Sheet[$"{ability}Check"].Should().Be(3, "2 and half of 3, rounded down");
    }

    // Remarkable Athlete adds half the proficiency bonus, rounded up, to Strength, Dexterity and Constitution only.
    // Champion 7: proficiency 3, half 2.
    [TestCase("Strength", 4)]
    [TestCase("Dexterity", 4)]
    [TestCase("Constitution", 4)]
    [TestCase("Intelligence", 2)]
    [TestCase("Wisdom", 2)]
    [TestCase("Charisma", 2)]
    public void RemarkableAthleteAddsToStrengthDexterityAndConstitution(string ability, int check)
    {
        var champion = TestCharacters.Dnd5e("Fighter", 7);
        champion.Choose(champion.ChoiceNamed("Martial Archetype"), _rules.Layer("Champion"));

        champion.Set(ability, 15);

        champion.Sheet[$"{ability}Check"].Should().Be(check);
    }

    // A check made without a roll: 10 and what the roll adds. Wisdom 12, Intelligence 14, proficient in Insight and Perception.
    [Test]
    public void PassiveScores()
    {
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        fighter.Set("Wisdom", 12);
        fighter.Set("Intelligence", 14);

        fighter.Choose(fighter.ChoiceNamed("Skills"), _rules.Layer("Insight Proficiency"), _rules.Layer("Perception Proficiency"));

        fighter.Sheet["PassivePerception"].Should().Be(13, "10 + 1 Wisdom + 2 proficiency");
        fighter.Sheet["PassiveInsight"].Should().Be(13, "10 + 1 Wisdom + 2 proficiency");
        fighter.Sheet["PassiveInvestigation"].Should().Be(12, "10 + 2 Intelligence");
    }

    [Test]
    public void StrengthSaysWhatTheCharacterCarries()
    {
        var character = new Character(_rules.Layer("Base"));

        character.Set("Strength", 13);

        character.Sheet["CarryingCapacity"].Should().Be(195, "15 pounds for each point");
        character.Sheet["PushDragLift"].Should().Be(390, "twice as much");
    }

    // Twice as much for each size past Medium, and half for a Tiny creature: Strength 13 carries 195 pounds as a Small or a Medium one.
    // No race is Tiny or larger than Medium, so the sizes of a monster stand in for them.
    [TestCase("Tiny", 97.5)]
    [TestCase("Small", 195)]
    [TestCase("Medium", 195)]
    [TestCase("Large", 390)]
    [TestCase("Huge", 780)]
    [TestCase("Gargantuan", 1560)]
    public void SizeSaysWhatTheCharacterCarries(string size, double carried)
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, size);

        character.Set("Strength", 13);

        character.Sheet["CarryingCapacity"].Should().Be(carried);
        character.Sheet["PushDragLift"].Should().Be(2 * carried);
    }

    // After a run of 10 feet a character jumps as many feet long as its Strength score, and 3 + its Strength modifier high,
    // never below 0. Climbing costs a foot more for each foot, so it climbs at half its speed, rounded down.
    // The human adds 1 to the Strength typed in, and walks 30 feet; the dwarf walks 25.
    [TestCase("Human", 15, 16, 6, 15)]
    [TestCase("Dwarf", 3, 3, 0, 12)]
    public void JumpingAndClimbing(string race, int strength, int longJump, int highJump, int climbSpeed)
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, race);

        character.Set("Strength", strength);

        character.Sheet["LongJump"].Should().Be(longJump);
        character.Sheet["HighJump"].Should().Be(highJump);
        character.Sheet["ClimbSpeed"].Should().Be(climbSpeed);
    }

    // How long a character holds its breath: 1 + its Constitution modifier minutes, at least half a minute.
    // Then as many rounds as its modifier, at least 1. It lasts 3 + its modifier days without food, at least 1.
    // A Constitution of 14 holds 3 minutes and lasts 2 rounds, as the SRD says.
    // 13 is the highest Constitution that lasts 1 round, and 7 the highest that lasts 1 day.
    [TestCase(14, "3 minutes", "2 rounds", "5 days")]
    [TestCase(13, "2 minutes", "1 round", "4 days")]
    [TestCase(10, "1 minute", "1 round", "3 days")]
    [TestCase(8, "0.5 minutes", "1 round", "2 days")]
    [TestCase(7, "0.5 minutes", "1 round", "1 day")]
    [TestCase(1, "0.5 minutes", "1 round", "1 day")]
    public void BreathFoodAndWaterFollowConstitution(int constitution, string breath, string outOfBreath, string withoutFood)
    {
        var character = new Character(_rules.Layer("Base"));

        character.Set("Constitution", constitution);

        character.DescriptionOf("Holding Breath").Should().Be(
            $"You can hold your breath for {breath}. Out of breath, you last {outOfBreath}, then drop to 0 hit points and are dying.");
        character.DescriptionOf("Food and Water").Should().Be(
            "You need a pound of food and a gallon of water a day, two in hot weather. "
            + $"You last {withoutFood} without food; each day past that costs a level of exhaustion.");
    }

    // The jumps and the needs of a character are not on the sheet of a monster, which has what its stat block gives.
    [Test]
    public void MonsterHasNoneOfTheNeedsOfACharacter()
    {
        var monster = new Character(_rules.Layer("Monster"));

        monster.FeatureNames().Should().NotContain(["Holding Breath", "Food and Water"]);
        monster.Sheet.Defines("LongJump").Should().BeFalse();
    }
}
