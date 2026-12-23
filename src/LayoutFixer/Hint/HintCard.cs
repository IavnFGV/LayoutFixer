using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using Palisadnik.Motion;
using Palisadnik.Motion.Data;
using Palisadnik.Wpf;

namespace LayoutFixer.Hint;

/// <summary>The picture of a hint: the flower, the word that is being corrected and one line below. Units of the window.</summary>
internal sealed class HintCard
{
    private const double Left = 60, Middle = 22, NoteAt = 43, Flower = 30, Radius = 18, Row = 62;
    private const int Longest = 60;
    private static readonly RayPainter Painter = new();
    private readonly RayStroke[] petals;
    private readonly RayStroke heart;
    private readonly double density;
    private readonly string before, after;
    private readonly double[] beforeWidths, afterWidths;
    private readonly FormattedText? note, message;

    internal Size Size { get; }

    /// <param name="density">Pixels in a unit of this screen, for sharp letters.</param>
    internal HintCard(Flower flower, string before, string after, string note, double density)
    {
        this.density = density;
        (petals, heart) = Of(flower);
        (this.before, this.after) = (Short(before), Short(after));
        this.note = Text(note, "NoteSize", 13, "Muted");
        (beforeWidths, afterWidths) = (Widths(this.before), Widths(this.after));
        Size = new(Math.Ceiling(Left + Math.Max(Math.Max(beforeWidths[^1], afterWidths[^1]), this.note.Width) + 16), Row);
    }

    /// <summary>Only words, nothing was corrected.</summary>
    internal HintCard(Flower flower, string message, double density)
    {
        this.density = density;
        (petals, heart) = Of(flower);
        (before, after, beforeWidths, afterWidths) = ("", "", [0], [0]);
        this.message = Text(message, "TextSize", 15, "Ink");
        this.message.MaxTextWidth = 320;
        Size = new(Math.Ceiling(Left + this.message.Width + 16), Math.Max(Row, Math.Ceiling(this.message.Height) + 24));
    }

    private static (RayStroke[], RayStroke) Of(Flower flower)
    {
        var rays = RaySignShape.Of(flower, flower.IconRays);
        return ([.. rays.Where(ray => !ray.Hero)], rays.Single(ray => ray.Hero));
    }

    // The stem goes down below the box of the flower, so the flower stands a little higher.
    private double FlowerY => Size.Height / 2 - 2;

    internal Heart Home => new(Flower + heart.X * Radius, FlowerY + heart.Y * Radius, heart.Half * Radius, 2);

    internal Heart Cursor(double written)
    {
        var (whole, part) = Letter(written);
        var x = afterWidths[whole] + (whole < after.Length ? part * (afterWidths[whole + 1] - afterWidths[whole]) : 0);
        return new(Left + x, Middle, 9, 2);
    }

    internal void Draw(DrawingContext canvas, HintFrame frame)
    {
        canvas.DrawRoundedRectangle(SceneLayer.BrushFor("Raised"), new Pen(SceneLayer.BrushFor("Line"), 1), new Rect(.5, .5, Size.Width - 1, Size.Height - 1), 9, 9);
        Painter.Draw(canvas, new Rect(Flower - Radius, FlowerY - Radius, 2 * Radius, 2 * Radius), petals, SceneLayer.PaletteOf(), finest: RayPainter.Finest(petals.Length + 1));
        if (message != null) canvas.DrawText(message, new Point(Left, (Size.Height - message.Height) / 2));
        else
        {
            // Left of the cursor the word is corrected already, right of it the old letters wait.
            var (whole, cut) = (Letter(frame.Written).Whole, Cursor(frame.Written).X);
            Part(after, Left, 0, cut);
            Part(before[Math.Min(whole, before.Length)..], Left + afterWidths[whole], cut, Size.Width);
            canvas.DrawText(note, new Point(Left, NoteAt - note!.Height / 2));
        }
        var pen = new Pen(SceneLayer.BrushFor("Hero"), frame.Heart.Width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        canvas.DrawLine(pen, new Point(frame.Heart.X, frame.Heart.Y - frame.Heart.Half), new Point(frame.Heart.X, frame.Heart.Y + frame.Heart.Half));

        void Part(string text, double x, double from, double to)
        {
            if (text == "" || to <= from) return;
            var line = Text(text, "TextSize", 15, "Ink");
            canvas.PushClip(new RectangleGeometry(new Rect(from, 0, to - from, Size.Height)));
            canvas.DrawText(line, new Point(x, Middle - line.Height / 2));
            canvas.Pop();
        }
    }

    private (int Whole, double Part) Letter(double written)
    {
        var at = Math.Clamp(written, 0, 1) * after.Length;
        var whole = Math.Min(after.Length, (int)at);
        return (whole, at - whole);
    }

    private double[] Widths(string text) =>
        [.. Enumerable.Range(0, text.Length + 1).Select(n => n == 0 ? 0 : Text(text[..n], "TextSize", 15, "Ink").WidthIncludingTrailingWhitespace)];

    /// <summary>One line: breaks become spaces, a long text is cut.</summary>
    internal static string Short(string text, int longest = Longest)
    {
        var line = Regex.Replace(text.Trim(), @"\s+", " ");
        return line.Length > longest ? line[..longest] + "…" : line;
    }

    private FormattedText Text(string text, string size, double usual, string brush) => new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
        new Typeface(Application.Current?.TryFindResource("TextFont") as FontFamily ?? SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
        Application.Current?.TryFindResource(size) is double value ? value : usual, SceneLayer.BrushFor(brush), density);
}
