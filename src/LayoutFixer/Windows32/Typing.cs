using System.Runtime.InteropServices;

namespace LayoutFixer.Windows32;

/// <summary>Types a text as if from the keyboard, in any layout. It takes the place of the selected one.</summary>
internal static class Typing
{
    private const uint KeyboardInput = 1, KeyUp = 2, Unicode = 4, Extended = 1;
    internal const ushort Backspace = 0x08, Left = 0x25, Right = 0x27;

    /// <summary>The user still holds the combination: letters typed now would be commands.</summary>
    internal static async Task<bool> KeysReleased(TimeSpan patience)
    {
        var end = DateTime.UtcNow + patience;
        while (Held())
        {
            if (DateTime.UtcNow > end) return false;
            await Task.Delay(15);
        }
        return true;
    }

    /// <returns>False when Windows did not take it, for example the program runs as administrator.</returns>
    internal static bool Type(string text)
    {
        return Send(text.SelectMany(letter => new[] { Key(letter, 0), Key(letter, KeyUp) }));
    }

    internal static bool Press(ushort key, int times)
    {
        var kind = key == Backspace ? 0 : Extended;
        return Send(Enumerable.Repeat(new[] { new Input { Kind = KeyboardInput, Code = key, Flags = kind }, new Input { Kind = KeyboardInput, Code = key, Flags = kind | KeyUp } }, times).SelectMany(pair => pair));
    }

    private static bool Send(IEnumerable<Input> all)
    {
        var keys = all.ToArray();
        return SendInput((uint)keys.Length, keys, Marshal.SizeOf<Input>()) == keys.Length;
    }

    /// <summary>A line break or a tab would press a button or send a message somewhere.</summary>
    internal static bool Plain(string text) => !text.Any(char.IsControl);

    private static Input Key(char letter, uint flags) => new() { Kind = KeyboardInput, Scan = letter, Flags = Unicode | flags };

    private static bool Held() => new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(key => GetAsyncKeyState(key) < 0); // Shift, Ctrl, Alt, Win.

    // The keyboard part of INPUT on 64-bit Windows; the rest of its 40 bytes is for the mouse.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct Input
    {
        [FieldOffset(0)] internal uint Kind;
        [FieldOffset(8)] internal ushort Code;
        [FieldOffset(10)] internal ushort Scan;
        [FieldOffset(12)] internal uint Flags;
    }

    [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] keys, int size);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
}
