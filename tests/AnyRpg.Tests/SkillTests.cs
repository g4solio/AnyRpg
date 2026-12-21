namespace AnyRpg.Tests;

/// <summary>The skills, in skills.yml: the proficiency in each, and the expertise that doubles it.</summary>
public class SkillTests
{
    // The eighteen skills, as their layers name them. The sheet writes each as one word: Animal Handling is AnimalHandling.
    private static readonly string[] Skills =
    [
        "Acrobatics", "Animal Handling", "Arcana", "Athletics", "Deception", "History", "Insight", "Intimidation",
        "Investigation", "Medicine", "Nature", "Perception", "Performance", "Persuasion", "Religion", "Sleight of Hand",
        "Stealth", "Survival",
    ];

    // A fighter of level 1 adds a proficiency bonus of 2 once with the proficiency, and twice with the expertise.
    // Every score is 10, so the ability adds nothing.
    [Test]
    public void ProficiencyAddsTheBonusOnceAndExpertiseTwice([ValueSource(nameof(Skills))] string skill)
    {
        var rules = TestRulebook.Dnd5e();
        var value = skill.Replace(" of ", " Of ").Replace(" ", "");
        var fighter = TestCharacters.Dnd5e("Fighter", 1);
        foreach (var ability in TestCharacters.Abilities)
            fighter.Set(ability, 10);

        fighter.Sheet[value].Should().Be(0);

        fighter.With(rules, $"{skill} Proficiency");
        fighter.Sheet[value].Should().Be(2);

        fighter.With(rules, $"{skill} Expertise");
        fighter.Sheet[value].Should().Be(4);
        fighter.FailedChecks().Should().BeEmpty("the expertise has its proficiency");
    }
}
