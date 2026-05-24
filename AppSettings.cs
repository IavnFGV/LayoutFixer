using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

public class AppSettings
{
    private static readonly string SettingsPath =
        Path.Combine(AppContext.BaseDirectory, "settings.json");

    private const int MOD_ALT     = 0x0001;
    private const int MOD_CONTROL = 0x0002;
    private const int MOD_SHIFT   = 0x0004;
    private const int MOD_WIN     = 0x0008;

    public int HotkeyModifiers { get; set; } = MOD_CONTROL | MOD_ALT;
    public int HotkeyVk        { get; set; } = 0x77; // VK_F8

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath))
                       ?? new AppSettings();
        }
        catch { }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(
                SettingsPath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }),
                System.Text.Encoding.UTF8
            );
        }
        catch { }
    }

    public string HotkeyDisplayName()
    {
        var parts = new List<string>();

        if ((HotkeyModifiers & MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((HotkeyModifiers & MOD_ALT) != 0) parts.Add("Alt");
        if ((HotkeyModifiers & MOD_SHIFT) != 0) parts.Add("Shift");
        if ((HotkeyModifiers & MOD_WIN) != 0) parts.Add("Win");

        parts.Add(((Keys)HotkeyVk).ToString());

        return string.Join("+", parts);
    }
}

