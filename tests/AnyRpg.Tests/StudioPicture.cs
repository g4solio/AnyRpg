using AnyRpg.Studio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Styling;

namespace AnyRpg.Tests;

/// <summary>
/// Draws the window of the studio with no screen, on the rules and the characters of the repository,
/// and says where the pictures are. Run it by name:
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
            var window = new StudioWindow([Path.Combine(folder, "rules", "dnd5e"), Path.Combine(folder, "characters", "dnd5e")]);
            window.Show();
            await window.Read();

            Draw(window, ThemeVariant.Light, "studio-opened.png");

            // The first character, with its AC picked and in view.
            var values = window.GetLogicalDescendants().OfType<ListBox>().First(list => list.Name == "Values");
            values.SelectedItem = values.Items.First(row => row!.ToString()!.StartsWith("AC "));
            values.ScrollIntoView(values.SelectedItem!);

            Draw(window, ThemeVariant.Light, "studio-light.png");
            Draw(window, ThemeVariant.Dark, "studio-dark.png");

            window.Close();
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
