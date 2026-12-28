namespace AutoClip;

public record Cue(long Start, long End, string Text);
public record Clip(long Start, long End, int Score, string Reason, bool Pinned = false);
public record Analysis(long Duration, List<double> Energy, List<Cue> Words)
{
    // Optional evidence. Existing schema-1 indexes without this field stay readable.
    public Dictionary<long, int> Laughs { get; init; } = new();

    public void AddLaughter(float[] frames, long from, long blockStart)
    {
        for (int i = 0; i < frames.Length; i++)
        {
            long center = from + (i + 1) * 480_000L;
            if (center < blockStart || center >= Duration || !float.IsFinite(frames[i]) || frames[i] < .01f) continue;
            int value = (int)Math.Round(100 * Math.Clamp(frames[i], 0, 1));
            long bin = center / Second;
            Laughs[bin] = Math.Max(value, Laughs.GetValueOrDefault(bin));
        }
    }

    public List<Clip> Reactions(int threshold = DefaultLaughThreshold)
    {
        var clips = new List<Clip>();
        foreach (var hit in Laughs.Where(x => x.Value >= Math.Max(1, threshold)).OrderByDescending(x => x.Value).ThenBy(x => x.Key))
        {
            long at = hit.Key * Second;
            if (at < 0 || at >= Duration) continue;
            long start = Math.Max(0, at - 12 * Second);
            var prior = Words.LastOrDefault(w => w.End <= at && w.End >= start && w.Start >= at - 20 * Second);
            if (prior != null) start = Math.Max(0, Math.Min(start, prior.Start));
            var c = new Clip(start, Math.Min(Duration, at + 8 * Second), hit.Value, $"YAMNet · {hit.Key}s");
            if (!clips.Any(existing => Overlap(existing, c))) clips.Add(c);
        }
        return clips;
    }
    static bool Overlap(Clip a, Clip b) => Math.Min(a.End, b.End) - Math.Max(a.Start, b.Start) >
        .6 * (Math.Max(a.End, b.End) - Math.Min(a.Start, b.Start));

    public const int DefaultLaughThreshold = 10;
    public const long Second = 1_000_000;
    public static int Fuse(double audio, double? speech = null) =>
        (int)Math.Round(100 * (30 * audio + 20 * (speech ?? 0)) / (speech.HasValue ? 50 : 30));

    public void AppendCue(Cue cue, long boundary)
    {
        if (Words.LastOrDefault() is { } last && cue.Start < boundary && last.End >= cue.Start)
        {
            var left = System.Text.RegularExpressions.Regex.Matches(last.Text, @"[\p{L}\p{N}]+");
            var right = System.Text.RegularExpressions.Regex.Matches(cue.Text, @"[\p{L}\p{N}]+");
            for (int n = Math.Min(left.Count, right.Count); n > 0; n--)
            {
                if (!Enumerable.Range(0, n).All(i => left[left.Count - n + i].Value.Equals(right[i].Value,
                    StringComparison.OrdinalIgnoreCase))) continue;
                if (n == right.Count) return;
                if (n == 1 && left.Count > 1) break;
                cue = cue with { Start = boundary, Text = cue.Text[right[n].Index..] };
                break;
            }
        }
        if (!string.IsNullOrWhiteSpace(cue.Text)) Words.Add(cue);
    }

    public string Context(Clip clip) => string.Join(" ", Words
        .Where(w => w.End > clip.Start && w.Start < clip.End).Select(w => w.Text));

    public IEnumerable<Clip> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) yield break;
        foreach (var cue in Words.Where(c => c.Text.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)))
            yield return new(Math.Max(0, cue.Start - 12 * Second), Math.Min(Duration, cue.End + 8 * Second), 0, "✎ " + cue.Text);
    }

    public List<Clip> Select(int threshold = 60, int before = 12, int after = 8, int laughThreshold = DefaultLaughThreshold)
    {
        var scores = new int[Energy.Count];
        for (int i = 1; i < Energy.Count; i++)
        {
            var history = Energy.Skip(Math.Max(0, i - 30)).Take(Math.Min(i, 30)).Order().ToArray();
            double median = (history[(history.Length - 1) / 2] + history[history.Length / 2]) / 2;
            if (Energy[i] > -50)
                scores[i] = Fuse(Math.Clamp((Energy[i] - median) / 12, 0, 1));
        }
        var result = new List<Clip>();
        foreach (int i in Enumerable.Range(0, scores.Length).Where(i =>
            scores[i] >= threshold && scores[i] > scores.ElementAtOrDefault(i - 1)
            && scores[i] >= scores.ElementAtOrDefault(i + 1)).OrderByDescending(i => scores[i]))
        {
            var clip = new Clip(Math.Max(0, (i - before) * Second),
                Math.Min(Duration, (i + after) * Second), scores[i], $"RMS ↑ {i}s");
            int match = result.FindIndex(c => Math.Min(c.End, clip.End) - Math.Max(c.Start, clip.Start)
                > .6 * (Math.Max(c.End, clip.End) - Math.Min(c.Start, clip.Start)));
            if (match < 0) result.Add(clip);
            else result[match] = result[match] with { Reason = result[match].Reason + $" + {i}s" };
        }
        foreach (var reaction in Reactions(laughThreshold))
        {
            int index = result.FindIndex(c => Overlap(c, reaction));
            if (index < 0) result.Add(reaction);
            else
            {
                var peak = result[index];
                result[index] = peak with
                {
                    Start = Math.Min(peak.Start, reaction.Start),
                    End = Math.Max(peak.End, reaction.End),
                    Score = Math.Max(peak.Score, reaction.Score),
                    Reason = $"{peak.Reason} + {reaction.Reason} ({reaction.Score})"
                };
            }
        }
        return result.OrderByDescending(c => c.Score).ThenBy(c => c.Start).ToList();
    }
}
