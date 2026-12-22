using Xunit;

namespace LayoutFixer.Tests;

public sealed class TypedTextTests
{
    private const ushort English = 0x0409, Russian = 0x0419;

    private static TypedText Typed(string text, ushort language, int limit = 200)
    {
        var typed = new TypedText(limit);
        foreach (var letter in text) typed.Add(letter, language);
        return typed;
    }

    [Fact]
    public void PhraseBeginsWhereTheLayoutWasSwitched()
    {
        var typed = Typed("привет ", Russian);
        foreach (var letter in "rfr ltkf") typed.Add(letter, English);
        Assert.Equal("rfr ltkf", typed.Phrase);
        typed.Replace("как дела", Russian);
        Assert.Equal("привет как дела", typed.Phrase);
    }

    [Fact]
    public void BackspaceAndForgetting()
    {
        var typed = Typed("ab", English);
        typed.Back();
        Assert.Equal("a", typed.Phrase);
        typed.Back();
        typed.Back();
        Assert.Equal("", typed.Phrase);
        typed.Add('c', English);
        typed.Forget();
        Assert.Equal("", typed.Phrase);
    }

    [Fact]
    public void OnlyTheLastLettersAreKept() => Assert.Equal("cde", Typed("abcde", English, limit: 3).Phrase);

    [Fact]
    public void EveryChangeIsSeen()
    {
        var typed = Typed("a", English);
        var before = typed.Version;
        typed.Add('b', English);
        typed.Back();
        Assert.Equal("a", typed.Phrase);
        Assert.NotEqual(before, typed.Version);
    }

    [Fact]
    public void RememberingIsOffUntilTheUserAgrees() => Assert.False(new AppSettings().Listen);
}
