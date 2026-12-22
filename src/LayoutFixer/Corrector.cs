using LayoutFixer.Windows32;

namespace LayoutFixer;

/// <summary>What was corrected. Corrected is null when it did not get to its place.</summary>
internal sealed record Correction(string? Text, string? Corrected, string? Layout, string? Problem);

/// <summary>The work itself: a new text, then the layout.</summary>
internal static class Corrector
{
    /// <summary>Over the selected text. The clipboard stays as it was.</summary>
    /// <param name="window">Where the text was selected: nothing is typed into another one.</param>
    internal static async Task<Correction> InPlace(string text, Func<string, Task<string?>> replace, IntPtr window)
    {
        var corrected = TranslITMap.Convert(text, out var layout);
        if (!await Typing.KeysReleased(TimeSpan.FromSeconds(2))) return new(text, null, layout, "KeysHeld");
        if (KeyboardLayout.GetForegroundWindow() != window) return new(text, null, layout, "OtherWindow");
        if (await replace(corrected) is { } problem) return new(text, null, layout, problem);
        return new(text, corrected, layout, KeyboardLayout.SwitchTo(layout));
    }

    /// <summary>What was typed last: it is erased and typed anew. Works in every program where Backspace erases one letter.</summary>
    internal static async Task<Correction> Typed(Listener listener)
    {
        var (text, version) = (listener.Phrase, listener.Text.Version);
        var corrected = TranslITMap.Convert(text, out var layout);
        if (!await Typing.KeysReleased(TimeSpan.FromSeconds(2))) return new(text, null, layout, "KeysHeld");
        if (listener.Text.Version != version || listener.Phrase != text) return new(text, null, layout, "TextChanged");
        if (!Typing.Type(corrected, erase: text.Length)) return new(text, null, layout, "NotTyped");
        listener.Text.Replace(corrected, layout == null ? (ushort)0 : KeyboardLayout.LanguageOf(layout) ?? 0);
        return new(text, corrected, layout, KeyboardLayout.SwitchTo(layout));
    }

    /// <summary>Into the clipboard, the user pastes it. Only after the user agreed: what was there is lost.</summary>
    internal static Correction ToClipboard(string text)
    {
        var corrected = TranslITMap.Convert(text, out var layout);
        var kept = ClipboardText.Set(corrected);
        var problem = KeyboardLayout.SwitchTo(layout); // Even when the clipboard was busy, as in version 0.6.
        return kept ? new(text, corrected, layout, problem) : new(text, null, layout, "ClipboardBusy");
    }
}
