using System.IO;
using System.Text.Json;
using System.Windows.Input;

namespace LayoutFixer;

/// <summary>The choices of the user. The first two names are as old as the program: its files are read further.</summary>
public sealed class AppSettings
{
    internal const int Alt = 1, Control = 2, Shift = 4, Win = 8;

    /// <summary>Raised when an older version would read the file wrongly. A file without the number is as old as the first ones.</summary>
    internal const int Known = 1;
    public int Schema { get; set; } = Known;

    public int HotkeyModifiers { get; set; } = Control | Alt;
    public int HotkeyVk { get; set; } = 0x77; // F8
    public bool ShowHint { get; set; } = true;
    /// <summary>Remember what is typed. Only when the user has turned it on.</summary>
    public bool Listen { get; set; }
    public int ListenLength { get; set; } = 200;
    internal static readonly int[] ListenLengths = [50, 100, 200, 500];
    public bool Animation { get; set; } = true;
    public string Theme { get; set; } = "System";
    public string Language { get; set; } = "System";
    public string? Pair { get; set; }
    /// <summary>Look for a new version once a day.</summary>
    public bool CheckUpdates { get; set; } = true;
    /// <summary>Whether Windows started the program at its first start: the installer asks about it. Null when nobody wrote it down.</summary>
    public bool? StartedWithWindows { get; set; }

    public static AppSettings Load()
    {
        try
        {
            var file = AppFolder.Of("settings.json");
            if (!File.Exists(file)) return new();
            if (Read(File.ReadAllText(file)) is { } settings) return settings;
            AppFolder.PutAside("settings.json");
            var usual = new AppSettings();
            usual.Save(); // Without the file the next start would be taken for the very first one.
            return usual;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return new(); }
    }

    /// <returns>Null for a spoiled file and for a file of a newer version: the next Save would wipe what is new in it.</returns>
    private static AppSettings? Read(string text)
    {
        try { return JsonSerializer.Deserialize<AppSettings>(text) is { Schema: >= 1 and <= Known } settings ? settings : null; }
        catch (JsonException) { return null; }
    }

    /// <returns>False when the disk did not take it: the choice lasts until the program ends.</returns>
    public bool Save()
    {
        try
        {
            Directory.CreateDirectory(AppFolder.Path);
            var file = AppFolder.Of("settings.json");
            File.WriteAllText(file + ".new", JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(file + ".new", file, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    internal static T Choice<T>(string name) where T : struct, Enum => Enum.TryParse<T>(name, out var value) ? value : default;

    public string HotkeyDisplayName() => string.Join("+", Names(HotkeyModifiers).Append(KeyName(HotkeyVk)));

    internal static IEnumerable<string> Names(int modifiers) =>
        new[] { (Control, "Ctrl"), (Alt, "Alt"), (Shift, "Shift"), (Win, "Win") }.Where(m => (modifiers & m.Item1) != 0).Select(m => m.Item2);

    private static string KeyName(int code) => code is >= 0x30 and <= 0x39 ? ((char)code).ToString() : KeyInterop.KeyFromVirtualKey(code).ToString();
}
