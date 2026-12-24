using System.IO;

namespace LayoutFixer;

/// <summary>Settings, the table of letters and the journal. They live outside the program: an update replaces its folder.</summary>
internal static class AppFolder
{
    internal static string Path { get; set; } = System.IO.Path.Combine(
        Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? System.IO.Path.GetTempPath(), "LayoutFixer"); // The test of the installer gives its own folder.

    internal static string Of(string name) => System.IO.Path.Combine(Path, name);

    /// <summary>Up to version 0.6 the files lay beside the program. Takes copies of them once, the old ones stay.</summary>
    /// <returns>True on the very first start of this version.</returns>
    internal static bool MoveIn(IEnumerable<string> oldFolders)
    {
        if (File.Exists(Of("settings.json"))) return false;
        try
        {
            Directory.CreateDirectory(Path);
            foreach (var folder in oldFolders)
                foreach (var name in new[] { "settings.json", "transliteration.json" })
                {
                    var old = System.IO.Path.Combine(folder, name);
                    if (File.Exists(old) && !File.Exists(Of(name))) File.Copy(old, Of(name));
                }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return true;
    }

    /// <summary>A spoiled file stays beside the new one under a free name, so an older spoiled one is kept too.</summary>
    internal static void PutAside(string name)
    {
        var (start, end) = (System.IO.Path.GetFileNameWithoutExtension(name), System.IO.Path.GetExtension(name));
        for (var number = 1; number < 1000; number++)
        {
            var kept = Of($"{start}.broken-{number}{end}");
            if (File.Exists(kept)) continue;
            File.Move(Of(name), kept);
            return;
        }
    }

    /// <summary>The newest spoiled copy, as long as nothing was saved in its place. It is asked from the disk, so the next start knows it too.</summary>
    internal static string? InsteadOf(string name)
    {
        if (File.Exists(Of(name)) || !Directory.Exists(Path)) return null;
        var (start, end) = (System.IO.Path.GetFileNameWithoutExtension(name), System.IO.Path.GetExtension(name));
        return Directory.GetFiles(Path, $"{start}.broken-*{end}").OrderBy(file => file.Length).ThenBy(file => file, StringComparer.Ordinal).LastOrDefault();
    }
}
