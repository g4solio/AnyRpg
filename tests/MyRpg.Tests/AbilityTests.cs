namespace MyRpg.Tests;

/// <summary>What base.yml works out from the ability scores beyond their modifiers:
/// the plain ability checks, the passive scores and what Strength carries.</summary>
public class AbilityTests
{
    private static readonly string[] Abilities = ["Strength", "Dexterity", "Constitution", "Intelligence", "Wisdom", "Charisma"];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // A check that uses no skill is the modifier alone: it never adds the proficiency bonus.
    [Test]
    public void PlainCheckIsTheModifier([ValueSource(nameof(Abilities))] string ability)
    {
        var fighter = Character("Fighter", 5);

        fighter.Set(ability, 15);

        fighter.Sheet[$"{ability}Check"].Should().Be(2);
    }

    // Jack of All Trades adds half the proficiency bonus, rounded down, to every plain check.
    // Bard 5: proficiency 3, half 1.
    [Test]
    public void JackOfAllTradesAddsToEveryPlainCheck([ValueSource(nameof(Abilities))] string ability)
    {
        var bard = Character("Bard", 5);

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
        var champion = Character("Fighter", 7);
        champion.Choose(champion.ChoiceNamed("Martial Archetype"), _rules.Layer("Champion"));

        champion.Set(ability, 15);

        champion.Sheet[$"{ability}Check"].Should().Be(check);
    }

    // A check made without a roll: 10 and what the roll adds. Wisdom 12, Intelligence 14, proficient in Insight and Perception.
    [Test]
    public void PassiveScores()
    {
        var fighter = Character("Fighter", 1);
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

    private Character Character(string className, int level) =>
        new Character(_rules.Layer("Base")).WithFirstClass(_rules, className).WithLevels(_rules, className, level);
}
