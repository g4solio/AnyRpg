using AnyRpg.Core;
using AnyRpg.Rules;

namespace AnyRpg.Tests;

/// <summary>
/// A table: a folder with a table.yml that names the book the table plays, and the rules of its own in its folder rules.
/// It is read wherever a rulebook folder is. What docs/rule-files.md says in "The folder of a table".
/// </summary>
public class TableFolderTests
{
    private DirectoryInfo _folder = null!;

    [SetUp]
    public void MakeFolder()
    {
        _folder = Directory.CreateTempSubdirectory("anyrpg-tests");

        Write("book/base.yml", "name: Base\nsheet:\n  Armor: 10\nchoose:\n  Gear:\n    pick: 1\n    from: Gear");
        Write("book/gear/helmet.yml", "name: Helmet\ngroups: Gear\nsheet:\n  Armor: { add: 1 }");
        Write("friday/table.yml", "book: ../book");
        Write("friday/rules/gauntlets.yml", "name: Gauntlets\ngroups: Gear\nsheet:\n  Armor: { add: 2 }");
        // The characters of a table are kept in its folder, and are no rules of it.
        Write("friday/party/odo.yml", "base: Base\nlayers: [Helmet, Gauntlets]");
    }

    [TearDown]
    public void RemoveFolder() => _folder.Delete(recursive: true);

    [Test]
    public void TableIsReadAsItsBookAndTheRulesOfItsOwn()
    {
        var table = Rulebook.Load(In("friday"));
        var odo = CharacterFile.Load(In("friday/party/odo.yml"), table);

        odo.Sheet["Armor"].Should().Be(13);
        odo.Sheet.Explain("Armor").Select(step => step.Source).Should().Equal("Base", "Helmet", "Gauntlets");

        // The book is the folder it was: it has no layer of the table.
        Rulebook.Load(In("book")).Invoking(book => book.Layer("Gauntlets")).Should().Throw<KeyNotFoundException>();
    }

    // A program that is about to make a rule file reads the rules with it first: the file is on no disk,
    // the program lists it, and gives its text as it gives the text of a file an editor has not saved.
    [Test]
    public void FileThatIsOnNoDiskYetIsReadWithTheRulesWhenItIsListed()
    {
        var cloak = In("friday/rules/cloak.yml");
        var text = "name: Cloak\ngroups: Gear\nsheet:\n  Armor: { add: 3 }";
        string Read(string file) => file == cloak ? text : File.ReadAllText(file);

        Rulebook.Mistakes(In("friday"), Read, [cloak]).Should().BeEmpty();
        Rulebook.Load(In("friday"), Read, [cloak]).Layers.Select(layer => (layer.Name, layer.At!.File))
            .Should().Equal(("Base", "../book/base.yml"), ("Helmet", "../book/gear/helmet.yml"), ("Cloak", "rules/cloak.yml"), ("Gauntlets", "rules/gauntlets.yml"));

        // A mistake of it names it as a file of the folder, and it is still on no disk.
        text = "name: Helmet";
        Rulebook.Mistakes(In("friday"), Read, [cloak]).Should().ContainSingle()
            .Which.Message.Should().StartWith("rules/cloak.yml, line 1: two layers are named 'Helmet'");
        File.Exists(cloak).Should().BeFalse();

        // Listed and on the disk too, it is read once.
        Write("friday/rules/cloak.yml", "name: Cloak");
        text = "name: Cloak\nabout:\n  Kind: the newer text";
        Rulebook.Load(In("friday"), Read, [cloak]).Layer("Cloak").About.Should().ContainKey("Kind");
    }

    // A file that is in none of the folders would not be read, and the rules would be said to read with it: it is refused.
    [Test]
    public void FileThatIsOnNoDiskYetAndInNoFolderOfTheRulesIsRefused()
    {
        var reading = () => Rulebook.Mistakes(In("friday"), File.ReadAllText, [In("friday/party/cloak.yml")]);

        reading.Should().Throw<ArgumentException>().WithMessage("*cloak.yml' would not be read with the rules*");

        // Nor is one that is no rule file by its name.
        var naming = () => Rulebook.Load(In("friday"), File.ReadAllText, [In("friday/rules/cloak.txt")]);

        naming.Should().Throw<ArgumentException>().WithMessage("*cloak.txt' would not be read with the rules*");
    }

    // The book is read first, so a choice of the book offers its own layers and then those of the table,
    // whatever the folders are called.
    [TestCase("../shelf")]
    [TestCase("zebra", Description = "a book kept in the folder of the table, whose files are named after the rules of the table")]
    public void ChoiceOfTheBookOffersTheLayersOfTheTableAfterItsOwn(string book)
    {
        Directory.Move(In("book"), In("friday/" + book));
        Write("friday/table.yml", $"book: {book}");

        var table = Rulebook.Load(In("friday"));

        table.Offered(table.Layer("Base").Choices.Single()).Should().Equal("Helmet", "Gauntlets");
    }

    // A place is a file and a line. A program that goes to it joins the name of the file to the folder it gave,
    // so a file of the book is named by its path from the folder of the table.
    [Test]
    public void RuleFileIsNamedFromTheFolderOfTheTable()
    {
        var table = Rulebook.Load(In("friday"));

        table.Layer("Gauntlets").At.Should().Be(new Place("rules/gauntlets.yml", 1));
        table.Layer("Helmet").At.Should().Be(new Place("../book/gear/helmet.yml", 1));

        Path.GetFullPath(table.Layer("Helmet").At!.File, In("friday")).Should().Be(In("book/gear/helmet.yml"));
    }

    [Test]
    public void MistakeOfTheBookIsSaidFromTheFolderOfTheTable()
    {
        Write("book/gear/helmet.yml", "name: Helmet\nsheet:\n  Armor: { ad: 1 }");

        Mistakes().Should().Equal(
            "../book/gear/helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.");
    }

    // The rules of the book and of the table are one rulebook: what the files share is checked over both.
    [Test]
    public void LayerOfTheTableNamedAsOneOfTheBookIsRefused()
    {
        Write("friday/rules/helmet.yml", "name: Helmet");

        Mistakes().Should().Equal(
            "rules/helmet.yml, line 1: two layers are named 'Helmet'; the other is at ../book/gear/helmet.yml, line 1.");
    }

    [Test]
    public void TableWithNoRulesOfItsOwnIsItsBook()
    {
        Directory.Delete(In("friday/rules"), recursive: true);

        var table = Rulebook.Load(In("friday"));

        table.Layers.Select(layer => layer.Name).Should().Equal("Base", "Helmet");
    }

    // Only the folder rules of a table is read as rules: a file next to table.yml is not.
    [Test]
    public void FileOfATableOutsideItsRulesIsNoRuleFile()
    {
        Write("friday/notes.yml", "not: rules");

        Rulebook.Load(In("friday")).Layers.Select(layer => layer.Name).Should().Equal("Base", "Helmet", "Gauntlets");
    }

    [Test]
    public void TableFileNamedYamlIsReadLikeOneNamedYml()
    {
        File.Move(In("friday/table.yml"), In("friday/table.yaml"));

        Rulebook.Load(In("friday")).Layer("Gauntlets").Name.Should().Be("Gauntlets");
    }

    [Test]
    public void FoldersOfATableAreItsBookAndTheRulesOfItsOwn()
    {
        Rulebook.Folders(In("friday")).Should().Equal(In("book"), In("friday/rules"));
        Rulebook.Folders(In("book")).Should().Equal(In("book"));
    }

    // A program that follows the files follows the book as the table names it, a rulebook or not: it sees a book that is made later.
    [Test]
    public void BookOfATableIsTheFolderItNamesWhetherOrNotItIsThere()
    {
        Rulebook.BookOf(In("friday")).Should().Be(In("book"));
        Rulebook.BookOf(In("book")).Should().BeNull("a rulebook folder is no table");

        Write("friday/table.yml", "book: ../later");

        Rulebook.BookOf(In("friday")).Should().Be(In("later"));

        Write("friday/table.yml", "bok: ../later");

        var naming = () => Rulebook.BookOf(In("friday"));

        naming.Should().Throw<RuleFileException>().WithMessage("table.yml, line 1: unknown key 'bok'*");
    }

    // A table can keep its whole book in the folder of its rules. Each file is a rule file once, however the folder is spelled.
    [TestCase("rules")]
    [TestCase("RULES", IncludePlatform = "Win", Description = "Windows tells no capital from a small letter in a path")]
    public void BookThatIsTheRulesOfTheTableIsReadOnce(string book)
    {
        File.Copy(In("book/base.yml"), In("friday/rules/base.yml"));
        Write("friday/table.yml", $"book: {book}");

        Rulebook.Load(In("friday")).Layers.Select(layer => layer.Name).Should().BeEquivalentTo("Base", "Gauntlets");
    }

    // An editor has a newer text of table.yml than the disk, as it has of a rule file.
    [Test]
    public void TableFileIsReadFromTheTextAProgramGives()
    {
        Write("other/base.yml", "name: Base\n---\nname: Cap");
        Directory.Delete(In("friday/rules"), recursive: true);

        var table = Rulebook.Load(In("friday"), file => file == In("friday/table.yml") ? "book: ../other" : File.ReadAllText(file));

        table.Layers.Select(layer => layer.Name).Should().Equal("Base", "Cap");
    }

    [TestCase("bok: ../book", "table.yml, line 1: unknown key 'bok'; expected one of: book.")]
    [TestCase("# The table of Friday.\nbook:", "table.yml, line 2: expected a value here.")]
    [TestCase("book: [../book, ../other]", "table.yml, line 1: expected a value here.")]
    [TestCase("", "table.yml, line 1: expected one table: a line 'book:' with the folder of the rulebook the table plays.")]
    [TestCase("book: ../book\n---\nbook: ../other", "table.yml, line 1: expected one table: a line 'book:' with the folder of the rulebook the table plays.")]
    [TestCase("book: ../book\n  rules: here", "table.yml, line 2: *", Description = "a text YAML cannot read")]
    [TestCase("# Friday\nbook: ../bok", "table.yml, line 2: there is no folder '*bok': 'book' is the path of the rulebook folder, from the folder of the table.")]
    [TestCase("book: ../saturday", "table.yml, line 1: '../saturday' is the folder of a table, not of a rulebook: name the book that table plays.")]
    [TestCase("book: .", "table.yml, line 1: '.' is the folder of a table, not of a rulebook: name the book that table plays.")]
    [TestCase("book: \"\\0\"", "table.yml, line 1: this cannot be the path of a folder: 'book' is the path of the rulebook folder, from the folder of the table.",
        Description = "between quotes YAML reads a null character, and no path holds one")]
    public void MistakeOfTheTableFileIsSaidAtItsLine(string text, string mistake)
    {
        Write("saturday/table.yml", "book: ../book");
        Write("friday/table.yml", text);

        Mistakes().Should().ContainSingle().Which.Should().Match(mistake);
    }

    // A rulebook folder reads every file under it as rules, so a table kept in its book would be read as rules of the book.
    [Test]
    public void TableInsideItsBookIsRefused()
    {
        Directory.Move(In("friday"), In("book/friday"));
        Write("book/friday/table.yml", "book: ..");

        Rulebook.Mistakes(In("book/friday")).Select(mistake => mistake.Message).Should().Equal(
            "table.yml, line 1: this table is inside its book: keep the folder of a table out of the rulebook folder.");

        // And the book, read alone, says what it found in its folder.
        Rulebook.Mistakes(In("book")).Select(mistake => mistake.Message).Should().Contain(
            "friday/table.yml, line 1: this is the file of a table, not a rule file: keep the table out of the rulebook folder.");
    }

    private string In(string path) => Path.GetFullPath(Path.Combine(_folder.FullName, path));

    private void Write(string file, string yaml)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(In(file))!);
        File.WriteAllText(In(file), yaml);
    }

    // The mistakes of the table, as they are printed. Rulebook.Load is held against them, as in RulebookMistakesTests.
    private List<string> Mistakes()
    {
        var mistakes = Rulebook.Mistakes(In("friday")).Select(mistake => mistake.Message).ToList();
        var loading = () => Rulebook.Load(In("friday"));

        if (mistakes.Count == 0)
            loading.Should().NotThrow();
        else
            loading.Should().Throw<RuleFileException>().Which.Message.Should().BeOneOf(mistakes);

        return mistakes;
    }
}
