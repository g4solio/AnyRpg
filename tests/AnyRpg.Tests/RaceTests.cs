namespace AnyRpg.Tests;

/// <summary>What every race of races/ says alike: its languages, the facts about it, and that a subrace needs its race.</summary>
public class RaceTests
{
    private static readonly string[] Races =
        ["Dwarf", "Elf", "Halfling", "Human", "Dragonborn", "Gnome", "Half-Elf", "Half-Orc", "Tiefling"];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // Each language is a layer that comes with the race and says what the character speaks.
    [TestCase("Dwarf", new[] { "Common", "Dwarvish" })]
    [TestCase("Elf", new[] { "Common", "Elvish" })]
    [TestCase("Halfling", new[] { "Common", "Halfling" })]
    [TestCase("Human", new[] { "Common" })]
    [TestCase("Dragonborn", new[] { "Common", "Draconic" })]
    [TestCase("Gnome", new[] { "Common", "Gnomish" })]
    [TestCase("Half-Elf", new[] { "Common", "Elvish" })]
    [TestCase("Half-Orc", new[] { "Common", "Orc" })]
    [TestCase("Tiefling", new[] { "Common", "Infernal" })]
    public void EachRaceBringsItsLanguages(string race, string[] languages)
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, race);

        character.Sheet.Features.Where(feature => feature.Source.EndsWith(" Language")).Select(feature => feature.Name)
            .Should().Equal(languages);
    }

    // How old its people grow, how they lean and how big they are: facts no rule reads.
    [Test]
    public void EachRaceSaysItsAgeAlignmentAndSize([ValueSource(nameof(Races))] string race)
    {
        var about = new Character(_rules.Layer("Base")).With(_rules, race).Sheet.About[race];

        about.Keys.Should().Equal("Age", "Alignment", "Size");
        about["Size"].Should().StartWith(race is "Halfling" or "Gnome" ? "Small" : "Medium");
    }

    // The size the race says is SizeCategory too, which the rules read: 1 Small, 2 Medium.
    [Test]
    public void EachRaceHasTheSizeItSays([ValueSource(nameof(Races))] string race)
    {
        var sheet = new Character(_rules.Layer("Base")).With(_rules, race).Sheet;

        sheet["SizeCategory"].Should().Be(sheet.About[race]["Size"].StartsWith("Small") ? 1 : 2);
    }

    // A subrace, an ancestry or the half-elf's point more is part of its race. Alone, it fails no other check:
    // a subrace adds nothing to Races.
    [TestCase("Hill Dwarf", "Dwarf")]
    [TestCase("High Elf", "Elf")]
    [TestCase("Lightfoot", "Halfling")]
    [TestCase("Rock Gnome", "Gnome")]
    [TestCase("Black Dragon Ancestry", "Dragonborn")]
    [TestCase("Blue Dragon Ancestry", "Dragonborn")]
    [TestCase("Brass Dragon Ancestry", "Dragonborn")]
    [TestCase("Bronze Dragon Ancestry", "Dragonborn")]
    [TestCase("Copper Dragon Ancestry", "Dragonborn")]
    [TestCase("Gold Dragon Ancestry", "Dragonborn")]
    [TestCase("Green Dragon Ancestry", "Dragonborn")]
    [TestCase("Red Dragon Ancestry", "Dragonborn")]
    [TestCase("Silver Dragon Ancestry", "Dragonborn")]
    [TestCase("White Dragon Ancestry", "Dragonborn")]
    [TestCase("Half-Elf Strength +1", "Half-Elf")]
    [TestCase("Half-Elf Dexterity +1", "Half-Elf")]
    [TestCase("Half-Elf Constitution +1", "Half-Elf")]
    [TestCase("Half-Elf Intelligence +1", "Half-Elf")]
    [TestCase("Half-Elf Wisdom +1", "Half-Elf")]
    public void SubraceNeedsItsRace(string subrace, string race)
    {
        var character = new Character(_rules.Layer("Base")).With(_rules, subrace);

        character.FailedChecks().Should().Equal($"{subrace}: Requires {race}");

        character.Add(_rules.Layer(race));
        character.FailedChecks().Should().BeEmpty();
    }

    // The human, the half-elf and the high elf learn one more language, a standard one. An exotic one needs the GM's
    // permission: the table rule gives it. One the race has already is refused, and the player picks another.
    [TestCase("Human", "Human")]
    [TestCase("Half-Elf", "Half-Elf")]
    [TestCase("High Elf", "Elf")]
    public void ExtraLanguageIsStandardOrExoticWithTheTableRule(string race, string bringsCommon)
    {
        var character = WithRace(race);
        var extra = character.ChoiceNamed("Extra Language");
        var languages = _rules.Options(extra).ToList();
        languages.Should().HaveCount(8).And.OnlyContain(language => language.Groups.Contains("Standard Language"));

        character.Invoking(c => c.Choose(extra, _rules.Layer("Common Language")))
            .Should().Throw<ArgumentException>().WithMessage($"'Common Language' already comes with {bringsCommon}.");
        character.Invoking(c => c.Choose(extra, _rules.Layer("Sylvan Language")))
            .Should().Throw<ArgumentException>().WithMessage($"{race} does not offer 'Sylvan Language' for Extra Language.");

        character.Add(_rules.Layer("Exotic Languages Allowed"));
        extra = character.ChoiceNamed("Extra Language");
        _rules.Options(extra).Should().HaveCount(16, "the eight exotic languages too");

        character.Choose(extra, _rules.Layer("Sylvan Language"));
        character.DescriptionOf("Sylvan").Should().Be("You speak, read and write Sylvan.");
        character.Sheet.About["Sylvan Language"]["Script"].Should().Be("Elvish");
    }

    private Character WithRace(string race)
    {
        var character = new Character(_rules.Layer("Base"));
        if (race != "High Elf")
            return character.With(_rules, race);

        character.Add(_rules.Layer("Elf"));
        character.Choose(character.ChoiceNamed("Subrace"), _rules.Layer("High Elf"));
        return character;
    }
}
