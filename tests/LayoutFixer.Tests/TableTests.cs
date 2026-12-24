using System.IO;
using System.Windows.Controls;
using BusyGarden.Wpf;
using LayoutFixer.Screens;
using Xunit;
using static LayoutFixer.Tests.Screen;

namespace LayoutFixer.Tests;

/// <summary>The table of letters is the work of the user: a spoiled file is never lost.</summary>
[Collection("Folder")]
public sealed class TableTests : IDisposable
{
    private const string Own = """{ "layouts": ["ru", "en"], "map": [["ф", "x"]], "targetLayout": "en" }""";
    private readonly Screen screen;
    private readonly string before = AppFolder.Path, work = Directory.CreateTempSubdirectory("layoutfixer-").FullName;

    public TableTests(Screen screen)
    {
        this.screen = screen;
        AppFolder.Path = work;
    }

    public void Dispose()
    {
        AppFolder.Path = before;
        TranslITMap.Reload();
        Directory.Delete(work, true);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{ "layouts": ["ru", "en"], "map": [["ф", "x"]""")]
    [InlineData("""{ "layouts": ["ru", "en"], "map": null }""")]
    [InlineData("""{ "layouts": ["ru", "en"], "map": [["ф", null]] }""")]
    [InlineData("""{ "Layouts": ["ru", "en"], "Map": [["ф", "x"]] }""")]
    public void SpoiledTableStaysBesideAfterSaving(string text)
    {
        var kept = AppFolder.Of("transliteration.broken-1.json");
        File.WriteAllText(TranslITMap.ConfigFilePath, text);
        TranslITMap.Reload();
        TranslITMap.Reload(); // The next start still knows about it.
        Assert.Equal("привет", TranslITMap.Convert("ghbdtn"));
        Assert.Equal(kept, TranslITMap.SpoiledFilePath);

        TranslITMap.Map[0][0] = "own";
        Assert.True(TablePage.Keep());
        TranslITMap.Reload();
        Assert.Equal("own", TranslITMap.Map[0][0]);
        Assert.Equal(text, File.ReadAllText(kept));
        Assert.Null(TranslITMap.SpoiledFilePath);
    }

    [Fact]
    public void TableSpoiledWhileTheProgramWorksIsKeptToo()
    {
        foreach (var text in new[] { "{ first", "{ second" })
        {
            File.WriteAllText(TranslITMap.ConfigFilePath, text);
            Assert.True(TablePage.Keep());
        }
        Assert.Equal(["{ first", "{ second"], new[] { 1, 2 }.Select(number => File.ReadAllText(AppFolder.Of($"transliteration.broken-{number}.json"))));
    }

    [Fact]
    public void SpoiledTableThatCannotBeMovedIsNotOverwritten()
    {
        File.WriteAllText(TranslITMap.ConfigFilePath, "{ spoiled");
        using (File.Open(TranslITMap.ConfigFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            TranslITMap.Reload();
            Assert.Equal("привет", TranslITMap.Convert("ghbdtn"));
            Assert.False(TablePage.Keep());
        }
        Assert.Equal("{ spoiled", File.ReadAllText(TranslITMap.ConfigFilePath));
    }

    [Fact]
    public void GoodTableIsReadAndStays()
    {
        File.WriteAllText(TranslITMap.ConfigFilePath, Own);
        TranslITMap.Reload();
        Assert.Equal("x", TranslITMap.Convert("ф", out var to));
        Assert.Equal("en", to);
        Assert.Equal(Own, File.ReadAllText(TranslITMap.ConfigFilePath));
        Assert.Null(TranslITMap.SpoiledFilePath);
        Assert.True(TablePage.Keep());
        Assert.Single(Directory.GetFiles(work));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("""{ "layouts": ["ru", "en"], "map": [] }""")] // The user deleted all rows: nothing is spoiled.
    public void WithoutLettersTheTableIsTheUsualOne(string? text)
    {
        if (text != null) File.WriteAllText(TranslITMap.ConfigFilePath, text);
        TranslITMap.Reload();
        Assert.Equal("привет", TranslITMap.Convert("ghbdtn"));
        Assert.Null(TranslITMap.SpoiledFilePath);
        Assert.Equal(text == null ? 0 : 1, Directory.GetFiles(work).Length);
    }

    [OnGitHubFact]
    public void PageTellsAboutTheSpoiledTableUntilSaving() => screen.Run(app =>
    {
        File.WriteAllText(TranslITMap.ConfigFilePath, "{ spoiled");
        TranslITMap.Reload();
        Speech.Choose(LanguageChoice.Russian);
        var window = Pictures.Aside(app.Window);
        window.Section = 2;
        window.Refresh();
        Settle();
        TextBlock[] Told() => [.. Inside<TextBlock>(window).Where(block => block.IsVisible && block.Text.Contains("transliteration.broken-1.json"))];
        Assert.StartsWith("Файл с вашей таблицей испорчен", Assert.Single(Told()).Text);
        Speech.Choose(LanguageChoice.English);
        Settle();
        Assert.StartsWith("The file with your table is spoiled", Assert.Single(Told()).Text);

        var save = Inside<Button>(window).Single(button => button.IsVisible && button.Content as string == "Save");
        save.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Settle();
        Assert.Empty(Told());
        Assert.Equal("{ spoiled", File.ReadAllText(AppFolder.Of("transliteration.broken-1.json")));
        Speech.Choose(LanguageChoice.Russian);
        window.Close();
    });
}
