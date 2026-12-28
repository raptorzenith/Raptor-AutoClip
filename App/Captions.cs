using System.Globalization;
using System.Text;

namespace AutoClip;

public static class Captions
{
    static string Stamp(long us) => TimeSpan.FromMicroseconds(us)
        .ToString(@"hh\:mm\:ss\,fff", CultureInfo.InvariantCulture);

    public static string Format(Analysis analysis, Clip clip)
    {
        var text = new StringBuilder();
        int i = 0;
        foreach (var cue in analysis.Words)
        {
            long start = Math.Max(clip.Start, cue.Start) - clip.Start;
            long end = Math.Min(clip.End, cue.End) - clip.Start;
            if (end - start < 1000) continue;
            text.AppendLine((++i).ToString(CultureInfo.InvariantCulture))
                .AppendLine($"{Stamp(start)} --> {Stamp(end)}").AppendLine(cue.Text).AppendLine();
        }
        return text.ToString();
    }

    public static async Task Export(Analysis analysis, Clip clip, string path, CancellationToken ct)
    {
        string contents = Format(analysis, clip);
        if (contents.Length == 0) throw new InvalidOperationException("Aucun texte / No captions");
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, contents, ct);
            ct.ThrowIfCancellationRequested();
            File.Move(temp, path);
        }
        finally { File.Delete(temp); }
    }
}
