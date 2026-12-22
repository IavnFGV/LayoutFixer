using System.IO;
using Microsoft.Win32;

namespace LayoutFixer;

/// <summary>Start together with Windows: a line in HKCU\...\Run. Its name is the old one, or there would be two lines.</summary>
internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LayoutFixer";

    internal static bool IsEnabled() => string.Equals(Registered(), Command, StringComparison.OrdinalIgnoreCase);

    internal static bool SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
            if (enabled) key.SetValue(ValueName, Command, RegistryValueKind.String);
            else key.DeleteValue(ValueName, false);
            return IsEnabled() == enabled;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return false; }
    }

    /// <summary>The folder of another copy that starts with Windows, for example of version 0.6.</summary>
    internal static string? OtherCopy()
    {
        var path = Registered()?.Trim('"');
        return path != null && !IsEnabled() && Path.GetFileName(path).Equals("LayoutFixer.exe", StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(path) : null;
    }

    private static string? Registered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) as string;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return null; }
    }

    private static string Command => $"\"{Environment.ProcessPath}\"";
}
