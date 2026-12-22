using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace LayoutFixer.Windows32;

/// <summary>The key combination of the program and, while a hint is shown, Enter and Esc.</summary>
internal sealed class Keyboard : IDisposable
{
    private const int HotKeyMessage = 0x0312, LowLevel = 13, KeyDown = 0x0100, AltKeyDown = 0x0104, RawInput = 0x00FF, Enter = 0x0D, Escape = 0x1B, NoRepeat = 0x4000;
    private readonly HwndSource source;
    private readonly HwndSourceHook receive; // The source holds it weakly.
    private readonly HookProc hook;          // And Windows does not hold it at all.
    private readonly Func<bool, bool> dismiss;
    private readonly IntPtr hooked;
    private Listener? listener;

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
            if (message == RawInput && listener != null && MouseButton(data)) listener.Text.Forget(); // The cursor may stand elsewhere now.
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

    /// <summary>Remembers what is typed, or with null stops it and forgets everything.</summary>
    internal void Listen(Listener? listener)
    {
        this.listener?.Text.Forget();
        this.listener = listener;
        // Clicks come as messages, they do not wait for us as they would with a hook.
        var mouse = new RawDevice { Page = 1, Usage = 2, Flags = listener != null ? 0x100u : 1u, Window = listener != null ? source.Handle : IntPtr.Zero };
        RegisterRawInputDevices([mouse], 1, Marshal.SizeOf<RawDevice>());
    }

    private static bool MouseButton(IntPtr data)
    {
        var size = 48; // The header is 24 bytes, then the mouse; the buttons are 4 bytes further.
        var input = new byte[size];
        return GetRawInputData(data, 0x10000003, input, ref size, 24) > 0 && (input[28] & 0x55) != 0; // Any button goes down.
    }

    private IntPtr Hook(int code, IntPtr word, IntPtr data)
    {
        if (code >= 0 && word is KeyDown or AltKeyDown)
        {
            if (word == KeyDown && Marshal.ReadInt32(data) is Enter or Escape && dismiss(Marshal.ReadInt32(data) == Enter)) return 1;
            listener?.Key(data);
        }
        return CallNextHookEx(hooked, code, word, data);
    }

    public void Dispose()
    {
        Release();
        if (listener != null) Listen(null);
        if (hooked != IntPtr.Zero) UnhookWindowsHookEx(hooked);
        source.Dispose();
    }

    private delegate IntPtr HookProc(int code, IntPtr word, IntPtr data);
    private struct RawDevice { internal ushort Page, Usage; internal uint Flags; internal IntPtr Window; }
    [DllImport("user32.dll")] private static extern bool RegisterRawInputDevices(RawDevice[] devices, uint count, int size);
    [DllImport("user32.dll")] private static extern int GetRawInputData(IntPtr input, uint command, [Out] byte[] data, ref int size, int header);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, int key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr word, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadLibrary(string name);
}
