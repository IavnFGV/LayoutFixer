using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace LayoutFixer.Windows32;

/// <summary>The key combination of the program and, while a hint is shown, Enter and Esc.</summary>
internal sealed class Keyboard : IDisposable
{
    private const int HotKeyMessage = 0x0312, LowLevel = 13, KeyDown = 0x0100, Enter = 0x0D, Escape = 0x1B, NoRepeat = 0x4000;
    private readonly HwndSource source;
    private readonly HwndSourceHook receive; // The source holds it weakly.
    private readonly HookProc hook;          // And Windows does not hold it at all.
    private readonly Func<bool, bool> dismiss;
    private readonly IntPtr hooked;

    /// <summary>Whether Windows gave the combination to us. Another program may have it.</summary>
    internal bool Registered { get; private set; }

    /// <param name="dismiss">Enter or Esc: hides the hint, the argument is true for Enter; when it returns true, nobody else gets the key.</param>
    internal Keyboard(Action pressed, Func<bool, bool> dismiss)
    {
        this.dismiss = dismiss;
        source = new HwndSource(new HwndSourceParameters("LayoutFixerKeys") { ParentWindow = new IntPtr(-3) });
        source.AddHook(receive = (IntPtr window, int message, IntPtr word, IntPtr data, ref bool handled) =>
        {
            if (message == HotKeyMessage) { handled = true; pressed(); }
            return IntPtr.Zero;
        });
        hook = Hook;
        hooked = SetWindowsHookEx(LowLevel, hook, LoadLibrary("user32.dll"), 0);
    }

    internal bool Register(int modifiers, int key)
    {
        Release();
        return Registered = RegisterHotKey(source.Handle, 1, modifiers | NoRepeat, key); // Held keys would correct the text back and forth.
    }

    /// <summary>While the user is choosing a new combination, the old one must not work.</summary>
    internal void Release()
    {
        UnregisterHotKey(source.Handle, 1);
        Registered = false;
    }

    private IntPtr Hook(int code, IntPtr word, IntPtr data) =>
        code >= 0 && word == KeyDown && Marshal.ReadInt32(data) is Enter or Escape && dismiss(Marshal.ReadInt32(data) == Enter) ? 1 : CallNextHookEx(hooked, code, word, data);

    public void Dispose()
    {
        Release();
        if (hooked != IntPtr.Zero) UnhookWindowsHookEx(hooked);
        source.Dispose();
    }

    private delegate IntPtr HookProc(int code, IntPtr word, IntPtr data);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, int key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr word, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadLibrary(string name);
}
