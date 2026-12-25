using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BusyGarden.Wpf;
using LayoutFixer.Screens;
using Xunit;
using static LayoutFixer.Tests.Screen;

namespace LayoutFixer.Tests;

/// <summary>Busy Garden checks its colors by pairs. Here is every text of the real windows over what really lies under it.</summary>
[Collection("Folder")]
public sealed class ContrastTests(Screen screen)
{
    [OnGitHubFact]
    public void EveryTextIsReadableInBothThemes() => screen.Run(app =>
    {
        if (SystemParameters.HighContrast) return;
        TranslITMap.Reload();
        var window = Pictures.Aside(app.Window);
        var hand = Pictures.Aside(new TextWindow());
        hand.Poke();
        var worst = new SortedDictionary<string, (double Contrast, string Text)>();
        foreach (var theme in new[] { ThemeChoice.Light, ThemeChoice.Dark })
            foreach (var pair in BusyGarden.Motion.Data.Colors.Current.Pairs)
            {
                app.Theme.Choose(theme);
                app.Theme.ChoosePair(pair.Id);
                var all = new List<(double, string)>();
                for (var section = 0; section < window.Count; section++)
                {
                    window.Section = section;
                    if (section == 3) window.AskToReset();
                    Settle();
                    all.AddRange(Read(window));
                }
                all.AddRange(Read(hand));
                Assert.True(all.Count > 100);
                worst[$"{theme} {pair.Id}"] = all.Min();
            }
        hand.CloseForGood();
        window.Close();
        app.Theme.Choose(ThemeChoice.System);
        app.Theme.ChoosePair("iris");
        var told = string.Join("\n", worst.Select(row => $"{row.Key}: {row.Value.Contrast:0.00} «{row.Value.Text}»"));
        Console.WriteLine(told);
        Assert.True(worst.Values.All(row => row.Contrast >= 4.5), told);
    });

    private static IEnumerable<(double, string)> Read(DependencyObject window)
    {
        foreach (var block in Inside<TextBlock>(window))
            if (block.IsVisible && block.IsEnabled && block.Text != "") yield return (Contrast(block, block.Foreground), block.Text);
        foreach (var box in Inside<TextBox>(window))
            if (box.IsVisible && box.IsEnabled) yield return (Contrast((Visual)box.Template.FindName("PART_ContentHost", box), box.Foreground), box.Text);
    }

    // The window lets a little of the desktop through: the worse of a black and a white one.
    private static double Contrast(Visual at, Brush ink)
    {
        var layers = Under(at).ToArray();
        return new[] { Colors.Black, Colors.White }.Min(desktop =>
        {
            var ground = layers.Reverse().Aggregate(desktop, (below, above) => Over(above, below));
            var (a, b) = (Light(Over(((SolidColorBrush)ink).Color, ground)), Light(ground));
            return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
        });
    }

    /// <summary>Fills from the nearest to the farthest: of the parents and of what is drawn in them before.</summary>
    private static IEnumerable<Color> Under(DependencyObject at)
    {
        for (var up = VisualTreeHelper.GetParent(at); up != null; (at, up) = (up, VisualTreeHelper.GetParent(up)))
        {
            for (var i = VisualTreeHelper.GetChildrenCount(up) - 1; up is Grid && i >= 0; i--)
                if (VisualTreeHelper.GetChild(up, i) is Border { IsVisible: true } side && side != at && side.TransformToVisual((Visual)up).TransformBounds(new Rect(side.RenderSize)).Contains(Middle((FrameworkElement)at, (Visual)up)) && Fill(side.Background, side.Opacity) is { } color) yield return color;
            var fill = up switch { Border border => border.Background, Panel panel => panel.Background, _ => null };
            if (Fill(fill, 1) is { } own) yield return own;
        }
    }

    private static Point Middle(FrameworkElement at, Visual up) => at.TransformToVisual(up).Transform(new Point(at.ActualWidth / 2, at.ActualHeight / 2));
    private static Color? Fill(Brush? brush, double share) => brush is SolidColorBrush { Color: var color } && color.A * share > 0 ? Color.FromArgb((byte)(color.A * share), color.R, color.G, color.B) : null;

    private static Color Over(Color above, Color below)
    {
        byte Mix(byte a, byte b) => (byte)Math.Round((a * above.A + b * (255 - above.A)) / 255.0);
        return Color.FromRgb(Mix(above.R, below.R), Mix(above.G, below.G), Mix(above.B, below.B));
    }

    private static double Light(Color color)
    {
        static double Of(byte value) => value / 255.0 is var part && part <= .04045 ? part / 12.92 : Math.Pow((part + .055) / 1.055, 2.4);
        return .2126 * Of(color.R) + .7152 * Of(color.G) + .0722 * Of(color.B);
    }
}
