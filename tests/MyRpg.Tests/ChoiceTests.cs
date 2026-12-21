namespace MyRpg.Tests;

public class ChoiceTests
{
    private Rulebook _rules = null!;
    private Character _rogue = null!;

    [SetUp]
    public void Rogue()
    {
        _rules = Rulebook.Parse("""
            name: Base
            sheet:
              Stealth: 0
              Arcana: 0
              History: 0
            ---
            name: Rogue
            choose:
              Skills:
                pick: 2
                from: [Stealth Training, Arcana Training]
              Hobby:
                pick: 1
                from: Training
            ---
            name: Stealth Training
            groups: Training
            sheet:
              Stealth: { add: 2 }
            ---
            name: Arcana Training
            groups: Training
            sheet:
              Arcana: { add: 2 }
            ---
            name: History Training
            groups: Training
            sheet:
              History: { add: 2 }
            """);
        _rogue = new Character(_rules.Layer("Base"));
        _rogue.Add(_rules.Layer("Rogue"));
    }

    [Test]
    public void PickedLayersJoinTheCharacter()
    {
        _rogue.OpenChoices.Select(choice => choice.Name).Should().Equal("Skills", "Hobby");

        _rogue.Choose(_rogue.ChoiceNamed("Skills"), _rules.Layer("Stealth Training"), _rules.Layer("Arcana Training"));

        _rogue.Sheet["Stealth"].Should().Be(2);
        _rogue.Sheet["Arcana"].Should().Be(2);
        _rogue.Sheet["History"].Should().Be(0, "not picked");
        _rogue.Sheet.Explain("Stealth").Select(step => step.Source)
            .Should().Equal(["Base", "Rogue: Stealth Training"], "a pick is shown with the layer that asked for it");
        _rogue.OpenChoices.Select(choice => choice.Name).Should().Equal("Hobby");
    }

    [Test]
    public void AnswersLeaveWithALayerThatIsTakenOff()
    {
        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), _rules.Layer("History Training"));

        _rogue.Remove(_rules.Layer("Rogue"));

        _rogue.Sheet["History"].Should().Be(0, "what the Rogue picked leaves with it");
        _rogue.Choices.Should().BeEmpty();

        _rogue.Add(_rules.Layer("Rogue"));

        _rogue.Sheet["History"].Should().Be(0, "the answer went with the Rogue, as a character file does not keep it");
        _rogue.OpenChoices.Select(choice => choice.Name).Should().Equal("Skills", "Hobby");
    }

    [Test]
    public void AnswersOfWhatALayerPickedLeaveWithIt()
    {
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Human
            choose:
              Feat:
                pick: 1
                from: Skilled
            ---
            name: Skilled
            choose:
              Skill:
                pick: 1
                from: Stealth Training
            ---
            name: Stealth Training
            """);
        var human = rules.CharacterWith("Human");
        human.Choose(human.ChoiceNamed("Feat"), rules.Layer("Skilled"));
        human.Choose(human.ChoiceNamed("Skill"), rules.Layer("Stealth Training"));

        human.Remove(rules.Layer("Human"));
        human.Add(rules.Layer("Human"));
        human.Choose(human.ChoiceNamed("Feat"), rules.Layer("Skilled"));

        human.OpenChoices.Select(choice => choice.Name).Should().Equal(["Skill"], "the feat asks its question again");
    }

    [Test]
    public void GroupOffersEveryLayerInIt()
    {
        _rules.Options(_rogue.ChoiceNamed("Hobby")).Select(layer => layer.Name)
            .Should().Equal("Stealth Training", "Arcana Training", "History Training");

        _rules.Options(_rogue.ChoiceNamed("Skills")).Select(layer => layer.Name)
            .Should().Equal("Stealth Training", "Arcana Training");
    }

    [Test]
    public void LayerCanBeInManyGroups()
    {
        var rules = Rulebook.Parse("""
            name: Wizard
            choose:
              Spell:
                pick: 1
                from: Wizard Spell
            ---
            name: Sorcerer
            choose:
              Spell:
                pick: 1
                from: Sorcerer Spell
            ---
            name: Fire Bolt
            groups: [Wizard Spell, Sorcerer Spell]
            ---
            name: Mending
            groups: Wizard Spell
            """);

        Offered("Wizard").Should().Equal("Fire Bolt", "Mending");
        Offered("Sorcerer").Should().Equal("Fire Bolt");

        IEnumerable<string> Offered(string layer) =>
            rules.Options(rules.Layer(layer).Choices.Single()).Select(option => option.Name);
    }

    [Test]
    public void LayerThatStacksCanBePickedManyTimes()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Strength: 10
              Dexterity: 10
            ---
            name: Veteran
            choose:
              Training:
                pick: 3
                from: Increase
            ---
            name: Strength +1
            groups: Increase
            stacks: true
            sheet:
              Strength: { add: 1 }
            ---
            name: Dexterity +1
            groups: Increase
            stacks: true
            sheet:
              Dexterity: { add: 1 }
            """);
        var veteran = new Character(rules.Layer("Base"));
        veteran.Add(rules.Layer("Veteran"));
        var training = veteran.Choices.Single();

        var strength = rules.Layer("Strength +1");

        veteran.Choose(training, strength, strength, strength);
        veteran.Sheet["Strength"].Should().Be(13, "10 + 1 + 1 + 1");
        veteran.Sheet.Explain("Strength").Select(step => step.Source)
            .Should().Equal("Base", "Veteran: Strength +1", "Veteran: Strength +1", "Veteran: Strength +1");

        veteran.Choose(training, strength, strength, rules.Layer("Dexterity +1"));
        veteran.Sheet["Strength"].Should().Be(12, "10 + 1 + 1");
        veteran.Sheet["Dexterity"].Should().Be(11, "10 + 1");
    }

    [Test]
    public void LayerThatDoesNotStackIsPickedForOneChoiceOnly()
    {
        var stealth = _rules.Layer("Stealth Training");
        var arcana = _rules.Layer("Arcana Training");
        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), stealth);

        _rogue.Invoking(rogue => rogue.Choose(_rogue.ChoiceNamed("Skills"), stealth, arcana))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Stealth Training' is already picked for Hobby of Rogue.");

        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), stealth);
        _rogue.Sheet["Stealth"].Should().Be(2, "the same choice can be answered again");

        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), _rules.Layer("History Training"));
        _rogue.Choose(_rogue.ChoiceNamed("Skills"), stealth, arcana);
        _rogue.OpenChoices.Should().BeEmpty("the new answer of Hobby let go of Stealth Training");
    }

    [Test]
    public void LayerThatStacksCanBePickedForManyChoices()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Strength: 10
            ---
            name: Veteran
            choose:
              Training:
                pick: 1
                from: Strength +1
            ---
            name: Hero
            choose:
              Gift:
                pick: 1
                from: Strength +1
            ---
            name: Strength +1
            stacks: true
            sheet:
              Strength: { add: 1 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Veteran"));
        character.Add(rules.Layer("Hero"));
        var strength = rules.Layer("Strength +1");

        character.Choose(character.ChoiceNamed("Training"), strength);
        character.Choose(character.ChoiceNamed("Gift"), strength);

        character.Sheet["Strength"].Should().Be(12, "10 + 1 + 1");
    }

    [Test]
    public void LayerThatDoesNotStackIsOnTheCharacterOnlyOnce()
    {
        const string alreadyThere = "'Stealth Training' is already on the character, and it does not stack.";
        var stealth = _rules.Layer("Stealth Training");
        _rogue.Add(stealth);

        _rogue.Invoking(rogue => rogue.Add(stealth))
            .Should().Throw<ArgumentException>().WithMessage(alreadyThere);
        _rogue.Invoking(rogue => rogue.Choose(_rogue.ChoiceNamed("Hobby"), stealth))
            .Should().Throw<ArgumentException>().WithMessage(alreadyThere);
        _rogue.Sheet["Stealth"].Should().Be(2, "it counts once");

        _rogue.Remove(stealth);
        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), stealth);

        _rogue.Invoking(rogue => rogue.Add(stealth))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Stealth Training' is already picked for Hobby of Rogue.");
    }

    [Test]
    public void LayerTheCharacterHasAlreadyCannotBePicked()
    {
        _rogue.Add(_rules.Layer("Arcana Training"));
        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), _rules.Layer("Stealth Training"));

        CanBePicked("Hobby").Should().Equal(
            ["Stealth Training", "History Training"], "Hobby can be answered again with its own pick, and Arcana Training was added");
        CanBePicked("Skills").Should().BeEmpty("Hobby holds Stealth Training");

        IEnumerable<string> CanBePicked(string name)
        {
            var choice = _rogue.ChoiceNamed(name);
            return _rules.Options(choice).Where(option => _rogue.CanPick(choice, option)).Select(option => option.Name);
        }
    }

    [Test]
    public void LayerAddedAgainDoesNotHoldALayerAddedInTheMeantime()
    {
        var history = _rules.Layer("History Training");
        _rogue.Choose(_rogue.ChoiceNamed("Skills"), _rules.Layer("Stealth Training"), _rules.Layer("Arcana Training"));
        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), history);

        _rogue.Remove(_rules.Layer("Rogue"));
        _rogue.Add(history);
        _rogue.Add(_rules.Layer("Rogue"));

        _rogue.OpenChoices.Select(choice => choice.Name).Should().Equal(
            ["Skills", "Hobby"], "the Rogue asks its choices again");
        _rogue.Sheet["History"].Should().Be(2, "the character has History Training once, as it was added");

        _rogue.Invoking(rogue => rogue.Choose(rogue.ChoiceNamed("Hobby"), history))
            .Should().Throw<ArgumentException>()
            .WithMessage("'History Training' is already on the character, and it does not stack.");
    }

    [Test]
    public void LayerAddedAgainDoesNotHoldALayerPickedElsewhereInTheMeantime()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              History: 0
            ---
            name: Rogue
            choose:
              Hobby:
                pick: 1
                from: Training
            ---
            name: Scholar
            choose:
              Study:
                pick: 1
                from: Training
            ---
            name: History Training
            groups: Training
            sheet:
              History: { add: 2 }
            ---
            name: Arcana Training
            groups: Training
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Rogue"));
        character.Add(rules.Layer("Scholar"));
        var history = rules.Layer("History Training");

        character.Choose(character.ChoiceNamed("Hobby"), history);
        character.Remove(rules.Layer("Rogue"));
        character.Choose(character.ChoiceNamed("Study"), history);
        character.Add(rules.Layer("Rogue"));

        character.OpenChoices.Select(choice => choice.Name).Should().Equal(
            ["Hobby"], "the Rogue asks again, and Study keeps History Training");
        character.Sheet["History"].Should().Be(2, "the character has History Training once, as Study picked it");

        character.Choose(character.ChoiceNamed("Hobby"), rules.Layer("Arcana Training"));
        character.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void ChoosingAgainReplacesTheAnswer()
    {
        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), _rules.Layer("History Training"));
        _rogue.Choose(_rogue.ChoiceNamed("Hobby"), _rules.Layer("Stealth Training"));

        _rogue.Sheet["History"].Should().Be(0, "the first answer is gone");
        _rogue.Sheet["Stealth"].Should().Be(2);
    }

    [Test]
    public void WrongPicksAreRejected()
    {
        var skills = _rogue.ChoiceNamed("Skills");
        var stealth = _rules.Layer("Stealth Training");

        _rogue.Invoking(rogue => rogue.Choose(skills, stealth))
            .Should().Throw<ArgumentException>().WithMessage("Rogue asks for 2 Skills, not 1.");

        _rogue.Invoking(rogue => rogue.Choose(skills, stealth, _rules.Layer("History Training")))
            .Should().Throw<ArgumentException>().WithMessage("Rogue does not offer 'History Training' for Skills.");

        _rogue.Invoking(rogue => rogue.Choose(skills, stealth, stealth))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Stealth Training' can be picked only once for Skills of Rogue.");

        new Character(_rules.Layer("Base")).Invoking(nobody => nobody.Choose(skills, stealth, stealth))
            .Should().Throw<ArgumentException>().WithMessage("No layer of the character asks for Skills of Rogue.");
    }

    [Test]
    public void ChangedCopyOfAChoiceDoesNotBendTheRules()
    {
        var stealth = _rules.Layer("Stealth Training");
        var skills = _rogue.ChoiceNamed("Skills");

        _rogue.Invoking(rogue => rogue.Choose(skills with { Ways = [skills.Ways[0] with { Pick = _ => 1 }] }, stealth))
            .Should().Throw<ArgumentException>().WithMessage("Rogue asks for 2 Skills, not 1.");

        _rogue.Invoking(rogue => rogue.Choose(
                skills with { Ways = [skills.Ways[0] with { From = ["Training"] }] }, stealth, _rules.Layer("History Training")))
            .Should().Throw<ArgumentException>().WithMessage("Rogue does not offer 'History Training' for Skills.");
    }

    [Test]
    public void AnswerDoesNotFollowTheCallersArray()
    {
        var picks = new[] { _rules.Layer("Stealth Training"), _rules.Layer("Arcana Training") };
        _rogue.Choose(_rogue.ChoiceNamed("Skills"), picks);

        picks[0] = _rules.Layer("History Training");

        _rogue.Sheet["Stealth"].Should().Be(2, "the answer was Stealth when it was given");
        _rogue.Sheet["History"].Should().Be(0);
    }

    [Test]
    public void PickThatLeadsBackToItsAskerIsRejected()
    {
        // Only a layer that stacks gets this far: any other is refused before, as a second copy.
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Mirror
            groups: Glass
            stacks: true
            choose:
              Reflection:
                pick: 1
                from: Glass
            ---
            name: Window
            groups: Glass
            stacks: true
            choose:
              Reflection:
                pick: 1
                from: Glass
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Mirror"));

        character.Invoking(c => c.Choose(c.OpenChoices.Single(), rules.Layer("Mirror")))
            .Should().Throw<ArgumentException>()
            .WithMessage("Mirror cannot pick 'Mirror' for Reflection: it leads back to Mirror.");

        character.Choose(character.OpenChoices.Single(), rules.Layer("Window"));

        character.Invoking(c => c.Choose(c.OpenChoices.Single(), rules.Layer("Mirror")))
            .Should().Throw<ArgumentException>()
            .WithMessage("Window cannot pick 'Mirror' for Reflection: it leads back to Window.");

        character.OpenChoices.Single().Source.Should().Be("Window", "the character still works after the refusals");
    }

    [Test]
    public void PickedLayerCanAskItsOwnChoice()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Stealth: 0
            ---
            name: Human
            choose:
              Feat:
                pick: 1
                from: Skilled
            ---
            name: Skilled
            choose:
              Skill:
                pick: 1
                from: Stealth Training
            ---
            name: Stealth Training
            sheet:
              Stealth: { add: 2 }
            """);
        var human = new Character(rules.Layer("Base"));
        human.Add(rules.Layer("Human"));

        human.Choose(human.OpenChoices.Single(), rules.Layer("Skilled"));
        human.OpenChoices.Single().Name.Should().Be("Skill", "the feat asks its own question");

        human.Choose(human.OpenChoices.Single(), rules.Layer("Stealth Training"));
        human.Sheet["Stealth"].Should().Be(2);
        human.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void UnknownOptionIsReportedWhenTheRulesAreRead()
    {
        var parsing = () => Rulebook.Parse("""
            name: Rogue
            choose:
              Skills:
                pick: 1
                from:
                  - Stealth Training
                  - Stelth Training
            ---
            name: Stealth Training
            sheet:
              Stealth: { add: 2 }
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 7: Rogue offers 'Stelth Training' for Skills, which is no layer and no group.");
    }

    [Test]
    public void UnknownOptionOfALevelWrittenOnOneLineIsReportedAtThatLine()
    {
        var parsing = () => Rulebook.Parse("""
            name: Rogue
            levels:
              1:
                choose:
                  Skills:
                    pick: 1
                    from: [Stealth Training, Stelth Training]
            ---
            name: Stealth Training
            """);

        parsing.Should().Throw<RuleFileException>()
            .WithMessage("rules, line 7: Rogue 1 offers 'Stelth Training' for Skills, which is no layer and no group.");
    }

    [Test]
    public void UnknownOptionOfAPartIsReportedAtItsLine()
    {
        var parsing = () => Rulebook.Parse("""
            name: Rogue
            with:
              Stealth Training:
                choose:
                  Skills:
                    pick: 1
                    from:
                      - Stealth Training
                      - Stelth Training
            ---
            name: Stealth Training
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(
            "rules, line 9: Rogue with Stealth Training offers 'Stelth Training' for Skills, which is no layer and no group.");
    }
}
