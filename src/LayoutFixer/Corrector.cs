using System.Windows;
using LayoutFixer.Windows32;

namespace LayoutFixer;

/// <summary>What one press has done. Text is null when there was nothing to correct.</summary>
internal sealed record Correction(string? Text, string? Corrected, string? Layout, string? LayoutProblem, Task<Rect?> Place);

/// <summary>The work itself: the text in the clipboard, then the layout. The user pastes the text.</summary>
internal static class Corrector
{
    private static readonly TimeSpan Patience = TimeSpan.FromMilliseconds(250);

    internal static Correction Fix()
    {
        var text = ClipboardText.Get();
        if (string.IsNullOrWhiteSpace(text)) return new(null, null, null, null, Task.FromResult<Rect?>(null));
        var place = SelectedText.FindAsync(Patience); // Meanwhile the layout is being switched.
        var corrected = TranslITMap.Convert(text, out var layout);
        var kept = ClipboardText.Set(corrected);
        var problem = KeyboardLayout.SwitchTo(layout); // Even when the clipboard was busy, as in version 0.6.
        return kept ? new(text, corrected, layout, problem, place) : new(text, null, layout, "ClipboardBusy", place);
    }
}
