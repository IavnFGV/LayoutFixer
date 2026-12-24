using System.Windows;
using BusyGarden.Wpf;

namespace LayoutFixer;

internal static class Program
{
    [STAThread]
    public static int Main(string[] arguments)
    {
        Speech.Load(typeof(App).Assembly);
        var demo = arguments.Contains("--demo");
        if (demo) AppFolder.Path = AppFolder.Of("demo");
        if (arguments is ["--shot", var folder, ..]) return Pictures.Make(folder);

        // One program near the clock. A second start shows the window of the first.
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\LayoutFixer.Show" + (demo ? ".Demo" : ""), out var first);
        if (!first) { show.Set(); return 0; }
        // The installer asks for this before it replaces the files.
        using var leave = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\LayoutFixer.Exit.{Environment.ProcessId}");
        var app = new App(demo, arguments.Contains("--updated"));
        var shown = ThreadPool.RegisterWaitForSingleObject(show, (_, _) => app.Dispatcher.BeginInvoke(() => app.ShowSettings()), null, Timeout.Infinite, false);
        var left = ThreadPool.RegisterWaitForSingleObject(leave, (_, _) => app.Dispatcher.BeginInvoke(() => app.Shutdown()), null, Timeout.Infinite, true);
        try { return app.Run(); }
        finally { shown.Unregister(null); left.Unregister(null); }
    }
}
