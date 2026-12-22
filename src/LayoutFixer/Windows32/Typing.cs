using System.Runtime.InteropServices;

namespace LayoutFixer.Windows32;

/// <summary>Types a text as if from the keyboard, in any layout. It takes the place of the selected one.</summary>
internal static class Typing
{
    private const uint KeyboardInput = 1, KeyUp = 2, Unicode = 4;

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
        var keys = text.SelectMany(letter => new[] { Key(letter, 0), Key(letter, KeyUp) }).ToArray();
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
        [FieldOffset(10)] internal ushort Scan;
        [FieldOffset(12)] internal uint Flags;
    }

    [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] keys, int size);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
}
