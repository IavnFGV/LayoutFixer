using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using BusyGarden.Wpf;
using LayoutFixer.Screens;
using Xunit;

namespace LayoutFixer.Tests;

/// <summary>The real windows, far outside of the screen. There is one application for a process, so one test walks through all of it.</summary>
[Collection("Folder")]
public sealed class WindowTests
{
    [Fact]
    public void WindowHidesSpeaksBothLanguagesAndForgetsSettings()
    {
        Exception? problem = null;
        var thread = new Thread(() =>
        {
            var app = new App(demo: true, updated: false) { Still = true };
            app.Dispatcher.BeginInvoke(() =>
            {
                try { Walk(app); }
                catch (Exception error) { problem = error; }
                app.Shutdown();
            });
            app.Run(); // It comes back only when nothing holds the program.
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromMinutes(1)), "The window thread does not end.");
        Assert.True(problem == null, problem?.ToString());
    }

    private static void Walk(App app)
    {
        TranslITMap.Reload();
        TranslITMap.Map[0][0] = "own";
        Speech.Choose(LanguageChoice.Russian);
        app.Prepare();
        Animations.User = false;
        var window = Pictures.Aside(app.Window);
        var hand = Pictures.Aside(new TextWindow());
        foreach (var section in Enumerable.Range(0, window.Count)) { window.Section = section; Settle(); }

        // Another language: the same windows, every text at once.
        Assert.Contains("Вернуть как было", Texts(window));
        Speech.Choose(LanguageChoice.English);
        Settle();
        Assert.Equal(2, app.Windows.Count);
        foreach (var open in new Window[] { window, hand })
            Assert.DoesNotContain(Texts(open), text => text.Length > 1 && text != "Русский" && !text.Contains("привет") && text.Any(letter => letter is >= 'А' and <= 'я'));
        hand.Close();
        Assert.Single(app.Windows);

        // The cross hides, the same window comes back.
        window.Close();
        Settle();
        Assert.False(window.IsVisible);
        app.ShowSettings();
        Settle();
        Assert.True(window.IsVisible);
        Assert.Same(window, app.Windows.OfType<MainWindow>().Single());

        // A reset: all settings, but not the table.
        (app.Settings.HotkeyVk, app.Settings.ShowHint, app.Settings.Listen, app.Settings.ListenLength, app.Settings.CheckUpdates) = (0x4B, false, true, 50, false);
        (app.Settings.Theme, app.Settings.Pair, app.Settings.Language) = ("Dark", "sea", "English");
        app.Settings.StartedWithWindows = true;
        app.Theme.Choose(ThemeChoice.Dark);
        app.Theme.ChoosePair("sea");
        window.Refresh();
        Assert.Contains("Ctrl+Alt+K", Texts(window));
        app.Reset();
        Settle();
        var fresh = System.Text.Json.JsonSerializer.Serialize(new AppSettings { StartedWithWindows = true });
        Assert.Equal(fresh, System.Text.Json.JsonSerializer.Serialize(app.Settings));
        Assert.Equal(fresh, System.Text.Json.JsonSerializer.Serialize(AppSettings.Load()));
        Assert.Equal((ThemeChoice.System, "iris", LanguageChoice.System), (app.Theme.Choice, app.Theme.Pair.Id, Speech.Choice));
        Assert.Contains("Ctrl+Alt+F8", Texts(window));
        Assert.Equal("own", TranslITMap.Map[0][0]);
        Assert.False(File.Exists(TranslITMap.ConfigFilePath));

        window.Close(); // The program ends with a hidden window.
        Settle();
        Assert.False(window.IsVisible);
    }

    private static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static HashSet<string> Texts(DependencyObject root)
    {
        var found = new HashSet<string>();
        // Not the header: its two buttons come from Busy Garden 0.7.0 and keep the first language.
        if (root is Window window) (root, _) = ((DependencyObject)window.Content, found.Add(window.Title));
        void Look(DependencyObject at)
        {
            if (at is TextBlock block) found.Add(block.Text);
            if (at is TextBox { IsReadOnly: true } box) found.Add(box.Text);
            if (at is FrameworkElement { ToolTip: string tip }) found.Add(tip);
            if (at is UIElement) found.Add(AutomationProperties.GetName(at));
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++) Look(VisualTreeHelper.GetChild(at, i));
        }
        Look(root);
        return found;
    }
}
