using System.IO;
using System.Windows;
using LayoutFixer.Hint;
using Palisadnik.Motion;
using Palisadnik.Motion.Data;
using Xunit;

namespace LayoutFixer.Tests;

public sealed class HintTests
{
    private static readonly Heart Home = new(26, 31, 5, 3);
    private static Heart Cursor(double written) => new(54 + 100 * written, 22, 9, 2);
    private static HintMotion Motion(bool animated = true) => new(new RayMotion { User = animated, System = true });
    private static double Of(string timing) => Timings.Get(timing).Seconds;

    [Fact]
    public void HeartFliesWritesAndComesHome()
    {
        var motion = Motion();
        motion.Fix(Home, Cursor, 0);
        Near(Home, motion.Frame(0).Heart);
        Assert.Equal("летит", motion.Frame(.1).State);
        var middle = motion.Frame(Of("flight") + Of("hero-run") / 2);
        Assert.Equal("работает", middle.State);
        Assert.Equal(.5, middle.Written, 6);
        Near(Cursor(.5), middle.Heart);
        Assert.Equal("возвращается", motion.Frame(Of("flight") + Of("hero-run") + .1).State);
        var end = motion.Frame(2 * Of("flight") + Of("hero-run") + .01);
        Assert.True(end is { State: "дома", Written: 1, AtRest: true });
        Near(Home, end.Heart);
    }

    [Theory]
    [InlineData(.2)]
    [InlineData(1.0)]
    [InlineData(1.8)]
    [InlineData(2.5)]
    public void NextCorrectionStartsWhereTheHeartIs(double moment)
    {
        var motion = Motion();
        motion.Fix(Home, Cursor, 0);
        var before = motion.Frame(moment);
        motion.Fix(Home, Cursor, moment);
        var after = motion.Frame(moment);
        Assert.Equal("летит", after.State);
        Near(before.Heart, after.Heart);
    }

    [Fact]
    public void HeartStaysOnItsPlaceOfTheScreenWhenTheHintMoves()
    {
        var motion = Motion();
        motion.Fix(Home, Cursor, 0);
        var before = motion.Frame(1);
        motion.Fix(Home, Cursor, 1, (30, -20));
        Near(before.Heart with { X = before.Heart.X + 30, Y = before.Heart.Y - 20 }, motion.Frame(1).Heart);
    }

    [Fact]
    public void WithoutAnimationTheWordIsReadyAtOnce()
    {
        var motion = Motion(animated: false);
        motion.Fix(Home, Cursor, 0);
        Assert.True(motion.Frame(0) is { State: "дома", Written: 1, AtRest: true });
    }

    /// <summary>docs/motion.md and hero.json are one thing.</summary>
    [Fact]
    public void DescriptionSaysWhatTheTableDoes()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "VERSION"))) folder = folder.Parent;
        var rows = File.ReadAllLines(Path.Combine(folder.FullName, "docs", "motion.md")).Where(line => line.StartsWith("| TI-")).Select(line => line.Split('|').Select(cell => cell.Trim()).ToArray()).ToArray();
        Assert.Equal(HintMotion.Table.Transitions.Select(row => row.Id).Distinct(), rows.Select(cells => cells[1]));
        foreach (var row in HintMotion.Table.Transitions)
        {
            var words = rows.Single(cells => cells[1] == row.Id);
            Assert.EndsWith($"→ `{row.To}`", words[2]);
            Assert.Equal($"`{row.Cause} {row.Event}`", words[3]);
            Assert.Equal(row.Timing == null ? "–" : $"`{row.Timing}`", words[5]);
        }
    }

    [Fact]
    public void HintFitsTheScreen()
    {
        var area = new Rect(0, 0, 1920, 1040);
        var size = new Size(200, 62);
        Assert.Equal(new Rect(300, 128, 200, 62), HintScene.Place(new Rect(300, 100, 80, 20), false, size, area, 1));
        Assert.Equal(new Rect(300, 920, 200, 62), HintScene.Place(new Rect(300, 990, 80, 20), false, size, area, 1)); // Above.
        Assert.Equal(new Rect(112, 120, 200, 62), HintScene.Place(new Rect(100, 100, 1, 1), true, size, area, 1));
        Assert.True(area.Contains(HintScene.Place(new Rect(1919, 1039, 1, 1), true, size, area, 2)));
    }

    [Fact]
    public void LongTextBecomesOneShortLine()
    {
        Assert.Equal("a b c", HintCard.Short("  a\r\n b\tc "));
        Assert.Equal(new string('x', 60) + "…", HintCard.Short(new string('x', 100)));
    }

    [Fact]
    public void OnlyOneLineIsTypedOverTheSelection()
    {
        Assert.True(LayoutFixer.Windows32.Typing.Plain("ghbdtn, vbh!"));
        Assert.False(LayoutFixer.Windows32.Typing.Plain("ghbdtn\r"));
        Assert.False(LayoutFixer.Windows32.Typing.Plain("a\tb"));
    }

    private static void Near(Heart a, Heart b) => Assert.True(Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) + Math.Abs(a.Half - b.Half) + Math.Abs(a.Width - b.Width) < 1e-6, $"{a} {b}");
}
