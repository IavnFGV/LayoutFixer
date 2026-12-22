namespace LayoutFixer;

/// <summary>
/// The last letters the user typed in one place, each with the language of its layout. Only in memory.
/// Anything after which the place of the cursor is not known makes it forget everything.
/// </summary>
internal sealed class TypedText(int limit)
{
    private readonly List<(char Letter, ushort Language)> letters = [];

    /// <summary>Grows with every change: tells whether the user went on typing.</summary>
    internal int Version { get; private set; }

    internal void Add(char letter, ushort language)
    {
        letters.Add((letter, language));
        if (letters.Count > limit) letters.RemoveRange(0, letters.Count - limit);
        Version++;
    }

    internal void Back()
    {
        if (letters.Count > 0) letters.RemoveAt(letters.Count - 1);
        Version++;
    }

    internal void Forget()
    {
        letters.Clear();
        Version++;
    }

    /// <summary>What was typed since the layout was switched the last time: the text before it was right.</summary>
    internal string Phrase => string.Concat(letters.Skip(Start).Select(item => item.Letter));

    /// <summary>The phrase was typed anew. Another press turns it back.</summary>
    internal void Replace(string corrected, ushort language)
    {
        letters.RemoveRange(Start, letters.Count - Start);
        foreach (var letter in corrected) Add(letter, language);
        Version++;
    }

    private int Start => letters.Count == 0 ? 0 : letters.FindLastIndex(item => item.Language != letters[^1].Language) + 1;
}
