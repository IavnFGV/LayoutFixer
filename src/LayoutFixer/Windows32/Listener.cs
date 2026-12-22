using System.Runtime.InteropServices;

namespace LayoutFixer.Windows32;

/// <summary>Remembers what is being typed, only after the user agreed. See <see cref="TypedText"/>.</summary>
/// <param name="shortcut">Whether these keys are the combination of the program: it must not spoil the memory.</param>
internal sealed class Listener(int limit, Func<int, int, bool> shortcut)
{
    /// <summary>Marks the keys that the program itself presses.</summary>
    internal const nint Own = 0x49524953;
    private const int Injected = 0x10, Backspace = 0x08, Space = 0x20;
    private readonly byte[] state = new byte[256];
    private readonly char[] letters = new char[8];
    private IntPtr window;

    internal TypedText Text { get; } = new(limit);

    /// <summary>Empty when the user is already in another window.</summary>
    internal string Phrase => window == KeyboardLayout.GetForegroundWindow() ? Text.Phrase : "";

    /// <param name="data">KBDLLHOOKSTRUCT of a pressed key.</param>
    internal void Key(IntPtr data)
    {
        var (key, scan, flags) = (Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4), Marshal.ReadInt32(data, 8));
        if (Marshal.ReadIntPtr(data, 16) == Own) return;
        if (key is >= 0x10 and <= 0x12 or 0x14 or 0x5B or 0x5C or 0x90 or 0x91 or >= 0xA0 and <= 0xB7) return; // Shift, Ctrl, Alt, Win, locks and sound.
        var held = (Typing.Down(0x12) ? AppSettings.Alt : 0) | (Typing.Down(0x11) ? AppSettings.Control : 0)
            | (Typing.Down(0x10) ? AppSettings.Shift : 0) | (Typing.Down(0x5B) || Typing.Down(0x5C) ? AppSettings.Win : 0);
        if (shortcut(held, key) || key == Space && held == AppSettings.Win) return; // Win+Space switches the layout.

        var front = KeyboardLayout.GetForegroundWindow();
        if (front != window) { Text.Forget(); window = front; }
        // Another program types, or a combination may move the cursor: from here on nothing is known.
        if ((flags & Injected) != 0 || (held & ~AppSettings.Shift) != 0) { Text.Forget(); return; }
        if (key == Backspace) { Text.Back(); return; }

        var layout = KeyboardLayout.Of(front);
        state[0x10] = (byte)((held & AppSettings.Shift) != 0 ? 0x80 : 0);
        state[0x14] = (byte)(GetKeyState(0x14) & 1);
        state[0x90] = (byte)(GetKeyState(0x90) & 1);
        // 4: do not touch the state of the keyboard, or accents would break in the other program.
        if (ToUnicodeEx((uint)key, (uint)scan, state, letters, letters.Length, 4, layout) == 1 && !char.IsControl(letters[0]))
            Text.Add(letters[0], unchecked((ushort)layout.ToInt64()));
        else Text.Forget(); // Enter, Tab, arrows and the like.
    }

    [DllImport("user32.dll")] private static extern short GetKeyState(int key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint key, uint scan, byte[] state, [Out] char[] letters, int size, uint flags, IntPtr layout);
}
