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
            case "--notices":
                var name = args[0] == "--notices" ? "notices.txt" : "raptor.json";
                using (var stream = typeof(Program).Assembly.GetManifestResourceStream(name))
                {
                    if (stream == null) { Console.WriteLine("LICENSE + notices/"); return 0; }
                    using var reader = new StreamReader(stream);
                    Console.WriteLine(reader.ReadToEnd());
                }
                break;
            case "--check-health":
                try
                {
                    foreach (var command in new[] { "ffmpeg", "ffprobe" })
                        Media.Run(command, default, "-version").GetAwaiter().GetResult();
                    if (File.Exists(Laughter.Model))
                    {
                        using var detector = new Laughter(Laughter.Model);
                        if (detector.Detect(new byte[32000], default).Length == 0) throw new InvalidDataException();
                        Console.WriteLine("YAMNet OK");
                    }
                    Console.WriteLine("OK");
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e is FileNotFoundException ? e.Message : "Media health check failed");
                    return 1;
                }
                break;
            default:
                Console.WriteLine("AutoClip [--version | --notices | --raptor-info | --check-health | --help]");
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
