namespace MyRpg.Tests;

public class CantripTests
{
    // The 24 cantrips of the SRD 5.1.
    private static readonly string[] AllCantrips =
    [
        "Acid Splash", "Chill Touch", "Dancing Lights", "Druidcraft", "Eldritch Blast", "Fire Bolt",
        "Guidance", "Light", "Mage Hand", "Mending", "Message", "Minor Illusion",
        "Poison Spray", "Prestidigitation", "Produce Flame", "Ray of Frost", "Resistance", "Sacred Flame",
        "Shillelagh", "Shocking Grasp", "Spare the Dying", "Thaumaturgy", "True Strike", "Vicious Mockery",
    ];

    private readonly Rulebook _rules = TestRulebook.Dnd5e();

    // The class lists of the SRD 5.1, as the choice of the first level of each class offers them.
    [TestCase("Bard", new[] { "Dancing Lights", "Light", "Mage Hand", "Mending", "Message", "Minor Illusion",
        "Prestidigitation", "True Strike", "Vicious Mockery" })]
    [TestCase("Cleric", new[] { "Guidance", "Light", "Mending", "Resistance", "Sacred Flame", "Spare the Dying",
        "Thaumaturgy" })]
    [TestCase("Druid", new[] { "Druidcraft", "Guidance", "Mending", "Poison Spray", "Produce Flame", "Resistance",
        "Shillelagh" })]
    [TestCase("Sorcerer", new[] { "Acid Splash", "Chill Touch", "Dancing Lights", "Fire Bolt", "Light", "Mage Hand",
        "Mending", "Message", "Minor Illusion", "Poison Spray", "Prestidigitation", "Ray of Frost", "Shocking Grasp",
        "True Strike" })]
    [TestCase("Warlock", new[] { "Chill Touch", "Eldritch Blast", "Mage Hand", "Minor Illusion", "Poison Spray",
        "Prestidigitation", "True Strike" })]
    [TestCase("Wizard", new[] { "Acid Splash", "Chill Touch", "Dancing Lights", "Fire Bolt", "Light", "Mage Hand",
        "Mending", "Message", "Minor Illusion", "Poison Spray", "Prestidigitation", "Ray of Frost", "Shocking Grasp",
        "True Strike" })]
    public void ClassList(string className, string[] cantrips)
    {
        var caster = Caster(className, 1);

        _rules.Options(caster.ChoiceNamed("Cantrips")).Select(option => option.Name).Should().BeEquivalentTo(cantrips);
    }

    [Test]
    public void EveryCantripTellsTheFiveFactsInOrder()
    {
        foreach (var cantrip in AllCantrips)
            _rules.Layer(cantrip).About.Keys.Should()
                .Equal(["School", "Casting Time", "Range", "Components", "Duration"], cantrip);
    }

    // The facts of the SRD 5.1. The components are the letters: a material follows them in brackets.
    [TestCase("Acid Splash", "Conjuration", "1 action", "60 feet", "V, S", "Instantaneous")]
    [TestCase("Chill Touch", "Necromancy", "1 action", "120 feet", "V, S", "1 round")]
    [TestCase("Dancing Lights", "Evocation", "1 action", "120 feet", "V, S, M", "Concentration, up to 1 minute")]
    [TestCase("Druidcraft", "Transmutation", "1 action", "30 feet", "V, S", "Instantaneous")]
    [TestCase("Eldritch Blast", "Evocation", "1 action", "120 feet", "V, S", "Instantaneous")]
    [TestCase("Fire Bolt", "Evocation", "1 action", "120 feet", "V, S", "Instantaneous")]
    [TestCase("Guidance", "Divination", "1 action", "Touch", "V, S", "Concentration, up to 1 minute")]
    [TestCase("Light", "Evocation", "1 action", "Touch", "V, M", "1 hour")]
    [TestCase("Mage Hand", "Conjuration", "1 action", "30 feet", "V, S", "1 minute")]
    [TestCase("Mending", "Transmutation", "1 minute", "Touch", "V, S, M", "Instantaneous")]
    [TestCase("Message", "Transmutation", "1 action", "120 feet", "V, S, M", "1 round")]
    [TestCase("Minor Illusion", "Illusion", "1 action", "30 feet", "S, M", "1 minute")]
    [TestCase("Poison Spray", "Conjuration", "1 action", "10 feet", "V, S", "Instantaneous")]
    [TestCase("Prestidigitation", "Transmutation", "1 action", "10 feet", "V, S", "Up to 1 hour")]
    [TestCase("Produce Flame", "Conjuration", "1 action", "Self", "V, S", "10 minutes")]
    [TestCase("Ray of Frost", "Evocation", "1 action", "60 feet", "V, S", "Instantaneous")]
    [TestCase("Resistance", "Abjuration", "1 action", "Touch", "V, S, M", "Concentration, up to 1 minute")]
    [TestCase("Sacred Flame", "Evocation", "1 action", "60 feet", "V, S", "Instantaneous")]
    [TestCase("Shillelagh", "Transmutation", "1 bonus action", "Touch", "V, S, M", "1 minute")]
    [TestCase("Shocking Grasp", "Evocation", "1 action", "Touch", "V, S", "Instantaneous")]
    [TestCase("Spare the Dying", "Necromancy", "1 action", "Touch", "V, S", "Instantaneous")]
    [TestCase("Thaumaturgy", "Transmutation", "1 action", "30 feet", "V", "Up to 1 minute")]
    [TestCase("True Strike", "Divination", "1 action", "30 feet", "S", "Concentration, up to 1 round")]
    [TestCase("Vicious Mockery", "Enchantment", "1 action", "60 feet", "V", "Instantaneous")]
    public void Facts(string cantrip, string school, string castingTime, string range, string components, string duration)
    {
        var about = _rules.Layer(cantrip).About;

        about["School"].Should().Be(school);
        about["Casting Time"].Should().Be(castingTime);
        about["Range"].Should().Be(range);
        about["Components"].Split(" (")[0].Should().Be(components);
        about["Duration"].Should().Be(duration);
    }

    // Cantrips known in the table of each class of the SRD, at class levels 1, 4 and 10.
    [TestCase("Bard", 2, 3, 4)]
    [TestCase("Cleric", 3, 4, 5)]
    [TestCase("Druid", 2, 3, 4)]
    [TestCase("Sorcerer", 4, 5, 6)]
    [TestCase("Warlock", 2, 3, 4)]
    [TestCase("Wizard", 3, 4, 5)]
    public void HowManyToPickFollowsTheClassLevel(string className, int first, int fourth, int tenth)
    {
        CantripsAsked(className, 1).Should().Be(first);
        CantripsAsked(className, 3).Should().Be(first);
        CantripsAsked(className, 4).Should().Be(fourth);
        CantripsAsked(className, 9).Should().Be(fourth);
        CantripsAsked(className, 10).Should().Be(tenth);
        CantripsAsked(className, 20).Should().Be(tenth);
    }

    [Test]
    public void PickedCantripsStayWhileALevelAsksForOneMore()
    {
        var wizard = Caster("Wizard", 3);
        wizard.Choose(wizard.ChoiceNamed("Cantrips"), Layers("Fire Bolt", "Light", "Mage Hand"));
        wizard.OpenChoices.Should().NotContain(choice => choice.Name == "Cantrips");

        wizard.Add(_rules.Layer("Wizard 4"));

        wizard.OpenChoices.Should().Contain(choice => choice.Name == "Cantrips", "a wizard of level 4 knows four");
        wizard.FeatureNames().Should().Contain(["Fire Bolt", "Light", "Mage Hand"], "the three stay until the next answer");

        wizard.Choose(wizard.ChoiceNamed("Cantrips"), Layers("Fire Bolt", "Light", "Mage Hand", "Ray of Frost"));
        wizard.OpenChoices.Should().NotContain(choice => choice.Name == "Cantrips");
    }

    [Test]
    public void CircleOfTheLandAsksForOneMore()
    {
        var druid = Caster("Druid", 2);

        druid.Choose(druid.ChoiceNamed("Druid Circle"), _rules.Layer("Circle of the Land"));

        druid.PicksAsked(druid.ChoiceNamed("Cantrips")).Should().Be(3, "2 of the druid, and the bonus cantrip");
    }

    // The dice of a cantrip at each character level: one more at levels 5, 11 and 17.
    [TestCase(1, 1)]
    [TestCase(4, 1)]
    [TestCase(5, 2)]
    [TestCase(10, 2)]
    [TestCase(11, 3)]
    [TestCase(16, 3)]
    [TestCase(17, 4)]
    [TestCase(20, 4)]
    public void DamageFollowsTheCharacterLevel(int level, int dice)
    {
        // A high elf fighter: the levels are of a class that casts nothing.
        var elf = new Character(_rules.Layer("Base")).WithLevels(_rules, "Fighter", level);
        elf.Add(_rules.Layer("Elf"));
        elf.Choose(elf.ChoiceNamed("Subrace"), _rules.Layer("High Elf"));
        elf.Choose(elf.ChoiceNamed("Cantrip"), _rules.Layer("Fire Bolt"));

        elf.Sheet["CantripDice"].Should().Be(dice);
        elf.DescriptionOf("Fire Bolt").Should().Contain($"takes {dice}d10 fire damage");
    }

    // Every cantrip that grows, at character level 11.
    [TestCase("Acid Splash", "takes 3d6 acid damage")]
    [TestCase("Chill Touch", "takes 3d8 necrotic damage")]
    [TestCase("Eldritch Blast", "The number of beams is 3.")]
    [TestCase("Fire Bolt", "takes 3d10 fire damage")]
    [TestCase("Poison Spray", "takes 3d12 poison damage")]
    [TestCase("Produce Flame", "deals 3d8 fire damage")]
    [TestCase("Ray of Frost", "takes 3d8 cold damage")]
    [TestCase("Sacred Flame", "takes 3d8 radiant damage")]
    [TestCase("Shocking Grasp", "takes 3d8 lightning damage")]
    [TestCase("Vicious Mockery", "takes 3d4 psychic damage")]
    public void CantripThatGrowsSaysItsDice(string cantrip, string text)
    {
        var character = new Character(_rules.Layer("Base")).WithLevels(_rules, "Fighter", 11);

        character.Add(_rules.Layer(cantrip));

        character.DescriptionOf(cantrip).Should().Contain(text);
    }

    [Test]
    public void OnlyTheCantripsThatGrowBringTheDice()
    {
        AllCantrips.Where(cantrip => _rules.Layer(cantrip).Brings.Any(brought => brought.Name == "Cantrip Dice"))
            .Should().Equal("Acid Splash", "Chill Touch", "Eldritch Blast", "Fire Bolt", "Poison Spray", "Produce Flame",
                "Ray of Frost", "Sacred Flame", "Shocking Grasp", "Vicious Mockery");

        var wizard = Caster("Wizard", 1);
        wizard.Choose(wizard.ChoiceNamed("Cantrips"), Layers("Light", "Mage Hand", "Message"));
        wizard.Sheet.Defines("CantripDice").Should().BeFalse("none of the three deals damage");

        wizard.Choose(wizard.ChoiceNamed("Cantrips"), Layers("Light", "Mage Hand", "Fire Bolt"));
        wizard.Sheet.Explain("CantripDice").Single().Source.Should().Be("Wizard 1: Fire Bolt: Cantrip Dice");
    }

    [Test]
    public void HighElfPicksOneWizardCantrip()
    {
        var elf = new Character(_rules.Layer("Base"));
        elf.Add(_rules.Layer("Elf"));
        elf.Choose(elf.ChoiceNamed("Subrace"), _rules.Layer("High Elf"));
        var cantrip = elf.ChoiceNamed("Cantrip");
        elf.PicksAsked(cantrip).Should().Be(1);
        _rules.Options(cantrip).Should().HaveCount(14, "the wizard list");

        elf.Invoking(e => e.Choose(cantrip, _rules.Layer("Sacred Flame")))
            .Should().Throw<ArgumentException>().WithMessage("High Elf does not offer 'Sacred Flame' for Cantrip.");

        elf.Choose(cantrip, _rules.Layer("Prestidigitation"));
        elf.FeatureNames().Should().Contain(["Cantrip", "Prestidigitation"]);
        elf.OpenChoices.Select(choice => choice.Name).Should().Equal("First Class", "Extra Language");
    }

    [Test]
    public void TieflingKnowsThaumaturgy()
    {
        var tiefling = new Character(_rules.Layer("Base"));

        tiefling.Add(_rules.Layer("Tiefling"));

        tiefling.FeatureNames().Should().Contain(["Infernal Legacy", "Thaumaturgy"]);
        tiefling.Sheet.About.Should().ContainKey("Thaumaturgy", "its facts come with it");
        tiefling.Sheet.Defines("CantripDice").Should().BeFalse("thaumaturgy deals no damage");
    }

    [Test]
    public void TieflingClericPicksAnotherCantripThanThaumaturgy()
    {
        var cleric = Caster("Cleric", 1);
        cleric.Add(_rules.Layer("Tiefling"));
        var cantrips = cleric.ChoiceNamed("Cantrips");

        cleric.Invoking(c => c.Choose(cantrips, Layers("Thaumaturgy", "Light", "Guidance")))
            .Should().Throw<ArgumentException>().WithMessage("'Thaumaturgy' already comes with Tiefling.");

        cleric.Choose(cantrips, Layers("Sacred Flame", "Light", "Guidance"));
        cleric.OpenChoices.Should().NotContain(choice => choice.Name == "Cantrips");
    }

    [Test]
    public void PactOfTheTomeOffersEveryCantripOnce()
    {
        var warlock = Caster("Warlock", 3);
        warlock.Choose(warlock.ChoiceNamed("Pact Boon"), _rules.Layer("Pact of the Tome"));
        var book = warlock.Choices.Single(choice => choice.Source == "Pact of the Tome");

        book.Name.Should().Be("Cantrips");
        warlock.PicksAsked(book).Should().Be(3);
        _rules.Options(book).Select(option => option.Name).Should()
            .OnlyHaveUniqueItems("Mending is on five lists, and is still one cantrip")
            .And.BeEquivalentTo(AllCantrips, "the lists of all the classes hold every cantrip");

        warlock.Choose(book, Layers("Sacred Flame", "Druidcraft", "Vicious Mockery"));
        warlock.FeatureNames().Should().Contain(["Sacred Flame", "Druidcraft", "Vicious Mockery"]);
    }

    [Test]
    public void PactOfTheTomeCannotTakeACantripTheWarlockKnows()
    {
        var warlock = Caster("Warlock", 3);
        warlock.Choose(warlock.ChoiceNamed("Cantrips"), Layers("Eldritch Blast", "Mage Hand"));
        warlock.Choose(warlock.ChoiceNamed("Pact Boon"), _rules.Layer("Pact of the Tome"));
        var book = warlock.Choices.Single(choice => choice.Source == "Pact of the Tome");

        warlock.Invoking(w => w.Choose(book, Layers("Mage Hand", "Guidance", "Light")))
            .Should().Throw<ArgumentException>().WithMessage("'Mage Hand' is already picked for Cantrips of Warlock 1.");
    }

    [Test]
    public void CantripTakenForOneClassIsRefusedForAnother()
    {
        var character = Caster("Wizard", 1).WithLevels(_rules, "Sorcerer", 1);
        character.Choose(CantripsOf(character, "Wizard 1"), Layers("Fire Bolt", "Light", "Mage Hand"));
        var sorcerer = CantripsOf(character, "Sorcerer 1");

        character.Invoking(c => c.Choose(sorcerer, Layers("Fire Bolt", "Ray of Frost", "Shocking Grasp", "Acid Splash")))
            .Should().Throw<ArgumentException>().WithMessage("'Fire Bolt' is already picked for Cantrips of Wizard 1.");

        character.Choose(sorcerer, Layers("Chill Touch", "Ray of Frost", "Shocking Grasp", "Acid Splash"));
        character.OpenChoices.Should().NotContain(choice => choice.Name == "Cantrips");
    }

    private Character Caster(string className, int level) =>
        new Character(_rules.Layer("Base")).WithFirstClass(_rules, className).WithLevels(_rules, className, level);

    private int CantripsAsked(string className, int level)
    {
        var caster = Caster(className, level);
        return caster.PicksAsked(caster.ChoiceNamed("Cantrips"));
    }

    private static Choice CantripsOf(Character character, string level) =>
        character.Choices.Single(choice => choice.Name == "Cantrips" && choice.Source == level);

    private Layer[] Layers(params string[] names) => names.Select(_rules.Layer).ToArray();
}
