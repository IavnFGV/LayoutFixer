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
        var settings = AppSettings.Load(); // The file has no Schema yet.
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
    [InlineData("""{ "Schema": 2, "HotkeyVk": 120 }""")] // Of a newer version.
    public void SpoiledSettingsAreTheUsualOnes(string text)
    {
        Directory.CreateDirectory(AppFolder.Path);
        File.WriteAllText(AppFolder.Of("settings.json"), text);
        Assert.Equal("Ctrl+Alt+F8", AppSettings.Load().HotkeyDisplayName());
        Assert.Equal(text, File.ReadAllText(AppFolder.Of("settings.broken-1.json")));
        Assert.False(AppFolder.MoveIn([])); // Not the very first start.
    }

    [Fact]
    public void SpoiledSettingsAreAllKept()
    {
        Directory.CreateDirectory(AppFolder.Path);
        foreach (var text in new[] { "{ first", "null", """{ "HotkeyVk": "third" }""" })
        {
            File.WriteAllText(AppFolder.Of("settings.json"), text);
            var settings = AppSettings.Load();
            settings.HotkeyVk = 0x4B;
            Assert.True(settings.Save());
            Assert.Equal("Ctrl+Alt+K", AppSettings.Load().HotkeyDisplayName());
        }
        Assert.Equal(["{ first", "null", """{ "HotkeyVk": "third" }"""], Enumerable.Range(1, 3).Select(number => File.ReadAllText(AppFolder.Of($"settings.broken-{number}.json"))));
        Assert.Equal(4, Directory.GetFiles(AppFolder.Path).Length);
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
        var services = new Services(demo: true, () => false);
        services.Log(new Correction("ghbdtn-secret", "привет-secret", "ru", null));
        try { throw new InvalidOperationException("secret"); }
        catch (Exception error) { services.Log("fix_layout", error); }
        var journal = File.ReadAllText(AppFolder.Of("events.jsonl"));
        Assert.DoesNotContain("secret", journal);
        Assert.Contains("\"length\":13", journal);
        Assert.Contains("InvalidOperationException", journal);
        Assert.Contains(nameof(JournalNeverHoldsTheText), journal);
    }
}
