using System.Runtime.InteropServices;

namespace LayoutFixer.Windows32;

/// <summary>Switches the layout of the window that has the keyboard. Moved from version 0.6 as it was: the order of steps matters.</summary>
internal static class KeyboardLayout
{
    private const uint LanguageRequest = 0x0050, KeyUp = 2, AbortIfHung = 2;

    /// <returns>Null when the layout is right now, otherwise a short name of what went wrong.</returns>
    internal static string? SwitchTo(string? layout)
    {
        var window = GetForegroundWindow();
        var thread = GetWindowThreadProcessId(window, IntPtr.Zero);
        var current = GetKeyboardLayout(thread);
        var layouts = new IntPtr[GetKeyboardLayoutList(0, null)];
        GetKeyboardLayoutList(layouts.Length, layouts);
        if (layouts.Length == 0) return "NoLayouts";

        ushort? language = layout == null ? null : LanguageOf(layout);
        var next = language == null
            ? layouts[(Math.Max(Array.IndexOf(layouts, current), -1) + 1) % layouts.Length]
            : Array.Find(layouts, item => Has(item, language.Value));
        if (next == IntPtr.Zero) return "NotInstalled";
        if (next == current) return null;

        // The request goes to the control that has the focus.
        var own = GetCurrentThreadId();
        AttachThreadInput(own, thread, true);
        var focused = GetFocus();
        AttachThreadInput(own, thread, false);
        var target = focused != IntPtr.Zero ? focused : window;
        SendMessageTimeout(target, LanguageRequest, IntPtr.Zero, next, AbortIfHung, 1000, out _); // A hung program must not hang the keyboard.
        PostMessage(target, LanguageRequest, IntPtr.Zero, next);

        Thread.Sleep(100);
        if (Switched()) return null;
        // Some programs ignore the request; Win+Space works everywhere.
        for (var attempt = 0; attempt < layouts.Length; attempt++)
        {
            WinSpace();
            Thread.Sleep(100);
            if (Switched()) return null;
        }
        return "Ignored";

        bool Switched()
        {
            var after = GetKeyboardLayout(GetWindowThreadProcessId(window, IntPtr.Zero));
            return language == null ? after != current : Has(after, language.Value);
        }
    }

    internal static IntPtr Of(IntPtr window) => GetKeyboardLayout(GetWindowThreadProcessId(window, IntPtr.Zero));

    internal static ushort? LanguageOf(string layout) => layout.Trim().ToLowerInvariant() switch
    {
        "en" => 0x0409,
        "ru" => 0x0419,
        "uk" or "ua" => 0x0422,
        _ => null,
    };

    private static bool Has(IntPtr layout, ushort language) => unchecked((ushort)layout.ToInt64()) == language;

    private static void WinSpace()
    {
        const byte win = 0x5B, space = 0x20;
        keybd_event(win, 0, 0, UIntPtr.Zero);
        keybd_event(space, 0, 0, UIntPtr.Zero);
        keybd_event(space, 0, KeyUp, UIntPtr.Zero);
        keybd_event(win, 0, KeyUp, UIntPtr.Zero);
    }

    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr process);
    [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll")] private static extern int GetKeyboardLayoutList(int count, [Out] IntPtr[]? list);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("user32.dll")] private static extern IntPtr GetFocus();
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr word, IntPtr data, uint flags, uint milliseconds, out IntPtr result);
    [DllImport("user32.dll", EntryPoint = "PostMessageW")] private static extern bool PostMessage(IntPtr window, uint message, IntPtr word, IntPtr data);
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
}
