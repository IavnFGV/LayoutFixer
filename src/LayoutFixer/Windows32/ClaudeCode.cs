using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace LayoutFixer.Windows32;

/// <summary>The line where the user types. Columns are letters from the left edge of the terminal.</summary>
/// <param name="To">The first column after the selection.</param>
internal sealed record InputLine(string Text, int From, int To, int Caret)
{
    /// <summary>After the prompt and a space.</summary>
    private const int Start = 2;

    /// <summary>The selection without the prompt and without the empty place after the text. Null when nothing is left.</summary>
    internal InputLine? Trimmed()
    {
        var line = this with { From = Math.Max(From, Start), To = Math.Min(To, Text.Length) };
        while (line.From < line.To && char.IsWhiteSpace(Text[line.To - 1])) line = line with { To = line.To - 1 };
        // Signs of double width take two places on the screen, then the columns are not letters.
        return line.From < line.To && line.Caret >= Start && !Text.Any(char.IsSurrogate) ? line : null;
    }

    internal string Selected => Text[From..To];

    /// <summary>Spaces at the end are seen only while the cursor is after them, so they do not count.</summary>
    internal bool Holds(string text) => Text.TrimEnd() == text.TrimEnd();

    internal string Without => Text[..From] + Text[To..];

    /// <summary>The only row between two rules. A text of several rows is not touched.</summary>
    internal static int? Row(IReadOnlyList<string> rows)
    {
        for (var i = rows.Count - 2; i > 0; i--)
            if (rows[i].StartsWith('❯') && Rule(rows[i - 1]) && Rule(rows[i + 1])) return i;
        return null;

        static bool Rule(string row) => row.StartsWith("─────", StringComparison.Ordinal);
    }
}

/// <summary>
/// Claude Code draws the selection itself: the terminal knows nothing about it, but tells the color under every letter.
/// Checked with version 2.1 in Windows Terminal.
/// </summary>
internal static class ClaudeCode
{
    private const int SelectionColor = 0x7F4C19; // #194C7F, Windows keeps blue first.

    private sealed record Row(TextPatternRange Range, string Text, int From, int To);

    internal static Selection? Find(TextPattern terminal)
    {
        var rows = Rows(terminal);
        var selected = rows.Where(row => row.To > row.From).ToArray();
        if (selected.Length == 0) return null;
        var lines = selected.SelectMany(row => row.Range.GetBoundingRectangles()).Where(line => line is { Width: > 1, Height: > 1 }).ToArray();
        Rect? place = lines.Length == 0 ? null : lines.Aggregate(Rect.Union);
        if (selected.Length == 1 && Input(terminal, rows) is { } input && input.Trimmed() is { } line)
            return new(line.Selected, place, text => Task.Run(() => Replace(terminal, line, text)));
        // Somewhere in the conversation: it can be read, but not changed.
        var text = string.Join(" ", selected.Select(row => row.Text[Math.Min(row.From, row.Text.Length)..Math.Min(row.To, row.Text.Length)].Trim()).Where(part => part != ""));
        return text == "" ? null : new(text, place, null);
    }

    /// <summary>Every step is checked on the screen before the next one.</summary>
    private static async Task<string?> Replace(TextPattern terminal, InputLine line, string text)
    {
        // The first key after a selection may only take the selection away, so the cursor gets three tries.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (Now() is not { } now || !now.Holds(line.Text)) return "TextChanged";
            var steps = line.To - now.Caret;
            if (steps == 0) break;
            if (!Typing.Press(steps > 0 ? Typing.Right : Typing.Left, Math.Abs(steps))) return "NotTyped";
            await Seen(state => state.Caret == line.To, 0.6);
        }
        if (Now() is not { } ready || ready.Caret != line.To || !ready.Holds(line.Text)) return "CursorNotMoved";
        if (!Typing.Press(Typing.Backspace, line.To - line.From)) return "NotTyped";
        if (!await Seen(state => state.Caret == line.From && state.Holds(line.Without), 1.5)) return "NotErased";
        return Typing.Type(text) ? null : "NotTyped";

        InputLine? Now() => Input(terminal, Rows(terminal, colors: false));

        async Task<bool> Seen(Func<InputLine, bool> right, double seconds)
        {
            for (var end = DateTime.UtcNow.AddSeconds(seconds); DateTime.UtcNow < end; await Task.Delay(30))
                if (Now() is { } state && right(state)) return true;
            return false;
        }
    }

    private static InputLine? Input(TextPattern terminal, List<Row> rows)
    {
        if (InputLine.Row([.. rows.Select(row => row.Text)]) is not { } index || terminal.GetSelection() is not [var caret]) return null;
        var row = rows[index];
        if (caret.CompareEndpoints(TextPatternRangeEndpoint.Start, row.Range, TextPatternRangeEndpoint.Start) < 0 ||
            caret.CompareEndpoints(TextPatternRangeEndpoint.Start, row.Range, TextPatternRangeEndpoint.End) >= 0) return null;
        var before = row.Range.Clone();
        before.MoveEndpointByRange(TextPatternRangeEndpoint.End, caret, TextPatternRangeEndpoint.Start);
        var column = before.GetText(-1).Length;
        return new(row.Text.PadRight(column), row.From, row.To, column); // Spaces at the end are seen only by the cursor.
    }

    /// <summary>Every question goes to another process, so there are as few of them as possible.</summary>
    private static List<Row> Rows(TextPattern terminal, bool colors = true)
    {
        var rows = new List<Row>();
        if (terminal.GetVisibleRanges() is not { Length: > 0 } visible) return rows;
        var line = visible[0].Clone();
        line.MoveEndpointByRange(TextPatternRangeEndpoint.End, line, TextPatternRangeEndpoint.Start);
        line.ExpandToEnclosingUnit(TextUnit.Line);
        while (rows.Count < 400 && line.CompareEndpoints(TextPatternRangeEndpoint.Start, visible[^1], TextPatternRangeEndpoint.End) < 0)
        {
            var text = line.GetText(-1);
            var (from, to) = colors ? Colored(line, text.Length) : (0, 0);
            rows.Add(new(line.Clone(), text.TrimEnd(), from, to));
            if (line.Move(TextUnit.Line, 1) == 0) break;
        }
        return rows;
    }

    private static (int From, int To) Colored(TextPatternRange row, int length)
    {
        var color = row.GetAttributeValue(TextPattern.BackgroundColorAttribute);
        if (color is SelectionColor) return (0, length);
        if (color != TextPattern.MixedAttributeValue) return (0, 0);
        // The row is one color, then the selection, then the rest: both borders are found by halves.
        // The terminal leaves the last letter of a piece out of the answer, so every border is made exact by single letters.
        if (Exact(Longest(0, length, found => found is int and not SelectionColor), selected: true) is not { } from) return (0, 0);
        var to = Exact(from + Longest(from, length - from, found => found is SelectionColor), selected: false);
        return to is { } end ? (from, end) : (0, 0);

        // The first column from which the letters are selected, or are not any more. Null when it is not near: the row has other colors.
        int? Exact(int near, bool selected)
        {
            for (var border = Math.Max(0, near - 2); border <= Math.Min(length, near + 2); border++)
                if ((border == 0 || Selected(border - 1) != selected) && (border == length ? !selected : Selected(border) == selected)) return border;
            return null;
        }

        bool Selected(int column) => Color(column, 1) is SelectionColor;

        int Longest(int start, int most, Func<object, bool> right)
        {
            var (good, bad) = (0, most + 1);
            while (bad - good > 1)
            {
                var middle = (good + bad) / 2;
                if (right(Color(start, middle))) good = middle; else bad = middle;
            }
            return good;
        }

        object Color(int start, int count)
        {
            var part = row.Clone();
            part.MoveEndpointByRange(TextPatternRangeEndpoint.End, part, TextPatternRangeEndpoint.Start);
            part.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, start + count);
            if (start > 0) part.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, start);
            return part.GetAttributeValue(TextPattern.BackgroundColorAttribute);
        }
    }
}
