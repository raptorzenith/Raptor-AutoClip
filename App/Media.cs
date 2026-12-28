using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using static AutoClip.Analysis;

namespace AutoClip;

public record Source(string Path, long Duration, int Tracks, long Size, long Stamp, string Details)
{
    public FileStream Lock()
    {
        var file = File.OpenRead(Path);
        if (file.Length == Size && File.GetLastWriteTimeUtc(Path).Ticks == Stamp) return file;
        file.Dispose();
        throw new IOException("Source modifiée / Source changed");
    }
}

public static class Media
{
    public static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Raptor", "raptor-autoclip");
    public static string Cache => Path.Combine(Root, "cache");
    public static string Seconds(long us) => (us / 1e6m).ToString(CultureInfo.InvariantCulture);
    public static string Tool(string name) => (Environment.GetEnvironmentVariable("PATH") ?? "")
        .Split(Path.PathSeparator).Where(Path.IsPathFullyQualified)
        .Prepend(Path.Combine(AppContext.BaseDirectory, "tools", name == "whisper-cli" ? "whisper" : "ffmpeg"))
        .Select(d => Path.Combine(d, name + ".exe")).FirstOrDefault(File.Exists)
        ?? throw new FileNotFoundException(name + ".exe — PATH");
    public static async Task<byte[]> Run(string name, CancellationToken token, params string[] args)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromMinutes(15));
        var info = new ProcessStartInfo(Tool(name))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        using var p = Process.Start(info)!;
        using var stop = limit.Token.Register(() => { try { p.Kill(true); } catch (InvalidOperationException) { } });
        var drain = p.StandardError.BaseStream.CopyToAsync(Stream.Null);
        using var data = new MemoryStream();
        byte[] buffer = new byte[16384];
        while (await p.StandardOutput.BaseStream.ReadAsync(buffer) is int n && n > 0)
        {
            if (data.Length + n > 2_000_000) { p.Kill(true); throw new InvalidDataException(name); }
            data.Write(buffer, 0, n);
        }
        await p.WaitForExitAsync();
        await drain;
        token.ThrowIfCancellationRequested();
        if (limit.IsCancellationRequested) throw new TimeoutException(name);
        if (p.ExitCode != 0) throw new IOException($"{name} · code {p.ExitCode}");
        return data.ToArray();
    }

    static readonly string[] Input = ["-protocol_whitelist", "file", "-format_whitelist", "mov,matroska,webm"];
    public static async Task<Source> Probe(string path, CancellationToken ct)
    {
        if (!Path.IsPathFullyQualified(path) || path.StartsWith('\\') || path.StartsWith('/')
            || new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Network
            || Path.GetExtension(path).ToLowerInvariant() is not (".mp4" or ".mkv"))
            throw new InvalidDataException("MP4 / MKV local");
        var file = new FileInfo(path);
        using var read = file.OpenRead();
        using var json = JsonDocument.Parse(await Run("ffprobe", ct, ["-v","error",..Input,
            "-show_streams","-show_format","-of","json",path]));
        var streams = json.RootElement.GetProperty("streams").EnumerateArray().ToArray();
        string Type(JsonElement s) => s.GetProperty("codec_type").GetString()!;
        if (!streams.Any(s => Type(s) == "video" && s.GetProperty("disposition").GetProperty("attached_pic").GetInt32() == 0))
            throw new InvalidDataException("Vidéo absente / No video");
        var duration = decimal.Parse(json.RootElement.GetProperty("format").GetProperty("duration").GetString()!,
            CultureInfo.InvariantCulture);
        if (duration <= 0) throw new InvalidDataException("Durée / Duration");
        return new(path, (long)(duration * Second), streams.Count(s => Type(s) == "audio"),
            file.Length, file.LastWriteTimeUtc.Ticks, string.Join(" · ", streams.Select(s => s.GetProperty("codec_name").GetString())));
    }

    public static async Task<Analysis> Analyze(Source source, int track, string model, string lang,
        IProgress<int> progress, CancellationToken ct, string? checkpoint = null, string? laughterModel = null)
    {
        using var read = source.Lock();
        var result = new Analysis(source.Duration, [], []);
        if (source.Tracks == 0) return result;
        using var detector = laughterModel == null ? null : await Task.Run(() => new Laughter(laughterModel), ct);
        Directory.CreateDirectory(Cache);
        if (checkpoint != null && File.Exists(checkpoint))
        {
            var saved = JsonSerializer.Deserialize<Analysis>(await File.ReadAllBytesAsync(checkpoint, ct));
            if (saved?.Duration == source.Duration && saved.Energy.Count % 30 == 0 && saved.Energy.Count * Second < source.Duration)
                result = saved;
        }
        for (long start = result.Energy.Count * Second; start < source.Duration; start += 30 * Second)
        {
            long from = Math.Max(0, start - 2 * Second);
            long length = Math.Min(source.Duration, start + 30 * Second) - from;
            byte[] pcm = await Run("ffmpeg", ct, ["-nostdin","-v","error",..Input,"-ss",Seconds(from),
                "-i",source.Path,"-t",Seconds(length),"-map",$"0:a:{track}","-af","aresample=16000:async=1:first_pts=0",
                "-ac","1","-f","s16le","pipe:1"]);
            if (detector != null)
                result.AddLaughter(await Task.Run(() => detector.Detect(pcm, ct), ct), from, start);
            int skip = (int)((start - from) * 32000 / Second);
            for (int i = skip; i < length * 32000 / Second; i += 32000)
            {
                double sum = 0;
                for (int j = i; j + 1 < Math.Min(i + 32000, pcm.Length); j += 2)
                {
                    double x = BitConverter.ToInt16(pcm, j) / 32768d;
                    sum += x * x;
                }
                result.Energy.Add(10 * Math.Log10(Math.Max(1e-10, sum / 16000)));
            }
            if (File.Exists(model) && pcm.Length > 0 && pcm.AsSpan().ContainsAnyExcept((byte)0))
            {
                string wav = Path.Combine(Cache, Guid.NewGuid() + ".wav");
                try
                {
                    using (var writer = new BinaryWriter(File.Create(wav)))
                    {
                        writer.Write("RIFF"u8); writer.Write(36 + pcm.Length); writer.Write("WAVEfmt "u8);
                        foreach (int value in new[] { 16, 65537, 16000, 32000, 1048578 }) writer.Write(value);
                        writer.Write("data"u8); writer.Write(pcm.Length); writer.Write(pcm);
                    }
                    await Run("whisper-cli", ct, "-ng", "-m", model, "-l", lang, "-f", wav, "-oj", "-of", wav);
                    using var json = JsonDocument.Parse(await File.ReadAllBytesAsync(wav + ".json", ct));
                    foreach (var part in json.RootElement.GetProperty("transcription").EnumerateArray())
                    {
                        var times = part.GetProperty("offsets");
                        long a = from + times.GetProperty("from").GetInt64() * 1000;
                        long b = Math.Min(from + length, from + times.GetProperty("to").GetInt64() * 1000);
                        string text = part.GetProperty("text").GetString()!.Trim();
                        if (b > start && b > a) result.AppendCue(new(a, b, text), start);
                    }
                }
                finally { File.Delete(wav); File.Delete(wav + ".json"); }
            }
            if (checkpoint != null && from + length < source.Duration)
            {
                string tmp = checkpoint + "." + Guid.NewGuid() + ".tmp";
                try
                {
                    await File.WriteAllBytesAsync(tmp, JsonSerializer.SerializeToUtf8Bytes(result), ct);
                    File.Move(tmp, checkpoint, true);
                }
                finally { File.Delete(tmp); }
            }
            progress.Report((int)((from + length) * 100 / source.Duration));
        }
        return result;
    }

    static string FrameFilter(bool portrait, int focus)
    {
        string size = portrait ? "1080:1920" : "1920:1080";
        return $"scale={size}:force_original_aspect_ratio=increase,crop={size}:(iw-ow)*{focus}/100:(ih-oh)/2,setsar=1";
    }

    public static async Task<byte[]> Preview(Source source, Clip clip, int position, bool portrait, int focus, CancellationToken ct)
    {
        if (clip.Start < 0 || clip.Start >= clip.End || clip.End > source.Duration ||
            position is < 0 or > 2 || focus is < 0 or > 100) throw new ArgumentOutOfRangeException();
        using var read = source.Lock();
        long duration = clip.End - clip.Start;
        long offset = position switch { 0 => 0, 1 => duration / 2, _ => Math.Max(0, duration - 100_000) };
        string size = portrait ? "270:480" : "480:270";
        byte[] image = await Run("ffmpeg", ct, ["-nostdin","-v","error",..Input,"-ss",Seconds(clip.Start+offset),
            "-i",source.Path,"-t",Seconds(duration-offset),"-map","0:V:0","-frames:v","1",
            "-vf",FrameFilter(portrait,focus)+",scale="+size,"-c:v","png","-f","image2pipe","pipe:1"]);
        if (image.Length == 0) throw new InvalidDataException("Image indisponible / No frame");
        return image;
    }

    public static async Task Render(Source source, int track, Clip clip, string output, bool portrait, int focus, CancellationToken ct)
    {
        using var read = source.Lock();
        if (clip.Start < 0 || clip.End > source.Duration || clip.Start >= clip.End || focus is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(clip));
        if (File.Exists(output)) throw new IOException("Existe déjà / Already exists");

        string temp = output + "." + Guid.NewGuid() + ".mp4";
        try
        {
            await Run("ffmpeg", ct, ["-nostdin","-v","error","-n",..Input,"-ss",Seconds(clip.Start),"-i",source.Path,
                "-t",Seconds(clip.End-clip.Start),"-map","0:V:0","-map",$"0:a:{track}?","-map_metadata","-1","-map_chapters","-1",
                "-vf",FrameFilter(portrait,focus),
                "-pix_fmt","yuv420p","-c:v","libx264","-preset","veryfast","-c:a","aac","-ar","48000","-b:a","128k","-aac_coder","fast",temp]);
            var check = await Probe(temp, ct);
            if (Math.Abs(check.Duration - (clip.End - clip.Start)) > 150000 || source.Tracks > 0 && check.Tracks != 1)
                throw new InvalidDataException("Contrôle export / Output check");
            ct.ThrowIfCancellationRequested();
            File.Move(temp, output);
        }
        finally { File.Delete(temp); }
    }

    public static void Purge()
    {
        if (!Directory.Exists(Cache)) return;
        foreach (var file in Directory.EnumerateFiles(Cache))
            if (Regex.IsMatch(Path.GetFileName(file), @"^([0-9a-f-]{36}\.wav(\.json)?|[A-F0-9]{64}\.resume(\.[0-9a-f-]{36}\.tmp)?)$")) File.Delete(file);
    }
}
