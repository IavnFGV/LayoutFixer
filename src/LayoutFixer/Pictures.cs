using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LayoutFixer.Hint;
using LayoutFixer.Screens;
using BusyGarden.Motion;
using BusyGarden.Motion.Data;
using BusyGarden.Wpf;

namespace LayoutFixer;

/// <summary>The sign of the program in any size, and with --shot the pictures for the README with invented words.</summary>
internal static class Pictures
{
    private static readonly RayPainter Painter = new();

    internal static void Icon(DrawingContext canvas, int size, (Color, Color, Color) colors)
    {
        var flower = Flower.Get("iris");
        var box = new Rect(0, 0, size, size);
        if (size >= 64) box.Inflate(-size * .12, -size * .12); // The whole flower has a stem that goes further.
        Painter.Draw(canvas, box, (size < 64 ? flower.Icon(size) : flower.Rays(flower.RaysFor(size))).Select(ray => new RayStroke(ray)), colors);
    }

    internal static int Make(string folder)
    {
        AppFolder.Path = Path.Combine(Path.GetTempPath(), "pocket-iris-pictures");
        Directory.CreateDirectory(folder);
        var app = new App(demo: true, updated: false) { Still = true };
        var code = 0;
        app.Dispatcher.InvokeAsync(async () =>
        {
            try { await All(app, folder); }
            catch (Exception error) { Console.Error.WriteLine(error); code = 1; }
            app.Dispatcher.InvokeShutdown();
        });
        Dispatcher.Run();
        return code;
    }

    private static async Task All(App app, string folder)
    {
        TranslITMap.Reload();
        Speech.Choose(LanguageChoice.Russian);
        var theme = app.Prepare();
        Animations.User = false;
        var flower = theme.Flower;
        WriteIcon(Path.Combine(folder, "app.ico"), theme);
        Large(flower, Bright(theme), Path.Combine(folder, "flower.png"));
        foreach (var language in new[] { LanguageChoice.Russian, LanguageChoice.English })
            foreach (var choice in new[] { ThemeChoice.Light, ThemeChoice.Dark })
            {
                Speech.Choose(language);
                theme.Choose(choice);
                var name = (language == LanguageChoice.Russian ? "" : "english-") + (choice == ThemeChoice.Dark ? "dark" : "light");
                var window = Aside(new MainWindow(app));
                foreach (var section in Enumerable.Range(0, window.Count))
                {
                    window.Section = section;
                    await Settle();
                    Save(window, Path.Combine(folder, $"section-{section}-{name}.png"));
                }
                (window.Width, window.Height) = (window.MinWidth, window.MinHeight);
                foreach (var section in Enumerable.Range(0, window.Count))
                {
                    window.Section = section;
                    await Settle();
                    if (section == 3) { window.AskToReset(); await Settle(); }
                    Save(window, Path.Combine(folder, $"narrow-{section}-{name}.png"));
                }
                window.CloseForGood();
                var text = Aside(new TextWindow());
                text.Input.Text = "yt pf,elm regbnm vjkjrj";
                await Settle();
                Save(text, Path.Combine(folder, $"text-{name}.png"));
                (text.Width, text.Height) = (text.MinWidth, text.MinHeight);
                text.Poke();
                await Settle();
                Save(text, Path.Combine(folder, $"narrow-text-{name}.png"));
                text.CloseForGood();
                Before(flower, Path.Combine(folder, $"readme-hint-{name}.png"));
                app.Fill();
                foreach (var (part, moment) in new[] { ("start", .3), ("middle", 1.0), ("back", 1.85), ("end", 10.0) })
                    Card(new HintCard(flower, "ghbdtn", "привет", Speech.Text("hint.paste"), 2), moment, Path.Combine(folder, $"hint-{part}-{name}.png"));
                Card(new HintCard(flower, App.Question("ghbdtn", Speech.Text("hint.nothing-selected"), Speech.Text("hint.correct-clipboard")), 2), null, Path.Combine(folder, $"hint-question-{name}.png"));
                Card(new HintCard(flower, Speech.Text("hint.select-or-copy", app.Settings.HotkeyDisplayName()), 2), null, Path.Combine(folder, $"hint-words-{name}.png"));
            }
    }

    /// <summary>The large flower of the README. Bright colors: it is seen on a light and on a dark page.</summary>
    private static void Large(Flower flower, (Color, Color, Color) colors, string file)
    {
        const double sign = 184, side = 4, top = 24; // The petals and the stem go a little further than the box.
        var picture = new DrawingVisual();
        using (var canvas = picture.RenderOpen())
            Painter.Draw(canvas, new Rect(side, top, sign, sign), flower.Rays(144).Select(ray => new RayStroke(ray)), colors);
        Save(picture, new Size(sign + 2 * side, sign + 2 * top), file);
    }

    /// <summary>The first picture of the README: a selected word before, the corrected one with the hint after. The flower is open.</summary>
    private static void Before(Flower flower, string file)
    {
        const double zoom = 1.5, width = 236, height = 130, gap = 56;
        var picture = new DrawingVisual();
        using (var canvas = picture.RenderOpen())
        {
            canvas.PushTransform(new ScaleTransform(zoom, zoom));
            Field(0, "ghbdtn", true);
            Field(width + gap, "привет", false);
            var arrow = new Pen(SceneLayer.BrushFor("Muted"), 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            var (middle, y) = (width + gap / 2, height / 2);
            canvas.DrawLine(arrow, new Point(middle - 12, y), new Point(middle + 12, y));
            canvas.DrawLine(arrow, new Point(middle + 6, y - 6), new Point(middle + 12, y));
            canvas.DrawLine(arrow, new Point(middle + 6, y + 6), new Point(middle + 12, y));
            var card = new HintCard(flower, "ghbdtn", "привет", Speech.Text("hint.corrected"), 3);
            var motion = new HintMotion(new RayMotion { User = true, System = true });
            motion.Stay(card.Home);
            canvas.PushTransform(new TranslateTransform(width + gap + 16, 52));
            card.Draw(canvas, motion.Frame(0));
            canvas.Pop();
            canvas.Pop();

            void Field(double x, string word, bool selected)
            {
                canvas.DrawRoundedRectangle(SceneLayer.BrushFor("Surface"), new Pen(SceneLayer.BrushFor("Line"), 1), new Rect(x + .5, .5, width - 1, height - 1), 9, 9);
                var text = new FormattedText(word, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface(BusyGarden.Wpf.Fonts.Text, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 18, SceneLayer.BrushFor("Ink"), 3);
                if (selected) canvas.DrawRectangle(new SolidColorBrush(Color.FromArgb(90, 120, 110, 240)), null, new Rect(x + 15, 14, text.Width + 4, text.Height + 2));
                canvas.DrawText(text, new Point(x + 17, 15));
            }
        }
        Save(picture, new Size((2 * width + gap) * zoom, height * zoom), file);
    }

    internal static T Aside<T>(T window) where T : BusyGardenWindow
    {
        (window.WindowStartupLocation, window.Left, window.Top) = (WindowStartupLocation.Manual, -20000, 0);
        (window.ShowActivated, window.ShowInTaskbar, window.AppearOnShow) = (false, false, false);
        window.Show();
        return window;
    }

    private static async Task Settle()
    {
        await Task.Delay(120);
        await Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private static void Card(HintCard card, double? moment, string file)
    {
        var motion = new HintMotion(new RayMotion { User = true, System = true });
        if (moment is null) motion.Stay(card.Home); else motion.Fix(card.Home, card.Cursor, 0);
        var picture = new DrawingVisual();
        using (var canvas = picture.RenderOpen()) card.Draw(canvas, motion.Frame(moment ?? 0));
        Save(picture, card.Size, file);
    }

    private static void Save(FrameworkElement window, string file)
    {
        window.UpdateLayout();
        Save(window, new Size(window.ActualWidth, window.ActualHeight), file);
    }

    private static void Save(Visual visual, Size size, string file)
    {
        const int scale = 2;
        var bitmap = new RenderTargetBitmap((int)(size.Width * scale), (int)(size.Height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(file);
        encoder.Save(stream);
    }

    private static (Color, Color, Color) Bright(Theme theme) =>
        (Theme.Color(theme.Pair.Icon.First), Theme.Color(theme.Pair.Icon.Second), Theme.Color(theme.Flower.HeroColor!.Icon));

    /// <summary>app.ico of the program itself: bright colors, they are seen on a light and on a dark taskbar.</summary>
    private static void WriteIcon(string file, Theme theme)
    {
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 256];
        var colors = Bright(theme);
        var pictures = sizes.Select(size =>
        {
            var visual = new DrawingVisual();
            using (var canvas = visual.RenderOpen()) Icon(canvas, size, colors);
            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var memory = new MemoryStream();
            encoder.Save(memory);
            return memory.ToArray();
        }).ToArray();
        using var writer = new BinaryWriter(File.Create(file));
        writer.Write((short)0); writer.Write((short)1); writer.Write((short)sizes.Length);
        var offset = 6 + 16 * sizes.Length;
        for (var i = 0; i < sizes.Length; i++)
        {
            writer.Write((byte)sizes[i]); writer.Write((byte)sizes[i]); writer.Write((short)0); // 256 is written as 0.
            writer.Write((short)1); writer.Write((short)32); writer.Write(pictures[i].Length); writer.Write(offset);
            offset += pictures[i].Length;
        }
        foreach (var picture in pictures) writer.Write(picture);
    }
}
