using System.Diagnostics;
using Microsoft.Win32;

internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LayoutFixer";

    internal static bool IsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            string? registeredCommand = key?.GetValue(ValueName) as string;

            return string.Equals(
                registeredCommand,
                GetStartupCommand(),
                StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not read startup registration: {ex.Message}");
            return false;
        }
    }

    internal static bool SetEnabled(bool enabled)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);

            if (enabled)
                key.SetValue(ValueName, GetStartupCommand(), RegistryValueKind.String);
            else
                key.DeleteValue(ValueName, false);

            return IsEnabled() == enabled;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not update startup registration: {ex.Message}");
            return false;
        }
    }

    private static string GetStartupCommand()
    {
        string executablePath = Environment.ProcessPath ?? Application.ExecutablePath;
        return $"\"{executablePath}\"";
    }
}
