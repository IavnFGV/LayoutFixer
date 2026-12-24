using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace LayoutFixer.Tests;

/// <summary>texts/ru.json, texts/en.json and the keys in the code are one thing.</summary>
public sealed class TextsTests
{
    private static readonly string Source = Path.Combine(Root(), "src", "LayoutFixer");

    [Fact]
    public void LanguagesHaveTheSameKeys() => Assert.Equal(Keys("ru"), Keys("en"));

    [Fact]
    public void CodeUsesAllKeysAndOnlyThem()
    {
        var keys = Keys("ru");
        var screens = keys.Select(key => key.Split('.')[0]).ToHashSet();
        var code = string.Join("\n", Directory.GetFiles(Source, "*.cs", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(Source, file).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj")).Select(File.ReadAllText));
        var used = Regex.Matches(code, @"(?<=Speech\.Text\()""([^""]+)""").Select(match => match.Groups[1].Value)
            .Concat(Regex.Matches(code, @"""([a-z-]+)(\.[a-z-]+)+""").Where(match => screens.Contains(match.Groups[1].Value)).Select(match => match.Value.Trim('"')))
            .Distinct().Order(StringComparer.Ordinal);
        Assert.Equal(keys, used);
        Assert.DoesNotMatch(@"Speech\.Of\(|w:Say", code);
    }

    private static string[] Keys(string language) =>
        [.. JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(Source, "texts", language + ".json")))!.Keys.Order(StringComparer.Ordinal)];

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "VERSION"))) folder = folder.Parent;
        return folder.FullName;
    }
}
