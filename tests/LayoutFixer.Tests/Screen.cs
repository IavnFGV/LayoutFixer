using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using BusyGarden.Wpf;
using Xunit;

namespace LayoutFixer.Tests;

/// <summary>They share one folder and one application, so they go one after another.</summary>
[CollectionDefinition("Folder")]
public sealed class Folder : ICollectionFixture<Screen>;

/// <summary>The real windows on a thread of their own, far outside of the screen. There is one application for a process.</summary>
public sealed class Screen : IDisposable
{
    private readonly Thread thread;
    private readonly TaskCompletionSource<App> ready = new();

    public Screen()
    {
        thread = new Thread(() =>
        {
            Speech.Choose(LanguageChoice.Russian);
            var app = new App(demo: true, updated: false) { Still = true };
            app.Prepare();
            Animations.User = false;
            app.Dispatcher.BeginInvoke(() => ready.SetResult(app));
            app.Run(); // It comes back only when nothing holds the program.
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    internal void Run(Action<App> action)
    {
        var app = ready.Task.GetAwaiter().GetResult();
        app.Dispatcher.Invoke(() => action(app));
    }

    public void Dispose()
    {
        Run(app => app.Shutdown());
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "The window thread does not end.");
    }

    internal static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>As from the keyboard, but only to our window: nothing is typed on the computer.</summary>
    internal static void Press(Window window, Key key)
    {
        var source = PresentationSource.FromVisual(window)!;
        foreach (var part in new[] { Keyboard.PreviewKeyDownEvent, Keyboard.PreviewKeyUpEvent })
        {
            // Windows tells this with a real key; without it no focus frame is drawn.
            typeof(InputManager).GetProperty(nameof(InputManager.MostRecentInputDevice))!.SetValue(InputManager.Current, Keyboard.PrimaryDevice);
            InputManager.Current.ProcessInput(new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key) { RoutedEvent = part });
        }
        Settle();
    }

    internal static IEnumerable<T> Inside<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found) yield return found;
            foreach (var deeper in Inside<T>(child)) yield return deeper;
        }
    }
}

/// <summary>
/// Even far outside of the screen a window may take the keyboard from the person at the computer, and the person may take it from the test.
/// So these tests run on GitHub, where nobody works.
/// </summary>
public sealed class OnGitHubFactAttribute : FactAttribute
{
    public OnGitHubFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") Skip = "Takes the keyboard: runs on GitHub.";
    }
}
