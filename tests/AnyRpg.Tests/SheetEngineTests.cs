namespace AnyRpg.Tests;

public class SheetEngineTests
{
    [Test]
    public void EarlierLayerSeesWhatLaterLayerAdds()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Wisdom: 0
              AC: 10
            ---
            name: Monk
            sheet:
              AC: { add: Wisdom }
            ---
            name: Wise
            sheet:
              Wisdom: { add: 2 }
            """);
        var character = new Character(rules.Layer("Base"));

        character.Add(rules.Layer("Monk"));
        character.Add(rules.Layer("Wise"));

        character.Sheet["AC"].Should().Be(12, "the Monk bonus follows Wisdom, even when Wisdom grows afterwards");
    }

    [Test]
    public void RuleAppliesOnlyWhenItsConditionHolds()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 0
              Dexterity: 0
            ---
            name: Late Bloomer
            sheet:
              Dexterity: { add: 2, if: Level >= 2 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Late Bloomer"));

        character.Set("Level", 1);
        character.Sheet["Dexterity"].Should().Be(0, "level 1 is too early");

        character.Set("Level", 2);
        character.Sheet["Dexterity"].Should().Be(2, "level 2 => +2");
    }

    [Test]
    public void ValueExplainsWhereItComesFrom()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Dexterity: 0
              AC: 10 + Dexterity
            ---
            name: Shield
            sheet:
              AC: { add: 2 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Set("Dexterity", 3);
        character.Add(rules.Layer("Shield"));

        var explanation = character.Sheet.Explain("AC");

        explanation.Select(part => (part.Source, part.Amount)).Should().Equal(("Base", 13), ("Shield", 2));
        explanation[0].Reads.Should().Equal("Dexterity");
        character.Sheet.Explain("Dexterity").Select(part => (part.Source, part.Amount))
            .Should().Equal(("Base", 0), ("Player", 3));
    }

    [Test]
    public void AtLeastRaisesAValueThatIsLower()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Strength: 0
            ---
            name: Belt of Giant Strength
            sheet:
              Strength: { at_least: 21 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Belt of Giant Strength"));

        character.Set("Strength", 15);
        character.Sheet["Strength"].Should().Be(21, "15 is below the belt's 21");

        character.Set("Strength", 23);
        character.Sheet["Strength"].Should().Be(23, "23 is already above the belt's 21");
    }

    [Test]
    public void AtMostLowersAValueThatIsHigher()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              CriticalOn: 20
            ---
            name: Superior Critical
            sheet:
              CriticalOn: { at_most: 18 }
            ---
            name: Improved Critical
            sheet:
              CriticalOn: { at_most: 19 }
            """);
        var character = new Character(rules.Layer("Base"));

        character.Add(rules.Layer("Improved Critical"));
        character.Sheet["CriticalOn"].Should().Be(19, "20 is above 19");

        character.Add(rules.Layer("Superior Critical"));
        character.Sheet["CriticalOn"].Should().Be(18, "the lowest limit wins: 20, at most 19, at most 18");
    }

    [Test]
    public void AtMostComesAfterAtLeast()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Strength: 0
            ---
            name: Curse of Weakness
            sheet:
              Strength: { at_most: 8 }
            ---
            name: Belt of Giant Strength
            sheet:
              Strength: { at_least: 21 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Set("Strength", 15);

        character.Add(rules.Layer("Curse of Weakness"));
        character.Add(rules.Layer("Belt of Giant Strength"));

        character.Sheet["Strength"].Should().Be(8, "15, lifted to 21 by the belt, then held at 8 by the curse");
    }

    [Test]
    public void OperationsKeepTheirOrderWhateverTheLayerOrder()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Strength: 0
            ---
            name: Belt of Giant Strength
            sheet:
              Strength: { at_least: 21 }
            ---
            name: Blessing
            sheet:
              Strength: { add: 2 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Set("Strength", 18);

        character.Add(rules.Layer("Belt of Giant Strength"));
        character.Add(rules.Layer("Blessing"));

        character.Sheet["Strength"].Should().Be(21, "18 + 2 = 20, then the belt lifts it to 21; not 21 + 2");
        character.Sheet.Explain("Strength").Select(step => (step.Source, step.Operation, step.Amount))
            .Should().Equal(
                ("Base", Operation.Add, 0),
                ("Player", Operation.Add, 18),
                ("Blessing", Operation.Add, 2),
                ("Belt of Giant Strength", Operation.AtLeast, 21));
    }

    [Test]
    public void ValuesKeepTheOrderTheRulesMentionThem()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Strength: 0
              Dexterity: 0
              AC: 10 + Dexterity
            ---
            name: Monk
            sheet:
              Ki: 2
              AC: { add: 1 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Set("Dexterity", 14);
        character.Add(rules.Layer("Monk"));

        character.Sheet.Values.Should().Equal("Strength", "Dexterity", "AC", "Ki");
    }

    // A line that reads its own value is refused when the rules are read: the loop goes through another value.
    [Test]
    public void RuleThatAddsBackWhatItReadsNeverSettles()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Strength: 0
              Constitution: 0
            ---
            name: Greedy
            sheet:
              Strength: { add: Constitution + 2 }
              Constitution: { add: Strength + 2 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Greedy"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<SheetDidNotSettleException>()
            .Which.StillChanging.Should().Equal("Strength", "Constitution");
    }

    [Test]
    public void LongChainOfValuesEachReadingTheOneBeforeSettles()
    {
        // Link1: 1, Link2: Link1 + 1, ... Link50: Link49 + 1. Each pass moves the change one link along.
        var links = Enumerable.Range(2, 49).Select(link => $"  Link{link}: Link{link - 1} + 1");
        var rules = Rulebook.Parse($"name: Base\nsheet:\n  Link1: 1\n{string.Join("\n", links)}");
        var character = new Character(rules.Layer("Base"));

        character.Sheet["Link50"].Should().Be(50);
    }

    [Test]
    public void ValueThatShowsForOnePassOnlyIsALinkOfTheChainToo()
    {
        // Link1: 1 ... Link20: Link19 + 1, and Flash, given only in the pass that reads Link20 as 19.
        // The finished sheet has 20 values, but the change takes 21 passes to go through.
        var links = Enumerable.Range(2, 19).Select(link => $"  Link{link}: Link{link - 1} + 1");
        var rules = Rulebook.Parse(
            $"name: Base\nsheet:\n  Link1: 1\n{string.Join("\n", links)}\n  Flash: {{ at_least: 1, if: Link20 == 19 }}");
        var character = new Character(rules.Layer("Base"));

        character.Sheet["Link20"].Should().Be(20);
        character.Sheet.Defines("Flash").Should().BeFalse("Link20 ends at 20");
    }

    [Test]
    public void ValueThatReadsItselfWithoutAddingToItselfSettles()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Guard: 4
            ---
            name: Shield Wall
            sheet:
              Guard: { at_least: 6, if: Guard > 0 }
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Shield Wall"));

        character.Sheet["Guard"].Should().Be(6, "the first pass reads Guard as 0, the second as 4");
    }

    [Test]
    public void RuleThatGivesANewValueInEveryPassStillEnds()
    {
        var settling = () => SheetEngine.Settle([new Layer("Base", [new GrowsAndNamesAValueAfterIt()])]);

        settling.Should().Throw<SheetDidNotSettleException>().Which.StillChanging.Should().Contain("Level");
    }

    // Adds Level + 1 to Level, which never settles, and gives a value named after Level: Mark0, Mark1, Mark2 ...
    private sealed record GrowsAndNamesAValueAfterIt : IRule
    {
        public IEnumerable<Change> Apply(SheetReader sheet) =>
        [
            new Change("Level", Operation.Add, sheet["Level"] + 1),
            new Change($"Mark{sheet["Level"]}", Operation.Add, 1),
        ];
    }

    [TestCase("Sign(Hp / Level)", 1)]
    [TestCase("Round(Hp, Level / Hp)", 20)]
    [TestCase("(Hp / Level) & 1", 1)]
    public void FormulaThatFailsOnlyBeforeTheSheetSettlesIsWorkedOut(string formula, double result)
    {
        var rules = Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 4
              Hp: 20
              Trend: {formula}
            """);
        var character = new Character(rules.Layer("Base"));

        character.Sheet["Trend"].Should().Be(result, "the first pass reads Hp and Level as 0, the finished sheet does not");
    }

    [Test]
    public void FormulaThatStillFailsOnTheSettledSheetIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 0
              Hp: 0
              Trend: Sign(Hp / Level)
            """);
        var character = new Character(rules.Layer("Base"));

        // Whatever the formula throws: the message is all this test holds on to.
        character.Invoking(c => c.Sheet).Should().Throw<Exception>().WithMessage("*Not-a-Number*");
    }

    [Test]
    public void FailureAfterReadingAValueNothingDefinesIsReportedAsThatRead()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 4
              Luck: Round(Level, 10 / Missing)
            ---
            name: Amulet
            sheet:
              Missing: 1
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Base (Luck: add Round(Level, 10 / Missing)) reads 'Missing', which nothing defines.");
    }

    [Test]
    public void FailureIsNotHiddenByTheRuleThatReadsItsValue()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 4
              Mood: Luck + 1
              Luck: true + 1
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet).Should().Throw<Exception>()
            .WithMessage("*true + 1*", "Luck has a rule, so 'nothing defines Luck' would send the author the wrong way");
    }

    [Test]
    public void RuleThatFailsHalfwayGivesNothingInThatPass()
    {
        var character = new Character(new Layer("Base", [new ConstantRule("Luck", 0), new GivesThenFails()]));

        character.Invoking(c => c.Sheet)
            .Should().Throw<InvalidOperationException>()
            .WithMessage("No luck.", "the +1 of a pass in which the rule failed is not kept, so Luck stays 0");
    }

    // Gives Luck +1, then fails unless Luck is there already.
    private sealed record GivesThenFails : IRule
    {
        public IEnumerable<Change> Apply(SheetReader sheet)
        {
            yield return new Change("Luck", Operation.Add, 1);

            if (sheet["Luck"] == 0)
                throw new InvalidOperationException("No luck.");
        }
    }

    [TestCase("Sqrt(-1)")]
    [TestCase("Level % 0")]
    public void AmountThatIsNotANumberIsAnError(string formula)
    {
        var rules = Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 4
              Luck: {formula}
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<MistakeException>()
            .WithMessage($"Base (Luck: add {formula}) gives 'Luck' an amount that is not a number.");
    }

    [Test]
    public void InfiniteAmountIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 0
              Share: 100 / Level
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<RuleFileException>()
            .WithMessage("rules, line 4: '100 / Level' gives an infinite amount: an endless one is written unlimited.");

        character.Set("Level", 4);
        character.Sheet["Share"].Should().Be(25, "the first pass still reads Level as 0, and that is no mistake");
    }

    // Whole numbers written in a formula are worked out as whole numbers, which must not wrap around past two billion.
    [TestCase("50000 * 50000 * Level", 2_500_000_000)]
    [TestCase("Level * 50000 * 50000", 2_500_000_000)]
    [TestCase("(2147483647 + 1) * Level", 2_147_483_648)]
    public void LargeNumbersWrittenInAFormulaDoNotWrapAround(string formula, double result)
    {
        var rules = Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 1
              Big: {formula}
            """);

        new Character(rules.Layer("Base")).Sheet["Big"].Should().Be(result);
    }

    // A program that reads what a person wrote catches the one kind, and answers every mistake with its message.
    [TestCase(typeof(RuleFileException))]
    [TestCase(typeof(UndefinedValueException))]
    [TestCase(typeof(SheetDidNotSettleException))]
    public void EveryKindOfMistakeIsCaughtAsOne(Type kind) => kind.Should().BeDerivedFrom<MistakeException>();

    [Test]
    public void ReadingAValueNoLayerOfTheCharacterGivesIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              AC: 10 + Shield
            ---
            name: Buckler
            sheet:
              Shield: 1
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Base (AC: add 10 + Shield) reads 'Shield', which nothing defines.");

        character.Add(rules.Layer("Buckler"));
        character.Sheet["AC"].Should().Be(11);
    }

    [TestCase("floor('abc')", "rules, line 4: 'floor('abc')' cannot be worked out: *")]
    [TestCase("true + 1", "rules, line 4: 'true + 1' cannot be worked out: *")]
    public void FormulaThatCannotBeWorkedOutIsReportedWithItsLine(string formula, string problem)
    {
        var rules = Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 4
              Luck: {formula}
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet).Should().Throw<RuleFileException>().WithMessage(problem);
    }

    // For a yes or no the formula library names the kinds of .NET it was given: "True + 1: Boolean, Int64".
    [TestCase("true + 1", "a yes or no stands where a number belongs.")]
    [TestCase("Level * (Level > 2)", "a yes or no stands where a number belongs.")]
    [TestCase("-(Level > 2)", "a yes or no stands where a number belongs.")]
    [TestCase("Level + 'one'", "*'one'*", Description = "a text keeps the library's words, which name it")]
    public void YesOrNoWhereANumberBelongsIsSaidInPlainWords(string formula, string ending)
    {
        var rules = Rulebook.Parse($"""
            name: Base
            sheet:
              Level: 4
              Luck: {formula}
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<RuleFileException>()
            .WithMessage($"rules, line 4: '{formula}' cannot be worked out: {ending}");
    }

    [Test]
    public void CheckThatCannotBeWorkedOutIsReportedWithItsLine()
    {
        var rules = Rulebook.Parse("""
            name: Base
            checks:
              Lucky: true + 1 > 1
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<RuleFileException>()
            .WithMessage("rules, line 3: 'true + 1 > 1' cannot be worked out: *");
    }

    [Test]
    public void CheckThatDoesNotHoldIsListed()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Strength: 0
            checks:
              Strength is at most 20: Strength <= 20
            """);
        var character = new Character(rules.Layer("Base"));

        character.Set("Strength", 20);
        character.FailedChecks().Should().BeEmpty("20 is still allowed");

        character.Set("Strength", 22);
        character.Sheet["Strength"].Should().Be(22, "a check stops nothing");
        character.FailedChecks().Should().Equal("Base: Strength is at most 20");
    }

    [Test]
    public void LayerAsksItsChecksOnlyWhileItIsOnTheCharacter()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Classes: 0
            ---
            name: Monk
            sheet:
              Classes: 1
            ---
            name: Rogue
            sheet:
              Classes: 1
            ---
            name: One Class Only
            checks:
              One class only: Classes <= 1
            """);
        var character = new Character(rules.Layer("Base"));
        character.Add(rules.Layer("Monk"));
        character.Add(rules.Layer("Rogue"));

        character.FailedChecks().Should().BeEmpty("no layer of this character asks for one class");

        character.Add(rules.Layer("One Class Only"));
        character.FailedChecks().Should().Equal("One Class Only: One class only");

        character.Remove(rules.Layer("Rogue"));
        character.FailedChecks().Should().BeEmpty();
    }

    [Test]
    public void LayerOnTheCharacterTwiceAsksItsChecksOnce()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Rings: 0
            ---
            name: Ring
            stacks: true
            sheet:
              Rings: 1
            checks:
              One ring on each hand: Rings <= 2
            """);
        var character = new Character(rules.Layer("Base"));

        character.Add(rules.Layer("Ring"));
        character.Add(rules.Layer("Ring"));
        character.Add(rules.Layer("Ring"));

        character.FailedChecks().Should().Equal("Ring: One ring on each hand");
    }

    [Test]
    public void CheckReadingAValueNoLayerOfTheCharacterGivesIsAnError()
    {
        var rules = Rulebook.Parse("""
            name: Base
            checks:
              One shield at most: Shield <= 1
            ---
            name: Buckler
            sheet:
              Shield: 1
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Base (One shield at most) reads 'Shield', which nothing defines.");
    }

    [Test]
    public void CheckThatFailsAfterReadingAValueNothingDefinesIsReportedAsThatRead()
    {
        var rules = Rulebook.Parse("""
            name: Base
            sheet:
              Level: 4
            checks:
              Lucky: Round(Level, 10 / Missing) > 0
            ---
            name: Amulet
            sheet:
              Missing: 1
            """);
        var character = new Character(rules.Layer("Base"));

        character.Invoking(c => c.Sheet)
            .Should().Throw<UndefinedValueException>()
            .WithMessage("Base (Lucky) reads 'Missing', which nothing defines.");
    }
}
