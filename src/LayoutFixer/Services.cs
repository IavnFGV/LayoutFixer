using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Palisadnik.Support;

namespace LayoutFixer;

/// <summary>Updates, the journal and messages to the developer.</summary>
internal sealed class Services
{
    private readonly Journal journal;

    internal AppInfo App { get; }
    internal UpdateChecker Checker { get; }
    internal UpdateDownload Download { get; }
    internal UpdateInstall Install { get; }
    internal Feedback Feedback { get; }

    /// <summary>It has become known whether there is a new version.</summary>
    internal event Action? Checked;

    internal Services(bool demo)
    {
        var folder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        App = AppInfo.From(typeof(Services).Assembly, "pocket-iris", "IavnFGV/LayoutFixer", "PocketIris", AppFolder.Path, "{6E0B7C52-3F0E-4C57-9B1B-6C7D5A3E4F18}") with
        {
            ReportSettings = Path.Combine(folder, "report-hub.json"),
            InstallRoot = Path.GetDirectoryName(folder) ?? folder,
            ExeName = "LayoutFixer.exe",
        };
        journal = new Journal(App);
        Checker = new UpdateChecker(App);
        Download = new UpdateDownload(App, journal);
        Install = new UpdateInstall(App, journal, demo);
        Feedback = new Feedback(App, journal);
    }

    internal bool HasUpdate => Checker.State == UpdateState.Available;

    /// <summary>Once after the start, without words if there is no network.</summary>
    internal async Task CheckQuietly()
    {
        if (!App.Version.Released) return;
        await Checker.CheckAsync();
        Told();
    }

    internal void Told() => Checked?.Invoke();

    /// <summary>Only the length and the layout. The text itself never gets to the journal.</summary>
    internal void Log(Correction done)
    {
        var problem = done.Text == null ? "NoText" : done.LayoutProblem;
        journal.Add(new JournalEvent(Guid.NewGuid().ToString(), problem == null ? "succeeded" : "failed", "fix_layout",
            problem == null ? null : new EventError(problem, null, null),
            Attributes: new() { ["length"] = JsonSerializer.SerializeToElement(done.Text?.Length ?? 0), ["layout"] = JsonSerializer.SerializeToElement(done.Layout) }));
    }

    /// <summary>The kind of the error and the place in the code. Its message may hold a text or a path of the user.</summary>
    internal void Log(string operation, Exception error)
    {
        var places = new StackTrace(error).GetFrames().Select(frame => frame.GetMethod()).Where(method => method != null)
            .Select(method => $"   at {method!.DeclaringType?.FullName}.{method.Name}");
        journal.Add(new JournalEvent(Guid.NewGuid().ToString(), "failed", operation, new EventError(error.GetType().FullName, null, string.Join("\n", places))));
    }
}
