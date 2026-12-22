using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Palisadnik.Motion;
using Palisadnik.Motion.Data;
using Palisadnik.Wpf;

namespace LayoutFixer.Hint;

/// <summary>A hint over all windows. It takes neither the mouse nor the keyboard, and goes away by itself.</summary>
internal sealed class HintScene
{
    private const double Usual = 4, Asking = 8, Gap = 8;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly DispatcherTimer wait = new();
    private SceneLayer? layer;
    private HintMotion motion = new(RayMotion.Current);
    private HintCard? card;
    private Rect box;
    private double scale, shown, leaving, life;
    private bool takesKeys;
    private Action? agreed;
    private bool drawing;

    internal HintScene() => wait.Tick += (_, _) => { wait.Stop(); Leave(); };

    private double Now => clock.Elapsed.TotalSeconds;

    /// <summary>It is on the screen and has not begun to fade.</summary>
    internal bool Visible => card != null && leaving == 0;

    /// <param name="place">The selected text in pixels; null puts the hint at the mouse.</param>
    /// <param name="keys">Enter and Esc only hide the hint. Without it they also do their work in the program.</param>
    internal void Correct(string before, string after, string note, Rect? place, Point mouse, bool keys)
    {
        var (old, oldBox, now) = (Visible, box, Now);
        if (!Stand(density => new HintCard(Theme.Current!.Flower, before, after, note, density), place, mouse, keep: old)) return;
        if (!old) motion = new(RayMotion.Current);
        var moved = old ? ((oldBox.X - box.X) / scale, (oldBox.Y - box.Y) / scale) : default;
        motion.Fix(card!.Home, card!.Cursor, now, moved);
        (life, takesKeys, agreed) = (Usual, keys, null);
        Begin(now);
    }

    internal void Say(string message, Point mouse)
    {
        if (!Stand(density => new HintCard(Theme.Current!.Flower, message, density), null, mouse, keep: false)) return;
        motion = new(RayMotion.Current);
        motion.Stay(card!.Home);
        (life, takesKeys, agreed) = (Usual, true, null);
        Begin(Now);
    }

    /// <summary>Enter agrees. Esc, another press of the combination or no answer changes nothing.</summary>
    internal void Ask(string question, Point mouse, Action agree, double seconds = Asking)
    {
        Say(question, mouse);
        if (Visible) (life, agreed) = (seconds, agree);
    }

    /// <summary>Enter or Esc.</summary>
    /// <returns>True when nobody else should get the key.</returns>
    internal bool Dismiss(bool enter)
    {
        if (!Visible) return false;
        var answer = enter ? agreed : null;
        agreed = null;
        // The keyboard waits for this method, the rest may come later.
        wait.Dispatcher.BeginInvoke(() => { Leave(); answer?.Invoke(); });
        return takesKeys;
    }

    internal void Close()
    {
        Rest();
        wait.Stop();
        card = null;
        layer?.Close();
        layer = null;
    }

    private bool Stand(Func<double, HintCard> make, Rect? place, Point mouse, bool keep)
    {
        var target = place ?? new Rect(mouse, new Size(1, 1));
        var middle = new Point(target.X + target.Width / 2, target.Y + target.Height / 2);
        var found = SceneLayer.WorkArea(middle);
        // A selection may be scrolled out of the screen. The mouse may be over the taskbar: then the hint stands beside it.
        if (place != null && found?.IntersectsWith(target) != true) return Stand(make, null, mouse, keep);
        if (found is not { } area) return false;
        if (!keep) Close();
        layer ??= new SceneLayer();
        if (!layer.IsVisible) layer.Present(new Rect(middle, new Size(1, 1))); // Only to learn the scale of this screen.
        else layer.Present(new Rect(middle, box.Size));
        scale = VisualTreeHelper.GetDpi(layer).DpiScaleX;
        var picture = card = make(scale);
        box = Place(target, place == null, new Size(picture.Size.Width * scale, picture.Size.Height * scale), area, scale);
        return true;
    }

    /// <summary>Under the selected text or above it; at the mouse as in version 0.6, a little aside.</summary>
    internal static Rect Place(Rect target, bool mouse, Size size, Rect area, double scale)
    {
        var (width, height) = (Math.Min(size.Width, area.Width), Math.Min(size.Height, area.Height));
        var x = mouse ? target.X + 12 * scale : target.X;
        var y = mouse ? target.Y + 20 * scale : target.Bottom + Gap * scale;
        if (!mouse && y + height > area.Bottom) y = target.Y - Gap * scale - height;
        return new(Math.Clamp(x, area.Left, area.Right - width), Math.Clamp(y, area.Top, area.Bottom - height), width, height);
    }

    private void Begin(double now)
    {
        (shown, leaving) = (now, 0);
        wait.Stop();
        layer!.Present(box);
        Paint();
        if (!drawing) { drawing = true; CompositionTarget.Rendering += Tick; }
    }

    private void Tick(object? sender, EventArgs e)
    {
        try { Paint(); }
        catch (Exception) { Close(); } // A hint is never worth a fall of the program.
    }

    private void Paint()
    {
        if (card is not { } picture || layer == null) return;
        var now = Now;
        var frame = motion.Frame(now);
        var fade = leaving == 0 ? 0 : (now - leaving) / Timings.Get("lap-fade").Seconds;
        if (fade >= 1 || leaving > 0 && !Animations.Allowed) { Close(); return; }
        var (at, unit) = (box, scale);
        layer.Draw(canvas =>
        {
            canvas.PushOpacity(1 - MotionEase.At("lap-fade", fade));
            canvas.PushTransform(new MatrixTransform(unit, 0, 0, unit, at.X, at.Y));
            picture.Draw(canvas, frame);
            canvas.Pop();
            canvas.Pop();
        });
        if (leaving > 0 || !frame.AtRest) return;
        // Nothing moves: no more frames until it is time to go.
        Rest();
        wait.Interval = TimeSpan.FromSeconds(Math.Max(.01, shown + life - now));
        wait.Start();
    }

    private void Leave()
    {
        if (!Visible) return;
        wait.Stop();
        leaving = Now;
        if (!drawing) { drawing = true; CompositionTarget.Rendering += Tick; }
    }

    private void Rest()
    {
        if (!drawing) return;
        drawing = false;
        CompositionTarget.Rendering -= Tick;
    }
}
