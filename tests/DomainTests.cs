using AutoClip;
using Xunit;

public class DomainTests
{
    [Fact]
    public void EdgesAndMerge()
    {
        var levels = Enumerable.Repeat(-65d, 90).ToList();
        foreach (int i in new[] { 2, 40, 42, 89 }) levels[i] = -12;
        var a = new Analysis(90_000_000, levels, [new(0, 900000, "Avant")]);
        var clips = a.Select();
        Assert.Equal(3, clips.Count);
        Assert.Equal(0, clips[0].Start);
        Assert.Equal("Avant", a.Context(clips[0]));
        Assert.Contains("42s", clips[1].Reason);
        Assert.Equal(a.Duration, clips[2].End);
        Assert.Equal(72, Analysis.Fuse(.8, .6));
    }

    [Fact]
    public void CaptionsFollowCut()
    {
        var a = new Analysis(9_000_000, [], [new(0, 2_000_000, "A"), new(3_000_000, 8_000_000, "B")]);
        var text = Captions.Format(a, new Clip(1_000_000, 5_000_000, 0, ""));
        Assert.Contains("00:00:00,000 --> 00:00:01,000", text);
        Assert.Contains("00:00:02,000 --> 00:00:04,000", text);
    }

    [Fact]
    public void JoinPreservesOnlyNewWords()
    {
        var a = new Analysis(36_000_000, [], [new(28_000_000, 30_000_000, "Une belle surprise.")]);
        a.AppendCue(new(28_000_000, 33_000_000, "une belle surprise ! Bravo."), 30_000_000);
        Assert.Equal("Bravo.", a.Words.Last().Text);
        Assert.Equal(30_000_000, a.Words.Last().Start);
    }

    [Fact]
    public void SearchIncludesLeadInEvenWithoutPeak()
    {
        var a = new Analysis(20_000_000, [], [new(2_000_000, 4_000_000, "Avant"), new(6_000_000, 8_000_000, "[Rires]")]);
        var clip = Assert.Single(a.Search("rires"));
        Assert.Equal(0, clip.Start);
        Assert.Equal("Avant [Rires]", a.Context(clip));
        Assert.Empty(a.Search("absent"));
    }

    [Theory]
    [InlineData(-90)]
    [InlineData(-10)]
    public void Flat(double level) =>
        Assert.Empty(new Analysis(40_000_000, Enumerable.Repeat(level, 40).ToList(), []).Select());
}
