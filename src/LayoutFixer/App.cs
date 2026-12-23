using System.Windows;
using System.Windows.Interop;
using LayoutFixer.Hint;
using LayoutFixer.Screens;
using LayoutFixer.Windows32;
using Palisadnik.Support;
using Palisadnik.Wpf;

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
        Services = new Services(demo);
        // The old copy started with Windows, now this one does it.
        if (first && other != null && Services.Install.CanInstall) StartupRegistration.SetEnabled(true);
        DispatcherUnhandledException += (_, error) =>
        {
            Services.Log("crash", error.Exception);
            hint.Close();
            error.Handled = tray != null; // Once it lives near the clock, one failed action does not end it.
        };

        Keys = new Keyboard(Fix, hint.Dismiss);
        Register();
        Listen();
        tray = new TrayIcon((canvas, size) => Pictures.Icon(canvas, size, Theme.IconColors), Speech.Of("Ирис: исправляет раскладку", "Pocket Iris: fixes the keyboard layout"));
        tray.MenuAsked += () => menu!.Toggle(tray.Bounds());
        tray.OpenAsked += () => { menu!.Dismiss(); ShowSettings(); };
        Services.Checked += Fill;
        Fill();
        if (Services.Install.TakeResult(updated) is var (version, problem))
            hint.Say(problem ?? Speech.Of($"Ирис обновлён до версии {version.Product}, сборка {version.Build}.", $"Pocket Iris is updated to {version.Product}, build {version.Build}."), SelectedText.Mouse);
        if (first || demo) ShowSettings();
        _ = Services.CheckQuietly();
    }

    /// <summary>The icons only Iris needs, icons.json. A window takes them by name, so they come before the first one.</summary>
    private static readonly Lazy<int> OwnIcons = new(() =>
    {
        using var file = new System.IO.StreamReader(typeof(App).Assembly.GetManifestResourceStream("icons.json")!);
        return Palisadnik.Motion.Data.Icons.Register(file.ReadToEnd()).Count;
    });

    internal static Theme Dress(Application app, AppSettings settings)
    {
        _ = OwnIcons.Value;
        var pair = Palisadnik.Motion.Data.Colors.Current.Pairs.Any(pair => pair.Id == settings.Pair) ? settings.Pair : null;
        return Theme.Attach(app, "iris", pair, AppSettings.Choice<ThemeChoice>(settings.Theme));
    }

    /// <summary>For pictures: the look and the services without the keyboard and the icon near the clock.</summary>
    internal Theme Prepare()
    {
        Services = new Services(true);
        return Theme = Dress(this, Settings);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        closing = true;
        window?.Stop();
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
        window?.ShowListening();
    }

    internal static string AboutListening(int length) => Speech.Of(
        $"Помню до {length} последних знаков, только в памяти. Забываю после Enter, щелчка мышью, стрелок и смены окна. Пароль тоже побудет в памяти до Enter.",
        $"I remember up to {length} last letters, only in memory. I forget them after Enter, a click, arrows and another window. A password stays in memory until Enter too.");

    private void AskToListen() => hint.Ask(
        $"{Speech.Of("Запоминать, что вы набираете?", "Remember what you type?")}\n{AboutListening(Settings.ListenLength)}\n{Speech.Of("Enter – да, Esc – нет", "Enter – yes, Esc – no")}",
        SelectedText.Mouse, () => Listen(true), seconds: 20);

    internal void Fill()
    {
        if (closing) return;
        menu?.CloseForGood();
        menu = new TrayMenu(Speech.Of("Ирис", "Pocket Iris")) { Sign = new FlowerSign { Width = 22, Height = 22 } };
        if (demo || Keys.Registered) menu.SetState(
            Settings.Listen ? Speech.Of($"Наберите или выделите текст и нажмите {Settings.HotkeyDisplayName()}", $"Type or select a text and press {Settings.HotkeyDisplayName()}")
                : Speech.Of($"Выделите текст и нажмите {Settings.HotkeyDisplayName()}", $"Select a text and press {Settings.HotkeyDisplayName()}"),
            Settings.Listen ? Speech.Of($"Помню набранное: до {Settings.ListenLength} знаков", $"I remember what you type: up to {Settings.ListenLength} letters") : null);
        else menu.SetState(Speech.Of($"{Settings.HotkeyDisplayName()} занято", $"{Settings.HotkeyDisplayName()} is taken"), Speech.Of("Выберите другое сочетание в настройках", "Choose another combination in the settings"));
        menu.Items =
        [
            new(Speech.Of("Исправить вручную", "Correct by hand"), ShowText) { Icon = "rename" },
            Settings.Listen ? new(Speech.Of("Не запоминать набранное", "Stop remembering what I type"), () => Listen(false)) { Icon = "forget" }
                : new(Speech.Of("Запоминать набранное…", "Remember what I type…"), AskToListen) { Icon = "remember" },
            new(Speech.Of("Настройки", "Settings"), ShowSettings) { Icon = "settings", Dot = Services.HasUpdate ? Speech.Of("есть новая версия", "there is a new version") : null },
            new(Speech.Of("Выйти", "Exit"), Shutdown) { Separated = true },
        ];
    }

    internal void ShowSettings()
    {
        if (tray == null && !Still || closing) return; // A second copy may ask before this one is ready.
        if (window == null)
        {
            window = new MainWindow(this);
            window.Closed += (closed, _) => { if (window == closed) window = null; }; // Another language brings a new window.
        }
        Open(window);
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

    private void Open(PalisadnikWindow window)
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

    /// <summary>Another language: open windows keep theirs, so they are made anew.</summary>
    internal void Retell(LanguageChoice choice)
    {
        Speech.Choose(choice);
        var old = window;
        window = new MainWindow(this);
        window.Closed += (closed, _) => { if (window == closed) window = null; };
        if (old != null)
        {
            (window.WindowStartupLocation, window.Left, window.Top) = (WindowStartupLocation.Manual, old.Left, old.Top);
            (window.Width, window.Height, window.AppearOnShow) = (old.Width, old.Height, false);
        }
        window.Icon = old?.Icon;
        window.Show();
        old?.CloseForGood();
        text?.CloseForGood();
        tray?.Update(Speech.Of("Ирис: исправляет раскладку", "Pocket Iris: fixes the keyboard layout"));
        Fill();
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
                hint.Say(Speech.Of("Это поле пароля, его я не трогаю.", "This is a password, I do not touch it."), mouse);
                return;
            }
            if (selected == null && listener is { } typed && !string.IsNullOrWhiteSpace(typed.Phrase))
            {
                var done = await Corrector.Typed(typed);
                Services.Log(done);
                if (closing) return;
                if (done.Corrected == null) hint.Say(Speech.Of("Не получилось заменить набранное. Попробуйте ещё раз.", "Could not replace what you typed. Try again."), mouse);
                else if (Settings.ShowHint) hint.Correct(done.Text!, done.Corrected, Speech.Of("Исправлено", "Corrected"), null, mouse, keys: false);
                return;
            }
            if (selected?.Replace is { } replace)
            {
                var done = await Corrector.InPlace(selected.Text, replace, window);
                Services.Log(done);
                if (closing) return;
                if (done.Corrected != null)
                {
                    if (Settings.ShowHint) hint.Correct(selected.Text, done.Corrected, Speech.Of("Исправлено", "Corrected"), selected.Place, mouse, keys: false);
                    return;
                }
            }
            // The clipboard is changed only after a yes.
            if (selected != null)
                Ask(selected.Text, Speech.Of("Здесь текст на месте не заменить.", "The text cannot be replaced here."), Speech.Of("Положить исправленный в буфер?", "Put the corrected one into the clipboard?"));
            else if (ClipboardText.Get() is { } copied && !string.IsNullOrWhiteSpace(copied))
                Ask(copied, Speech.Of("Выделенного текста не вижу.", "I see no selected text."), Speech.Of("Исправить текст в буфере?", "Correct the text in the clipboard?"));
            else
                hint.Say(Speech.Of($"Выделите или скопируйте текст, потом нажмите {Settings.HotkeyDisplayName()}.", $"Select or copy a text, then press {Settings.HotkeyDisplayName()}."), mouse);

            void Ask(string text, string reason, string question) => hint.Ask(Question(text, reason, question), mouse, () => ToClipboard(text, mouse));
        }
        catch (Exception error) { Services.Log("fix_layout", error); }
        finally { busy = false; }
    }

    internal static string Question(string text, string reason, string question) =>
        $"{reason}\n{question}\n{HintCard.Short(text, 24)} → {HintCard.Short(TranslITMap.Convert(text), 24)}\n{Speech.Of("Enter – да, Esc – нет", "Enter – yes, Esc – no")}";

    private void ToClipboard(string text, Point mouse)
    {
        if (closing) return;
        try
        {
            var done = Corrector.ToClipboard(text);
            Services.Log(done);
            if (done.Corrected == null)
                hint.Say(Speech.Of("Буфер обмена занят другой программой. Попробуйте ещё раз.", "Another program holds the clipboard. Try again."), mouse);
            else if (Settings.ShowHint)
                hint.Correct(text, done.Corrected, Speech.Of("Ctrl+V – вставить", "Ctrl+V to paste"), null, mouse, keys: true);
        }
        catch (Exception error) { Services.Log("fix_layout", error); }
    }
}
