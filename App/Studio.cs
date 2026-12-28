using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Input;
using static AutoClip.Analysis;

namespace AutoClip;

public class Studio : Window
{
    readonly Image wide = new() { Height = 216, Width = 384 }, tall = new() { Height = 216, Width = 122 };
    readonly Editor editor = new();
    readonly StackPanel body = new() { Spacing = 12, Margin = new Thickness(24) };
    readonly TextBlock status = Label("MP4 · MKV");
    readonly TextBlock source = Label("");
    readonly TextBlock context = Label("");
    readonly ListBox cards = new() { Height = 155 };
    readonly ComboBox track = new(), language = new() { ItemsSource = new[] { "auto", "fr", "en" }, SelectedIndex = 0 };
    readonly ComboBox ratio = new() { ItemsSource = new[] { "16:9 + 9:16", "16:9", "9:16" }, SelectedIndex = 0 };
    readonly NumericUpDown start = Number(0, 0, 999999), end = Number(8, 0, 999999),
        laughThreshold = Number(DefaultLaughThreshold, 1, 100), threshold = Number(60, 1, 100), focus = Number(50, 0, 100);
    readonly TextBox search = new() { Width = 220, Watermark = "rires / laughter…" };
    readonly CheckBox laughter = new(), onlyLaughs = new(), subtitles = new(), rights = new(), chronological = new();
    readonly ProgressBar bar = new() { Maximum = 100, Height = 5, Foreground = Brushes.Red };
    readonly Wave wave = new() { Height = 74 };
    readonly TextBlock modelLabel = Label("");
    readonly List<Action> translations = [];
    string model = "";
    bool en;
    CancellationTokenSource? job;
    List<Clip> ordered = [];
    Clip? Selected => cards.SelectedIndex is int i && i >= 0 && i < ordered.Count ? ordered[i] : null;
    string T(string fr, string english) => en ? english : fr;
    static NumericUpDown Number(int value, int min, int max) => new() { Minimum = min, Maximum = max, Value = value, Width = 125, Increment = .1m };
    static TextBlock Label(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    TextBlock L(string fr, string english)
    {
        var label = Label("");
        translations.Add(() => label.Text = T(fr, english));
        return label;
    }
    Button Button(string fr, string english, Action action)
    {
        var button = new Button { Content = L(fr, english) };
        button.Click += (_, _) => action();
        return button;
    }
    void Row(params Control[] controls)
    {
        var row = new WrapPanel();
        foreach (var c in controls) { c.Margin = new Thickness(0, 3, 12, 3); row.Children.Add(c); }
        body.Children.Add(row);
    }
    void Heading(string fr, string english)
    {
        var title = L(fr, english);
        title.FontWeight = FontWeight.Bold;
        title.FontSize = 19;
        body.Children.Add(title);
    }
    public Studio()
    {
        Title = "Raptor AutoClip";
        Width = 960; Height = 900; MinWidth = 460; MinHeight = 460;
        var panel = new DockPanel();
        var footer = new StackPanel { Margin = new Thickness(20, 8), Spacing = 6 };
        footer.Children.Add(bar);
        var cancel = Button("Annuler", "Cancel", () => job?.Cancel());
        var line = new DockPanel();
        DockPanel.SetDock(cancel, Dock.Right);
        line.Children.Add(cancel); line.Children.Add(status); footer.Children.Add(line);
        DockPanel.SetDock(footer, Dock.Bottom);
        panel.Children.Add(footer);
        panel.Children.Add(new ScrollViewer { Content = body });
        Content = panel;
        KeyDown += (_, e) => { if (e.Key == Key.Escape) job?.Cancel(); };
        Closing += (_, e) => { if (job != null) { job.Cancel(); e.Cancel = true; } };
        Row(new TextBlock { Text = "RAPTOR  /  AutoClip", FontSize = 26, FontWeight = FontWeight.Bold },
            Button("EN", "FR", () => { en = !en; Translate(); }),
            Button("Clair / sombre", "Light / dark", () => RequestedThemeVariant = ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark),
            Button("Purger extraits et reprises", "Clear clips and checkpoints", () => Run(ct => Task.Run(Media.Purge, ct))));
        Heading("01   Sources", "01   Sources");
        subtitles.Content = L("Sous-titres SRT", "SRT captions");
        rights.Content = L("Enregistrement autorisé", "Recording authorized");
        Row(rights, Button("Ouvrir…", "Open…", () => Run(Open)), L("Piste", "Track"), track, L("Langue", "Language"), language);
        body.Children.Add(source);
        Heading("02   Analyse locale", "02   Local analysis");
        var analyze = Button("Analyser / reprendre", "Analyze / resume", () => Run(Analyze));
        analyze.Background = Brushes.Firebrick; analyze.Foreground = Brushes.White;
        laughThreshold.Increment = threshold.Increment = focus.Increment = 1;
        Row(analyze, L("Seuil RMS /100", "RMS threshold /100"), threshold, Button("Recalculer", "Rescore", () => Run(ct =>
        {
            editor.Reselect((int)threshold.Value!, laughThreshold: (int)laughThreshold.Value!); Refresh(); return Task.CompletedTask;
        })), Button("Modèle Whisper…", "Whisper model…", () => Run(async ct =>
        {
            var file = await Pick("*.bin");
            if (file != null) model = file;
            ModelLabel();
        })), Button("Audio seul", "Audio only", () => { model = ""; ModelLabel(); }));
        laughter.Content = L("Détection des rires · YAMNet (expérimental)", "Laugh detection · YAMNet (experimental)");
        laughter.IsEnabled = File.Exists(Laughter.Model);
        Row(laughter, L("Seuil rire /100", "Laugh threshold /100"), laughThreshold, L("Installation : Install-Tools.ps1 -Laughs", "Setup: Install-Tools.ps1 -Laughs"));
        body.Children.Add(modelLabel);
        body.Children.Add(wave);
        Heading("03   Sélection", "03   Selection");
        chronological.Content = L("Chronologie", "Timeline");
        chronological.IsCheckedChanged += (_, _) => Refresh();
        search.TextChanged += (_, _) => Refresh();
        Row(L("Rechercher dans le texte", "Search transcript"), search);
        laughThreshold.ValueChanged += (_, _) => { if (onlyLaughs.IsChecked == true) Refresh(); };
        onlyLaughs.Content = L("Rires possibles", "Possible laughs");
        onlyLaughs.IsCheckedChanged += (_, _) => Refresh();
        Row(onlyLaughs, chronological, Button("Écouter", "Listen", () => Run(ct => editor.Listen(Plan(), ct))),
            Button("Repère manuel", "Manual marker", () => { cards.SelectedIndex = -1; context.Text = ""; }));
        cards.SelectionChanged += (_, _) =>
        {
            if (Selected is { } c)
            {
                start.Value = c.Start / (decimal)Second; end.Value = c.End / (decimal)Second;
                context.Text = editor.Current!.Analysis.Context(c);
            }
        };
        body.Children.Add(cards);
        Heading("04   Montage", "04   Edit");
        Row(L("Début (s)", "Start (s)"), start, L("Fin (s)", "End (s)"), end, L("Cadre X (%)", "Frame X (%)"), focus,
            Button("Épingler", "Pin", () => Run(ct =>
            {
                var c = Plan(); editor.Pin(Selected, c.Start, c.End); Refresh(); return Task.CompletedTask;
            })));
        body.Children.Add(context);
        Row(Button("Début", "Start", () => Run(ct => Preview(0, ct))),
            Button("Milieu", "Middle", () => Run(ct => Preview(1, ct))),
            Button("Fin", "End", () => Run(ct => Preview(2, ct))));
        Row(wide, tall);
        start.ValueChanged += (_, _) => ClearFrames();
        end.ValueChanged += (_, _) => ClearFrames();
        focus.ValueChanged += (_, _) => ClearFrames();
        Closed += (_, _) => ClearFrames();
        ClearFrames();
        Heading("05   Exports", "05   Exports");
        Row(ratio, subtitles, Button("Exporter en MP4…", "Export MP4…", () => Run(Export)));
        Translate();
    }

    void Translate() { foreach (var f in translations) f(); ModelLabel(); }
    void ModelLabel() => modelLabel.Text = File.Exists(model) ? Path.GetFileName(model) : T("Sans transcription · choisir un modèle local pour le texte", "No transcript · choose a local model for speech");
    async Task<string?> Pick(params string[] patterns)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new() { FileTypeFilter = [new FilePickerFileType(string.Join(", ", patterns)) { Patterns = patterns }] });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }
    async void Run(Func<CancellationToken, Task> action)
    {
        if (job != null) return;
        body.IsEnabled = false;
        job = new();
        status.Text = T("En cours…", "Working…");
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await action(job.Token);
            status.Text = T("Terminé", "Done") + $" · {timer.Elapsed.TotalSeconds:F2} s";
        }
        catch (OperationCanceledException) { status.Text = T("Annulé", "Cancelled"); }
        catch (Exception e) { status.Text = "⚠ " + e.Message; }
        finally { job.Dispose(); job = null; body.IsEnabled = true; }
    }
    async Task Open(CancellationToken ct)
    {
        if (rights.IsChecked != true) throw new InvalidOperationException(T("Confirmer les droits", "Confirm rights"));
        var path = await Pick("*.mp4", "*.mkv");
        if (path == null) return;
        await editor.Open(path, ct);
        var s = editor.Source!;
        source.Text = $"{Path.GetFileName(path)} · {Media.Seconds(s.Duration)} s · {s.Details}";
        track.ItemsSource = Enumerable.Range(1, s.Tracks).ToArray();
        track.SelectedIndex = s.Tracks == 0 ? -1 : editor.Current?.Track ?? 0;
        language.SelectedItem = editor.Current?.Language ?? "auto";
        search.Text = "";
        model = editor.Current?.Model ?? "";
        end.Value = Math.Min(8, s.Duration / (decimal)Second); start.Value = 0;
        ModelLabel(); Refresh();
    }
    async Task Analyze(CancellationToken ct)
    {
        if (editor.Source == null) throw new InvalidOperationException("MP4 / MKV");
        bar.Value = 0;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        await editor.Analyze(Math.Max(0, track.SelectedIndex), model, (string)language.SelectedItem!,
            (int)threshold.Value!, new Progress<int>(p =>
            {
                bar.Value = p;
                if (job != null) status.Text = $"{p}% · ≈ {timer.Elapsed.TotalSeconds * (100 - p) / Math.Max(1, p):F0} s";
            }), ct, laughter.IsChecked == true, (int)laughThreshold.Value!);
        Refresh();
    }
    void ClearFrames()
    {
        foreach (var image in new[] { wide, tall })
        {
            var previous = image.Source as IDisposable;
            image.Source = null;
            image.IsVisible = false;
            previous?.Dispose();
        }
    }

    async Task Preview(int position, CancellationToken ct)
    {
        var clip = Plan();
        int x = (int)focus.Value!;
        var source = editor.Current!.Source;
        var landscape = await Media.Preview(source, clip, position, false, x, ct);
        var portrait = await Media.Preview(source, clip, position, true, x, ct);
        ct.ThrowIfCancellationRequested();
        ClearFrames();
        wide.Source = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(landscape));
        tall.Source = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(portrait));
        wide.IsVisible = tall.IsVisible = true;
        tall.BringIntoView();
    }

    void Refresh()
    {
        ClearFrames();
        context.Text = "";
        cards.SelectedIndex = -1;
        var p = editor.Current;
        ordered = chronological.IsChecked == true ? p?.Clips.OrderBy(c => c.Start).ToList() ?? [] : p?.Clips ?? [];
        if (p != null && onlyLaughs.IsChecked == true)
        {
            ordered = p.Analysis.Reactions((int)(laughThreshold.Value ?? DefaultLaughThreshold))
                .Select(r => p.Clips.FirstOrDefault(c => c.Pinned && c.Reason == r.Reason) ?? r).ToList();
            if (!string.IsNullOrWhiteSpace(search.Text)) ordered = ordered.Where(c => p.Analysis.Context(c).Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (chronological.IsChecked == true) ordered = ordered.OrderBy(c => c.Start).ToList();
        }
        else if (p != null && !string.IsNullOrWhiteSpace(search.Text)) ordered = p.Analysis.Search(search.Text).ToList();
        cards.ItemsSource = ordered.Select((c, i) => $"{i + 1:00}   {(c.Pinned ? "★" : "")} {c.Score}/100   {Media.Seconds(c.Start)} – {Media.Seconds(c.End)} s    {c.Reason}    {p!.Analysis.Context(c)}").ToArray();
        if (ordered.Count > 0) cards.SelectedIndex = 0;
        else if (onlyLaughs.IsChecked == true) context.Text = T("Aucun rire au seuil choisi. Vérifier le modèle et relancer l’analyse avec la détection activée.", "No laughs at this threshold. Check the model and analyze with detection enabled.");
        wave.Values = p?.Analysis.Energy ?? [];
        wave.InvalidateVisual();
    }
    Clip Plan()
    {
        if (editor.Current == null) throw new InvalidOperationException(T("Analyser d’abord", "Analyze first"));
        var c = new Clip((long)(start.Value! * Second), (long)(end.Value! * Second), 0, "");
        if (c.Start >= c.End || c.End > editor.Current.Source.Duration) throw new ArgumentException("Bornes / Range");
        return c;
    }
    async Task Export(CancellationToken ct)
    {
        var clip = Plan();
        var p = editor.Current!;
        var folder = (await StorageProvider.OpenFolderPickerAsync(new())).FirstOrDefault()?.TryGetLocalPath();
        if (folder == null) return;
        string stem = "AutoClip-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        if (subtitles.IsChecked == true) await Captions.Export(p.Analysis, clip, Path.Combine(folder, stem + ".srt"), ct);
        foreach (bool portrait in new[] { false, true })
        {
            if (ratio.SelectedIndex == (portrait ? 1 : 2)) continue;
            status.Text = portrait ? "9:16" : "16:9";
            await Media.Render(p.Source, p.Track, clip, Path.Combine(folder, stem + (portrait ? "-9x16" : "-16x9") + ".mp4"),
                portrait, (int)focus.Value!, ct);
        }
    }
}

public class Wave : Control
{
    public List<double> Values = [];
    public override void Render(DrawingContext dc)
    {
        dc.FillRectangle(new SolidColorBrush(Color.Parse("#17171F")), new Rect(Bounds.Size));
        var pen = new Pen(new SolidColorBrush(Color.Parse("#FF3030")), 2);
        for (int i = 0; i < Values.Count; i++)
        {
            double x = i * Bounds.Width / Values.Count;
            double y = Math.Clamp((Values[i] + 70) / 70, 0.02, 1) * Bounds.Height / 2;
            dc.DrawLine(pen, new Point(x, Bounds.Height / 2 - y), new Point(x, Bounds.Height / 2 + y));
        }
    }
}
