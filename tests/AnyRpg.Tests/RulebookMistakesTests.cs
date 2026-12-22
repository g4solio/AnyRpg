using AnyRpg.Rules;

namespace AnyRpg.Tests;

/// <summary>
/// Rulebook.Mistakes: the first mistake of each rule file of a folder, where Rulebook.Load stops at the first of all.
/// </summary>
public class RulebookMistakesTests
{
    private DirectoryInfo _folder = null!;

    [SetUp]
    public void MakeFolder() => _folder = Directory.CreateTempSubdirectory("anyrpg-tests");

    [TearDown]
    public void RemoveFolder() => _folder.Delete(recursive: true);

    [Test]
    public void EachFileThatCannotBeReadSaysItsFirstMistake()
    {
        Write("base.yml", "name: Base\nsheet:\n  Armor: 0");
        Write("helmet.yml", "name: Helmet\nsheet:\n  Armor: { ad: 1 }");
        // Two mistakes in one file: the first one found is said, the other shows once it is fixed.
        Write("gear/boots.yml", "name: Boots\nsheet:\n  Armor: { add: 1, at_least: 2 }\n  Speed: { ad: 1 }");
        Write("visor.yml", "name: Visor\ncounts: Level");

        // In the order the files are read: by their path from the folder.
        Mistakes().Should().Equal(
            "gear/boots.yml, line 3: expected exactly one of: add, at_least, at_most, times.",
            "helmet.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.",
            "visor.yml, line 2: 'counts' goes only next to 'levels'.");
    }

    // A file that cannot be read gives no layer, so Knight would say that Dwarf is none. That mistake is none,
    // and it cannot be told from a name written wrong, so both wait for the file.
    [Test]
    public void WhatFilesShareIsCheckedOnceEachFileCanBeRead()
    {
        Write("base.yml", "name: Base\nsheet:\n  Armor: 0\n---\nname: Squire");
        Write("dwarf.yml", "name: Dwarf\nsheet:\n  Armor: { ad: 1 }");
        Write("knight.yml", "name: Knight\nrequires: [Dwarf, Sqire]");

        Mistakes().Should().Equal(
            "dwarf.yml, line 3: unknown key 'ad'; expected one of: add, up_to, at_least, at_most, times, round, if.");

        Write("dwarf.yml", "name: Dwarf\nsheet:\n  Armor: { add: 1 }");

        Mistakes().Should().Equal("knight.yml, line 2: Knight requires 'Sqire', which is no layer.");
    }

    [Test]
    public void EachFileSaysItsFirstMistakeInWhatFilesShare()
    {
        Write("base.yml", "name: Base\nsheet:\n  Armor: 0\n---\nname: Squire");
        // The values are checked after the names, and the mistakes still come in the order of the files.
        Write("a-boots.yml", "name: Boots\nsheet:\n  Sped: { add: 1 }");
        // Two mistakes in one file: the name is checked first, and Grit shows once it is fixed.
        Write("b-knight.yml", "name: Knight\nrequires: Sqire\nsheet:\n  Armor: { add: Grit }");
        Write("c-squire.yml", "name: Squire");
        // The first Squire stays, so a file that names it has no mistake.
        Write("d-page.yml", "name: Page\nrequires: Squire");
        Write("e-ring.yml", "name: Ring\nsheet:\n  Armor: { add: Luck }");

        Mistakes().Should().Equal(
            "a-boots.yml, line 3: Boots changes 'Sped', which no layer starts.",
            "b-knight.yml, line 2: Knight requires 'Sqire', which is no layer.",
            "c-squire.yml, line 1: two layers are named 'Squire'; the other is at base.yml, line 5.",
            "e-ring.yml, line 3: 'Luck' reads 'Luck', which no layer defines.");
    }

    // A file with a mistake still brings the layers that are there, so a file that brings itself through it says so.
    [Test]
    public void LayerThatBringsItselfThroughAFileWithAnotherMistakeIsFound()
    {
        Write("base.yml", "name: Base");
        Write("cloak.yml", "name: Cloak\nbrings: [Scraf, Hood]");
        Write("hood.yml", "name: Hood\nbrings: Cloak");

        Mistakes().Should().Equal(
            "cloak.yml, line 2: Cloak brings 'Scraf', which is no layer.",
            "hood.yml, line 2: Hood brings 'Cloak', which leads back to Hood.");
    }

    // The second Base is said, and the Knight under it still counts as written: a third file cannot write it again.
    [Test]
    public void LayerOfAFileWithAMistakeCannotBeNamedAgain()
    {
        Write("a.yml", "name: Base");
        Write("b.yml", "name: Base\n---\nname: Knight");
        Write("c.yml", "name: Knight");

        Mistakes().Should().Equal(
            "b.yml, line 1: two layers are named 'Base'; the other is at a.yml, line 1.",
            "c.yml, line 1: two layers are named 'Knight'; the other is at b.yml, line 3.");
    }

    [TestCase("dnd5e")]
    [TestCase("couriers")]
    public void RulebookOfTheRepositoryHasNone(string rulebook) =>
        Rulebook.Mistakes(Path.Combine(AppContext.BaseDirectory, "rules", rulebook)).Should().BeEmpty();

    private void Write(string file, string yaml)
    {
        var path = Path.Combine(_folder.FullName, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, yaml);
    }

    // The mistakes of the folder, as they are printed. Rulebook.Load is held against them each time:
    // it reads the folder when there is none, and stops at one of them otherwise.
    private List<string> Mistakes()
    {
        var mistakes = Rulebook.Mistakes(_folder.FullName).Select(mistake => mistake.Message).ToList();
        var loading = () => Rulebook.Load(_folder.FullName);

        if (mistakes.Count == 0)
            loading.Should().NotThrow();
        else
            loading.Should().Throw<RuleFileException>().Which.Message.Should().BeOneOf(mistakes);

        return mistakes;
    }
}
