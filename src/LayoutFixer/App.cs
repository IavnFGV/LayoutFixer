using System.Windows;
using System.Windows.Interop;
using LayoutFixer.Hint;
using LayoutFixer.Screens;
using LayoutFixer.Windows32;
using BusyGarden.Support;
using BusyGarden.Wpf;

namespace LayoutFixer;

/// <summary>The icon near the clock, the key combination and what happens after it.</summary>
internal sealed class App(bool demo, bool updated) : Application
{
    private readonly HintScene hint = new();
    private TrayIcon? tray;
    private TrayMenu? menu;
    private MainWindow? window;
    private TextWindow? text;
    private bool busy, closing;
    private Listener? listener;

    internal AppSettings Settings { get; private set; } = new();
    internal Keyboard Keys { get; private set; } = null!;
    internal Services Services { get; private set; } = null!;
    internal Theme Theme { get; private set; } = null!;
    internal bool Demo => demo;

    /// <summary>Only pictures are needed: no icon near the clock and no keys.</summary>
    internal bool Still { get; init; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (Still) return;
        var other = StartupRegistration.OtherCopy();
        var first = AppFolder.MoveIn(demo ? [] : other == null ? [AppContext.BaseDirectory] : [AppContext.BaseDirectory, other]);
        TranslITMap.Reload();
        Settings = AppSettings.Load();
        if (first) Settings.Save();
        Speech.Choose(AppSettings.Choice<LanguageChoice>(Settings.Language));
        Theme = Dress(this, Settings);
        Animations.User = Settings.Animation;
        Services = new Services(demo, () => Settings.CheckUpdates);
        // The old copy started with Windows, now this one does it.
        if (first && other != null && Services.Install.CanInstall) StartupRegistration.SetEnabled(true);
        if (first && !demo)
        {
            Settings.StartedWithWindows = StartupRegistration.IsEnabled();
            Settings.Save();
        }
        DispatcherUnhandledException += (_, error) =>
        {
            Services.Log("crash", error.Exception);
            hint.Close();
            error.Handled = tray != null; // Once it lives near the clock, one failed action does not end it.
        };

        Keys = new Keyboard(Fix, hint.Dismiss);
        Register();
        Listen();
        tray = new TrayIcon((canvas, size) => Pictures.Icon(canvas, size, Theme.IconColors), Speech.Text("iris.tip"));
        tray.MenuAsked += () => menu!.Toggle(tray.Bounds());
        tray.OpenAsked += () => { menu!.Dismiss(); ShowSettings(); };
        Services.Checked += Fill;
        Speech.Changed += () => { tray.Update(Speech.Text("iris.tip")); Fill(); };
        Fill();
        if (Services.Install.TakeResult(updated) is var (version, problem))
            hint.Say(problem ?? Speech.Text("iris.updated", version.Product, version.Build), SelectedText.Mouse);
        if (first || demo) ShowSettings();
        Services.CheckDaily();
    }

    /// <summary>The icons only Iris needs, icons.json. A window takes them by name, so they come before the first one.</summary>
    private static readonly Lazy<int> OwnIcons = new(() =>
    {
        using var file = new System.IO.StreamReader(typeof(App).Assembly.GetManifestResourceStream("icons.json")!);
        return BusyGarden.Motion.Data.Icons.Register(file.ReadToEnd()).Count;
    });

    internal static Theme Dress(Application app, AppSettings settings)
    {
        _ = OwnIcons.Value;
        var pair = BusyGarden.Motion.Data.Colors.Current.Pairs.Any(pair => pair.Id == settings.Pair) ? settings.Pair : null;
        return Theme.Attach(app, "iris", pair, AppSettings.Choice<ThemeChoice>(settings.Theme));
    }

    /// <summary>For pictures: the look and the services without the keyboard and the icon near the clock.</summary>
    internal Theme Prepare()
    {
        Services = new Services(true, () => Settings.CheckUpdates);
        return Theme = Dress(this, Settings);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        closing = true;
        window?.Stop();
        Services?.Dispose();
        hint.Close();
        Keys?.Dispose();
        tray?.Dispose();
        base.OnExit(e);
    }

    /// <summary>The demo leaves the keys to the real program.</summary>
    internal bool Register() => demo || Keys.Register(Settings.HotkeyModifiers, Settings.HotkeyVk);

    /// <summary>Remembering begins, ends or gets another length, as the settings say.</summary>
    internal void Listen()
    {
        if (demo || Still) return;
        listener = Settings.Listen ? new Listener(Math.Clamp(Settings.ListenLength, 10, 1000), (held, key) => held == Settings.HotkeyModifiers && key == Settings.HotkeyVk) : null;
        Keys.Listen(listener);
    }

    internal void Listen(bool on)
    {
        Settings.Listen = on;
        Settings.Save();
        Listen();
        Fill();
        window?.Refresh();
    }

    /// <summary>What a reset does with the start together with Windows; null when it stays as it is.</summary>
    internal bool? StartAfterReset => !demo && Settings.StartedWithWindows is { } first && first != StartupRegistration.IsEnabled() ? first : null;

    /// <summary>All settings are as after the first start. The table of letters is the work of the user and stays.</summary>
    internal void Reset()
    {
        if (StartAfterReset is { } start) StartupRegistration.SetEnabled(start);
        Settings = new() { StartedWithWindows = Settings.StartedWithWindows };
        Settings.Save();
        Animations.User = Settings.Animation;
        Theme.Choose(ThemeChoice.System);
        Theme.ChoosePair(Theme.Flower.Pair ?? Theme.Flower.Id);
        Register();
        Listen();
        Speech.Choose(LanguageChoice.System);
        Fill();
        window?.Refresh();
    }

    internal static string AboutListening(int length) => Speech.Text("listen.about", length);

    private void AskToListen() => hint.Ask(
        $"{Speech.Text("listen.ask")}\n{AboutListening(Settings.ListenLength)}\n{Speech.Text("hint.yes-no")}",
        SelectedText.Mouse, () => Listen(true), seconds: 20);

    internal void Fill()
    {
        if (closing) return;
        menu?.CloseForGood();
        menu = new TrayMenu(Speech.Text("iris.name")) { Sign = new FlowerSign { Width = 22, Height = 22 } };
        if (demo || Keys.Registered) menu.SetState(
            Settings.Listen ? Speech.Text("menu.type-or-select", Settings.HotkeyDisplayName()) : Speech.Text("menu.select", Settings.HotkeyDisplayName()),
            Settings.Listen ? Speech.Text("menu.remembering", Settings.ListenLength) : null);
        else menu.SetState(Speech.Text("menu.taken", Settings.HotkeyDisplayName()), Speech.Text("menu.choose-another"));
        menu.Items =
        [
            new(Speech.Text("menu.by-hand"), ShowText) { Icon = "rename" },
            Settings.Listen ? new(Speech.Text("menu.forget"), () => Listen(false)) { Icon = "forget" }
                : new(Speech.Text("menu.remember"), AskToListen) { Icon = "remember" },
            new(Speech.Text("menu.settings"), ShowSettings) { Icon = "settings", Dot = Services.HasUpdate ? Speech.Text("menu.new-version") : null },
            new(Speech.Text("menu.exit"), Shutdown) { Separated = true },
        ];
    }

    internal TrayMenu? Menu => menu;
    internal MainWindow Window => window ??= new MainWindow(this);

    internal void ShowSettings()
    {
        if (tray == null && !Still || closing) return; // A second copy may ask before this one is ready.
        Open(Window);
    }

    internal void ShowText()
    {
        if (text == null)
        {
            text = new TextWindow();
            text.Closed += (closed, _) => { if (text == closed) text = null; };
        }
        Open(text);
    }

    private void Open(BusyGardenWindow window)
    {
        window.Icon = IconPicture.ForWindow((canvas, size) => Pictures.Icon(canvas, size, Theme.IconColors));
        if (window.IsVisible)
        {
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
            return;
        }
        window.OpenFrom(() => tray?.Bounds() is { } at ? new Rect(at.X, at.Y, at.Width, at.Height) : null);
    }

    private async void Fix()
    {
        if (busy) return;
        busy = true;
        try
        {
            var mouse = SelectedText.Mouse;
            // In our own window there is nothing to copy: it corrects at once.
            if (text != null && new WindowInteropHelper(text).Handle is var own && own != IntPtr.Zero && own == KeyboardLayout.GetForegroundWindow()) { text.Poke(); return; }
            var window = KeyboardLayout.GetForegroundWindow();
            var selected = await SelectedText.FindAsync(TimeSpan.FromMilliseconds(600));
            if (closing) return;
            if (selected == SelectedText.Password)
            {
                listener?.Text.Forget();
                hint.Say(Speech.Text("hint.password"), mouse);
                return;
            }
            if (selected == null && listener is { } typed && !string.IsNullOrWhiteSpace(typed.Phrase))
            {
                var done = await Corrector.Typed(typed);
                Services.Log(done);
                if (closing) return;
                if (done.Corrected == null) hint.Say(Speech.Text("hint.not-replaced"), mouse);
                else if (Settings.ShowHint) hint.Correct(done.Text!, done.Corrected, Speech.Text("hint.corrected"), null, mouse, keys: false);
                return;
            }
            if (selected?.Replace is { } replace)
            {
                var done = await Corrector.InPlace(selected.Text, replace, window);
                Services.Log(done);
                if (closing) return;
                if (done.Corrected != null)
                {
                    if (Settings.ShowHint) hint.Correct(selected.Text, done.Corrected, Speech.Text("hint.corrected"), selected.Place, mouse, keys: false);
                    return;
                }
            }
            // The clipboard is changed only after a yes.
            if (selected != null)
                Ask(selected.Text, Speech.Text("hint.not-in-place"), Speech.Text("hint.put-into-clipboard"));
            else if (ClipboardText.Get() is { } copied && !string.IsNullOrWhiteSpace(copied))
                Ask(copied, Speech.Text("hint.nothing-selected"), Speech.Text("hint.correct-clipboard"));
            else
                hint.Say(Speech.Text("hint.select-or-copy", Settings.HotkeyDisplayName()), mouse);

            void Ask(string text, string reason, string question) => hint.Ask(Question(text, reason, question), mouse, () => ToClipboard(text, mouse));
        }
        catch (Exception error) { Services.Log("fix_layout", error); }
        finally { busy = false; }
    }

    internal static string Question(string text, string reason, string question) =>
        $"{reason}\n{question}\n{HintCard.Short(text, 24)} → {HintCard.Short(TranslITMap.Convert(text), 24)}\n{Speech.Text("hint.yes-no")}";

    private void ToClipboard(string text, Point mouse)
    {
        if (closing) return;
        try
        {
            var done = Corrector.ToClipboard(text);
            Services.Log(done);
            if (done.Corrected == null)
                hint.Say(Speech.Text("hint.clipboard-busy"), mouse);
            else if (Settings.ShowHint)
                hint.Correct(text, done.Corrected, Speech.Text("hint.paste"), null, mouse, keys: true);
        }
        catch (Exception error) { Services.Log("fix_layout", error); }
    }
}
