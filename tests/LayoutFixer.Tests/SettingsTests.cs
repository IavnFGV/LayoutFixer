using System.IO;
using LayoutFixer.Windows32;
using Xunit;

namespace LayoutFixer.Tests;

[Collection("Folder")] // They change the folder of the settings.
public sealed class SettingsTests : IDisposable
{
    private readonly string before = AppFolder.Path, work = Directory.CreateTempSubdirectory("layoutfixer-").FullName;

    public SettingsTests() => AppFolder.Path = Path.Combine(work, "data");

    public void Dispose()
    {
        AppFolder.Path = before;
        Directory.Delete(work, true);
    }

    [Fact]
    public void FilesOfTheOldVersionAreTakenOnce()
    {
        var old = Directory.CreateDirectory(Path.Combine(work, "old")).FullName;
        File.WriteAllText(Path.Combine(old, "settings.json"), """{ "HotkeyModifiers": 6, "HotkeyVk": 120 }""");
        Assert.True(AppFolder.MoveIn([old]));
        var settings = AppSettings.Load();
        Assert.Equal("Ctrl+Shift+F9", settings.HotkeyDisplayName());
        Assert.True(settings.ShowHint && settings.Animation);
        Assert.True(File.Exists(Path.Combine(old, "settings.json")));

        settings.HotkeyVk = 0x4B;
        Assert.True(settings.Save());
        Assert.False(AppFolder.MoveIn([old]));
        Assert.Equal("Ctrl+Shift+K", AppSettings.Load().HotkeyDisplayName());
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    public void SpoiledSettingsAreTheUsualOnes(string text)
    {
        Directory.CreateDirectory(AppFolder.Path);
        File.WriteAllText(AppFolder.Of("settings.json"), text);
        Assert.Equal("Ctrl+Alt+F8", AppSettings.Load().HotkeyDisplayName());
    }

    [Fact]
    public void LanguagesHaveTheNumbersOfWindows()
    {
        Assert.Equal([0x0409, 0x0419, 0x0422, 0x0422], new[] { "en", " RU", "uk", "ua" }.Select(name => (int)KeyboardLayout.LanguageOf(name)!.Value));
        Assert.Null(KeyboardLayout.LanguageOf("de"));
    }

    [Fact]
    public void JournalNeverHoldsTheText()
    {
        Directory.CreateDirectory(AppFolder.Path);
        var services = new Services(demo: true);
        services.Log(new Correction("ghbdtn-secret", "привет-secret", "ru", null, Task.FromResult<System.Windows.Rect?>(null)));
        try { throw new InvalidOperationException("secret"); }
        catch (Exception error) { services.Log("fix_layout", error); }
        var journal = File.ReadAllText(AppFolder.Of("events.jsonl"));
        Assert.DoesNotContain("secret", journal);
        Assert.Contains("\"length\":13", journal);
        Assert.Contains("InvalidOperationException", journal);
        Assert.Contains(nameof(JournalNeverHoldsTheText), journal);
    }
}
