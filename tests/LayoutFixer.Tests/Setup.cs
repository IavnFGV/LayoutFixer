using System.IO;
using System.Runtime.CompilerServices;

namespace LayoutFixer.Tests;

internal static class Setup
{
    /// <summary>The tests never touch the settings of the person who runs them.</summary>
    [ModuleInitializer]
    internal static void OwnFolder()
    {
        AppFolder.Path = Path.Combine(Path.GetTempPath(), "layoutfixer-tests-" + Environment.ProcessId);
        BusyGarden.Wpf.Speech.Load(typeof(App).Assembly);
    }
}
