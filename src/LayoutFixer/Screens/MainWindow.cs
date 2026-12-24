using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using BusyGarden.Wpf;
using BusyGarden.Wpf.Pages;

namespace LayoutFixer.Screens;

/// <summary>Settings, the table of letters, updates, messages to the developer and what the program is. The cross hides it: there is one for the whole life of the program.</summary>
internal sealed class MainWindow : BusyGardenWindow
{
    private readonly App app;
    private readonly ListBox sections = new();
    private readonly Grid pages = new() { Margin = new Thickness(22, 18, 14, 18) };
    private readonly UpdatePage updates = new();
    private readonly Ellipse dot = new() { Width = 8, Height = 8, Margin = new Thickness(8, 0, 0, 0) };
    private readonly List<Action> shows = [];
    private readonly Button reset = TablePage.Button("reset.title");

    internal MainWindow(App app)
    {
        this.app = app;
        this.Say(TitleProperty, "iris.name");
        (Width, Height, MinWidth, MinHeight) = (792, 592, 672, 492);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        (CanHide, HideOnClose) = (true, true);
        Sign = new FlowerSign { BloomOnHover = true };

        sections.SetResourceReference(StyleProperty, "SectionList");
        sections.Say(AutomationProperties.NameProperty, "sections.title");
        sections.SelectionChanged += (_, e) => { if (e.Source == sections) Turn(); };

        var services = app.Services;
        updates.Connect(new UpdateSource(services.App, services.Checker)
        {
            Download = services.Download, Install = services.Install,
            Daily = () => Settings.CheckUpdates, DailyChosen = on => { Settings.CheckUpdates = on; Settings.Save(); },
        });
        updates.Checked += services.Told;
        var feedback = new FeedbackPage();
        Keep(() => feedback.Connect(services.Feedback, Speech.Text("feedback.journal")));

        Moves.SetPages(pages, true);
        Add("fix", "sections.correction", Scroll(Correction()));
        Add("remember", "sections.typed", Scroll(Typed()));
        var table = new TablePage();
        Keep(table.Refresh);
        Add("table", "sections.table", table);
        Add("view", "sections.view", Scroll(Look()));
        var update = Add("update", "sections.update", updates, dot);
        Add("write", "sections.write", feedback);
        Add("about", "sections.about", About(services));
        dot.SetResourceReference(Shape.FillProperty, "Accent");
        void Mark()
        {
            Moves.SetDot(dot, services.HasUpdate);
            AutomationProperties.SetName(update, Speech.Text(services.HasUpdate ? "sections.update-new" : "sections.update"));
        }
        Keep(Mark);

        var version = TablePage.Words(null, "NoteText");
        Keep(() => version.Text = Speech.Text("iris.version", UpdatePage.Title(services.App.Version)));
        version.Margin = new Thickness(10, 4, 10, 8);
        DockPanel.SetDock(version, Dock.Bottom);
        var side = new DockPanel { Margin = new Thickness(8, 10, 8, 10) };
        side.Children.Add(version);
        side.Children.Add(sections);
        var border = new Border { Width = 200, BorderThickness = new Thickness(0, 0, 1, 0), Child = side };
        border.SetResourceReference(Border.BorderBrushProperty, "Line");
        DockPanel.SetDock(border, Dock.Left);
        var all = new DockPanel();
        all.Children.Add(border);
        all.Children.Add(pages);
        Content = all;
        Section = 0;

        Speech.Changed += Refresh;
        services.Checked += Found;
        Closed += (_, _) => { Speech.Changed -= Refresh; services.Checked -= Found; };
        void Found()
        {
            updates.WorkChanged(); // The schedule may have found a version while the window was open.
            Mark();
        }
        // Shown again, the window would give the keyboard to the field of the combination, and that one switches the combination off.
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) return;
            System.Windows.Input.Keyboard.ClearFocus();
            FocusManager.SetFocusedElement(this, null);
        };
    }

    internal int Count => pages.Children.Count;
    internal int Section { get => sections.SelectedIndex; set => sections.SelectedIndex = value; }

    /// <summary>The program ends: a download stops and goes on next time.</summary>
    internal void Stop() => updates.Stop();

    internal void AskToReset() => reset.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

    /// <summary>Another language, or the settings were changed elsewhere: in the menu near the clock, by a reset.</summary>
    internal void Refresh() => shows.ForEach(show => show());

    private AppSettings Settings => app.Settings;

    /// <summary>Now and at every Refresh.</summary>
    private void Keep(Action show)
    {
        show();
        shows.Add(show);
    }

    private ListBoxItem Add(string icon, string key, FrameworkElement page, FrameworkElement? mark = null)
    {
        var row = new DockPanel();
        if (mark != null) { DockPanel.SetDock(mark, Dock.Right); row.Children.Add(mark); }
        row.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap }.Say(TextBlock.TextProperty, key));
        var item = new ListBoxItem { Content = row }.Say(AutomationProperties.NameProperty, key);
        BusyGarden.Wpf.Sign.SetIcon(item, icon); // Sign alone is the flower of this window.
        sections.Items.Add(item);
        page.Visibility = Visibility.Collapsed;
        if (page is UserControl) page.Margin = new Thickness(0, 0, 8, 0);
        pages.Children.Add(page);
        return item;
    }

    private void Turn()
    {
        for (var i = 0; i < pages.Children.Count; i++) pages.Children[i].Visibility = i == Section ? Visibility.Visible : Visibility.Collapsed;
        if (pages.Children[Section] == updates && !app.Demo) updates.Begin();
    }

    private static ScrollViewer Scroll(UIElement content) => new() { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

    private StackPanel Correction()
    {
        var panel = Page();
        Head(panel, "keys.title");
        Note(panel, "keys.about");
        var keys = new HotkeyBox(app);
        panel.Children.Add(keys);
        var taken = new Border { Child = TablePage.Words("keys.taken", "BodyText"), Margin = new Thickness(0, 8, 0, 0) };
        taken.SetResourceReference(StyleProperty, "WarningBar");
        panel.Children.Add(taken);
        Keep(() =>
        {
            keys.Refresh();
            taken.Visibility = app.Demo || app.Keys.Registered || keys.Choosing ? Visibility.Collapsed : Visibility.Visible;
        });
        keys.Chosen += () => { Refresh(); app.Fill(); };

        Head(panel, "work.title");
        Check(panel, "work.show-hint", () => Settings.ShowHint, on => Settings.ShowHint = on);
        var demo = false; // The demo leaves Windows alone.
        var start = Check(panel, "work.start", () => app.Demo ? demo : StartupRegistration.IsEnabled(), on => { if (app.Demo) demo = on; else StartupRegistration.SetEnabled(on); });
        Activated += (_, _) => start(); // Windows has its own switch for it.
        Old();
        return panel;

        // Up to version 0.6 the journal held every corrected text. The file belongs to the user, so only on request.
        void Old()
        {
            var file = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "layoutfixer.log");
            if (app.Demo || !File.Exists(file)) return;
            var row = new StackPanel();
            var about = TablePage.Words(null, "BodyText");
            Keep(() => about.Text = Speech.Text("work.old-journal", file));
            row.Children.Add(about);
            var bar = new Border { Child = row, Margin = new Thickness(0, 8, 0, 0) };
            bar.SetResourceReference(StyleProperty, "MessageBar");
            var delete = TablePage.Button("work.delete-old-journal", () =>
            {
                try { File.Delete(file); bar.Visibility = Visibility.Collapsed; }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { app.Services.Log("delete_old_journal", error); }
            });
            (delete.Margin, delete.HorizontalAlignment) = (new Thickness(0, 8, 0, 0), HorizontalAlignment.Left);
            row.Children.Add(delete);
            panel.Children.Add(bar);
        }
    }

    private StackPanel Typed()
    {
        var panel = Page();
        Check(panel, "listen.on", () => Settings.Listen, app.Listen);
        var about = TablePage.Words(null, "NoteText");
        about.Margin = new Thickness(28, 0, 0, 2);
        Keep(() => about.Text = App.AboutListening(Settings.ListenLength));
        panel.Children.Add(about);
        Head(panel, "listen.how-much");
        Choices(panel, "Lengths", [.. AppSettings.ListenLengths.Select(length => (length, (Func<string>)(() => Speech.Text("listen.letters", length))))], () => Settings.ListenLength, length =>
        {
            Settings.ListenLength = length;
            app.Listen();
            app.Fill();
            Refresh();
        });
        return panel;
    }

    private StackPanel Look()
    {
        var panel = Page();
        Head(panel, "view.theme");
        Choices(panel, "Themes", [(ThemeChoice.System, () => Speech.Text("view.as-windows")), (ThemeChoice.Light, () => Speech.Text("view.light")), (ThemeChoice.Dark, () => Speech.Text("view.dark"))],
            () => app.Theme.Choice, choice => { Settings.Theme = choice.ToString(); app.Theme.Choose(choice); });
        var colors = new Decorator { Margin = new Thickness(0, 6, 0, 0) };
        bool? told = null;
        Keep(() =>
        {
            if (told == Speech.Russian) return;
            told = Speech.Russian;
            var picker = new PairPicker(); // It names the colors in one language only.
            picker.Chosen += id => { Settings.Pair = id; Settings.Save(); };
            colors.Child = picker;
        });
        panel.Children.Add(colors);

        Head(panel, "view.language");
        Choices(panel, "Languages", [(LanguageChoice.System, () => Speech.Text("view.as-windows")), (LanguageChoice.Russian, () => "Русский"), (LanguageChoice.English, () => "English")],
            () => Speech.Choice, choice => { Settings.Language = choice.ToString(); Speech.Choose(choice); });
        Head(panel, "view.motion");
        Check(panel, "view.animation", () => Settings.Animation, on => Animations.User = Settings.Animation = on);

        reset.Click += (_, _) => Refresh(); // The question tells about the start with Windows.
        (reset.HorizontalAlignment, reset.Margin) = (HorizontalAlignment.Left, new Thickness(0, 14, 0, 0));
        var question = TablePage.Words(null, "BodyText");
        Keep(() => question.Text = Speech.Text("reset.ask") + " " + Speech.Text(app.StartAfterReset switch { true => "reset.start-on", false => "reset.start-off", null => "reset.start-same" }));
        panel.Children.Add(reset);
        panel.Children.Add(TablePage.Ask(reset, question, "reset.yes", "reset.no", app.Reset));
        return panel;
    }

    private static StackPanel Page() => new() { Margin = new Thickness(0, 0, 8, 0) };

    private static void Head(Panel panel, string key)
    {
        var head = TablePage.Words(key, "SectionText");
        head.Margin = new Thickness(0, panel.Children.Count == 0 ? 0 : 20, 0, 4);
        panel.Children.Add(head);
    }

    private static void Note(Panel panel, string key)
    {
        var note = TablePage.Words(key, "NoteText");
        note.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(note);
    }

    /// <returns>Shows it again when it was changed elsewhere.</returns>
    private Action Check(Panel panel, string key, Func<bool> now, Action<bool> change)
    {
        var check = new CheckBox { Content = new TextBlock { TextWrapping = TextWrapping.Wrap }.Say(TextBlock.TextProperty, key), Margin = new Thickness(0, 4, 0, 4) }.Say(AutomationProperties.NameProperty, key);
        void Show() => check.IsChecked = now();
        Keep(Show);
        void Changed(bool on)
        {
            if (on == now()) return;
            change(on);
            Settings.Save();
            Show(); // Windows may have refused.
        }
        check.Checked += (_, _) => Changed(true);
        check.Unchecked += (_, _) => Changed(false);
        panel.Children.Add(check);
        return Show;
    }

    private void Choices<T>(Panel panel, string group, (T Value, Func<string> Name)[] all, Func<T> now, Action<T> choose) where T : struct
    {
        var row = new WrapPanel();
        foreach (var (value, name) in all)
        {
            var button = new RadioButton { GroupName = group, Margin = new Thickness(0, 0, 6, 0) };
            button.SetResourceReference(StyleProperty, "PaletteChoice");
            Keep(() =>
            {
                button.Content = name();
                AutomationProperties.SetName(button, name());
                button.IsChecked = value.Equals(now());
            });
            button.Checked += (_, _) =>
            {
                if (value.Equals(now())) return;
                choose(value);
                Settings.Save();
            };
            row.Children.Add(button);
        }
        panel.Children.Add(row);
    }

    private AboutPage About(Services services)
    {
        var page = new AboutPage();
        var sign = new FlowerSign { BloomOnHover = true };
        Keep(() => page.Connect(new AboutInfo(Speech.Text("iris.short-name"), Speech.Text("about.purpose"), services.App.Version, Speech.Text("about.story"))
        {
            Network = Speech.Text("about.network"),
            Licenses = Speech.Text("about.licence"),
            Links = [(Speech.Text("about.source"), new Uri("https://github.com/" + services.App.Repo)), (Speech.Text("about.garden"), new Uri("https://github.com/IavnFGV/busy-garden"))],
        }, sign));
        return page;
    }
}
