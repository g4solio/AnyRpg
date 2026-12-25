using AnyRpg.Studio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Styling;

namespace AnyRpg.Tests;

/// <summary>
/// Draws the window of the studio with no screen, on the rules and the characters of the repository,
/// as it opens, with a layer unfolded, with an option tried and after a save, and says where the pictures are. Run it by name:
/// <code>
/// dotnet test --filter Name=PicturesOfTheWindow
/// </code>
/// </summary>
[Explicit("Draws the window for a person to look at: it checks nothing.")]
public class StudioPicture
{
    // The window is drawn for real, and not only laid out as in the tests of the studio.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    [Test]
    public void PicturesOfTheWindow()
    {
        using var screen = HeadlessUnitTestSession.StartNew(typeof(StudioPicture));

        screen.Dispatch(async () =>
        {
            var folder = TestContext.CurrentContext.TestDirectory;
            // With an editor, as on a machine that has one: the places under the steps are drawn as links. It opens nothing here.
            var window = new StudioWindow([Path.Combine(folder, "rules", "dnd5e"), Path.Combine(folder, "characters", "dnd5e")], (_, _) => { });
            window.Show();
            await window.Read();

            Draw(window, ThemeVariant.Light, "studio-opened.png");

            // The first character, with its AC picked and in view.
            var values = window.GetLogicalDescendants().OfType<ListBox>().First(list => list.Name == "Values");
            values.SelectedItem = values.Items.First(row => row!.ToString()!.StartsWith("AC "));
            values.ScrollIntoView(values.SelectedItem!);

            Draw(window, ThemeVariant.Light, "studio-light.png");
            Draw(window, ThemeVariant.Dark, "studio-dark.png");

            // Few values left on the list, so the features under them are in view, each with its place.
            window.GetLogicalDescendants().OfType<TextBox>().First().Text = "Armor";

            Draw(window, ThemeVariant.Light, "studio-features-light.png");
            Draw(window, ThemeVariant.Dark, "studio-features-dark.png");

            // The second character, with what came with its race unfolded in the list of its layers.
            window.GetLogicalDescendants().OfType<ListBox>().First(list => list.Name == "Party").SelectedIndex = 1;
            window.GetLogicalDescendants().OfType<Button>().First(row => row.Content is string says && says.StartsWith("+ Dwarf"))
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Draw(window, ThemeVariant.Light, "studio-layers-light.png");
            Draw(window, ThemeVariant.Dark, "studio-layers-dark.png");

            // A skill the second character still has to choose, tried: under it, what the sheet would say with it picked.
            window.GetLogicalDescendants().OfType<Button>().First(row => row.Content is "  Athletics Proficiency")
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            window.GetLogicalDescendants().OfType<StackPanel>().First(list => list.Name == "Choices").BringIntoView();

            Draw(window, ThemeVariant.Light, "studio-whatif-light.png");
            Draw(window, ThemeVariant.Dark, "studio-whatif-dark.png");

            window.Close();

            // A save, on a copy of the files: the Hill Dwarf gets 2 hit points a level, not 1.
            var copy = Directory.CreateTempSubdirectory("anyrpg-picture").FullName;
            foreach (var file in Directory.EnumerateFiles(folder, "*.yml", SearchOption.AllDirectories))
            {
                var to = Path.Combine(copy, Path.GetRelativePath(folder, file));
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(file, to);
            }

            window = new StudioWindow([Path.Combine(copy, "rules", "dnd5e"), Path.Combine(copy, "characters", "dnd5e")], (_, _) => { });
            window.Show();
            await window.Read();

            var dwarf = Path.Combine(copy, "rules", "dnd5e", "races", "dwarf.yml");
            File.WriteAllText(dwarf, File.ReadAllText(dwarf).Replace("HP: { add: Level }", "HP: { add: 2 * Level }"));
            await window.Read();

            values = window.GetLogicalDescendants().OfType<ListBox>().First(list => list.Name == "Values");
            values.SelectedItem = values.Items.First(row => row!.ToString()!.StartsWith("HP "));

            Draw(window, ThemeVariant.Light, "studio-changed-light.png");
            Draw(window, ThemeVariant.Dark, "studio-changed-dark.png");

            // A save with a mistake in a rule file: it is said at the top, as a link to its line.
            File.WriteAllText(dwarf, File.ReadAllText(dwarf).Replace("HP: { add: 2 * Level }", "HP: { ad: 2 * Level }"));
            await window.Read();

            Draw(window, ThemeVariant.Light, "studio-mistake-light.png");
            Draw(window, ThemeVariant.Dark, "studio-mistake-dark.png");

            window.Close();

            // The save set off a reading of its own, which can still have a file open, and Windows deletes no open file.
            // The folder is among the temporary ones of the system, so then it stays.
            try
            {
                Directory.Delete(copy, recursive: true);
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
            }

            return true;
        }, CancellationToken.None).GetAwaiter().GetResult();
    }

    private static void Draw(StudioWindow window, ThemeVariant look, string name)
    {
        Application.Current!.RequestedThemeVariant = look;
        var file = Path.Combine(TestContext.CurrentContext.WorkDirectory, name);
        window.CaptureRenderedFrame()!.Save(file, new PngBitmapEncoderOptions());
        TestContext.Out.WriteLine(file);
    }
}
