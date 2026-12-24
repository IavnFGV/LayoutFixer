using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LayoutFixer;

public static class TranslITMap
{
    const string FileName = "transliteration.json";

    static string ConfigPath => AppFolder.Of(FileName);

    public static List<string> Layouts { get; set; } = new();
    public static List<string[]> Map { get; set; } = new();
    public static string? TargetLayout { get; set; } = null;

    public static string ConfigFilePath => ConfigPath;

    /// <summary>The spoiled table of the user while the usual one works instead of it.</summary>
    internal static string? SpoiledFilePath => AppFolder.InsteadOf(FileName);

    static TranslITMap() => Reload();

    public static void Reload()
    {
        try
        {
            if (ReadOrPutAside() is { Layouts: { } layouts, Map: { Count: > 0 } map } cfg)
            {
                Layouts = layouts;
                Map = map;
                TargetLayout = cfg.TargetLayout;

                return;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }

        LoadDefault();
    }

    /// <returns>Null when there is no table in the file; a spoiled file is put aside.</returns>
    static TranslitConfig? ReadOrPutAside()
    {
        if (!File.Exists(ConfigPath)) return null;

        var cfg = Parse(File.ReadAllText(ConfigPath));
        if (cfg == null) AppFolder.PutAside(FileName);

        return cfg;
    }

    static TranslitConfig? Parse(string text)
    {
        try
        {
            var cfg = JsonSerializer.Deserialize<TranslitConfig>(text);

            return cfg is { Layouts: not null, Map: not null }
                && cfg.Layouts.All(name => name != null)
                && cfg.Map.All(row => row != null && row.All(letter => letter != null))
                    ? cfg
                    : null;
        }
        catch (JsonException) { return null; }
    }

    public static void Save()
    {
        ReadOrPutAside(); // The start may have failed to move a spoiled file. If it still cannot be moved, nothing is written over it.

        var cfg = new TranslitConfig
        {
            Layouts = Layouts,
            Map = Map,
            TargetLayout = TargetLayout
        };

        var json =
            JsonSerializer.Serialize(
                cfg,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                }
            );

        File.WriteAllText(ConfigPath, json);
    }

    /// <summary>Save is separate: the page tells the user if the disk did not take it.</summary>
    public static void ResetToDefaultInMemory() => LoadDefault();

    static void LoadDefault()
    {
        const string ru =
            "ёйцукенгшщзхъфывапролджэячсмитьбю";

        const string en =
            "`qwertyuiop[]asdfghjkl;'zxcvbnm,.";

        // Ukrainian ё -> ї, э -> є, etc.
        const string uk =
            "'йцукенгшщзхїфівапролджєячсмитьбю";

        // Unicode escapes keep the built-in map independent of source-file encoding.
        const string ruKeys =
            "\u0451\u0439\u0446\u0443\u043A\u0435\u043D\u0433\u0448\u0449\u0437\u0445\u044A\u0444\u044B\u0432\u0430\u043F\u0440\u043E\u043B\u0434\u0436\u044D\u044F\u0447\u0441\u043C\u0438\u0442\u044C\u0431\u044E";

        const string ukKeys =
            "'\u0439\u0446\u0443\u043A\u0435\u043D\u0433\u0448\u0449\u0437\u0445\u0457\u0444\u0456\u0432\u0430\u043F\u0440\u043E\u043B\u0434\u0436\u0454\u044F\u0447\u0441\u043C\u0438\u0442\u044C\u0431\u044E";

        _ = ru;
        _ = uk;
        TargetLayout = null;
        Layouts = new List<string> { "ru", "en", "uk" };

        Map = new List<string[]>();

        int len = Math.Min(
            ruKeys.Length,
            Math.Min(en.Length, ukKeys.Length)
        );

        for (int i = 0; i < len; i++)
        {
            Map.Add(
                new[]
                {
                    ruKeys[i].ToString(),
                    en[i].ToString(),
                    ukKeys[i].ToString()
                }
            );
        }
    }

    // Auto-detects source layout (most matching chars), maps to next layout column.
    public static string Convert(string text) =>
        Convert(text, out _);

    public static string Convert(string text, out string? destinationLayout)
    {
        destinationLayout = null;

        if (string.IsNullOrEmpty(text)
            || Layouts.Count < 2
            || Map.Count == 0)
        {
            return text;
        }

        int n = Layouts.Count;

        int[] votes = new int[n];

        foreach (char c in text)
        {
            bool found = false;
            char small = char.ToLowerInvariant(c);

            for (int col = 0; col < n && !found; col++)
            {
                foreach (var row in Map)
                {
                    if (col < row.Length
                        && row[col].Length == 1
                        && (row[col][0] == c || row[col][0] == small))
                    {
                        votes[col]++;
                        found = true;

                        break;
                    }
                }
            }
        }

        int srcCol = 0;

        for (int i = 1; i < n; i++)
        {
            if (votes[i] > votes[srcCol])
                srcCol = i;
        }

        int dstCol;

        if (TargetLayout != null)
        {
            int idx = Layouts.IndexOf(TargetLayout);

            if (idx < 0)
                return text;

            dstCol = idx;
        }
        else
        {
            // Auto: toggle between the first two layouts (ru ↔ en),
            // regardless of how many layouts exist
            dstCol = (srcCol == 0) ? 1 : 0;
        }

        destinationLayout = Layouts[dstCol];

        if (dstCol == srcCol)
            return text; // already in target layout

        var lookup = new Dictionary<char, char>();

        foreach (var row in Map)
        {
            if (srcCol < row.Length
                && dstCol < row.Length
                && row[srcCol].Length == 1
                && row[dstCol].Length == 1)
            {
                lookup[row[srcCol][0]] = row[dstCol][0];
            }
        }

        // The table has small letters only. What the user wrote in it goes first.
        foreach (var (from, to) in lookup.ToArray())
        {
            if (char.IsLetter(from) || char.IsLetter(to))
                lookup.TryAdd(WithShift(from), WithShift(to));
        }

        // Then the signs that stand on other keys: a full stop is typed as a slash.
        var signs = Signs(Layouts[srcCol], Layouts[dstCol]);
        for (int i = 0; i < signs.From.Length; i++)
            lookup.TryAdd(signs.From[i], signs.To[i]);

        var result = new char[text.Length];

        for (int i = 0; i < text.Length; i++)
        {
            // 3,14 and 10:30 are numbers in any layout.
            bool inNumber = i > 0 && i < text.Length - 1
                && char.IsDigit(text[i - 1]) && char.IsDigit(text[i + 1]);

            result[i] =
                !inNumber && lookup.TryGetValue(text[i], out char mapped)
                    ? mapped
                    : text[i];
        }

        return new string(result);
    }

    static (string From, string To) Signs(string from, string to)
    {
        const string english = "/?@#$^&", cyrillic = ".,\"№;:?";

        return (from, to) switch
        {
            ("en", "ru" or "uk" or "ua") => (english, cyrillic),
            ("ru" or "uk" or "ua", "en") => (cyrillic, english),
            _ => ("", "")
        };
    }

    /// <summary>The same key with Shift. Signs are as on the English keyboard, there they stand for letters.</summary>
    static char WithShift(char c)
    {
        int sign = "`[];',.".IndexOf(c);
        return sign < 0 ? char.ToUpperInvariant(c) : "~{}:\"<>"[sign];
    }
}

public class TranslitConfig
{
    [JsonPropertyName("layouts")]
    public List<string>? Layouts { get; set; }

    [JsonPropertyName("map")]
    public List<string[]>? Map { get; set; }

    [JsonPropertyName("targetLayout")]
    public string? TargetLayout { get; set; } = null;
}
