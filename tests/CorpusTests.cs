using AutoClip;
using Xunit;
using Xunit.Abstractions;

public class CorpusTests(ITestOutputHelper log)
{
    [Fact]
    public async Task HourWithRealLaugh()
    {
        string? dir = Environment.GetEnvironmentVariable("AUTOCLIP_ESC");
        if (dir == null || Environment.GetEnvironmentVariable("AUTOCLIP_CHECK_FR") != "1") return;
        var work = Directory.CreateTempSubdirectory();
        try
        {
            string file = Path.Combine(work.FullName, "show.mp4");
            string audio = Path.Combine(work.FullName, "mix.pcm");
            using (var stream = File.Create(audio))
            {
                stream.SetLength(60 * 32000);
                foreach (var (time, path) in new[]{(-4,Environment.GetEnvironmentVariable("AUTOCLIP_SPEECH")!),
                    (29,Path.Combine(dir,"1-36164-B-26.wav"))})
                {
                    stream.Position = Math.Max(0, time) * 32000;
                    var bytes = await Media.Run("ffmpeg", default, "-v", "error", "-i", path, "-ar", "16000", "-ac", "1", "-f", "s16le", "pipe:1");
                    stream.Write(bytes.AsSpan(Math.Max(0, -time) * 32000));
                }
            }
            string list = Path.Combine(work.FullName, "concat.txt");
            foreach (string name in new[] { "scene", "quiet" })
            {
                await Media.Run("ffmpeg", default, "-nostdin", "-v", "error", "-f", "lavfi", "-i", "color=s=160x90:r=5:d=" + (name == "scene" ? 60 : 30),
                    "-f", "s16le", "-ar", "16000", "-ac", "1", "-i", audio, "-t", "60", "-preset", "ultrafast", "-c:a", "alac", Path.Combine(work.FullName, name + ".mp4"));
                using var reset = File.Create(audio);
                reset.SetLength(30 * 32000);
            }
            var padding = Enumerable.Repeat("file quiet.mp4", 59);
            await File.WriteAllLinesAsync(list, padding.Append("file scene.mp4").Concat(padding));
            await Media.Run("ffmpeg", default, "-nostdin", "-v", "error", "-f", "concat", "-safe", "1", "-i", list, "-c", "copy", file);
            var editor = new Editor(work.FullName);
            await editor.Open(file, default);
            var source = editor.Source!;
            Assert.Equal(3600_000_000L, source.Duration);
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var model = Environment.GetEnvironmentVariable("AUTOCLIP_MODEL")!;
            var a = await Media.Analyze(source, 0, model, "fr", new Progress<int>(), default, null,
                Environment.GetEnvironmentVariable("AUTOCLIP_YAMNET"));
            log.WriteLine($"Elapsed {timer.Elapsed.TotalSeconds:F2}s, hits {string.Join(",", a.Laughs.Keys)}");
            var clip = Assert.Single(a.Reactions());
            Assert.InRange(clip.Start, 1787_000_000, 1792_000_000);
            log.WriteLine(a.Context(clip));
            Assert.Contains("surprise", a.Context(clip), StringComparison.OrdinalIgnoreCase);
            editor.Save(new Project(1, source, 0, "fr", model, a, a.Select()));
            editor.Pin(clip, clip.Start, clip.End);
            editor.Pin(clip, clip.Start, clip.End);
            var restored = new Editor(work.FullName);
            await restored.Open(file, default);
            var pin = Assert.Single(restored.Current!.Clips, c => c.Pinned);
            foreach (bool portrait in new[] { true, false })
            {
                string dest = Path.Combine(work.FullName, portrait + ".mp4");
                await Media.Render(source, 0, pin, dest, portrait, 50, default);
                var check = await Media.Analyze(await Media.Probe(dest, default), 0, "", "auto", new Progress<int>(), default,
                    null, Environment.GetEnvironmentVariable("AUTOCLIP_YAMNET"));
                Assert.NotEmpty(check.Reactions());
            }
        }
        finally { work.Delete(true); }
    }

    [Fact]
    public async Task Esc50()
    {
        string? dir = Environment.GetEnvironmentVariable("AUTOCLIP_ESC");
        if (dir == null) return;
        bool calibration = Environment.GetEnvironmentVariable("AUTOCLIP_SPLIT") == "calibration";
        using var detector = new Laughter(Environment.GetEnvironmentVariable("AUTOCLIP_YAMNET")!);
        var rows = new List<(string Kind, int Score, int Baseline, string File)>();
        foreach (var line in File.ReadLines(Path.Combine(dir, "cases.csv")).Skip(1))
        {
            var fields = line.Split(',').Select(s => s.Trim('"')).ToArray();
            if ((int.Parse(fields[1]) <= 2) != calibration) continue;
            Assert.Matches(@"^[1-5]-[0-9]+-[A-Z]-[0-9]+\.wav$", fields[0]);
            var pcm = await Media.Run("ffmpeg", default, "-v", "error", "-protocol_whitelist", "file", "-i",
                Path.Combine(dir, fields[0]), "-ar", "16000", "-ac", "1", "-f", "s16le", "pipe:1");
            var scores = detector.Detect(pcm, default);
            var analysis = new Analysis(5_000_000, [], []);
            analysis.AddLaughter(scores, 0, 0);
            var best = (int)Math.Round(scores.Max() * 100);
            Assert.Equal(best >= Analysis.DefaultLaughThreshold ? 1 : 0, analysis.Reactions().Count);
            rows.Add((fields[3], best, (int)Math.Round(detector.Detect(pcm, default, false).Max() * 100), fields[0]));
        }
        Assert.Equal(calibration ? 67 : 113, rows.Count);
        int positives = rows.Count(r => r.Kind == "laughing");
        Assert.Equal(calibration ? 13 : 21, positives);
        foreach (int threshold in calibration ? Enumerable.Range(2, 17).Select(i => 5 * i) : new[] { Analysis.DefaultLaughThreshold })
        {
            int tp = rows.Count(r => r.Kind == "laughing" && r.Score >= threshold);
            int fp = rows.Count(r => r.Kind != "laughing" && r.Score >= threshold);
            log.WriteLine($"{threshold} TP={tp} FP={fp} F1={2.0 * tp / (positives + tp + fp):F3}");
        }
        if (!calibration)
        {
            Assert.Equal(13, rows.Count(r => r.Kind == "laughing" && r.Score >= Analysis.DefaultLaughThreshold));
            Assert.Equal(2, rows.Count(r => r.Kind != "laughing" && r.Score >= Analysis.DefaultLaughThreshold));
        }
        foreach (var group in rows.GroupBy(r => r.Kind)) log.WriteLine($"{group.Key} raw60 {group.Count(r => r.Baseline >= 60)} new10 {group.Count(r => r.Score >= Analysis.DefaultLaughThreshold)}");
        if (calibration) foreach (var row in rows.Where(r => r.Kind == "laughing")) log.WriteLine($"{row.File} {row.Score}");
    }
}
