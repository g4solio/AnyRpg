using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace AnyRpg.Studio;

/// <summary>
/// The studio: a window on a rulebook and its characters, to look at while the rule files are written in an editor.
/// <code>
/// anyrpg-studio rules/dnd5e characters/dnd5e
/// </code>
/// </summary>
internal class App : Application
{
    [STAThread]
    public static int Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();

    // The look of the system: light or dark as the system is.
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var (editor, problem) = Editor.Find();
            desktop.MainWindow = new StudioWindow(desktop.Args ?? [], editor == null ? null : editor.Open, problem);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
