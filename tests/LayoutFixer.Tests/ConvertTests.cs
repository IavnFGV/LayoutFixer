using System;
using System.Linq;
using Xunit;

namespace LayoutFixer.Tests;

/// <summary>How the program corrects the layout.</summary>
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
    [InlineData("ghbdtn 123\r\nghbdtn", "привет 123\r\nпривет", "ru")]
    // Zero votes on all columns ties at 0, so column 0 ("ru") wins as source and reports "en".
    [InlineData("123 \r\n", "123 \r\n", "en")]
    public void DigitsSpacesAndNewlinesStayInPlace(string input, string expected, string expectedTo)
    {
        Assert.Equal(expected, TranslITMap.Convert(input, out var to));
        Assert.Equal(expectedTo, to);
    }

    [Theory]
    [InlineData("Ghbdtn", "Привет", "ru")]
    [InlineData("Привет", "Ghbdtn", "en")]
    [InlineData("GHBDTN", "ПРИВЕТ", "ru")]
    // With Shift these keys are signs in English and letters in Russian.
    [InlineData(">kz b <jhz", "Юля и Боря", "ru")]
    [InlineData("Юля и Боря", ">kz b <jhz", "en")]
    [InlineData("{kt, :erb \"nj ~krf J}tpl", "Хлеб Жуки Это Ёлка ОЪезд", "ru")]
    public void CapitalLettersAreConvertedToo(string input, string expected, string expectedTo)
    {
        Assert.Equal(expected, TranslITMap.Convert(input, out var to));
        Assert.Equal(expectedTo, to);
    }

    [Theory]
    [InlineData("ghbdtn? rfr ltkf&", "привет, как дела?")]
    [InlineData("jy crfpfk^ @lf@/", "он сказал: \"да\".")]
    [InlineData("ljv #5$ ldjh", "дом №5; двор")]
    public void SignsAreConvertedByTheirKeysBothWays(string english, string russian)
    {
        Assert.Equal(russian, TranslITMap.Convert(english, out _));
        Assert.Equal(english, TranslITMap.Convert(russian, out _));
    }

    [Theory]
    [InlineData("wtyf 3,14 d 10:30/", "цена 3,14 в 10:30.")]
    [InlineData("lfnf 22.12.2026", "дата 22.12.2026")]
    public void NumbersStay(string input, string expected) => Assert.Equal(expected, TranslITMap.Convert(input, out _));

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
