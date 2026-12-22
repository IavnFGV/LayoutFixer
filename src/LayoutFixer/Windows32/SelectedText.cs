using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;

namespace LayoutFixer.Windows32;

/// <summary>Where the selected text is on the screen. Many programs do not tell, then the hint stands at the mouse.</summary>
internal static class SelectedText
{
    private static int asking;

    /// <summary>Asks in the background: the other program may answer slowly or never.</summary>
    internal static async Task<Rect?> FindAsync(TimeSpan patience)
    {
        if (Interlocked.Exchange(ref asking, 1) == 1) return null; // The previous question is still without an answer.
        var question = Task.Run(() =>
        {
            try { return Find(); }
            catch (Exception) { return null; } // Anything may come from another program.
            finally { Volatile.Write(ref asking, 0); }
        });
        return await Task.WhenAny(question, Task.Delay(patience)) == question ? await question : null;
    }

    private static Rect? Find()
    {
        if (!AutomationElement.FocusedElement.TryGetCurrentPattern(TextPattern.Pattern, out var pattern)) return null;
        var lines = ((TextPattern)pattern).GetSelection().SelectMany(range => range.GetBoundingRectangles())
            .Where(line => line is { Width: > 1, Height: > 1 }).ToArray();
        return lines.Length == 0 ? null : lines.Aggregate(Rect.Union);
    }

    internal static Point Mouse => GetCursorPos(out var point) ? new(point.X, point.Y) : new();

    private struct Pixel { internal int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Pixel point);
}
