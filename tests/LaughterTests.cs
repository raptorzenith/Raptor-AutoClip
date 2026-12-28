using AutoClip;
using Xunit;
using Xunit.Abstractions;

public class LaughterTests(ITestOutputHelper log)
{
    [Fact]
    public void ContextAndOverlap()
    {
        var a = new Analysis(45_000_000, Enumerable.Repeat(-70d, 45).ToList(), [new(15_000_000, 22_000_000, "setup")]);
        a.AddLaughter([.99f, .1f, .1f, .1f, .84f, .91f, .92f, float.NaN], 28_000_000, 30_000_000);
        var clip = Assert.Single(a.Select());
        Assert.Equal(92, clip.Score);
        Assert.Equal("setup", a.Context(clip));
        Assert.DoesNotContain(28L, a.Laughs.Keys);
        Assert.Empty(a.Reactions(93));
        a.Energy[30] = -5;
        Assert.Contains("YAMNet", Assert.Single(a.Select()).Reason);
        var copy = System.Text.Json.JsonSerializer.Deserialize<Analysis>(System.Text.Json.JsonSerializer.Serialize(a))!;
        Assert.Equal(a.Laughs, copy.Laughs);
    }

    [Fact]
    public void Legacy()
    {
        var old = System.Text.Json.JsonSerializer.Deserialize<Analysis>("{\"Duration\":5000000,\"Energy\":[],\"Words\":[]}")!;
        Assert.Empty(old.Reactions());
        old.AddLaughter([.9f], 0, 0);
        Assert.Equal(0, Assert.Single(old.Select()).Start);
    }

    [Fact]
    public void InvalidModel()
    {
        var path = Path.GetTempFileName();
        try { Assert.Throws<InvalidDataException>(() => new Laughter(path)); }
        finally { File.Delete(path); }
    }

    // Synthetic voiced bursts with a falling pitch and breath noise, no recordings.
    static byte[] Bursts(double pitch)
    {
        var random = new Random(44);
        byte[] pcm = new byte[32000 * 4];
        double phase = 0;
        for (int i = 0; i < pcm.Length / 2; i++)
        {
            double t = i / 16000d;
            double pulse = t % 1.6;
            if (pulse > 1.18) continue;
            double x = pulse % .185 / .185;
            double hz = pitch * (1.2 - .22 * pulse + .12 * Math.Sin(x * 6) + .02 * random.NextDouble());
            phase += 2 * Math.PI * hz / 16000;
            double y = 0;
            for (int j = 1; j <= 14; j++)
            {
                double f = j * hz;
                y += Math.Sin(phase * j) * (.3 / j + Math.Exp(-Math.Pow((f - 760) / 180, 2)) + .4 * Math.Exp(-Math.Pow((f - 1240) / 260, 2)));
            }
            double env = Math.Pow(Math.Sin(Math.PI * x), 2) * (1 - .55 * pulse);
            var sample = (short)(9000 * env * (y + .45 * (random.NextDouble() - .5)));
            BitConverter.TryWriteBytes(pcm.AsSpan(i * 2), sample);
        }
        return pcm;
    }

    [Fact]
    public async Task LocalModel()
    {
        string? path = Environment.GetEnvironmentVariable("AUTOCLIP_YAMNET");
        if (path == null) return;
        using var detector = new Laughter(path);
        foreach (var pitch in new[] { 140, 190, 240, 290, 340, 390 })
            Assert.True(detector.Detect(Bursts(pitch), default).Max() < .4);
        var silence = detector.Detect(new byte[32000 * 5], default);
        Assert.NotEmpty(silence);
        Assert.True(silence.Max() < .4);
        Assert.Throws<OperationCanceledException>(() => detector.Detect(new byte[32000], new CancellationToken(true)));
        var voice = Environment.GetEnvironmentVariable("AUTOCLIP_SPEECH");
        if (voice != null)
        {
            var pcm = await Media.Run("ffmpeg", default, "-v", "error", "-i", voice, "-ar", "16000", "-ac", "1", "-f", "s16le", "pipe:1");
            var scores = detector.Detect(pcm, default);
            log.WriteLine($"Speech max {scores.Max()}");
            Assert.True(scores.Max() < .4);
            var source = await Media.Probe(voice, default);
            var analysis = await Media.Analyze(source, 0, "", "auto", new Progress<int>(), default, null, path);
            Assert.Empty(analysis.Reactions());
            Assert.NotEmpty(analysis.Energy);
        }
    }
}
