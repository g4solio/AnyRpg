namespace MyRpg.Tests;

/// <summary>The feat of the SRD 5.1, Grappler, taken in place of an Ability Score Improvement.</summary>
public class FeatTests
{
    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    [Test]
    public void FeatTakesThePlaceOfTheWholeImprovement()
    {
        var fighter = Fighter(4);
        fighter.Set("Strength", 13);
        var improvement = fighter.ChoiceNamed("Ability Score Improvement");
        _rules.Options(improvement).Select(option => option.Name)
            .Should().Contain(["Strength +1", "Charisma +1", "Grappler"]);

        fighter.Choose(improvement, _rules.Layer("Grappler"));

        fighter.OpenChoices.Should().NotContain(choice => choice.Name == "Ability Score Improvement");
        fighter.FeatureNames().Should().Contain("Grappler");
        fighter.Sheet["Strength"].Should().Be(13, "the feat raises no ability score");
        fighter.FailedChecks().Should().BeEmpty();
    }

    [TestCase(new[] { "Grappler", "Strength +1" }, "not Grappler and Strength +1.")]
    [TestCase(new[] { "Strength +1" }, "not Strength +1.")]
    public void AnswerThatIsNeitherTwoIncreasesNorOneFeatIsRefused(string[] picks, string given)
    {
        var fighter = Fighter(4);

        fighter.Invoking(f => f.Choose(f.ChoiceNamed("Ability Score Improvement"), [.. picks.Select(_rules.Layer)]))
            .Should().Throw<ArgumentException>()
            .WithMessage($"For Ability Score Improvement, Fighter 4 asks for 2 of Ability Increase or 1 of Feat, {given}");
    }

    // A feat whose prerequisite is lost stays on the character, and cannot be used until the prerequisite is back.
    [Test]
    public void GrapplerNeedsStrength13()
    {
        var fighter = Fighter(4);
        fighter.Set("Strength", 12);
        fighter.Choose(fighter.ChoiceNamed("Ability Score Improvement"), _rules.Layer("Grappler"));

        fighter.FailedChecks().Should().Equal("Grappler: Grappler needs Strength 13 or higher");
        fighter.FeatureNames().Should().NotContain("Grappler");

        fighter.Set("Strength", 13);
        fighter.FailedChecks().Should().BeEmpty();
        fighter.FeatureNames().Should().Contain("Grappler");
    }

    // Feats are an optional rule. A table that plays without them adds No Feats, and a feat taken all the same fails its check.
    [Test]
    public void TableCanPlayWithoutFeats()
    {
        var fighter = Fighter(4).With(_rules, "No Feats");
        fighter.Set("Strength", 13);
        fighter.FailedChecks().Should().BeEmpty();

        fighter.Choose(fighter.ChoiceNamed("Ability Score Improvement"), _rules.Layer("Grappler"));

        fighter.Sheet["Feats"].Should().Be(1);
        fighter.FailedChecks().Should().Equal("No Feats: This table plays without feats");
    }

    [Test]
    public void FeatIsTakenOnce()
    {
        var fighter = Fighter(6);
        fighter.Choose(Improvement(fighter, "Fighter 4"), _rules.Layer("Grappler"));

        fighter.Invoking(f => f.Choose(Improvement(f, "Fighter 6"), _rules.Layer("Grappler")))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Grappler' is already picked for Ability Score Improvement of Fighter 4.");
    }

    [Test]
    public void FighterWithAFeatIsReadBackTheSame()
    {
        var fighter = Fighter(4);
        fighter.Set("Strength", 15);
        fighter.Choose(fighter.ChoiceNamed("Ability Score Improvement"), _rules.Layer("Grappler"));

        var text = CharacterFile.Write(fighter);
        var copy = CharacterFile.Read(text, _rules);

        text.Should().Contain("Ability Score Improvement: Grappler");
        copy.FeatureNames().Should().Equal(fighter.FeatureNames());
        copy.OpenChoices.Should().NotContain(choice => choice.Name == "Ability Score Improvement");
    }

    [TestCase("Barbarian")]
    [TestCase("Bard")]
    [TestCase("Cleric")]
    [TestCase("Druid")]
    [TestCase("Fighter")]
    [TestCase("Monk")]
    [TestCase("Paladin")]
    [TestCase("Ranger")]
    [TestCase("Rogue")]
    [TestCase("Sorcerer")]
    [TestCase("Warlock")]
    [TestCase("Wizard")]
    public void EveryAbilityScoreImprovementOffersTwoIncreasesOrOneFeat(string className)
    {
        var character = new Character(_rules.Layer("Base")).WithFirstClass(_rules, className)
            .WithLevels(_rules, className, 20);
        var improvements = character.Choices.Where(choice => choice.Name == "Ability Score Improvement").ToList();

        improvements.Should().NotBeEmpty();
        foreach (var improvement in improvements)
            improvement.Ways.Select(way => $"{character.PicksAsked(improvement, way)} of {string.Join(", ", way.From)}")
                .Should().Equal(["2 of Ability Increase", "1 of Feat"], improvement.Source);
        character.Sheet.Features.Where(feature => feature.Name == "Ability Score Improvement")
            .Should().OnlyContain(feature => feature.Description.Contains("take a feat instead"));
    }

    private Character Fighter(int level) =>
        new Character(_rules.Layer("Base")).WithFirstClass(_rules, "Fighter").WithLevels(_rules, "Fighter", level);

    private static Choice Improvement(Character character, string level) =>
        character.Choices.Single(choice => choice.Name == "Ability Score Improvement" && choice.Source == level);
}
