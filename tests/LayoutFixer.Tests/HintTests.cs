using System.Windows;
using LayoutFixer.Hint;
using Palisadnik.Motion;
using Palisadnik.Motion.Data;
using Xunit;

namespace LayoutFixer.Tests;

public sealed class HintTests
{
    private static Heart Home(double open) => new(26, 40 - 9 * open, 5, 3);
    private static Heart Cursor(double written) => new(54 + 100 * written, 22, 9, 2);
    private static HintMotion Motion(bool animated = true) => new(new RayMotion { User = animated, System = true });
    private static double Of(string timing) => Timings.Get(timing).Seconds;

    [Fact]
    public void HeartFliesWritesAndComesHome()
    {
        var motion = Motion();
        motion.Fix(Home, Cursor, 0);
        Near(Home(1), motion.Frame(0).Heart);
        Assert.Equal("летит", motion.Frame(.1).State);
        var middle = motion.Frame(Of("flight") + Of("hero-run") / 2);
        Assert.Equal(("работает", 0.0), (middle.State, middle.Pose.Open));
        Assert.Equal(.5, middle.Written, 6);
        Near(Cursor(.5), middle.Heart);
        Assert.Equal("возвращается", motion.Frame(Of("flight") + Of("hero-run") + .1).State);
        Assert.Equal("раскрывается", motion.Frame(2 * Of("flight") + Of("hero-run") + .1).State);
        var end = motion.Frame(10);
        Assert.True(end is { State: "дома", Written: 1, AtRest: true, Pose: { Open: 1, Swing: 0 } });
        Near(Home(1), end.Heart);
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
        Assert.Equal(before.Pose.Open, after.Pose.Open, 6);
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
        Assert.True(motion.Frame(0) is { State: "дома", Written: 1, AtRest: true, Pose.Open: 1 });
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

    private const string Rule = "──────────";

    [Fact]
    public void InputOfClaudeCodeIsTheRowBetweenRules()
    {
        Assert.Equal(3, LayoutFixer.Windows32.InputLine.Row(["❯ old question", "answer", Rule, "❯ ghbdtn", Rule, "  help"]));
        Assert.Null(LayoutFixer.Windows32.InputLine.Row([Rule, "❯ first row", "  second row", Rule]));
        Assert.Null(LayoutFixer.Windows32.InputLine.Row(["❯ old question", "answer"]));
    }

    [Fact]
    public void SelectionOfTheInputHasNoPromptAndNoEmptyPlace()
    {
        var all = new LayoutFixer.Windows32.InputLine("❯ one ghbdtn", 0, 28, 5).Trimmed()!;
        Assert.Equal(("one ghbdtn", 2, 12, "❯ "), (all.Selected, all.From, all.To, all.Without));
        var middle = new LayoutFixer.Windows32.InputLine("❯ one ghbdtn two", 6, 13, 16).Trimmed()!;
        Assert.Equal(("ghbdtn", "❯ one  two"), (middle.Selected, middle.Without));
        Assert.Null(new LayoutFixer.Windows32.InputLine("❯ one", 5, 28, 5).Trimmed());
        // The cursor goes back over the last space, then the space is not seen any more.
        var spaced = new LayoutFixer.Windows32.InputLine("❯ ghbdtn ", 2, 9, 9).Trimmed()!;
        Assert.Equal(8, spaced.To);
        Assert.True(new LayoutFixer.Windows32.InputLine("❯ ghbdtn", 0, 0, 8).Holds(spaced.Text));
        Assert.False(new LayoutFixer.Windows32.InputLine("❯ ghbdt", 0, 0, 7).Holds(spaced.Text));
        Assert.Null(new LayoutFixer.Windows32.InputLine("❯ one", 0, 2, 5).Trimmed());
    }

    private static void Near(Heart a, Heart b) => Assert.True(Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) + Math.Abs(a.Half - b.Half) + Math.Abs(a.Width - b.Width) < 1e-6, $"{a} {b}");
}
