using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Styling;

namespace AutoClip;

public class Program : Application
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 0)
            return AppBuilder.Configure<Program>().UsePlatformDetect().WithInterFont()
                .StartWithClassicDesktopLifetime(args);
        switch (args[0])
        {
            case "--version":
                Console.WriteLine(typeof(Program).Assembly.GetCustomAttributes(false)
                    .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().Single().InformationalVersion.Split('+')[0]);
                break;
            case "--raptor-info":
                Console.WriteLine(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "raptor.json")));
                break;
            case "--check-health":
                try { Media.Tool("ffmpeg"); Media.Tool("ffprobe"); Console.WriteLine("OK"); }
                catch (FileNotFoundException e) { Console.Error.WriteLine(e.Message); return 1; }
                break;
            default:
                Console.WriteLine("AutoClip [--version | --raptor-info | --check-health | --help]");
                return args[0] == "--help" ? 0 : 2;
        }
        return 0;
    }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
    }
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new Studio();
        base.OnFrameworkInitializationCompleted();
    }
}
