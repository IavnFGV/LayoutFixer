using System;
using Xunit;

namespace LayoutFixer.Tests;

/// <summary>How the program corrects the layout today. These tests hold the behaviour while the windows change.</summary>
[Collection("Folder")]
public sealed class ConvertTests : IDisposable
{
    public ConvertTests() => TranslITMap.Reload();

    public void Dispose() => TranslITMap.TargetLayout = null;

    [Fact]
    public void WordTypedInTheWrongLayout()
    {
        Assert.Equal("привет", TranslITMap.Convert("ghbdtn", out var to));
        Assert.Equal("ru", to);
    }

    [Theory]
    [InlineData("руддщ", "hello", "en")]
    [InlineData("hello", "руддщ", "ru")]
    [InlineData("yt pf,elm regbnm vjkjrj", "не забудь купить молоко", "ru")]
    [InlineData("не забудь купить молоко", "yt pf,elm regbnm vjkjrj", "en")]
    public void ConvertsBetweenEnglishAndRussian(string input, string expected, string expectedTo)
    {
        Assert.Equal(expected, TranslITMap.Convert(input, out var to));
        Assert.Equal(expectedTo, to);
    }

    public static TheoryData<string, string> MapRows()
    {
        TranslITMap.Reload();
        var data = new TheoryData<string, string>();
        foreach (var row in TranslITMap.Map)
        {
            data.Add(row[0], row[1]);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(MapRows))]
    public void EveryMapRowConvertsThreeCharWordBothWays(string ru, string en)
    {
        var ruWord = string.Concat(ru, ru, ru);
        var enWord = string.Concat(en, en, en);

        Assert.Equal(enWord, TranslITMap.Convert(ruWord, out var toEn));
        Assert.Equal("en", toEn);

        Assert.Equal(ruWord, TranslITMap.Convert(enWord, out var toRu));
        Assert.Equal("ru", toRu);
    }

    [Theory]
    // Map only stores lowercase keys, so uppercase letters pass through unchanged.
    [InlineData("Ghbdtn", "Gривет", "ru")]
    [InlineData("Привет", "Пhbdtn", "en")]
    [InlineData("ghbdtn 123\r\nghbdtn", "привет 123\r\nпривет", "ru")]
    // Zero votes on all columns ties at 0, so column 0 ("ru") wins as source and reports "en".
    [InlineData("123 \r\n", "123 \r\n", "en")]
    public void UppercaseDigitsSpacesAndNewlinesStayInPlace(string input, string expected, string expectedTo)
    {
        Assert.Equal(expected, TranslITMap.Convert(input, out var to));
        Assert.Equal(expectedTo, to);
    }

    [Theory]
    // Only characters from the winning source column are converted; others stay untouched.
    [InlineData("приghbdtn", "припривет", "ru")]
    [InlineData("приветghb", "ghbdtnghb", "en")]
    // Tie goes to leftmost column ("ru"), regardless of character order in the text.
    [InlineData("приghb", "ghbghb", "en")]
    [InlineData("ghbпри", "ghbghb", "en")]
    public void MixedTextPicksMajorityOrLeftmostColumnOnTie(string input, string expected, string expectedTo)
    {
        Assert.Equal(expected, TranslITMap.Convert(input, out var to));
        Assert.Equal(expectedTo, to);
    }

    [Theory]
    [InlineData("ghbdsn", "привіт")]
    // Shared Cyrillic letters vote for column 0 ("ru"), so "привіт" runs ru->uk while 'і' passes through.
    [InlineData("привіт", "привіт")]
    [InlineData("іїє", "іїє")]
    public void ConvertsToUkrainianAndKeepsUkrainianText(string input, string expected)
    {
        TranslITMap.TargetLayout = "uk";

        Assert.Equal(expected, TranslITMap.Convert(input, out var to));
        Assert.Equal("uk", to);
    }

    [Theory]
    [InlineData("ghbdtn")]
    [InlineData("привет")]
    public void UnknownTargetLayoutLeavesTextUnchanged(string input)
    {
        TranslITMap.TargetLayout = "unknown";

        Assert.Equal(input, TranslITMap.Convert(input, out var to));
        Assert.Null(to);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("uk")]
    public void EmptyStringReturnsEmptyAndNullLayout(string? targetLayout)
    {
        TranslITMap.TargetLayout = targetLayout;

        Assert.Equal("", TranslITMap.Convert("", out var to));
        Assert.Null(to);
    }
}
