using AnyRpg.Studio;

namespace AnyRpg.Tests;

/// <summary>The editor a place is opened in: which program the studio finds, and what it starts it with.</summary>
public class EditorTests
{
    // What a program is called on this machine.
    private static readonly string Exe = OperatingSystem.IsWindows() ? ".exe" : "";

    private DirectoryInfo _folder = null!;

    [SetUp]
    public void MakeFolder() => _folder = Directory.CreateTempSubdirectory("anyrpg tests");

    [TearDown]
    public void RemoveFolder() => _folder.Delete(recursive: true);

    private string Program(string name)
    {
        var file = Path.Combine(_folder.FullName, name);
        File.WriteAllText(file, "");

        return file;
    }

    [Test]
    public void ZedIsTheEditorWhenItIsInstalledAndNoVariableNamesAnother()
    {
        var zed = Program("zed" + Exe);

        var (editor, problem) = Editor.Find(null, $"{Path.Combine(_folder.FullName, "nothing here")}{Path.PathSeparator}{_folder.FullName}");

        problem.Should().BeNull();
        editor!.Program.Should().Be(zed);
        editor.Start(@"C:\rules\equipment\armor.yml", 265).ArgumentList.Should().Equal(@"C:\rules\equipment\armor.yml:265");
    }

    // Nothing is wrong with a machine that has no Zed and names no editor: its places stay text.
    [Test]
    public void MachineWithNoZedAndNoVariableHasNoEditorAndNothingToSay()
    {
        Editor.Find(null, _folder.FullName).Should().Be((null, null));
        Editor.Find("  ", null).Should().Be((null, null));
    }

    [Test]
    public void VariableNamesTheEditorAndWhatItTakesBeforeZed()
    {
        Program("zed" + Exe);
        var mine = Program("mine" + Exe);

        var (editor, problem) = Editor.Find("mine --goto {file}:{line} --reuse", _folder.FullName);

        problem.Should().BeNull();
        editor!.Program.Should().Be(mine);
        // A file with a space in its name stays one part.
        editor.Start("/my rules/base.yml", 4).ArgumentList.Should().Equal("--goto", "/my rules/base.yml:4", "--reuse");
    }

    [Test]
    public void FileWhoseNameHasTheWordOfTheLineInItKeepsItsName()
    {
        Program("mine" + Exe);

        var (editor, _) = Editor.Find("mine {file}:{line}", _folder.FullName);

        editor!.Start("/rules/{line}/base.yml", 4).ArgumentList.Should().Equal("/rules/{line}/base.yml:4");
    }

    // The folder of these tests has a space in its name, as Program Files does.
    [Test]
    public void ProgramNamedWithItsFolderInQuotesIsFoundThere()
    {
        var mine = Program("mine" + Exe);

        var (editor, _) = Editor.Find($"\"{mine}\" \"{{file}}\" +{{line}}", null);

        editor!.Program.Should().Be(mine);
        editor.Start("base.yml", 4).ArgumentList.Should().Equal("base.yml", "+4");
    }

    [Test]
    public void VariableThatNamesNoProgramOfTheMachineSaysSoAndZedDoesNotStandIn()
    {
        Program("zed" + Exe);

        var (editor, problem) = Editor.Find("nosuch {file}:{line}", _folder.FullName);

        editor.Should().BeNull();
        problem.Should().StartWith("ANYRPG_EDITOR is 'nosuch {file}:{line}', and its program was not found");
    }

    // cmd.exe would run a .cmd, and reads a file named a&b.yml as two commands.
    [Test]
    [Platform("Win")]
    public void ScriptOfCmdIsNotStartedOnWindows()
    {
        Program("code.cmd");
        Program("zed.bat");
        // The script with no ending that sits next to zed.exe, for other shells.
        Program("zed");

        Editor.Find("code -g {file}:{line}", _folder.FullName).Editor.Should().BeNull();
        Editor.Find("code.cmd -g {file}:{line}", _folder.FullName).Editor.Should().BeNull();
        Editor.Find(null, _folder.FullName).Editor.Should().BeNull();
    }
}
