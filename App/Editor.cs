using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AutoClip;

public record Project(int Schema, Source Source, int Track, string Language, string Model, Analysis Analysis, List<Clip> Clips);

public sealed class Editor
{
    public Project? Current { get; private set; }
    public Source? Source { get; private set; }
    readonly string folder;
    public Editor(string? root = null) => folder = root ?? Path.Combine(Media.Root, "data");

    string Index(Source s) => Path.Combine(folder, Convert.ToHexString(SHA256.HashData(
        Encoding.UTF8.GetBytes($"{s.Path}|{s.Size}|{s.Stamp}"))) + ".json");

    public async Task Open(string path, CancellationToken ct)
    {
        var source = await Media.Probe(path, ct);
        var index = Index(source);
        var project = File.Exists(index) ? JsonSerializer.Deserialize<Project>(await File.ReadAllBytesAsync(index, ct)) : null;
        if (project != null && (project.Schema != 1 || project.Source != source))
            throw new InvalidDataException("Index incompatible / Unsupported index");
        Source = source;
        Current = project;
    }

    public async Task Analyze(int track, string model, string lang, int threshold, IProgress<int> progress, CancellationToken ct, bool laughter = false, int laughThreshold = Analysis.DefaultLaughThreshold)
    {
        var source = Source!;
        var identity = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Version = 3,
            Detector = laughter ? Laughter.Hash : null,
            source,
            track,
            model,
            lang,
            ModelTime = File.Exists(model) ? File.GetLastWriteTimeUtc(model).Ticks : 0
        });
        string checkpoint = Path.Combine(Media.Cache, Convert.ToHexString(SHA256.HashData(identity)) + ".resume");
        var analysis = await Media.Analyze(source, track, model, lang, progress, ct, checkpoint, laughter ? Laughter.Model : null);
        ct.ThrowIfCancellationRequested();
        Reselect(threshold, new(1, source, track, lang, model, analysis, []), laughThreshold);
        if (File.Exists(checkpoint)) File.Delete(checkpoint);
    }

    public void Reselect(int threshold, Project? updated = null, int laughThreshold = Analysis.DefaultLaughThreshold)
    {
        var next = updated ?? Current ?? throw new InvalidOperationException("Analyser / Analyze");
        var clips = next.Analysis.Select(threshold, laughThreshold: laughThreshold);
        foreach (var kept in Current?.Clips.Where(c => c.Pinned) ?? [])
        {
            clips.RemoveAll(c => c.Start == kept.Start && c.End == kept.End);
            clips.Insert(0, kept);
        }
        Save(next with { Clips = clips });
    }

    public void Save(Project project)
    {
        Directory.CreateDirectory(folder);
        var path = Index(project.Source);
        var temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(project));
            if (JsonSerializer.Deserialize<Project>(File.ReadAllBytes(temp))?.Schema != 1)
                throw new InvalidDataException("JSON");
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
            Current = project;
        }
        finally { File.Delete(temp); }
    }

    public void Pin(Clip? previous, long start, long end)
    {
        var p = Current!;
        if (start < 0 || start >= end || end > p.Source.Duration) throw new ArgumentException("Bornes / Range");
        var clips = p.Clips.ToList();
        if (previous != null) clips.Remove(previous);
        clips.RemoveAll(c => c.Start == start && c.End == end && (!c.Pinned || c.Reason == previous?.Reason));
        clips.Insert(0, new(start, end, previous?.Score ?? 0, previous?.Reason ?? "✎", true));
        Save(p with { Clips = clips });
    }

    public async Task Listen(Clip clip, CancellationToken ct)
    {
        var p = Current!;
        using var read = p.Source.Lock();
        await Media.Run("ffplay", ct, "-nodisp", "-autoexit", "-protocol_whitelist", "file",
            "-ss", Media.Seconds(clip.Start), "-t", Media.Seconds(clip.End - clip.Start),
            "-ast", $"a:{p.Track}", "-i", p.Source.Path);
    }
}
