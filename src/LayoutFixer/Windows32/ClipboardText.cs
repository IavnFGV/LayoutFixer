using System.Runtime.InteropServices;

namespace LayoutFixer.Windows32;

/// <summary>The text of the clipboard. Another program may hold it for a moment, so three tries.</summary>
internal static class ClipboardText
{
    private const uint UnicodeText = 13, Moveable = 2;

    internal static string? Get()
    {
        if (!IsClipboardFormatAvailable(UnicodeText)) return null;
        string? text = null;
        Open(() =>
        {
            var handle = GetClipboardData(UnicodeText);
            if (handle == IntPtr.Zero) return;
            var memory = GlobalLock(handle);
            if (memory == IntPtr.Zero) return;
            try { text = Marshal.PtrToStringUni(memory); }
            finally { GlobalUnlock(handle); }
        });
        return text;
    }

    /// <returns>False when the clipboard was busy all the time.</returns>
    internal static bool Set(string text) => Open(() =>
    {
        var bytes = System.Text.Encoding.Unicode.GetBytes(text + "\0");
        EmptyClipboard();
        var handle = GlobalAlloc(Moveable, (UIntPtr)bytes.Length);
        Marshal.Copy(bytes, 0, GlobalLock(handle), bytes.Length);
        GlobalUnlock(handle);
        SetClipboardData(UnicodeText, handle);
    });

    private static bool Open(Action work)
    {
        for (var i = 0; i < 3; i++)
        {
            if (OpenClipboard(IntPtr.Zero))
            {
                try { work(); return true; }
                finally { CloseClipboard(); }
            }
            Thread.Sleep(50);
        }
        return false;
    }

    [DllImport("user32.dll")] private static extern bool OpenClipboard(IntPtr window);
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("user32.dll")] private static extern bool EmptyClipboard();
    [DllImport("user32.dll")] private static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll")] private static extern IntPtr SetClipboardData(uint format, IntPtr memory);
    [DllImport("user32.dll")] private static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr memory);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr memory);
}
