using AutoClip;
using Xunit;
using Xunit.Abstractions;
using System.Diagnostics;
using System.Security.Cryptography;

public class MediaTests(ITestOutputHelper output)
{
    [Fact]
    public async Task RejectUrl() => await Assert.ThrowsAsync<InvalidDataException>(
        () => Media.Probe("https://example.invalid/x.mp4", default));

    sealed class Counter(Action<int> action) : IProgress<int>
    {
        public void Report(int value) => action(value);
    }

    [Fact]
    public async Task Reference()
    {
        if (Environment.GetEnvironmentVariable("AUTOCLIP_MEDIA") != "1") return;
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(dir.FullName, "reference.mp4");
            string pulses = string.Join("+", new[] { 2, 40, 42, 89 }.Select(i => $"between(t,{i},{i}.25)"));
            await Media.Run("ffmpeg", default, "-v", "error", "-f", "lavfi", "-i",
                $"color=black:s=320x180:r=25:d=90,drawbox=color=white:t=fill:enable='{pulses}'",
                "-f", "lavfi", "-i", $"aevalsrc='0.5*sin(2*PI*440*t)*({pulses})':s=48000:d=90",
                "-c:v", "libx264", "-c:a", "aac", path);
            var hash = SHA256.HashData(File.ReadAllBytes(path));
            var source = await Media.Probe(path, default);
            using var cancel = new CancellationTokenSource();
            string partial = Path.Combine(dir.FullName, "progress.resume");
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Media.Analyze(source, 0, "", "auto",
                new Counter(_ => cancel.Cancel()), cancel.Token, partial));
            Assert.True(File.Exists(partial));
            var reports = new List<int>();
            var resumed = await Media.Analyze(source, 0, "", "auto", new Counter(reports.Add), default, partial);
            Assert.Equal(2, reports.Count);
            Assert.Equal(90, resumed.Energy.Count);
            Assert.Equal(3, resumed.Select().Count);
            File.Delete(partial);
            var times = new List<double>();
            for (int i = 0; i < 5; i++)
            {
                var timer = Stopwatch.StartNew();
                var a = await Media.Analyze(source, 0, "", "auto", new Progress<int>(), default);
                times.Add(timer.Elapsed.TotalSeconds);
                var clips = a.Select();
                Assert.Equal(3, clips.Count);
                Assert.Equal(0, clips[0].Start);
                Assert.Contains("42s", clips[1].Reason);
                Assert.True(clips[2].End <= source.Duration);
            }
            output.WriteLine(string.Join(" ", times));
            foreach (bool portrait in new[] { false, true })
            {
                string dest = Path.Combine(dir.FullName, portrait + ".mp4");
                var clip = new Clip(1_000_000, 4_000_000, 100, "test");
                await Media.Render(source, 0, clip, dest, portrait, 50, default);
                var dimensions = await Media.Run("ffprobe", default, "-v", "error", "-select_streams", "v",
                    "-show_entries", "stream=width,height", "-of", "csv=p=0", dest);
                Assert.Equal(portrait ? "1080,1920" : "1920,1080", System.Text.Encoding.UTF8.GetString(dimensions).Trim());
                var frames = await Media.Run("ffmpeg", default, "-v", "error", "-i", dest, "-vf", "scale=1:1",
                    "-pix_fmt", "gray", "-f", "rawvideo", "pipe:1");
                var samples = await Media.Run("ffmpeg", default, "-v", "error", "-i", dest, "-ar", "16000", "-ac", "1", "-f", "s16le", "pipe:1");
                int flash = Array.FindIndex(frames, x => x > 150) * 40;
                int beep = Enumerable.Range(0, samples.Length / 2).First(i => Math.Abs((int)BitConverter.ToInt16(samples, i * 2)) > 3000) / 16;
                output.WriteLine($"{portrait} flash={flash} beep={beep} ms");
                Assert.InRange(flash, 960, 1040);
                Assert.True(Math.Abs(flash - beep) < 80);
                await Assert.ThrowsAsync<IOException>(() => Media.Render(source, 0, clip, dest, portrait, 50, default));
            }
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Media.Render(source, 0,
                new(0, 20_000_000, 0, ""), Path.Combine(dir.FullName, "cancel.mp4"), true, 50, new CancellationToken(true)));
            Assert.Equal(hash, SHA256.HashData(File.ReadAllBytes(path)));
            Assert.Equal(3, dir.GetFiles().Length);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public async Task Speech()
    {
        string? sample = Environment.GetEnvironmentVariable("AUTOCLIP_SPEECH");
        if (sample == null) return;
        var source = await Media.Probe(sample, default);
        var a = await Media.Analyze(source, 0, Environment.GetEnvironmentVariable("AUTOCLIP_MODEL")!, "auto",
            new Progress<int>(), default);
        Assert.NotEmpty(a.Words);
        Assert.NotEmpty(a.Select());
        output.WriteLine(a.Context(a.Select()[0]));
        var text = a.Context(a.Select()[0]);
        Assert.NotEmpty(text);
        if (Environment.GetEnvironmentVariable("AUTOCLIP_CHECK_FR") == "1")
            Assert.Equal("Voici une belle surprise. Nous avons gagné la partie.", text);
    }
}
