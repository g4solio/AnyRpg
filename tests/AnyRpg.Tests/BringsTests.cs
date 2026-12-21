namespace AnyRpg.Tests;

/// <summary>What docs/rule-files.md says in "Layers that come with another".</summary>
public class BringsTests
{
    private readonly Rulebook _rules = Rulebook.Parse("""
        name: Base
        sheet:
          Lore: 0
          Watch: 0
          Coins: 0
        ---
        name: Lore Training
        sheet:
          Lore: { add: 1 }
        ---
        name: Watch Training
        sheet:
          Watch: { add: 1 }
        ---
        name: Coin
        stacks: true
        sheet:
          Coins: { add: 1 }
        ---
        name: Scribe
        brings: Lore Training
        ---
        name: Sentry
        brings: [Watch Training, Lore Training]
        ---
        name: Purse
        brings: [Coin, Coin]
        ---
        name: Scholar
        choose:
          Studies:
            pick: 1
            from: [Lore Training, Watch Training]
        ---
        name: Guild
        brings: Scholar
        ---
        name: Order
        brings: Scribe
        ---
        name: Knight
        requires: Lore Training
        """);

    private Character _character = null!;

    [SetUp]
    public void Character()
    {
        _character = new Character(_rules.Layer("Base"));
    }

    [Test]
    public void BroughtLayerIsOnTheCharacterWhileTheLayerIs()
    {
        _character.Add(_rules.Layer("Scribe"));

        _character.Sheet["Lore"].Should().Be(1);
        _character.Sheet.Explain("Lore").Last().Source.Should().Be("Scribe: Lore Training");

        _character.Remove(_rules.Layer("Scribe"));
        _character.Sheet["Lore"].Should().Be(0);
    }

    [Test]
    public void BroughtLayersComeRightAfterTheLayerAndBeforeItsPicks()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Lore: 0
            ---
            name: Mentor
            sheet:
              Lore: { add: 1 }
            choose:
              Gift:
                pick: 1
                from: Old Book
            brings: Lore Training
            ---
            name: Old Book
            sheet:
              Lore: { add: 1 }
            ---
            name: Lore Training
            sheet:
              Lore: { add: 1 }
            ---
            name: Library
            sheet:
              Lore: { add: 1 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Mentor"));
        character.Add(rules.Layer("Library"));
        character.Choose(character.ChoiceNamed("Gift"), rules.Layer("Old Book"));

        character.Sheet.Explain("Lore").Select(step => step.Source).Should().Equal(
            "Base", "Mentor", "Mentor: Lore Training", "Mentor: Old Book", "Library");
    }

    [Test]
    public void LayerTwoLayersBringIsThereOnce()
    {
        _character.Add(_rules.Layer("Scribe"));
        _character.Add(_rules.Layer("Sentry"));

        _character.Sheet["Lore"].Should().Be(1, "it does not stack");
        _character.Sheet["Watch"].Should().Be(1);
        _character.Sheet.Explain("Lore").Last().Source.Should().Be("Scribe: Lore Training", "the first that brings it");

        _character.Remove(_rules.Layer("Scribe"));
        _character.Sheet.Explain("Lore").Last().Source.Should().Be("Sentry: Lore Training");
    }

    [Test]
    public void LayerThePlayerAddedIsNotBroughtAgain([Values] bool addedFirst)
    {
        string[] order = addedFirst ? ["Lore Training", "Scribe"] : ["Scribe", "Lore Training"];

        foreach (var layer in order)
            _character.Add(_rules.Layer(layer));

        _character.Sheet["Lore"].Should().Be(1);
        _character.Sheet.Explain("Lore").Last().Source.Should().Be("Lore Training");
    }

    [Test]
    public void LayerThatStacksIsBroughtEveryTime()
    {
        _character.Add(_rules.Layer("Purse"));
        _character.Add(_rules.Layer("Coin"));

        _character.Sheet["Coins"].Should().Be(3, "two with the purse, and the one added");
    }

    [Test]
    public void ChoiceCannotPickALayerThatComesWithAnother()
    {
        _character.Add(_rules.Layer("Scholar"));
        _character.Add(_rules.Layer("Scribe"));
        var studies = _character.ChoiceNamed("Studies");

        _character.Invoking(character => character.Choose(studies, _rules.Layer("Lore Training")))
            .Should().Throw<ArgumentException>().WithMessage("'Lore Training' already comes with Scribe.");
        _character.CanPick(studies, _rules.Layer("Lore Training")).Should().BeFalse();
        _character.CanPick(studies, _rules.Layer("Watch Training")).Should().BeTrue();

        _character.Choose(studies, _rules.Layer("Watch Training"));
        _character.OpenChoices.Should().BeEmpty();
    }

    [Test]
    public void AnswerHoldingALayerThatNowComesWithAnotherIsOpen()
    {
        _character.Add(_rules.Layer("Scholar"));
        _character.Choose(_character.ChoiceNamed("Studies"), _rules.Layer("Lore Training"));

        _character.Add(_rules.Layer("Scribe"));

        _character.OpenChoices.Select(choice => choice.Name).Should().Equal(
            ["Studies"], "the scribe brings Lore Training, and only the choice can change");
        _character.Sheet["Lore"].Should().Be(2, "the pick stays until the player answers again");

        _character.Choose(_character.ChoiceNamed("Studies"), _rules.Layer("Watch Training"));
        _character.OpenChoices.Should().BeEmpty();
        _character.Sheet["Lore"].Should().Be(1);
    }

    [Test]
    public void BroughtLayerAsksItsOwnChoice()
    {
        _character.Add(_rules.Layer("Guild"));

        _character.Choose(_character.OpenChoices.Single(), _rules.Layer("Watch Training"));

        _character.Sheet.Explain("Watch").Last().Source.Should().Be("Guild: Scholar: Watch Training");
    }

    [Test]
    public void BroughtLayerBringsItsOwn()
    {
        _character.Add(_rules.Layer("Order"));

        _character.Sheet.Explain("Lore").Last().Source.Should().Be("Order: Scribe: Lore Training");
    }

    [Test]
    public void BroughtLayerCountsForALayerThatRequiresIt()
    {
        _character.Add(_rules.Layer("Knight"));
        _character.FailedChecks().Should().Equal("Knight: Requires Lore Training");

        _character.Add(_rules.Layer("Order"));
        _character.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void LevelAndPartCanBring()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Lore: 0
              Watch: 0
            ---
            name: Lore Training
            sheet:
              Lore: { add: 1 }
            ---
            name: Watch Training
            sheet:
              Watch: { add: 1 }
            ---
            name: Squire
            levels:
              1:
              2:
                brings: Watch Training
            ---
            name: Oath
            with:
              Squire 2:
                brings: Lore Training
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Oath"));
        character.Add(rules.Layer("Squire 1"));

        character.Sheet["Watch"].Should().Be(0);
        character.Sheet["Lore"].Should().Be(0, "the part waits for Squire 2");

        character.Add(rules.Layer("Squire 2"));

        character.Sheet.Explain("Watch").Last().Source.Should().Be("Squire 2: Watch Training");
        character.Sheet.Explain("Lore").Last().Source.Should().Be("Oath with Squire 2: Lore Training");
    }

    [Test]
    public void PartWaitsForABroughtLayer()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Lore: 0
            ---
            name: Lore Training
            sheet:
              Lore: { add: 1 }
            ---
            name: Scribe
            brings: Lore Training
            ---
            name: Chronicle
            with:
              Lore Training:
                sheet:
                  Lore: { add: 2 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Chronicle"));
        character.Add(rules.Layer("Scribe"));

        character.Sheet.Explain("Lore").Select(step => step.Source).Should().Equal(
            "Base", "Scribe: Lore Training", "Chronicle with Lore Training");
    }

    private const string RulesWithAPartThatBrings = """
        name: Base
        sheet:
          Lore: 0
        ---
        name: Bell
        ---
        name: Lore Training
        sheet:
          Lore: { add: 1 }
        with:
          Bell:
            sheet:
              Lore: { add: 10 }
        ---
        name: Chronicle
        with:
          Lore Training:
            sheet:
              Lore: { add: 100 }
        ---
        name: Monastery
        with:
          Bell:
            brings: Lore Training
        ---
        name: Scribe
        brings: Lore Training
        """;

    [Test]
    public void LayerThatOnlyAPartBringsComesWithItsOwnParts()
    {
        var rules = Rulebook.Parse(RulesWithAPartThatBrings);
        var character = new Character(rules.Layer("Base"));

        foreach (var layer in new[] { "Chronicle", "Monastery", "Bell" })
            character.Add(rules.Layer(layer));

        character.Sheet.Explain("Lore").Select(step => step.Source).Should().Equal(
            ["Base", "Monastery with Bell: Lore Training", "Chronicle with Lore Training", "Lore Training with Bell"],
            "a part waits for a layer that came with a part, and that layer has its own parts");
    }

    [Test]
    public void PartBringsNoLayerTheCharacterHasAnotherWay([Values] bool partComesFirst)
    {
        var rules = Rulebook.Parse(RulesWithAPartThatBrings);
        var character = new Character(rules.Layer("Base"));
        string[] order = partComesFirst
            ? ["Chronicle", "Monastery", "Bell", "Scribe"]
            : ["Scribe", "Chronicle", "Monastery", "Bell"];

        foreach (var layer in order)
            character.Add(rules.Layer(layer));

        character.Sheet["Lore"].Should().Be(111, "the order of the layers changes no number");
        character.Sheet.Explain("Lore").Select(step => step.Source).Should().BeEquivalentTo(
            "Base", "Scribe: Lore Training", "Lore Training with Bell", "Chronicle with Lore Training");
    }

    [Test]
    public void PickIsLookedAtOnceHoweverManyLayersBringALayer()
    {
        // Every layer brings the next two, so the ways from the first to the last are far more than the layers.
        const int layers = 60;
        var chain = Enumerable.Range(1, layers).Select(number =>
            $"name: Link {number}\nbrings: [{string.Join(", ", Next(number).Select(next => $"Link {next}"))}]");
        var rules = Rulebook.Parse(
            "name: Base\nchoose:\n  Chain:\n    pick: 1\n    from: Link 1\n---\n" + string.Join("\n---\n", chain));
        var character = new Character(rules.Layer("Base"));

        var choosing = Task.Run(() => character.Choose(character.ChoiceNamed("Chain"), rules.Layer("Link 1")));

        choosing.Wait(TimeSpan.FromSeconds(10)).Should().BeTrue("each layer is followed once");
        character.Sheet.Should().NotBeNull();

        static IEnumerable<int> Next(int number) => new[] { number + 1, number + 2 }.Where(next => next <= layers);
    }

    [Test]
    public void PickThatBringsItsAskerBackIsRejected()
    {
        // As for a pick that leads back through another pick, only a layer that stacks gets this far.
        var rules = Rulebook.Parse("""
            name: Base
            ---
            name: Circle
            stacks: true
            choose:
              Member:
                pick: 1
                from: [Envoy, Scout]
            ---
            name: Envoy
            brings: Circle
            ---
            name: Scout
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Circle"));

        character.Invoking(c => c.Choose(c.OpenChoices.Single(), rules.Layer("Envoy")))
            .Should().Throw<ArgumentException>()
            .WithMessage("Circle cannot pick 'Envoy' for Member: it leads back to Circle.");

        character.Choose(character.OpenChoices.Single(), rules.Layer("Scout"));
        character.OpenChoices.Should().BeEmpty("the character still works after the refusal");
    }

    [Test]
    public void LayerMadeInCodeBringsLayersToo()
    {
        var rope = new Layer("Rope", [new ConstantRule("Weight", 10)]);
        var character = new Character(new Layer("Base", [new ConstantRule("Weight", 0)]));

        character.Add(new Layer("Climbing Kit", []) { Brings = [rope] });

        character.Sheet["Weight"].Should().Be(10);
    }

    [TestCase("name: Knight\nbrings: Squier", "rules, line 5: Knight brings 'Squier', which is no layer.")]
    [TestCase("name: Knight\nlevels:\n  1:\n    brings: [Squire, Hors]",
        "rules, line 7: Knight 1 brings 'Hors', which is no layer.")]
    [TestCase("name: Order\nwith:\n  Squire:\n    brings: Pages",
        "rules, line 7: Order with Squire brings 'Pages', which is no layer.", Description = "a group is no layer")]
    public void BringingNoLayerIsRejected(string content, string problem)
    {
        var parsing = () => Rulebook.Parse($"""
            name: Squire
            groups: Pages
            ---
            {content}
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [TestCase("name: Knight\nbrings: Knight", "rules, line 2: Knight brings 'Knight', which leads back to Knight.")]
    [TestCase("name: Knight\nbrings: Squire\n---\nname: Squire\nbrings: Page\n---\nname: Page\nbrings: Knight",
        "rules, line 2: Knight brings 'Squire', which leads back to Knight.")]
    [TestCase("name: Lord\nbrings: Knight\n---\nname: Knight\nbrings: Squire\n---\nname: Squire\nbrings: Knight",
        "rules, line 5: Knight brings 'Squire', which leads back to Knight.",
        Description = "the lord leads to the loop, and is no part of it")]
    public void LayerThatBringsItselfBackIsRejected(string rules, string problem)
    {
        var parsing = () => Rulebook.Parse(rules);

        parsing.Should().Throw<RuleFileException>().WithMessage(problem);
    }

    [Test]
    public void BringsGoesInsideALevel()
    {
        var parsing = () => Rulebook.Parse("""
            name: Squire
            brings: Squire 1
            levels:
              1:
            """);

        parsing.Should().Throw<RuleFileException>().WithMessage("*next to 'levels' go only 'name', 'counts' and 'follows'*");
    }
}
