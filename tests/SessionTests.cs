using AutoClip;
using Xunit;
using Xunit.Abstractions;
using System.Diagnostics;

public class SessionTests(ITestOutputHelper output)
{
    [Fact]
    public async Task SilentVideo()
    {
        if (Environment.GetEnvironmentVariable("AUTOCLIP_MEDIA") != "1") return;
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            string file = Path.Combine(dir.FullName, "silent.mp4");
            await Media.Run("ffmpeg", default, "-v", "error", "-f", "lavfi", "-i", "testsrc2=d=5:s=320x180", file);
            var editor = new Editor(dir.FullName);
            await editor.Open(file, default);
            await editor.Analyze(0, "", "auto", 60, new Progress<int>(), default);
            Assert.Empty(editor.Current!.Clips);
            editor.Pin(null, 1_000_000, 4_000_000);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                editor.Analyze(0, "", "auto", 60, new Progress<int>(), new CancellationToken(true)));
            var restored = new Editor(dir.FullName);
            await restored.Open(file, default);
            Assert.True(Assert.Single(restored.Current!.Clips).Pinned);
            await Media.Render(restored.Source!, 0, restored.Current.Clips[0], Path.Combine(dir.FullName, "out.mp4"), false, 50, default);
            var plan = restored.Current.Clips[0];
            foreach (int point in new[] { 0, 1, 2 })
            {
                foreach (bool vertical in new[] { false, true })
                {
                    var bytes = await Media.Preview(restored.Source!, plan, point, vertical, 50, default);
                    Assert.Equal(vertical ? 270 : 480, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)));
                    Assert.Equal(vertical ? 480 : 270, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)));
                }
            }
            Assert.NotEqual(await Media.Preview(restored.Source!, plan, 1, true, 0, default),
                await Media.Preview(restored.Source!, plan, 1, true, 100, default));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Media.Preview(restored.Source!, plan, 0, true, 50, new CancellationToken(true)));
            File.AppendAllText(file, "change");
            Assert.Throws<IOException>(() => restored.Source!.Lock());
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public async Task Hour()
    {
        if (Environment.GetEnvironmentVariable("AUTOCLIP_HOUR") != "1") return;
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            string file = Path.Combine(dir.FullName, "hour.mp4");
            await Media.Run("ffmpeg", default, "-v", "error", "-f", "lavfi", "-i", "color=s=160x90:r=5:d=3600",
                "-f", "lavfi", "-i", "sine=frequency=440:duration=0.3:sample_rate=16000,adelay=1800000,apad=whole_dur=3600", "-t", "3600", "-preset", "ultrafast", "-c:a", "aac", file);
            var source = await Media.Probe(file, default);
            var timer = Stopwatch.StartNew();
            var a = await Media.Analyze(source, 0, "", "auto", new Progress<int>(), default);
            output.WriteLine($"{timer.Elapsed.TotalSeconds} s · {a.Energy.Count}");
            Assert.Equal(3600, a.Energy.Count);
            Assert.Equal(1788_000_000, Assert.Single(a.Select()).Start);
        }
        finally { dir.Delete(true); }
    }
}
