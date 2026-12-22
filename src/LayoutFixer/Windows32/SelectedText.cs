using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace LayoutFixer.Windows32;

/// <param name="Place">In pixels of the screen; null when the program does not tell.</param>
/// <param name="Replace">Puts a new text there without the clipboard and tells what went wrong, null when nothing. Itself null when it cannot be done here.</param>
internal sealed record Selection(string Text, Rect? Place, Func<string, Task<string?>>? Replace);

/// <summary>What is selected in the program in front. Windows asks that program, the clipboard is not touched. Many programs do not tell.</summary>
internal static class SelectedText
{
    private const int Longest = 10_000;
    private static int asking;

    /// <summary>The user is in a field for a password: nothing is read and nothing is changed.</summary>
    internal static readonly Selection Password = new("", null, null);

    /// <summary>Asks in the background: the other program may answer slowly or never.</summary>
    internal static async Task<Selection?> FindAsync(TimeSpan patience)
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

    private static Selection? Find()
    {
        var field = AutomationElement.FocusedElement;
        if (field.Current.IsPassword) return Password;
        if (!field.TryGetCurrentPattern(TextPattern.Pattern, out var pattern)) return null;
        if (((TextPattern)pattern).GetSelection() is not [var range]) return null; // Several pieces at once cannot be typed over.
        var text = range.GetText(Longest + 1);
        if (string.IsNullOrWhiteSpace(text) || text.Length > Longest) return null;
        var lines = range.GetBoundingRectangles().Where(line => line is { Width: > 1, Height: > 1 }).ToArray();
        return new(text, lines.Length == 0 ? null : lines.Aggregate(Rect.Union),
            Editable(field, range) && Typing.Plain(text) ? corrected => Task.FromResult(Typing.Type(corrected) ? null : "NotTyped") : null);
    }

    /// <summary>Only when the program says so: on a web page typed letters would be commands.</summary>
    private static bool Editable(AutomationElement field, TextPatternRange range)
    {
        // A terminal types at its cursor, not over the selection.
        if (field.Current.ClassName is "TermControl" or "ConsoleWindowClass") return false;
        if (field.TryGetCurrentPattern(ValuePattern.Pattern, out var value)) return !((ValuePattern)value).Current.IsReadOnly;
        return range.GetAttributeValue(TextPattern.IsReadOnlyAttribute) is false;
    }

    internal static Point Mouse => GetCursorPos(out var point) ? new(point.X, point.Y) : new();

    private struct Pixel { internal int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Pixel point);
}
