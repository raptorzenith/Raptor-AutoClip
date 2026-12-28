namespace AutoClip;

public record Cue(long Start, long End, string Text);
public record Clip(long Start, long End, int Score, string Reason, bool Pinned = false);
public record Analysis(long Duration, List<double> Energy, List<Cue> Words)
{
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

    public List<Clip> Select(int threshold = 60, int before = 12, int after = 8)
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
        return result;
    }
}
