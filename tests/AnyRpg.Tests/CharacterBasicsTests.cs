namespace AnyRpg.Tests;

/// <summary>A character on the made-up rules of the tests folder: scores, armor class, hit points, a skill, the Paladin.</summary>
public class CharacterBasicsTests
{
    private Rulebook _rules = null!;
    private Character _character = null!;

    [SetUp]
    public void SetUp()
    {
        _rules = TestRulebook.Load();
        _character = new Character(_rules.Layer("Base"));
    }

    [Test]
    public void ModifierFollowsTheScore()
    {
        var expectedModifier = -5;

        for (var score = 1; score <= 20; score++)
        {
            if (score % 2 == 0)
                expectedModifier++;

            _character.Set("Dexterity", score);

            _character.Sheet["DexterityMod"].Should().Be(expectedModifier);
        }
    }

    [Test]
    public void ArmorClassFollowsDexterity()
    {
        _character.Set("Dexterity", 15);

        _character.Sheet["Dexterity"].Should().Be(15);
        _character.Sheet["AC"].Should().Be(12, "15 => +2, 10 + 2 = 12");
    }

    [Test]
    public void HitPointsFollowConstitution()
    {
        _character.Set("Constitution", 9);

        _character.Sheet["HP"].Should().Be(9, "9 => -1, 10 - 1 = 9");

        _character.Add(_rules.Layer("Dwarf"));

        _character.Sheet["HP"].Should().Be(10, "Dwarf => Const + 2 = 11, 11 => + 0, 10 + 0 = 10");
    }

    [Test]
    public void ProficiencyGrowsWithLevel()
    {
        _character.Add(_rules.Layer("Paladin 1"));

        _character.Sheet["Proficiency"].Should().Be(2);

        for (var level = 2; level <= 10; level++)
            _character.Add(_rules.Layer($"Paladin {level}"));

        _character.Sheet["Proficiency"].Should().Be(4);
    }

    [Test]
    public void SkillAddsProficiencyWhenProficient()
    {
        _character.Set("Dexterity", 15);
        _character.Set("Strength", 15);
        _character.Add(_rules.Layer("Paladin 1"));

        _character.Sheet["Acrobatics"].Should().Be(2, "15 => +2");
        _character.Sheet["Athletics"].Should().Be(2, "15 => +2");

        _character.Set("Dexterity", 16);

        _character.Sheet["Acrobatics"].Should().Be(3, "16 => +3");

        _character.Set("AcrobaticsProficiency", 1);
        _character.Sheet["Acrobatics"].Should().Be(5, "16 => +3 + proficiency");

        _character.Set("AthleticsProficiency", 1);
        _character.Sheet["Athletics"].Should().Be(4, "15 => +2 + proficiency");

        for (var level = 2; level <= 20; level++)
            _character.Add(_rules.Layer($"Paladin {level}"));

        _character.Sheet["Acrobatics"].Should().Be(9, "16 => +3 + proficiency at level 20");
        _character.Sheet["Athletics"].Should().Be(8, "15 => +2 + proficiency at level 20");
    }

    [Test]
    public void PaladinLevelsAddToArmorClass()
    {
        _character.Set("Dexterity", 15);

        _character.Sheet["AC"].Should().Be(12, "15 => +2, 10 + 2 = 12");

        _character.Add(_rules.Layer("Paladin 1"));
        _character.Sheet["AC"].Should().Be(13, "15 => +2, 10 + 2 = 12 + Paladin");

        _character.Set("Dexterity", 16);
        _character.Sheet["AC"].Should().Be(14, "16 => +3, 10 + 3 = 13 + Paladin");

        _character.Add(_rules.Layer("Paladin 2"));
        _character.Sheet["Level"].Should().Be(2);
        _character.Sheet["AC"].Should().Be(15, "16 => +3, 10 + 3 = 13 + Paladin + Paladin lv2");
    }

    [Test]
    public void DwarfAndPaladinAddUp()
    {
        _character.Set("Constitution", 9);
        _character.Set("Dexterity", 9);

        _character.Sheet["HP"].Should().Be(9, "9 => -1, 10 - 1 = 9");

        _character.Add(_rules.Layer("Dwarf"));

        _character.Sheet["HP"].Should().Be(10, "Dwarf => Const + 2 = 11, 11 => + 0, 10 + 0 = 10");
        _character.Sheet["AC"].Should().Be(9, "9 => -1, 10 - 1 = 9");

        _character.Add(_rules.Layer("Paladin 1"));

        _character.Sheet["AC"].Should().Be(10, "9 + Paladin");
    }

    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void NumberTypedInMustBeFinite(double amount)
    {
        var typing = () => _character.Set("Dexterity", amount);

        typing.Should().Throw<ArgumentException>().WithMessage("'Dexterity' needs a finite number.");
    }

    [TestCase("")]
    [TestCase(" ")]
    public void NumberTypedInNeedsAName(string name)
    {
        var typing = () => _character.Set(name, 5);

        typing.Should().Throw<ArgumentException>("no formula can read a name of only spaces")
            .WithMessage("A value needs a name.");
    }

    [Test]
    public void TextAboutTheCharacterIsKeptAndIsNoValueOfTheSheet()
    {
        _character.Describe("Name", "Brena");
        _character.Describe("Alignment", "Lawful Good");
        _character.Describe("Name", "Brena of the Hills");

        _character.About.Select(text => $"{text.Key}: {text.Value}")
            .Should().Equal("Name: Brena of the Hills", "Alignment: Lawful Good");
        _character.Sheet.Defines("Name").Should().BeFalse("no rule reads a text");
    }

    [TestCase("")]
    [TestCase(" \n")]
    public void EmptyTextTakesTheTextAway(string empty)
    {
        _character.Describe("Name", "Brena");

        _character.Describe("Name", empty);

        _character.About.Should().BeEmpty("a text of only spaces and line ends is empty too");
    }

    [Test]
    public void LinesOfATextEndTheSameOnEveryMachine()
    {
        _character.Describe("Story", "Born in the hills.\r\nLeft at sixteen.");

        _character.About["Story"].Should().Be("Born in the hills.\nLeft at sixteen.", "a file gives the lines back this way");
    }

    [TestCase("")]
    [TestCase(" ")]
    public void TextAboutTheCharacterNeedsAName(string name)
    {
        var describing = () => _character.Describe(name, "Brena");

        describing.Should().Throw<ArgumentException>().WithMessage("A text needs a name.");
    }

    [Test]
    public void LayerCanBeTakenOff()
    {
        _character.Set("Constitution", 9);
        _character.Add(_rules.Layer("Dwarf"));

        _character.Remove(_rules.Layer("Dwarf"));

        _character.Sheet["HP"].Should().Be(9, "without the Dwarf: 9 => -1, 10 - 1 = 9");
    }

    [Test]
    public void LayerTheCharacterDoesNotHaveCannotBeTakenOff()
    {
        var takingOff = () => _character.Remove(_rules.Layer("Dwarf"));

        takingOff.Should().Throw<ArgumentException>()
            .WithMessage("'Dwarf' was not added to the character, so it cannot be taken off.");
    }

    // The character has the layer, but only as an answer: the message does not say it has none.
    [Test]
    public void PickedLayerCannotBeTakenOff()
    {
        var rules = Rulebook.Parse("""
            name: Base
            choose:
              Homeland:
                pick: 1
                from: Hill Folk
            ---
            name: Hill Folk
            """);
        var character = new Character(rules.Layer("Base"));
        character.Choose(character.Choices.Single(), rules.Layer("Hill Folk"));

        var takingOff = () => character.Remove(rules.Layer("Hill Folk"));

        takingOff.Should().Throw<ArgumentException>()
            .WithMessage("'Hill Folk' was not added to the character, so it cannot be taken off.");
    }
}
